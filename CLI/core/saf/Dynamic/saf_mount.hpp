// 挂载点后端：FUSE / WinFSP / Dokany 挂载目录，底层仍是本地 fs
#pragma once

#include "saf.hpp"

#include <memory>
#include <string>

struct SafMountOptions {
    // 打开时校验确实是挂载点（卷/设备号与父目录不同），否则返回 SAF_E_BADARG
    bool require_mount = true;
    bool writable      = true;
};

SafStatus saf_open_mount_fs(const std::string& mount_point,
                            const SafMountOptions& opt,
                            std::shared_ptr<StorageBackend>& out);

bool saf_is_mount_point(const std::string& path);

bool saf_mount_alive(const std::string& path);
