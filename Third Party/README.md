# Third Party 随仓库分发的依赖库

| 目录 | 内容 | 来源 |
|---|---|---|
| `libsodium/` | 预编译 MSVC 包（头文件 + x64/Release/v143 静态库等） | libsodium 官方预编译发行包 |
| `yaml-cpp/` | 完整源码（include/ + src/）+ /MT 静态库 lib/yaml-cpp.lib | 上游源码；静态库用本机 MSVC 重建，/MT 与 smelibs 匹配 |
| `smelibs/` | 预编译静态 Qt6（Windows /MT，含主库与集成插件） | 按需下载，本仓库不再分发 |
| `curl/` | bundled curl 源码与头文件 | curl 上游；Updater 直接 add_subdirectory |
| `openssl/` | OpenSSL 源码与 Android 交叉编译产物 | OpenSSL 上游；PQC/ML-KEM 依赖 |
| `zstd/` | zstd 压缩库源码 | zstd 上游；CLI 压缩档依赖 |
| `winfsp-2.1.25156.msi` | WinFsp 运行时安装包 | WinFsp 官方发行包；MSI 打包取件 |
| `android-libraries/` | Media3 等 Android 绑定源码与构建脚本 | 本地绑定构建，scripts/build_media3_bindings.py 使用 |
| `libsodium-android/` / `yaml-cpp-android/` | Android native 依赖（libsodium / yaml-cpp 交叉编译） | 上游源码，由 Android 构建脚本消费 |
| `nextlib/` | nextlib FFmpeg 软解兜底源码（含 TMPlayer 解码器补丁） | nextlib 上游 + TMPlayer 补丁；产物落在 GUI-Android/ThirdParty/nextlib/ |
| `TMPlayer/` | TMPlayer 上游源码，提供 tmplayer-decoders.patch | TMPlayer 上游；补丁已应用到 nextlib/ |

构建系统优先使用本目录，系统安装路径作为回退：

- **CLI**：CLI/CMakeLists.txt 中 libsodium / yaml-cpp / fe_age / curl / OpenSSL / zstd 的查找均把 Third Party/ 放在首选；SODIUM_ROOT / YAMLCPP_ROOT / FE_AGE_DIR 仍可显式覆盖。
- **GUI**：Windows 静态 Qt 前缀优先 Third Party/smelibs，不存在时回退 C:/Program Files/smelibs；Linux 仍用系统 Qt。
- **Android**：GUI-Android/FileEncryptorMobile.csproj 里的 Media3 .aar 与 ffmpeg .so 从 GUI-Android/ThirdParty/ 取；nextlib/ 与 TMPlayer/ 只放源码与补丁，不参与增量编译。

Linux 下 CLI 的 libsodium / yaml-cpp 仍可用系统包（apt/dnf）或由 Third Party/yaml-cpp 源码自行编译安装。
