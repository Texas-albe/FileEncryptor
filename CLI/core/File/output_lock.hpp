// 输出侧：写产物前先取锁，创建用 no-follow
#pragma once
#include <string>

enum class LockResult { OK, LOCKED, CANNOT_CREATE };

LockResult fe_acquire_output_lock(const std::string& out_path, std::string& lock_path);

// 进程是否存活（用于判定锁是否失效）
bool fe_process_alive(int pid);

bool fe_create_output_no_follow(const std::string& path);

std::string atomic_output_tmp_path(const std::string& final_path);

void clear_readonly_attribute(const std::string& path);

void tighten_file_permissions(const std::string& path);

// 删除文件
bool remove_file_utf8(const std::string& path);

// RAII
struct OutputLockGuard {
    std::string path;
    bool owned;
    ~OutputLockGuard() {
        if(owned && !path.empty()) remove_file_utf8(path);
    }
};
