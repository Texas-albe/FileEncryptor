# FileEncryptor Updater

FileEncryptor 的**独立自动更新器**，供 GUI（Qt / WinUI）以子进程方式调用，查询 GitHub Releases 最新版本并完成「下载 → 校验 → 安装」。

- **无自更新、无版本号**：本工具不检查自身更新，也不携带版本号——「当前版本」由调用方经 `--current` 传入，便于长期复用而无需随各子项目一起升版。
- **跨平台**：Windows / Linux 同构编译。HTTP 层使用静态链接的 [libcurl](https://curl.se/)（bundled 源码 `../Third Party/curl`，双平台均静态链接 OpenSSL，Windows 亦非 Schannel），SHA-256 为内置纯 C++ 实现，JSON 为内置最小解析器——除系统库外**零外部依赖**。
- **单文件分发**：libcurl 静态链接进二进制（`CURL_STATICLIB` + `BUILD_SHARED_LIBS=OFF`），产物不依赖任何 curl/openssl 动态库。

## 用法

```text
Updater --check  --current <ver> --type <qt|winui> --platform <windows|linux> [--etag <etag>]
Updater --update --url <url> --sha256 <hex> --install-dir <dir> [--allow-any-host]
```

### `--check`：查询最新版本

请求 GitHub API 的 latest release，按调用方的框架/平台匹配资产，向 stdout 输出一行 JSON：

```json
{
  "ok": true,
  "has_update": true,
  "current_version": "2.0.3",
  "latest_version": "2.0.4",
  "tag": "GUI2.0.4_CLI2.4.5",
  "asset_name": "FileEncryptorGUI-2.0.4-Qt-Windows.exe",
  "download_url": "https://github.com/.../FileEncryptorGUI-2.0.4-Qt-Windows.exe",
  "sha256": "…（取自 release 资产的 API digest 字段）",
  "size": 24665600,
  "etag": "…",
  "notes": "…（release notes 全文）"
}
```

资产匹配规则（不区分大小写）：

| type | platform | 资产名模式 |
|---|---|---|
| `qt` | `windows` | `*Qt*Windows*.exe` |
| `qt` | `linux` | `*Qt*Linux` |
| `winui` | `windows` | `*WinUI*Windows*.msi` |

`has_update` 的判定：latest 版本号 > `--current` 传入版本（语义化版本比较）。携带 `--etag` 时若资源未变化返回 304，输出 `etag_unchanged: true`。

### `--update`：下载并安装

下载 `--url` 指向的资产到临时目录，依次执行：大小核对 → SHA-256 校验（`--sha256` 提供时）→ 复制进 `--install-dir`。过程中持续向 stdout 输出进度 JSON 行：

```json
{"progress": 42, "stage": "downloading"}
{"progress": 100, "stage": "verifying"}
{"progress": 100, "stage": "done", "path": "…"}
```

异常时输出 `{"stage": "error", "code": "download_failed"|"sha256_mismatch"|…}`。断点续传：目标文件已存在且小于远端大小时从已收字节续传（HTTP Range）。

## 构建与测试

```bash
cmake -S . -B out/build -G Ninja -DCMAKE_BUILD_TYPE=Release
cmake --build out/build
```

bundled libcurl 已关闭 FTP/LDAP/测试/示例等无关能力，仅保留 HTTPS；首次配置约数分钟（需编译 libcurl 静态库）。

## 与 GUI 的协作方式

- Qt（`MainWindow::onCheckForUpdate`）与 WinUI（`MainWindow::OnCheckForUpdate`）以 QProcess / Process 启动本工具，`--current` 传 GUI 自身版本、`--type` 传所属框架。
- GUI 侧（Qt / WinUI）的下载白名单与本工具一致（同一份四主机清单，各自代码注释互相指向）；安装目录约定由 GUI 自行维护。
- 工具查找顺序：`<GUI 同目录>/updater/Updater(.exe)` → `<GUI 同目录>/Updater(.exe)` → PATH。

## 注意

- **只访问 GitHub**：默认网络出口限定在 `github.com` / `api.github.com` / `objects.githubusercontent.com` / `codeload.github.com` 四个主机，且仅 `http(s)`。`--url` 指向白名单外主机时，在发起请求前即报错退出（`host_not_allowed`），不产生任何连接。主机匹配为**精确匹配**（无后缀模糊），`evilgithub.com` 这类无法绕过。调试第三方源时附加 `--allow-any-host` 临时放开（仅限自测，正式分发不要带）。重定向由 GitHub 自身发起（如 release 资产跳 `objects.githubusercontent.com`）不受影响。
- 网络访问强制 IPv4（`CURLOPT_IPRESOLVE_V4`）：部分环境无 IPv6 路由时避免连接失败，属无害限制。
- `--install-dir` 请传**原生路径**（Windows 上为 `E:\...` / `E:/...` 形式；Git Bash 的 `/e/...` 挂载路径不被 Win32 文件 API 识别）。

---

## English Version

# FileEncryptor Updater

FileEncryptor's **standalone automatic updater**, invoked by the GUI (Qt / WinUI) as a child process to query the latest version from GitHub Releases and complete the "download → verification → installation" flow.

- **No self-update, no version number**: This tool does not check for its own updates and carries no version number — the "current version" is supplied by the caller via `--current`, making it reusable long-term without needing to bump a version together with each sub-project.
- **Cross-platform**: Homogeneous builds on Windows / Linux. The HTTP layer uses statically linked [libcurl](https://curl.se/) (bundled source `../Third Party/curl`; OpenSSL is statically linked on both platforms, and Windows does not use Schannel either), SHA-256 is a built-in pure C++ implementation, and JSON is a built-in minimal parser — **zero external dependencies** apart from system libraries.
- **Single-file distribution**: libcurl is statically linked into the binary (`CURL_STATICLIB` + `BUILD_SHARED_LIBS=OFF`), so the produced artifact does not depend on any curl/openssl dynamic libraries.

## Usage

```text
Updater --check  --current <ver> --type <qt|winui> --platform <windows|linux> [--etag <etag>]
Updater --update --url <url> --sha256 <hex> --install-dir <dir> [--allow-any-host]
```

### `--check`: Query the latest version

Requests the latest release from the GitHub API, matches assets based on the caller's framework/platform, and outputs one line of JSON to stdout:

```json
{
  "ok": true,
  "has_update": true,
  "current_version": "2.0.3",
  "latest_version": "2.0.4",
  "tag": "GUI2.0.4_CLI2.4.5",
  "asset_name": "FileEncryptorGUI-2.0.4-Qt-Windows.exe",
  "download_url": "https://github.com/.../FileEncryptorGUI-2.0.4-Qt-Windows.exe",
  "sha256": "… (taken from the release asset's API digest field)",
  "size": 24665600,
  "etag": "…",
  "notes": "… (full release notes text)"
}
```

Asset matching rules (case-insensitive):

| type | platform | asset name pattern |
|---|---|---|
| `qt` | `windows` | `*Qt*Windows*.exe` |
| `qt` | `linux` | `*Qt*Linux` |
| `winui` | `windows` | `*WinUI*Windows*.msi` |

`has_update` is determined as: latest version number > version passed via `--current` (semantic version comparison). When `--etag` is supplied, a 304 is returned if the resource has not changed, and `etag_unchanged: true` is output.

### `--update`: Download and install

Downloads the asset pointed to by `--url` into a temporary directory, then performs, in order: size check → SHA-256 verification (when `--sha256` is provided) → copy into `--install-dir`. Throughout the process, progress JSON lines are continuously output to stdout:

```json
{"progress": 42, "stage": "downloading"}
{"progress": 100, "stage": "verifying"}
{"progress": 100, "stage": "done", "path": "…"}
```

On error, `{"stage": "error", "code": "download_failed"|"sha256_mismatch"|…}` is output. Resume support: if the target file already exists and is smaller than the remote size, the transfer resumes from the bytes already received (HTTP Range).

## Build and Test

```bash
cmake -S . -B out/build -G Ninja -DCMAKE_BUILD_TYPE=Release
cmake --build out/build
```

The bundled libcurl has unrelated capabilities such as FTP/LDAP/tests/examples disabled, keeping only HTTPS; the first configuration takes a few minutes (it needs to compile the libcurl static library).

## Collaboration with the GUI

- Qt (`MainWindow::onCheckForUpdate`) and WinUI (`MainWindow::OnCheckForUpdate`) launch this tool via QProcess / Process, passing the GUI's own version via `--current` and its framework via `--type`.
- The download whitelist on the GUI side (Qt / WinUI) is consistent with this tool's (the same four-host manifest, with cross-references in each codebase's comments); the install directory convention is maintained by the GUI itself.
- Tool lookup order: `<GUI same directory>/updater/Updater(.exe)` → `<GUI same directory>/Updater(.exe)` → PATH.

## Notes

- **GitHub only**: By default, network egress is restricted to the four hosts `github.com` / `api.github.com` / `objects.githubusercontent.com` / `codeload.github.com`, and only `http(s)` is allowed. If `--url` points to a host outside the whitelist, the tool reports an error and exits before making any request (`host_not_allowed`), establishing no connection at all. Host matching is **exact** (no suffix fuzzy matching), so addresses like `evilgithub.com` cannot bypass it. When debugging third-party sources, add `--allow-any-host` to temporarily lift the restriction (for self-testing only; do not include it in production distributions). Redirects initiated by GitHub itself (e.g., release assets jumping to `objects.githubusercontent.com`) are unaffected.
- Network access forces IPv4 (`CURLOPT_IPRESOLVE_V4`): this avoids connection failures in environments without IPv6 routes; it is a harmless restriction.
- For `--install-dir`, pass a **native path** (on Windows, in the form `E:\...` / `E:/...`; Git Bash's `/e/...` mount paths are not recognized by the Win32 file APIs).
