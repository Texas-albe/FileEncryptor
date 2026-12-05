// 索引派生缓存与刷新。这一层只管「索引的内存视图」：把 vault_read_index 读回来的条目变成
// 几张查表，readdir/getattr/stat_space 直接查表，不再每次扫全量索引。
// 磁盘上的索引文件本身由 core/Vault/vault_index.cpp 管。
#include "vdisk_internal.hpp"

#include "vault_index.hpp"

#include <filesystem>

namespace fs = std::filesystem;

namespace vdisk_internal {

// 读索引的当前版本戳。
// sharded 只用于日志和兼容判断，不参与判等。
void index_stamp(const std::string& dir, uint64_t& mtime, uint64_t& size, bool& sharded) {
    std::error_code ec;
    sharded = fs::exists(fs::u8path(dir + "/.feindex.d"), ec);
    mtime = vault_index_stamp(dir);
    size = 0;
}

// 重建索引派生缓存。调用方必须持有 h->mtx。
// 原来的做法是 readdir/getattr 每次线性扫整份索引，readdir 还要嵌套去重，
// 复杂度 O(N²)。文件一多，Explorer 反复滚动目录就能把界面卡死。
// 这里一次性把索引拆成几张表，之后每次查询降到 O(1) 或 O(子项数)。
void rebuild_index_caches(VDiskHandle* h) {
    h->index_map.clear();
    h->dir_children.clear();
    h->dir_mtime.clear();
    h->dir_set.clear();
    h->dir_set.insert("");   // 根永远是一个目录
    std::unordered_set<std::string> seen_child;   // 子项去重
    uint64_t used = 0;
    uint64_t trash = 0;

    // 第一遍：先扫出隐式目录（只有子项、没有显式目录条目的那些）。
    // 这类目录的 mtime 取子孙的最大值。
    {
        std::unordered_map<std::string, uint64_t> dmax;
        std::vector<std::string> comp;
        for (size_t i = 0; i < h->index.size(); ++i) {
            const VaultEntry& e = h->index[i];
            const std::string& rel = e.rel_path;
            if (rel.empty()) continue;
            if (e.is_dir) {
                h->dir_mtime[ci_key(rel)] = (uint64_t)e.mtime;
                continue;
            }
            comp.clear();
            std::string cur;
            for (char c : rel) {
                if (c == '/') { if (!cur.empty()) comp.push_back(cur); cur.clear(); }
                else cur += c;
            }
            if (!cur.empty()) comp.push_back(cur);
            std::string anc;   // 逐级拼出父目录
            for (size_t k = 0; k + 1 < comp.size(); ++k) {
                anc = anc.empty() ? comp[k] : (anc + "/" + comp[k]);
                auto& m = dmax[ci_key(anc)];
                if ((uint64_t)e.mtime > m) m = (uint64_t)e.mtime;
            }
        }
        for (auto& kv : dmax)
            if (!h->dir_mtime.count(kv.first)) h->dir_mtime[kv.first] = kv.second;
    }

    // 第二遍：建主表和目录子项表
    for (size_t i = 0; i < h->index.size(); ++i) {
        const VaultEntry& e = h->index[i];
        const std::string& rel = e.rel_path;
        if (rel.empty()) continue;                 // 防御
        h->index_map[ci_key(rel)] = i;             // 键统一小写
        if (!e.is_dir) {
            uint64_t sz = (e.size > 0) ? (uint64_t)e.size : 0;
            used += sz;
            if (rel_is_reserved(rel)) trash += sz;
        }
        // 把路径拆成各级分量
        std::vector<std::string> comp;
        std::string cur;
        for (char c : rel) {
            if (c == '/') { if (!cur.empty()) comp.push_back(cur); cur.clear(); }
            else cur += c;
        }
        if (!cur.empty()) comp.push_back(cur);
        if (comp.empty()) continue;
        // 末层分量：文件是最后一段，目录是最后一段（目录条目本身也要登记）
        size_t last_component = e.is_dir ? comp.size() : comp.size() - 1;
        // 逐层把目录挂上去
        std::string dparent;
        for (size_t k = 0; k < last_component; ++k) {
            std::string dir = dparent.empty() ? comp[k] : (dparent + "/" + comp[k]);
            h->dir_set.insert(ci_key(dir));
            std::string dkey = dparent.empty() ? comp[k] : (dparent + "/" + comp[k]);
            if (seen_child.insert(dkey).second) {
                auto dm = h->dir_mtime.find(ci_key(dir));
                h->dir_children[ci_key(dparent)].push_back(
                    { comp[k], 0, dm != h->dir_mtime.end() ? dm->second : 0 });   // 目录
            }
            dparent = dir;
        }
        // 末层挂上去。readdir 偶尔会把目录自身返回来，跳过。
        if (!e.is_dir) {
            std::string leaf = comp.back();
            std::string lkey = dparent.empty() ? leaf : (dparent + "/" + leaf);
            if (seen_child.insert(lkey).second)
                h->dir_children[ci_key(dparent)].push_back({ leaf, (uint64_t)e.size, (uint64_t)e.mtime });
        }
        if (e.is_dir) h->dir_set.insert(ci_key(rel));
    }
    h->index_used_bytes = used;
    h->index_trash_bytes = trash;
}

// 检查索引有没有被外部改过，改了就重读。调用方必须持有 h->mtx。
void refresh_index_locked(VDiskHandle* h) {
    if (!h->unlocked) return;
    // 轮询节流：200 毫秒内直接信上次的判定结果。
    // Explorer 会连续触发大量元数据查询，不节流的话每次都去 stat 盘面。
    uint64_t now = now_ms();
    if (h->feindex_stamp_ms != 0 && now - h->feindex_stamp_ms < 200) return;
    h->feindex_stamp_ms = now;
    uint64_t mt = 0, sz = 0; bool sharded = false;
    index_stamp(h->library_dir, mt, sz, sharded);
    if (mt == h->feindex_mtime && sz == h->feindex_size && sharded == h->feindex_sharded) return;
    h->feindex_mtime = mt; h->feindex_size = sz; h->feindex_sharded = sharded;
    std::vector<VaultEntry> entries; std::string err;
    if (!vault_read_index(h->library_dir, h->meta, h->passphrase, entries, err)) return;
    h->index = std::move(entries);
    rebuild_index_caches(h);
    refresh_held_ptd(h);          // 条目变了，占位得跟着重做
}

// 无条件重读索引。调用方必须持有 h->mtx。
void refresh_index_locked_force(VDiskHandle* h) {
    h->feindex_stamp_ms = 0;
    refresh_index_locked(h);
}

}  // namespace vdisk_internal
