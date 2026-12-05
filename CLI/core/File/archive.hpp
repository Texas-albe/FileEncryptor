#pragma once
// 盘面格式：
// header 32B
// 0  magic "FEPK1\r\n"     8
// 8  version               4   = 1
// 12 entry_count           4
// 16 total_raw             8
// 24 reserved              8   = 0
// entry × N（28B 头 + path + data）
// path_len 4
// flags    4   bit0 = 目录
// mode     4   POSIX 权限位 & 0xFFF
// mtime    8   Unix 秒
// path     path_len 字节长
// data     size 字节长
// trailer 16B：magic 8 + total_raw 8

#include <cstdint>
#include <functional>
#include <string>
#include <vector>

extern const char ARCHIVE_MAGIC[8];
inline constexpr uint32_t ARCHIVE_VERSION = 1;
inline constexpr size_t   ARCHIVE_HEADER_SIZE = 32;
inline constexpr uint32_t ARCHIVE_FLAG_DIR = 1u;

inline constexpr uint32_t ARCHIVE_MAX_ENTRIES = 1000000;
inline constexpr uint32_t ARCHIVE_MAX_PATH = 4096;

// 归档条目
struct ArchiveEntry {
    std::string path;      // 归档内相对路径
    uint64_t    size = 0;  // 原始字节数
    uint32_t    mode = 0;  // POSIX 权限 & 0xFFF
    int64_t     mtime = 0; // Unix 秒
    bool        is_dir = false;
    std::string source;    // 本地源文件路径
};

bool archive_collect(const std::vector<std::string>& inputs,
                     const std::vector<std::string>& excludes,
                     std::vector<ArchiveEntry>& out, std::string& err);

// O_EXCL 独占创建，目标已存在（含符号链接）时报错，不覆盖不跟随
bool archive_write(const std::string& out_path,
                   const std::vector<ArchiveEntry>& entries, std::string& err);

bool archive_probe(const std::string& path);

// 解包，路径穿越一律拒
bool archive_extract(const std::string& archive_path, const std::string& out_dir,
                     bool force_overwrite,
                     std::function<void(uint64_t,uint64_t)> progress, std::string& err);

bool archive_make_temp(const std::string& tag, std::string& out_path, std::string& err);

// 同名子项逐个并入，force_overwrite 决定覆盖
bool merge_dir_into(const std::string& src_dir, const std::string& dst_dir,
                    bool force_overwrite, std::string& err);

bool remove_tree(const std::string& dir);

bool list_dir_names(const std::string& dir, std::vector<std::string>& out);
