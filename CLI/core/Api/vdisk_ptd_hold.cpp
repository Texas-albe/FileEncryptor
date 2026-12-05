// 挂载期间占住 .ptd
// Windows 上握住 .ptd 的句柄，外部进程就删不掉、移动不了它。
// 打开时如果同时申请 DELETE / MoveFile 权限，系统会直接拒绝，
// 所以这里只给 GENERIC_READ；但共享标志必须放开，
// 否则挂载层自己后续的 DELETE 请求也会被挡掉。
// 非 Windows 平台（Android、Linux）不做占用：那边没有外部进程
// 会去动挂载盘里的 .ptd，占着反而白占句柄。
#include "vdisk_internal.hpp"

#ifdef _WIN32
#  include <windows.h>
#endif

namespace vdisk_internal {

#ifdef _WIN32

void hold_ptd(VDiskHandle* h, const std::string& ptd) {
    if (!h->mounted) return;
    if (h->held_ptd.count(ptd)) return;
    HANDLE fh = CreateFileW(utf8_to_wstring(ptd).c_str(), GENERIC_READ,
                            FILE_SHARE_READ | FILE_SHARE_WRITE, nullptr,
                            OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (fh != INVALID_HANDLE_VALUE) h->held_ptd[ptd] = fh;
}

void release_ptd(VDiskHandle* h, const std::string& ptd) {
    auto it = h->held_ptd.find(ptd);
    if (it != h->held_ptd.end()) { CloseHandle((HANDLE)it->second); h->held_ptd.erase(it); }
}

void release_all_ptd(VDiskHandle* h) {
    for (auto& kv : h->held_ptd) CloseHandle((HANDLE)kv.second);
    h->held_ptd.clear();
}

void refresh_held_ptd(VDiskHandle* h) {
    release_all_ptd(h);
    if (h->mounted) for (const auto& e : h->index)
        hold_ptd(h, ptd_path_for(h->library_dir, e.rel_path, e.store));
}

#else

void hold_ptd(VDiskHandle*, const std::string&) {}
void release_ptd(VDiskHandle*, const std::string&) {}
void release_all_ptd(VDiskHandle*) {}
void refresh_held_ptd(VDiskHandle*) {}

#endif

}  // namespace vdisk_internal
