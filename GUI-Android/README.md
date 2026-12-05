# FileEncryptor for Android 安卓端图形客户端

基于 .NET MAUI（net10.0-android36.0，最低 Android 8.0 / API 26）。

- 程序版本 1.3.0（versionCode 9），配套 CLI 3.3.0。
- 包名 com.yaoyingluo.fileencryptor。

## 项目定位

移动端与桌面端共用 C++ 加密核心（libvdisk.so），但不以子进程方式调用 CLI。所有加密盘与文件操作都走随包原生库，无需安装桌面 CLI。

| 项目 | 产物 | 技术栈 |
|---|---|---|
| `../CLI/` | `FileEncryptorCLI-3.3.0-cmd-Linux` | C++17 / CMake |
| `../GUI-Qt/` | `FileEncryptorGUI-3.3.0-Qt-Linux` | C++ / Qt6 |
| `../GUI-WinUI/` | `FileEncryptorGUI-3.3.0-WinUI-Windows.msi` | C# / WinUI 3 |
| **本项目** | `com.yaoyingluo.fileencryptor-Signed.apk` | C# / .NET MAUI |

## 功能

- 对称加密（XChaCha20-Poly1305 / AEGIS-256）与非对称多收件人加密
- 加密盘管理：创建、解锁、导入导出、改名与移动；后量子保护带生物识别门闩
- 大视频流式导入与播放，硬解不支持的格式走 nextlib FFmpeg 软解兜底
- 加密曲库音乐播放器，支持后台播放与媒体会话通知
- 后量子保护（ML-KEM），启用需生物识别验证
- 水印签名（ML-DSA-65 / RSA-3072）与 .ptd 文件校验
- 加密盘 HTTPS 局域网共享，锁库即停
- Minecraft 风格成就系统：解锁 Toast 与列表面板，由真实操作触发
- 批量文件操作，带进度浮层与取消
- 界面语言 简体中文 / English / Русский，切换即时生效
- 审计日志说明：桌面端写哈希链审计日志，移动端不写

## 已知限制

- 不提供虚拟盘挂载：Android 不能像桌面端那样暴露 FUSE 盘符
- 没有 CLI 的 --vault-snapshot；导出独立 .ptd 视为分享
- 长任务只能在应用内进度页取消，进程被杀后没有持久化队列恢复
- 成就解锁 Toast 挂在当页覆盖层，不是系统通知

## 构建

需要 .NET 10 SDK 与 maui-android 工作负载。Debug 构建仅供开发；快速部署产物直接侧载会原生崩溃，真机验证一律用签名 Release 包。

```bash
# Debug 编译
dotnet build FileEncryptorMobile.csproj -c Debug

# 签名 Release APK（native 库沿用仓库内已编版本）
python ../scripts/build_android_apk.py --no-native
```

本机 Android 工具链不在标准路径，工程文件里显式指定：

```xml
<AndroidSdkDirectory>E:\Microsoft Visual Studio SDK\Android\android-sdk</AndroidSdkDirectory>
<AndroidNdkDirectory>E:\Microsoft Visual Studio SDK\Android\AndroidNDK\android-ndk-r27c</AndroidNdkDirectory>
<JavaSdkDirectory>E:\Microsoft Visual Studio SDK\Android\openjdk\jdk-21.0.8</JavaSdkDirectory>
```

Release 签名复用本地 fe-release.keystore，口令来自 FE_KEYSTORE_PASS 或未入库的 keystore.local.props；覆盖升级必须使用同一证书。

## 数据布局

