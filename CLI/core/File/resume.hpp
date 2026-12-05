// 续传进度：.prs 记录已完成块和内容摘要，带 HMAC 防改
#pragma once
#include <string>
#include <cstdint>
#include <cstddef>

#include <sodium.h>

static const uint32_t PROGRESS_MAGIC   = 0x504F5247;   // "PROG"
static const uint32_t PROGRESS_VERSION = 3;

// 断点进度结构，尾部 HMAC 校验
#pragma pack(push, 1)
struct ProgressInfo {
    uint32_t      magic;
    uint32_t      version;
    uint64_t      processed_chunks;
    uint64_t      processed_bytes;
    uint64_t      output_size_at_save;
    unsigned char output_tag[16];
    unsigned char hmac[crypto_auth_BYTES];
};
#pragma pack(pop)
static constexpr size_t PROGRESS_SIZE = sizeof(ProgressInfo);
static constexpr size_t PROGRESS_HMAC_PREFIX = offsetof(ProgressInfo, hmac);

bool fe_is_complete_output(const std::string& out_path, bool encrypt, const std::string& in_path,
                           int64_t in_size_hint = -1, bool* header_ok = nullptr);

// 文件是否有效（看头）
bool fe_is_file_valid(const std::string& path);

bool fe_load_progress(const std::string& out_path, ProgressInfo& info);

// 校验 .prs 的 HMAC
bool fe_verify_progress_hmac(const ProgressInfo& info, const unsigned char* auth_key,
                             const std::string& binding);

bool fe_verify_progress_anchor(const ProgressInfo& info, const unsigned char* auth_key,
                               const std::string& anchor_path);

// 计算并写入带 HMAC 的进度：先写 <out>.prs.tmp 再原子替换，保证每块后都能覆盖更新。
bool fe_save_progress(const std::string& out_path, uint64_t processed_chunks,
                      uint64_t processed_bytes, const unsigned char* auth_key,
                      const std::string& binding,
                      const std::string& anchor_path = std::string());

// 删除 .prs（任务正常完成后清理）
void fe_remove_progress(const std::string& out_path);

// 源文件绑定标识（防重放）：规范化路径 + 大小 + mtime + 内容摘要
std::string fe_compute_progress_binding(const std::string& in_path);
