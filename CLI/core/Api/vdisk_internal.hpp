// libvdisk C ABI 的内部共享定义
// 这个头只在 core/Api/ 内部用，不对外暴露。外部契约看 include/vdisk.h。
// 拆成三个 .cpp 是因为 vdisk_abi.cpp 单文件太长：
//   vdisk_abi.cpp       导出面 + 主流程
//   vdisk_index.cpp     索引派生缓存与刷新
//   vdisk_ptd_hold.cpp  挂载期间占住 .ptd
// 三个文件共用下面这个结构体和一批小工具，所以放头里。
#ifndef VDISK_INTERNAL_HPP
#define VDISK_INTERNAL_HPP

#include "vdisk.h"
#include "FileEncryptor.hpp"   // SecureBuffer / random_read_ptd
#include "vault_index.hpp"     // VaultMeta / VaultEntry
#include "ptd_meta.hpp"        // PtdMeta / PtdReadSession
#include "ptd_format.hpp"      // CryptoMode

#include <list>
#include <string>
#include <unordered_map>
#include <unordered_set>
#include <vector>
#include <atomic>
#include <mutex>

// KEK 缓存上限与存活时间
constexpr size_t   LRU_MAX = 2048;              // 活跃 KEK 条数上限
constexpr uint64_t LRU_TTL_MS = 5ull * 60 * 1000;   // 5 分钟没碰就扔

// 单个 KEK 的缓存条目
struct KekEntry {
    SecureBuffer kek;          // 32 字节 Argon2id 输出
    uint64_t last_used_ms = 0;
};

// 目录下的一个子项
struct DirChild {
    std::string name;
    uint64_t size = 0;
    uint64_t mtime = 0;
};

// 库内部状态。vdisk.h 里这个类型是不透明的，库外看不到里面的字段。
struct VDiskHandle {
    std::string library_dir;
    VaultMeta meta;
    bool unlocked = false;
    SecureBuffer passphrase;                 // 逐文件随机读用
    std::vector<VaultEntry> index;           // 解锁后读进来的索引条目
    std::vector<std::string> name_scratch;   // readdir 的 name 临时存储
    // 索引派生缓存：索引重载时重建一次（O(N)），之后 readdir/getattr/stat_space
    // 都走这里，热点路径降到 O(1) 或 O(子项数)。文件数一多，
    // 每次扫全量索引会让 Explorer 滚动卡得没法用。
    std::unordered_map<std::string, size_t> index_map;                   // rel_path → h->index 下标
    std::unordered_map<std::string, std::vector<DirChild>> dir_children; // 父目录 → 子项
    std::unordered_map<std::string, uint64_t> dir_mtime;                // 目录 rel → mtime
    std::unordered_set<std::string> dir_set;                            // 目录 rel 集合
    uint64_t index_used_bytes = 0;              // 索引内文件明文总量
    uint64_t index_trash_bytes = 0;             // 其中回收站占的
    uint64_t feindex_stamp_ms = 0;              // 索引 mtime 轮询节流
    std::unordered_map<std::string, KekEntry> kek_cache;
    std::list<std::string> kek_lru;             // 队首最近用
    // salt 级 KEK 缓存：同一个盐的多个文件共用一次 KDF 派生，
    // 批量入盘时省时间的就是这一层。
    std::unordered_map<std::string, KekEntry> salt_kek_cache;
    std::list<std::string> salt_kek_lru;
    std::string mount_point;
    bool mounted = false;
    bool rw = false;          // 可写挂载标志
#ifdef _WIN32
    // 挂载期间占住的 .ptd：握住句柄让外部进程删不掉、移动不了。
    // 值是 HANDLE（Windows 上就是 void*），这里统一按 void* 存。
    std::unordered_map<std::string, void*> held_ptd;
#endif
    // 空闲超时自动锁。ipc / main / watchdog 共用这一份。
    // 批间 touch_activity 间隔超过阈值就算活动。
    std::atomic<uint64_t> last_activity_ms{0};
    uint32_t idle_timeout_s = 0;
    // 索引版本戳：变了说明索引被外部改过，得重读。
    // feindex_sharded 为 false 表示回退到旧的单 .feindex 格式。
    uint64_t feindex_mtime = 0;
    uint64_t feindex_size = 0;
    bool     feindex_sharded = false;
    // 预读缓存
    bool     cache_on = false;
    uint64_t cache_cap_bytes = 0;
    uint32_t cache_ahead = 0;
    std::unordered_map<std::string, std::vector<unsigned char>> seg_cache;
    std::unordered_map<std::string, PtdReadSession*> ptd_sess;   // 非压缩读会话
    std::list<std::string> seg_lru;
    std::unordered_map<std::string, std::list<std::string>::iterator> seg_lru_pos;
    uint64_t seg_bytes = 0;
    // 跨批导入共享 KEK
    bool import_active = false;
    std::vector<unsigned char> import_salt;   // ARGON2_SALT_LEN
    SecureBuffer import_kek;                   // ARGON2_OUTPUT_LEN
    // WinFSP dispatcher 是多线程的
    std::recursive_mutex mtx;
    // 索引损坏放行标志，用户进库后可点「重建索引」
    bool index_damaged = false;
};

