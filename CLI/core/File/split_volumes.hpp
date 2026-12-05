// 分卷：先写完整 .ptd，再切卷
#pragma once

#include <cstdint>
#include <string>
#include <vector>


// 卷路径
std::string volume_path(const std::string& ptd_path, uint32_t index);

// 卷名还原成 base.ptd
std::string base_ptd_of(const std::string& volume_file);

bool parse_split_size(const std::string& spec, uint64_t& out_bytes, std::string& err);

// 同名单卷
bool split_file(const std::string& src, uint64_t volume_bytes,
                uint32_t& out_count, std::string& err);

std::vector<std::string> find_volumes(const std::string& base_ptd,
                                      std::vector<uint32_t>* out_missing = nullptr);

bool merge_volumes(const std::string& base_ptd, const std::string& merged_path,
                   std::string& err, bool* out_conflict = nullptr);

bool finish_encrypt_split(const std::string& ptd_path, uint64_t volume_bytes,
                          bool sha_sidecar, std::string& err);

// 解密输入归一的结果。
struct SplitPlan {
    std::string real_input;            // 实际交给解密器
    std::string merged_path;           // 合并产物
    std::vector<std::string> volumes;  // 输入来自分卷
    bool from_volumes = false;
};

// 输入是 foo.003.ptd（或 foo.ptd 缺失但 foo.001.ptd 在）时合并出完整 .ptd 并把
// real_input 指向它；非分卷输入原样返回。
bool resolve_decrypt_input(const std::string& in_path, SplitPlan& plan, std::string& err);

struct MergedTemp {
    std::string path;
    ~MergedTemp();
};