密文容器、盘内索引与密钥材料放在应用私有目录。成就状态写在 achievements.state.json（只存准则与完成状态，实际计数不落盘）。成就定义来自 ../shared/pack.json 与 ../shared/achievements/story/*.json，随包作为 Android asset 打进 APK。

## 诊断

诊断日志写到应用外部 files 目录的 fe_diag.log；未捕获异常同时写私有 fe_crash.log 与外部镜像。adb 免 root 即可读取外部镜像。

## 语言

切换界面语言会锁定当前加密盘并重建外壳。中文原文即字典 key，新增文案需同步改 XAML 与 L10nEn / L10nRu。

---

## English Version

# FileEncryptor for Android

The Android graphical client for FileEncryptor, built with **.NET MAUI** (`net10.0-android36.0`, minimum Android 8.0 / API 26).

- Program version **1.3.0** (versionCode 9), paired with CLI 3.3.0.
- Package id `com.yaoyingluo.fileencryptor`.

## Positioning

The mobile client shares the C++ encryption core (`libvdisk.so`) with the desktop builds, but does not launch the CLI as a subprocess. All vault and file operations go through the bundled native library, so a desktop CLI installation is not required.

| Project | Artifact | Stack |
|---|---|---|
| `../CLI/` | `FileEncryptorCLI-3.3.0-cmd-Linux` | C++17 / CMake |
| `../GUI-Qt/` | `FileEncryptorGUI-3.3.0-Qt-Linux` | C++ / Qt6 |
| `../GUI-WinUI/` | `FileEncryptorGUI-3.3.0-WinUI-Windows.msi` | C# / WinUI 3 |
| **This project** | `com.yaoyingluo.fileencryptor-Signed.apk` | C# / .NET MAUI |

## Features

- Symmetric encryption (XChaCha20-Poly1305 / AEGIS-256) and asymmetric encryption with multiple recipients.
- Vault management: create, unlock, import/export, rename and move entries; biometric gate for post-quantum protection.
- Streaming import and playback for large videos; FFmpeg software fallback via nextlib for formats the hardware decoder cannot handle.
- Music player over the encrypted library, with background playback and media-session notifications.
- Post-quantum protection (ML-KEM) with a biometric gate.
- Watermark signing (ML-DSA-65 / RSA-3072) and verification of `.ptd` files.
- LAN sharing of the vault over HTTPS, stopped automatically when the vault locks.
- Minecraft-style achievements: unlock Toasts and a list panel, triggered by real operations.
- Batch file operations with progress overlay and cancellation.
- Chinese / English / Russian UI, switchable at runtime.
- Audit log explanation: desktop writes hash-chained audit logs; the mobile client does not write audit logs.

## Known limitations

- No virtual disk mount: Android cannot expose a FUSE drive letter like the desktop build.
- No CLI `--vault-snapshot`; exporting a standalone `.ptd` is counted as sharing.
- Long operations must be cancelled through the in-app progress page; no persistent queue recovery after process death.
- Achievement unlock Toasts attach to the current page overlay; they are not system notifications.

## Building

Requires the .NET 10 SDK with the `maui-android` workload. Debug builds are for development only; side-loading fast-deployment output crashes natively, so use the signed Release APK for real-device testing.

```bash
# Debug build
dotnet build FileEncryptorMobile.csproj -c Debug

# Signed Release APK (native library is reused from the repository)
python ../scripts/build_android_apk.py --no-native
```

This machine keeps its Android toolchain outside the standard paths, so the project file pins them explicitly:

```xml
<AndroidSdkDirectory>E:\Microsoft Visual Studio SDK\Android\android-sdk</AndroidSdkDirectory>
<AndroidNdkDirectory>E:\Microsoft Visual Studio SDK\Android\AndroidNDK\android-ndk-r27c</AndroidNdkDirectory>
<JavaSdkDirectory>E:\Microsoft Visual Studio SDK\Android\openjdk\jdk-21.0.8</JavaSdkDirectory>
```

Release signing reuses the local `fe-release.keystore`; the password comes from `FE_KEYSTORE_PASS` or an untracked `keystore.local.props`. Upgrading an installed build therefore requires the same certificate.

## Data layout

Encrypted containers, vault indexes and key material live in the app-private directory. Achievement state is stored in `achievements.state.json` (criteria and completion only, no accumulated counters on disk). Achievement definitions come from `../shared/pack.json` and `../shared/achievements/story/*.json`, bundled as Android assets.

## Diagnostics

Diagnostic messages go to `fe_diag.log` in the app's external files directory; unhandled exceptions go to both `fe_crash.log` (private files) and the external mirror. `adb` can read the external mirror without root.

## Localization

Changing the interface language re-locks the active vault and rebuilds the shell. Chinese source strings are also the lookup keys; new UI text must be added to the XAML plus the `L10nEn` / `L10nRu` dictionaries.