namespace vdisk_internal {

// ---- 路径与大小写 ----

// 虚拟路径转索引里的 rel_path，空串代表库根
std::string vpath_to_rel(const char* vpath);

// 取 rel_path 的最后一段
std::string rel_basename(const std::string& rel);

// 查找键统一转 ASCII 小写。Windows 语义大小写不敏感，
// 而 WinFSP 驱动给回来的路径会被大写归一化，精确匹配必然失配。
// 显示仍用原始大小写。
std::string ci_key(const std::string& s);

// a 是否以 b 开头（b 是前缀，逐字符比）
bool ci_starts_with(const std::string& a, const std::string& b);

// 两个路径是否相等（忽略 ASCII 大小写）
bool ci_equal(const std::string& a, const std::string& b);

// 是否落在保留命名空间里
bool rel_is_reserved(const std::string& rel);

// ---- 索引查找 ----

// 按 rel_path 找条目：先精确（快路径），再大小写不敏感扫描
const VaultEntry* find_entry(const std::vector<VaultEntry>& idx, const std::string& rel);

// 可写版本
VaultEntry* find_mut(VDiskHandle* h, const std::string& rel);

// 该 rel 是不是目录（有显式条目看条目，否则看有没有子项）
bool is_dir(const std::vector<VaultEntry>& idx, const std::string& rel);

// ---- 路径与时间 ----

// .ptd 的实际存放路径
std::string ptd_path_for(const std::string& library_dir, const std::string& rel,
                         const std::string& store);

// 随机存储名
std::string random_store_name();

// 单调时钟毫秒数
uint64_t now_ms();

// ---- 索引维护（vdisk_index.cpp 实现）----

// 读索引的当前版本戳
void index_stamp(const std::string& dir, uint64_t& mtime, uint64_t& size, bool& sharded);

// 重建索引派生缓存。调用方必须持有 h->mtx。
void rebuild_index_caches(VDiskHandle* h);

// 检查索引有没有被外部改过，改了就重读。调用方必须持有 h->mtx。
void refresh_index_locked(VDiskHandle* h);

// 无条件重读索引。调用方必须持有 h->mtx。
void refresh_index_locked_force(VDiskHandle* h);

// ---- .ptd 占用（vdisk_ptd_hold.cpp 实现）----

// 占住一个 .ptd
void hold_ptd(VDiskHandle* h, const std::string& ptd);

// 放开一个 .ptd
void release_ptd(VDiskHandle* h, const std::string& ptd);

// 放开全部
void release_all_ptd(VDiskHandle* h);

// 索引变了，按新条目重新占位
void refresh_held_ptd(VDiskHandle* h);

}  // namespace vdisk_internal

#endif  // VDISK_INTERNAL_HPP
