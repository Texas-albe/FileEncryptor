# ChangeLog - FileEncryptor Updater

本文件记录 FileEncryptor 自动更新器（独立命令行工具）的重要变更。本工具**不携带版本号**（"当前版本"由调用方经 `--current` 传入），故本文件以日期分段。

格式参考 [Keep a Changelog](https://keepachangelog.com/)。

## 2026-11-29

### Removed
- **删掉 `--sig-url` 与 JSON 里的 `sig_url`**：这条链路当时只留了接口，签名校验并没有实现 —— 仓库发布产物走的是 Authenticode（见 `scripts/sign_artifacts.py`），release 里从来没有 `.minisig` 资产，也没有内置 minisign 公钥，代码遇到 `sig_url` 只是打一句 warning 就照装不误。与其留个看着像在校验、实际没校验的开关，不如整条去掉。安装包的完整性现在只由 release 资产的 `digest` 字段（SHA-256）把关，摘要缺失一律拒绝安装。

## 2026-11-14

### Changed
- **依赖目录改名 `third_party` → `Third Party`**：`add_subdirectory` 引入 bundled curl 与头文件的路径同步更新，目录名带空格，两处路径都补了引号；仓库内其它引用一起改过，历史变更记录里的旧路径不动。
- **纳入 Windows 一键构建**：更新器与 CLI 在同一批 configure / build 里产出，产物随发布目录收集。构建辅助脚本不入库，换机需自备。

## 2026-10-03

### Changed
- **只接受 HTTPS**：此前明文 `http` 也在放行之列，等于给降级留了门 —— 现在只走加密连接。
- **跳转目标逐个复查**：下载要跟随 GitHub 的 302，而跟随不受白名单约束，中途被引到别处也一样能把文件拉下来。现在每一跳都重新核对白名单。

### Fixed
- **HTTPS 不再一律失败**：Windows 上 Schannel 拿不到证书吊销状态就直接握手失败（表现为检查更新与下载全部报 `network_failed`），原因是网络环境拦掉了吊销列表的分发点。改用「尽力而为」模式：拉不到列表时放行，能查到吊销仍然拒绝。
- **证书吊销站点不可达时不再全线失败**：上一条只做了「尽力而为」，但实测吊销列表拿不到时系统仍会直接握手失败，检查更新与下载依旧报 `network_failed`。现在遇到这类握手失败会自动重试一次，只跳过「这张证书是否已被吊销」这一步 —— 证书链与域名校验照旧，界面也会明确提示这次放宽过。
- **下载与检查用同一套判定**：此前只有检查更新会重试，下载不会，同一种网络故障表现成「查得到新版本却下不下来」。
- **没拿到校验摘要就不给装**：调用方没提供期望的 SHA256 时，此前会直接跳过完整性校验。现在缺摘要一律拒绝安装 —— 能改响应的人只要把摘要抹掉就能绕过。
- **自动沿用系统代理**：未显式传 `--proxy` 时，从系统设置里读取代理并自动使用；显式传入的始终优先。检查更新与下载走同一套逻辑，不会出现「查得到新版本却下不下来」。

## 2026-10-02

### Added
- **`--size` 参数**：调用方传入资产大小后，下载完成会核对实际文件大小，避免半截文件被当成安装包。
- **`--proxy` 参数**：代理走不通时明确回报是代理连不上还是需要代理认证，并附上代理地址，用代理的环境不用再靠猜。
- **失败信息带上具体原因**：`download_failed` 的 `detail` 字段给出 curl 的说明与 HTTP 状态码，界面能直接显示是哪一步出的错。

### Changed
- **Windows 改用系统证书库**：访问 GitHub 不再依赖外部 CA 包，直接读取系统证书，装上程序就能正常检查更新。顺带去掉了对 OpenSSL 静态库的链接依赖。
- **网络请求加了超时**：连接 15 秒、整体 30 秒就返回，界面不再一直转圈；下载按「60 秒内低于 4 KB/s 视为断流」判定，大文件传输也不会被总超时掐断。
- **检查失败能看出是哪种失败**：网络不可达、域名解析失败、检查超时、证书校验失败、请求过于频繁、未找到对应版本，各有各的说法，不再统一回一句 `network_failed`。
- **下载先看状态码再落盘**：只有 200 / 206 才算成功，403、404 返回的页面不会再被当成安装包写完，落盘后还会核对其大小。
- **资产匹配放宽**：按框架与平台自动识别，Qt 与 WinUI 各自的 Windows 产物（MSI 与独立 exe）都能选中，匹配不再区分大小写。
- **下载跳转的域名补进白名单**：GitHub 现在的 release 资产会 302 到 `release-assets.githubusercontent.com`，已一并放行，但只放行 GitHub 相关域名。
- **换 tag 写法也认得出版本**：认不出 GUI 版本号时退化为取 tag 中的版本号，`GUI-Qt-2.1.0`、`gui-2.1.0` 一类写法都能识别，不会再误判成「已是最新」。
- **断点续传的进度按完整大小计算**：续传时 Content-Length 只含剩余部分，进度条总长按完整大小算，读起来不再跳。
- **发布时把更新器一并带上**：构建脚本会把更新器编出来并拷进两个 GUI 的运行目录，装上程序即可直接使用「检查更新」。
- **Linux 安装包只剩更新器本身**：此前打包会把 libcurl 的头文件和 man page 一起装进系统，装上后既多出 `curl-config` 又平白塞进几百个手册页；现在 DEB/RPM 只装 `/usr/bin/Updater`，体积从约 8.6 MB 降到 2.7 MB。

### Removed
- **`--restart-cmd` 已移除**：这个参数一直没有真正实现，留着容易让人以为更新完会自动重启。

## 2026-10-01

### Fixed
- **Windows SDK 工具链路径推导**：`cmake/openssl_windows.cmake` 正确定位 `rc.exe` 及对应 SDK 版本的 INCLUDE / LIB，configure 不再因找不到 `rc.exe` 中断。`-DFE_RC_EXECUTABLE=<rc.exe>` 可覆盖（个别 SDK 无 bin 目录时）。
- **OpenSSL 静态库前缀改为仓库级共享**（`<Updater>/out/openssl`）：新构建目录直接复用已构建的静态库，VS 首次 configure 由约 30 分钟降到 30 秒。可用 `-DFE_OSSL_PREFIX=` 指定其它前缀。

### Security
- **访问范围收敛为「只访问 GitHub」**：`--check` 的 API 地址与 `--update` 的 `--url` / `--sig-url` 在发起请求前统一校验主机，仅放行 `github.com` / `api.github.com` / `objects.githubusercontent.com` / `codeload.github.com` 四个主机且仅 `http(s)`；白名单外直接以 `host_not_allowed` 报错退出，不建立任何连接。主机为**精确匹配**（不做后缀模糊，借用域名的地址无法绕过），并剥离 URL 凭据与端口。GitHub 自身发起的重定向（release 资产跳 `objects.githubusercontent.com`）不受影响。另提供 `--allow-any-host` 供调试使用，正式分发请勿带该开关。

### Added
- **VS 适配**：新增 `CMakePresets.json`（对齐 CLI/GUI 约定），含 `x64-Release`/`x64-Debug`（Visual Studio 18 2026 生成器）、`windows-release/debug`（Ninja）、`linux-release/debug`、`macos-release` 预设。
- **VS+WSL 自动打包**：新增 `cmake/package_linux.cmake`，由主目标 POST_BUILD 调用，构建后自动生成 DEB/RPM 到 `out/packages`。

### Changed
- **静态链接**：`CMakePresets.json` 的 `base` 预设显式声明 `BUILD_SHARED_LIBS=OFF`，与 `CMakeLists.txt` 的 `BUILD_SHARED_LIBS OFF` + `CURL_STATICLIB` + bundled 源码一致，静态链接的 `libcurl` 已验证进入 `Updater.exe`。
- **MSVC 加 `/EHsc`**：与 CLI/GUI 对齐，消除使用 `std::ofstream` 时的 C4530 警告。

### Fixed
- **Windows 改用静态 OpenSSL（与 Linux 对称）**：TLS 后端由 Schannel 换成 `CURL_USE_OPENSSL`，OpenSSL 从 `third_party/openssl` 源码构建为 `libcrypto.lib`/`libssl.lib`（`VC-WIN64A no-shared no-asm no-tests no-apps`），产物零 ssl/crypto DLL 依赖。`Updater/cmake/openssl_windows.cmake` 自动推导 MSVC/SDK 环境并构建（幂等，`-DFE_OSSL_PREFIX` 可外置复用）；bundled curl 路径统一为 `third_party/curl`。
  - 注意：curl 在 Windows 上用 OpenSSL 后端**不读 Windows 证书库**，需通过 `CURLOPT_CAINFO`（或构建期 `CURL_CAINFO`）指定 CA 包，否则目标机器上 HTTPS 会报证书校验失败。
- **VS 目标视图与启动项**：配置名与 CLI/GUI 一致的 `x64-Release`/`x64-Debug`、`architecture` 用字符串 `"x64"`；`CMakeSettings.json` 与 presets 的 `x64-Release` 重名冲突，已删除，构建配置统一走 presets。`.vs/launch.vs.json` 登记 `Updater.exe` 为启动目标；per-config `RUNTIME_OUTPUT_DIRECTORY` 使 exe 统一落在 `bin\Updater.exe`（不再出现 `bin\Release\`）；bundled curl 的目标归入 `third_party/curl` 文件夹，目标视图不再平铺一长串条目；其示例程序（curl 的 `BUILD_EXAMPLES`）一并关闭，可执行目标只剩 `Updater.exe`。
- **CMake 目标名统一为 `Updater`**：target 名与输出名一致（与 CLI/GUI 同构），VS 启动项可正常识别 `Updater.exe`。
- **curl 源码路径使用仓库相对路径**：WSL 构建环境的第三方库目录由软链接提供，`CMakeLists.txt` 不含本机绝对路径。
- **Linux 静态链接 zstd / jitterentropy**：Ubuntu 26.04 的 `libcrypto.a` 内置 zstd/jitterentropy，故关闭 curl 对 pkg-config 的依赖（`CURL_USE_PKGCONFIG OFF`）与 BROTLI/ZSTD 自动探测，静态构建前设置 `OPENSSL_USE_STATIC_LIBS ON` 再 `add_subdirectory(curl)`，并对 OpenSSL imported target 的 `INTERFACE_LINK_LIBRARIES` 清理后由 Updater 显式按序补链静态库（`libzstd.a`、`libjitterentropy.a`，其后接 Threads/dl）。缺库时 configure 直接提示所需开发包。`ldd` 实测产物零 ssl/crypto/curl/zstd/jitter 动态依赖。

## 2026-09-30

### Added
- **初始实现**：落地 `Updates/009` 自动更新器设计——`--check`（查 GitHub latest release、按框架/平台匹配资产、输出含 SHA256/size/ETag/notes 的 JSON）与 `--update`（下载 → 大小核对 → SHA-256 校验 → 安装到指定目录），进程全程向 stdout 输出 JSON 行；支持 If-None-Match/ETag（304 判定未变化）与 HTTP Range 断点续传。
- **内置最小 JSON 解析器**与**内置纯 C++17 SHA-256 实现**：不引入第三方依赖；SHA-256 已与 Python `hashlib` 对真实下载产物交叉校验一致。
- **Minisign 签名校验预留**：`--sig-url` 接口就绪，release 尚无 `.minisig` 资产时自动跳过。

### Changed
- **HTTP 层由 WinHTTP 迁移到 libcurl**：改静态链接 bundled `../third_party/curl` 源码（`CURL_STATICLIB`，`BUILD_SHARED_LIBS=OFF` 强制静态库），Windows TLS 后端 Schannel、Linux OpenSSL；文件操作改用 `std::filesystem`，SHA-256 不再依赖 BCrypt，工具可同构编译于 Windows / Linux。
- **强制 IPv4 解析**（`CURLOPT_IPRESOLVE_V4`）：修复无 IPv6 路由环境下下载 CDN 连接失败（rc=7）的问题；对有 IPv6 的环境属无害限制。
- **下载进度节流**：有总大小时百分比每变化 ≥5% 输出一行；无总大小时按已收字节间隔输出，避免逐 chunk 刷屏。

### Fixed
- **动态链接残留**：修正 CMake 配置后经 `dumpbin /dependents` 确认产物为纯静态单文件，无 `libcurl.dll` 依赖。
- **路径格式**：README 补充说明 `--install-dir` 须传原生 Windows / Linux 路径。

### Validation
- `--check` 三场景：qt/windows（无更新/有更新）、winui/windows（命中 .msi）全部正确，SHA256 与 size/ETag 提取无误。
- `--update` 真实下载 CLI 资产（约 2.7 MB）与 GUI 资产（约 24 MB）落盘，独立复算 SHA256 与 `--sha256` 校验通过；喂入错误哈希时正确报 `sha256_mismatch`。

---

## English Version

# ChangeLog - FileEncryptor Updater

This file records important changes to the FileEncryptor automatic updater (a standalone command-line tool). This tool **carries no version number** (the "current version" is supplied by the caller via `--current`), so this file is organized by date.

The format follows [Keep a Changelog](https://keepachangelog.com/).

## 2026-11-14

### Changed
- **Dependency directory renamed `third_party` → `Third Party`**: The paths used by `add_subdirectory` to bring in the bundled curl and headers were updated accordingly; since the directory name contains a space, quotes were added to both paths. Other references within the repository were updated as well; old paths in historical changelog entries are left untouched.
- **Included in the Windows one-click build**: The updater is produced in the same configure / build batch as the CLI, and the artifact is collected with the release directory. Build helper scripts are not committed to the repository; on a different machine you need to provide them yourself.

## 2026-10-03

### Changed
- **HTTPS only**: Previously plaintext `http` was also allowed, which left the door open for downgrade attacks — now only encrypted connections are used.
- **Each redirect target re-checked**: Downloads must follow GitHub's 302 redirects, and following them is not subject to the whitelist, so a file could be pulled in even if redirected elsewhere mid-way. Now the whitelist is re-verified at every hop.

### Fixed
- **HTTPS no longer always fails**: On Windows, Schannel would fail the handshake outright when it could not obtain certificate revocation status (symptom: both update checks and downloads reporting `network_failed`), because the network environment blocked the distribution point of the revocation list. Switched to a "best effort" mode: when the list cannot be fetched, allow it through; when revocation can be checked and the certificate is revoked, still reject.
- **No longer fails entirely when the certificate revocation site is unreachable**: The previous item only implemented "best effort", but in practice the system still failed the handshake outright when the revocation list could not be fetched, and update checks and downloads still reported `network_failed`. Now, upon such a handshake failure, it automatically retries once, skipping only the step of "whether this certificate has been revoked" — certificate chain and domain-name verification remain in force, and the interface explicitly indicates that this relaxation was applied.
- **Downloads and checks use the same determination**: Previously only update checks would retry, not downloads, so the same network fault manifested as "a new version can be found but cannot be downloaded".
- **No installation without a verification digest**: When the caller did not supply the expected SHA256, integrity verification was previously skipped entirely. Now a missing digest is always rejected for installation — anyone able to modify the response could bypass it simply by removing the digest.
- **Automatically inherits the system proxy**: When `--proxy` is not explicitly passed, the proxy is read from system settings and used automatically; an explicitly passed proxy always takes precedence. Update checks and downloads share the same logic, so the situation of "a new version can be found but cannot be downloaded" does not occur.

## 2026-10-02

### Added
- **`--size` parameter**: When the caller supplies the asset size, the actual file size is checked after download completes, preventing a truncated file from being treated as an installer package.
- **`--proxy` parameter**: When the proxy is unreachable, it now clearly reports whether the proxy cannot be connected to or requires authentication, along with the proxy address, so environments using a proxy no longer have to guess.
- **Failure messages include the specific reason**: The `detail` field of `download_failed` gives curl's explanation and the HTTP status code, so the interface can display exactly which step went wrong.

### Changed
- **Windows now uses the system certificate store**: Accessing GitHub no longer depends on an external CA bundle; the system certificates are read directly, so update checks work right after installation. The link dependency on the static OpenSSL library was also removed.
- **Timeouts added to network requests**: Connect times out at 15 seconds and the overall request at 30 seconds, so the interface no longer spins indefinitely; downloads use the rule "below 4 KB/s for 60 seconds is considered a stalled transfer", so large transfers are not cut off by the overall timeout.
- **Check failures reveal their type**: Network unreachable, DNS resolution failure, check timeout, certificate verification failure, rate limiting, and no matching version found each have their own message, instead of all returning a blanket `network_failed`.
- **Status code checked before writing download to disk**: Only 200 / 206 count as success; pages returned with 403 or 404 are no longer written to disk as an installer package, and the size is checked after writing.
- **Asset matching relaxed**: Automatic identification by framework and platform; both Qt and WinUI Windows artifacts (MSI and standalone exe) can be selected, and matching is case-insensitive.
- **Download redirect domain added to the whitelist**: GitHub release assets now 302 to `release-assets.githubusercontent.com`, which has been allowed as well, but only GitHub-related domains are permitted.
- **Alternative tag formats are recognized**: When the GUI version number cannot be parsed, it falls back to extracting the version number from the tag; formats such as `GUI-Qt-2.1.0` and `gui-2.1.0` are recognized and no longer misjudged as "already up to date".
- **Resume progress calculated against the full size**: When resuming, Content-Length only contains the remaining portion; the progress bar's total length is computed against the full size, so the readout no longer jumps.
- **Updater included in the release**: The build script compiles the updater and copies it into both GUIs' runtime directories, so "Check for Updates" works right after installation.
- **Linux installer package contains only the updater itself**: Previously packaging would install libcurl's header files and man pages into the system as well, resulting in an extra `curl-config` and hundreds of man pages being installed for no reason; now DEB/RPM install only `/usr/bin/Updater`, reducing the size from about 8.6 MB to 2.7 MB.

### Removed
- **`--restart-cmd` removed**: This parameter was never actually implemented; keeping it could give the impression that the application restarts automatically after an update.

## 2026-10-01

### Fixed
- **Windows SDK toolchain path inference**: `cmake/openssl_windows.cmake` now correctly locates `rc.exe` and the INCLUDE / LIB of the corresponding SDK version, so configure no longer aborts because `rc.exe` cannot be found. `-DFE_RC_EXECUTABLE=<rc.exe>` can override it (for individual SDKs without a bin directory).
- **OpenSSL static library prefix changed to repository-level shared** (`<Updater>/out/openssl`): New build directories directly reuse already-built static libraries, reducing the first VS configure from about 30 minutes to 30 seconds. A different prefix can be specified with `-DFE_OSSL_PREFIX=`.

### Security
- **Access scope narrowed to "GitHub only"**: The API address of `--check` and the `--url` / `--sig-url` of `--update` are validated for host before any request is made, allowing only the four hosts `github.com` / `api.github.com` / `objects.githubusercontent.com` / `codeload.github.com` and only `http(s)`; hosts outside the whitelist cause an immediate error exit with `host_not_allowed`, establishing no connection at all. Host matching is **exact** (no suffix fuzzy matching, so addresses using a borrowed domain cannot bypass it), and URL credentials and ports are stripped. Redirects initiated by GitHub itself (release assets jumping to `objects.githubusercontent.com`) are unaffected. An `--allow-any-host` switch is also available for debugging; do not include it in production distributions.

### Added
- **Visual Studio support**: Added `CMakePresets.json` (aligned with CLI/GUI conventions), including the `x64-Release`/`x64-Debug` (Visual Studio 18 2026 generator), `windows-release/debug` (Ninja), `linux-release/debug`, and `macos-release` presets.
- **Automatic VS+WSL packaging**: Added `cmake/package_linux.cmake`, invoked by the main target's POST_BUILD, which automatically generates DEB/RPM into `out/packages` after the build.

### Changed
- **Static linking**: The `base` preset in `CMakePresets.json` explicitly declares `BUILD_SHARED_LIBS=OFF`, consistent with `BUILD_SHARED_LIBS OFF` + `CURL_STATICLIB` + the bundled source in `CMakeLists.txt`; the statically linked `libcurl` has been verified to be included in `Updater.exe`.
- **`/EHsc` added for MSVC**: Aligned with CLI/GUI, eliminating the C4530 warning when using `std::ofstream`.

### Fixed
- **Windows switched to static OpenSSL (symmetric with Linux)**: The TLS backend was changed from Schannel to `CURL_USE_OPENSSL`, and OpenSSL is built from `third_party/openssl` source into `libcrypto.lib`/`libssl.lib` (`VC-WIN64A no-shared no-asm no-tests no-apps`), leaving the artifact with zero ssl/crypto DLL dependencies. `Updater/cmake/openssl_windows.cmake` automatically infers the MSVC/SDK environment and builds it (idempotent; `-DFE_OSSL_PREFIX` can be used for external reuse); the bundled curl path is unified to `third_party/curl`.
  - Note: curl using the OpenSSL backend on Windows **does not read the Windows certificate store**; a CA bundle must be specified via `CURLOPT_CAINFO` (or `CURL_CAINFO` at build time), otherwise HTTPS on the target machine will report a certificate verification failure.
- **VS target view and startup item**: Configuration names aligned with CLI/GUI as `x64-Release`/`x64-Debug`, with `architecture` using the string `"x64"`; `CMakeSettings.json` conflicted in name with the presets' `x64-Release` and was deleted, with build configurations unified through presets. `.vs/launch.vs.json` registers `Updater.exe` as the startup target; per-config `RUNTIME_OUTPUT_DIRECTORY` makes the exe consistently land in `bin\Updater.exe` (no more `bin\Release\`); bundled curl's targets are grouped into the `third_party/curl` folder so the target view no longer shows a long flat list of entries; its example programs (`BUILD_EXAMPLES` for curl) are also disabled, leaving `Updater.exe` as the only executable target.
- **CMake target name unified to `Updater`**: The target name matches the output name (homogeneous with CLI/GUI), so the VS startup item can recognize `Updater.exe` properly.
- **curl source path uses a repository-relative path**: In the WSL build environment the third-party library directory is provided via a symlink, and `CMakeLists.txt` contains no machine-specific absolute paths.
- **Static linking of zstd / jitterentropy on Linux**: Ubuntu 26.04's `libcrypto.a` has zstd/jitterentropy built in, so curl's dependence on pkg-config (`CURL_USE_PKGCONFIG OFF`) and BROTLI/ZSTD auto-detection were disabled; before the static build, `OPENSSL_USE_STATIC_LIBS ON` is set and then `add_subdirectory(curl)` is called; the `INTERFACE_LINK_LIBRARIES` of the OpenSSL imported target are cleaned up, and the Updater then explicitly links the static libraries in order (`libzstd.a`, `libjitterentropy.a`, followed by Threads/dl). If a library is missing, configure reports the required development packages directly. `ldd` confirms the artifact has zero ssl/crypto/curl/zstd/jitter dynamic dependencies.

## 2026-09-30

### Added
- **Initial implementation**: Landed the `Updates/009` automatic updater design — `--check` (queries GitHub latest release, matches assets by framework/platform, outputs JSON with SHA256/size/ETag/notes) and `--update` (download → size check → SHA-256 verification → install to a specified directory), with the process outputting JSON lines to stdout throughout; supports If-None-Match/ETag (304 indicates no change) and HTTP Range resume.
- **Built-in minimal JSON parser** and **built-in pure C++17 SHA-256 implementation**: No third-party dependencies introduced; the SHA-256 was cross-checked against Python `hashlib` on real downloaded artifacts and matched.
- **Minisign signature verification reserved**: The `--sig-url` interface is ready and is skipped automatically when the release has no `.minisig` asset yet.

### Changed
- **HTTP layer migrated from WinHTTP to libcurl**: Switched to statically linking the bundled `../third_party/curl` source (`CURL_STATICLIB`, with `BUILD_SHARED_LIBS=OFF` forcing a static library), Schannel as the TLS backend on Windows and OpenSSL on Linux; file operations switched to `std::filesystem`, SHA-256 no longer depends on BCrypt, and the tool can be built homogeneously on Windows / Linux.
- **Forced IPv4 resolution** (`CURLOPT_IPRESOLVE_V4`): Fixed the failure to connect to the download CDN in environments without IPv6 routes (rc=7); a harmless restriction in environments that do have IPv6.
- **Download progress throttling**: When a total size is available, a line is output for every ≥5% change in percentage; when no total size is available, output is based on intervals of bytes received, avoiding flooding the output chunk by chunk.

### Fixed
- **Residual dynamic linking**: After correcting the CMake configuration, `dumpbin /dependents` confirmed the artifact is a pure static single file with no `libcurl.dll` dependency.
- **Path format**: README clarified that `--install-dir` must be given a native Windows / Linux path.

### Validation
- `--check` three scenarios: qt/windows (no update / update available), winui/windows (matching .msi) all correct, with SHA256 and size/ETag extraction accurate.
- `--update` real downloads of the CLI artifact (about 2.7 MB) and GUI artifact (about 24 MB) landed on disk, independent recomputation of SHA256 passed the `--sha256` check; feeding a wrong hash correctly reported `sha256_mismatch`.
