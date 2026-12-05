#pragma once
#include <string>
#include <vector>

// 密钥库目录
// 存元数据

struct KeyLibEntry {
    std::string name;        // 唯一名称
    std::string kind;        
    std::string file;        // 密钥材料文件名
    std::string alias;       // 可选别名
    std::string notes;       // 可选备注
    std::string created;     // 本地时间 "YYYY-MM-DD
    std::string public_key;  // identity
};

std::string keylib_dir();

std::string keylib_index_path();

bool keylib_valid_name(const std::string& name);

// 读取索引
bool keylib_load(std::vector<KeyLibEntry>& out, std::string& err);

// 写回索引
bool keylib_save(const std::vector<KeyLibEntry>& entries, std::string& err);

// 在条目列表
bool keylib_find(const std::vector<KeyLibEntry>& entries,
                 const std::string& name, KeyLibEntry* out);

bool keylib_add(const std::string& key_path, const std::string& name,
                const std::string& alias, const std::string& notes, std::string& err);

// 移除条目并删除对应 .key 文件（文件缺失仅告警，不视为失败）。
bool keylib_remove(const std::string& name, std::string& err);

// 更新条目缓存公钥（-L pub 导出后回写索引）。
bool keylib_set_public(const std::string& name, const std::string& pub, std::string& err);

bool keylib_key_path(const std::string& name, std::string& path, std::string& err);

bool keylib_recipients(const std::vector<std::string>& names,
                       std::vector<std::string>& pubs, std::string& err);

// 导出密钥材料到 dest_dir（缺省为当前目录），目标名为 <原文件名>。
// plain_out=false 走 FEPK1
bool keylib_export(const std::string& name, const std::string& dest_dir,
                   bool plain_out, std::string& err);
