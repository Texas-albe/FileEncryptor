// 失败静默
#pragma once

namespace OsHarden {

void hardenProcessDacl();

void hardenImageLoadPolicy();

void disableCrashDump();

// 调试器检测
bool isDebuggerAttached();

}
