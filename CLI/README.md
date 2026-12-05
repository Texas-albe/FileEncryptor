# FileEncryptor CLI

跨平台（Windows / Linux / macOS）文件加密命令行工具，基于 [libsodium](https://doc.libsodium.org/) 实现高强度、抗篡改、可续传的分块加密。

- 磁盘文件格式默认版本 **v6**（可扩展加密容器；v4/v5 按需写出，v1~v6 全部可直接解密，旧文件无需重加密）。
- 程序版本 **3.3.0**。

---

## 项目定位

本项目是 **FileEncryptor CLI 独立子项目**：编译产出 `FileEncryptorCLI(.exe)`，所有加密 / 解密 / 续传 / 路径安全 / YAML 配置逻辑全部静态链接进此可执行文件，**零外部运行时依赖**（libsodium、yaml-cpp 均静态打进二进制）。

配套的图形界面项目位于 `../GUI-Qt/`（Qt6 跨平台）与 `../GUI-WinUI/`（Windows WinUI3）—— GUI 通过 `QProcess` 启动本 CLI 程序执行实际加解密，本身不链接任何加密代码。

| 项目 | 产物 | 依赖 | 关系 |
|---|---|---|---|
| **本项目**（CLI） | `FileEncryptorCLI(.exe)` | libsodium（静态）+ yaml-cpp（静态） | 完全独立，可单独发布 |
| `../GUI-Qt/`、`../GUI-WinUI/`（GUI） | `FileEncryptorGUI(.exe)` | Qt6（静态）/ WinUI3 + 本 CLI 作为运行时子进程 | GUI 依赖 CLI；CLI 不依赖 GUI |

> 为什么 GUI 不直接链接本项目的 `core/` 代码：Qt6 官方只提供 `/MD`（动态 CRT）构建，libsodium 静态库是 `/MT`，两者 CRT 冲突（LNK2038）。正确架构是**进程级隔离**：GUI 用 `QProcess` 启动本 CLI exe。

---

## 功能特性

- **算法**
  - `XChaCha20-Poly1305`（默认，IETF 变体）—— 无需硬件加速，移动端 / 服务器通用。
  - `AEGIS-256` —— 在支持 **AES-NI** 的 CPU 上性能极高（32 字节 nonce / 32 字节 tag 的 AEAD）。
  - `AES-256-GCM` 仅用于**解密旧版 v1/v2 文件**，新加密不再使用。
  - `SM4-GCM`（`-m sm4`）—— 16 字节密钥 / 12 字节 nonce / 16 字节 tag，由 OpenSSL 提供，需构建时启用 OpenSSL。
  - 非对称（`-m x25519` / `-m x448`）—— 随机 DEK 经收件人公钥（X25519 / X448）ECDH 封装后写入 `.ptd` 容器，支持多收件人、无需共享密码。
- **密钥派生**：Argon2id（默认 `opslimit=4` / `memlimit=128 MB`），参数随文件头持久化，未来可无损增强。
- **完整性保护**
  - 每文件 `salt` + `iv` 随机生成；每块 `nonce = sodium_increment(iv)` 逐块自增，杜绝 nonce 复用。
  - 明文 **Blake2b** 哈希写入文件头，解密后重新计算并比对，端到端验证完整性。
  - 进度文件 `.progress` 带 **HMAC-SHA512/256** 认证，防止续传劫持。
  - 审计 JSONL（可选，`FE_AUDIT_LOG`）：受保护模式用 HMAC-SHA256 哈希链 + 单调序号 + 外部锚点；`--audit-keygen` 生成密钥，`--audit-verify` 校验首个断点，`--audit-anchor` 写锚点（可配 WebDAV）。内容仍为明文，只保证篡改可发现，不保证机密性。strict 模式（`--audit-strict` 或 `FE_AUDIT_STRICT=1`）在无审计密钥时拒绝降级为明文日志（init 失败退出码 4）；密钥文件也可经 `FE_AUDIT_KEY` 环境变量传入路径。
- **可续传加密 / 解密**：中断后重跑可从中断点继续（含算法模式一致性校验，断点损坏或模式不匹配则安全从头重写）。
- **批量处理**：支持目录递归、多线程并行（并发数由 YAML `worker_threads` 配置）、源文件删除（`-de`）、强制覆盖（`-y`）、断点续传（重跑自动从 `.progress` 继续）。
- **防御文件头篡改（v4 头 HMAC 安全信封）**：v4 在 v3 头部基础上追加 32 字节 `header_hmac`，由"元数据认证密钥"（与主密钥域分离派生，标签 `FE_header_auth_v4`）对文件头前 77 字节（magic / version / mode / Argon2 参数 / salt / iv）做独立 HMAC-SHA512/256 认证；替换 salt / iv / mode 等头字段的篡改会在解密端被拒绝（仅通用错误，不泄露细节），文件头成为"安全信封"。
- **密钥内存安全（RAII SecureBuffer）**：所有密码 / 密钥 / 派生中间密钥统一由 `SecureBuffer` 持有（构造 `sodium_mlock` 锁页，析构自动 `sodium_memzero` + `sodium_munlock`）；禁止拷贝、允许移动（所有权转移避免双清零），任何正常返回或异常展开路径都不遗留明文密钥在堆内存。
- **续传进度文件双重保护（防重放）**：`.progress` 的 HMAC 额外绑定"源文件标识" `compute_progress_binding`（规范化路径 + 大小 + mtime），旧的有效 `.progress` 无法被重放到不同文件（路径 / mtime / size 任一变化即 HMAC 失配），合法中断续传则可正常恢复。
- **精确错误处理与信息泄露防护（`-v`）**：默认（非 `-v` 且非 DEBUG 日志）所有认证失败（密码错误 / 文件头被改 / 明文哈希不符 / 进度损坏）只返回通用错误；仅 `-v` 才在 stderr 暴露具体原因。
- **路径处理与资源耗尽防御**：`validate_io_paths` 先 `path_has_traversal` 拒绝任何 `..` 组件，再 `normalize_path_lexical`（解析 `.` / `..`、统一分隔符）做白名单前缀与长度比较；新增 YAML `max_open_files`（默认 256），批量 / 高并发时并发线程数上限 = `max_open_files / 3`。
- **文件尾部水印（可选，`--watermark` 默认关闭）**：密文末尾追加一条「机器指纹（MAC + 主板序列号哈希）+ 时间戳 + 随机 nonce + 后量子签名（ML-DSA-65，经典模式为 RSA）」记录，泄露后可用公钥验签溯源；机器指纹不含明文主机标识，详见 [文件尾部水印](#文件尾部水印---watermark)。
- **后量子密码（默认开启，`--pqc` / `--no-pqc`）**：非对称收件人密钥改为「X25519 ‖ ML-KEM-768」混合密钥（抗量子 + 经典兜底），水印签名改为 ML-DSA-65；`--no-pqc` 回退到 X25519/X448 + RSA，旧文件与旧密钥串照常可解密，详见 [后量子密码（PQC）](#后量子密码pqc)。
- **输出文件名混淆（v1.7.0+ 默认开启）**：加密产出形如 `<16位十六进制>.<3 位小写字母>.ptd`，原始文件名加密追加到密文末尾（`FENX` 信封），多语言文件名可正确还原；可通过 YAML `obfuscate_names: false` 关闭。

---

## 依赖

- **C++17** 编译器（MSVC / g++ / Clang）。
- **CMake ≥ 3.15**。
- **libsodium ≥ 1.0.19**（AEGIS-256 需要；1.0.22 及以上推荐）。预编译库已随仓库放于 `../Third Party/libsodium/`，CMake 默认优先使用；系统安装（Linux 发行版包 / vcpkg）作为回退。CMake 会在配置阶段校验版本，过低会给出明确报错。
- **yaml-cpp**（YAML 配置解析，v1.7.2 起依赖）。源码与预编译静态库（/MT）已随仓库放于 `../Third Party/yaml-cpp/`（`include/` + `src/` + `lib/yaml-cpp.lib`），CMake 默认优先使用；也可用系统安装（Linux `libyaml-cpp-dev`，Windows 标准布局或 `YAMLCPP_ROOT` 指定）。

---

## 构建

### Linux（生成自包含的 DEB / RPM）

默认**静态链接** libsodium，产出的安装包**无需在安装时再下载任何第三方库**。

```bash
# 1) 安装构建与打包工具（一次性）
sudo apt install cmake ninja-build pkg-config fakeroot rpm libyaml-cpp-dev
#    libsodium 需 >= 1.0.19；推荐从源码安装到 /usr/local（会被 CMake 优先选中）：
sudo apt remove libsodium-dev            # 若系统存在旧的 apt 版，建议先移除
curl -sSL https://github.com/jedisct1/libsodium/releases/download/1.0.22-RELEASE/libsodium-1.0.22.tar.gz | tar xz
cd libsodium-1.0.22 && ./configure && make -j && sudo make install
sudo ldconfig

# 2) 配置 + 构建（建议先清掉旧构建目录，避开历史同名目录残留）
rm -rf out/build/linux-release
cmake --preset linux-release
cmake --build --preset linux-release
# 构建完成后自动：
#   - 拷到 out/Ubuntu-26.04/build/linux-release/bin/FileEncryptorCLI-3.3.0-cmd-Linux
#   - cpack 生成 out/packages/file-encryptor-cli-3.3.0-Linux.deb 和 .rpm
```

> 若系统中同时存在多个 libsodium（如 apt 旧版 + `/usr/local` 新版），可显式指定：
> `cmake -S . -B build -DSODIUM_ROOT=/usr/local ...`

最终用户安装：

```bash
sudo dpkg -i file-encryptor-cli-3.3.0-Linux.deb
# 或
sudo rpm -ivh file-encryptor-cli-3.3.0-Linux.rpm
```

### Windows（预编译 libsodium + MSVC）

预编译包已随仓库放于 **`../Third Party/libsodium/`**，CMake 默认直接使用，无需安装。
若要用别的版本，传 `-DSODIUM_ROOT=<根目录>` 覆盖（相对路径如 `../Third Party/libsodium` 亦可）。
CMake 会自动按 `x64/Release/v143/static/` 找到静态库并完成静态链接（无需 DLL）：

```powershell
# 方式一：Visual Studio「打开文件夹」直接加载本工程的 CMakePresets，选 windows-vs2026-release / windows-vs2026-debug
# 方式二：命令行（需处于 VS 的 x64 开发者命令提示符 / Developer PowerShell 中）
cmake --preset windows-vs2026-release
cmake --build --preset windows-vs2026-release --config Release
# 产物：out\build\windows-vs2026-release\bin\Release\FileEncryptorCLI.exe
#     （已内嵌 libsodium + yaml-cpp，单文件可分发）
```

- 静态链接时 CMake 会自动把运行时库切换为 `/MT`（静态 CRT），并与 libsodium 的静态库保持一致，
  避免 `LNK2038` CRT 不匹配；同时定义 `SODIUM_STATIC`，避免 `__imp_` 符号找不到（`LNK2019`）。
- 也可用 vcpkg：`vcpkg install libsodium` 后启用 vcpkg toolchain，CMake 配置包会自动定位。

#### PGO（Profile-Guided Optimization，MSVC 可选）

在既有 LTO（`/GL` + `/LTCG`）基础上可再做基于训练样本的优化（两阶段、同一构建目录）：

```powershell
# Phase 1：插桩构建
cmake -B out/build/pgo-windows -DFE_PGO=INSTRUMENT
cmake --build out/build/pgo-windows
# 运行代表性训练负载（混合加/解密样本各跑一遍，覆盖常用模式与压缩档）
# → out/build/pgo-windows/bin/ 产生 FileEncryptorCLI.pgd 与训练期 *.pgc
# Phase 2：同一目录重配 + 重链（链接期合并 .pgc）
cmake -B out/build/pgo-windows -DFE_PGO=OPTIMIZE
cmake --build out/build/pgo-windows
```

`FE_PGO` 留空即关闭（默认）；非 MSVC 编译器不支持并自动忽略。
注意 Phase 2 必须复用 Phase 1 的构建目录（`.pgd`/`.pgc` 默认在 `bin/` 下相邻）。

**训练数据**：项目提供 `scripts/pgo_train.ps1`，执行 50 次代表性运行以模拟普通用户
经 GUI `QProcess` 调用 CLI 的真实路径（密钥经 stdin 注入、参数与 `CliArgBuilder::buildArguments`
一致）。覆盖单文件加/解密（小/中/大文件）、批量加/解密（含文件名还原）、zstd 压缩
（多级别）、AEGIS-256、非对称、密钥管理、rewrap、verify、源文件处置等高频场景。
训练后优化二进制约 2.59 MB（普通 Release 约 2.70 MB），核心热路径（KDF / AEAD / 块循环）
经 profile 引导布局与内联调整。插桩运行时需 `pgort140.dll`（CMake 自动复制到 exe 同目录）。

### macOS

```bash
brew install libsodium yaml-cpp cmake ninja
cmake --preset macos-release
cmake --build --preset macos-release
# 产物：out/build/macos-release/bin/FileEncryptorCLI
```

---

## 用法

```
FileEncryptorCLI <动作> <输入路径...> [选项]

动作：
  文件加解密：
    -e                加密单个文件（默认动作，也可省略）
    -d                解密单个文件（输入须为 .ptd）
    -be               批量加密目录/文件
    -bd               批量解密目录/文件
    -h / --help / -?  显示帮助
  密钥管理（非对称）：
    -g                随机生成密钥对（-x448 用 X448）（公钥→stdout 并写 <dir>/rage_public.txt，私钥→<dir>/rage_private.txt）
    -G                由密码确定性派生 X25519 密钥对（Argon2id），输出同 -g，另写 <dir>/rage_derive_salt.txt
    -Y                由私钥文件（-k）反推并打印对应公钥
    -L / --keylib     管理本机密钥库：list | add | remove | show | pub | export
    --salt <hex|file> -G 使用的盐（16 字节；省略则随机）
  只读 / 运维：
    -H / --info          只读查看密文头元数据（版本 / 算法 / Argon2 参数 / salt / iv / 明文哈希 / 是否带文件名信封），不解密、不校验密钥正确性
    -V / --verify        完整性校验（只验不解，不落盘明文）；对称用密码文件、非对称（-m x25519/x448）用身份私钥；通过输出 OK、失败输出 FAILED
    -R / --recover-name  由密码（非对称用身份私钥；私钥串以 AGE-SECRET-KEY- / MLKEM1SEC- / X448SEC- 开头即自动按非对称处理）离线还原混淆文件名（打印原始名；配合 --rename 把 .ptd 原地重命名为 <原始名>.ptd）
    --watermark-extract  只读提取水印记录（不需密码）：打印机器指纹 / 指纹来源 / 时间戳 / nonce，
                         带 --wm-verify 时同步验签（通过退出码 0，失败 / 无水印为 1）

选项：
  <输入路径>         单文件：一个位置参数；批量：用 -i <目录> 指定（可多次）
  -o <dir>          输出目录（默认：输入同级目录）
  -i <dir>          批量输入目录（可多次，仅 -be/-bd 使用）
  -m <mode>         加密模式：xchacha20（默认）| aegis256 | aes-gcm | sm4 | x25519 | x448（后两者为非对称）
  -z / --compress   对称加密（-e/-be）启用逐块 zstd 压缩（磁盘格式 v5；不压缩仍为 v4）。
                    未显式给 --compression-level 时默认级别 1
  --compression-level <N>, -cl <N>
                    zstd 压缩级别：1..22 常规（越大越慢、压缩率越高），-1..-5 快速档；
                    单独出现即启用压缩；解密方向会拒绝。
                    未集成 zstd 的构建请求压缩时报错退出。
                    解密无需任何参数：按密文头自动识别并解压，旧格式（v1~v4）不受影响。
  -r <pub|file>     非对称加密的收件人公钥：可直接给 age1... / X448-... 公钥字符串，
                    或给公钥文件（每行一个，支持 # 注释 / 空行 / publickey: 前缀）
  -K <name>[,...]   按名称引用密钥库（-L 管理）中的密钥，仅非对称模式：
                    加密时为收件人名称列表（逗号分隔，可与 -r 叠加，重复公钥自动去重）；
                    解密时为一个身份名称（等价 -k <库内私钥文件>）
  --key-stdin       从 stdin 读取密码直到 EOF（二进制安全，仅对称模式）；GUI 对称模式默认走此通道
  -de               加密成功后删除源文件（仅加密）
  -y / --force      覆盖已存在的输出（不再询问）
  -k <keyfile>      从文件读取密钥材料（非交互；替代：ENCRYPTOR_KEY 环境变量）；
                    非对称解密时该文件必须是身份私钥文件（AGE-SECRET-KEY-... / X448SEC-...）
  -v / --verbose    显示认证失败的详细原因（默认仅返回通用错误，防信息泄露）
  --restore-name, -rn  对称解密（含批量）时还原完整原始文件名；默认关闭，仅保留扩展名
                    （关闭可省去每文件一次 Argon2id KDF，批量解密显著加快）
                    非对称容器不写文件名信封，混淆后的原始名无法恢复，此开关对其无效
  --obfuscate-name, -on  非对称专用：把输出文件名混淆为 <16 位十六进制>.<混淆扩展名>.ptd。
                    注意：非对称模式没有加密文件名信封，混淆后原始文件名**不可恢复**，
                    因此需显式开启（不跟随 YAML 的 obfuscate_names）；不开启时输出名为明文。
  --sha256           加密成功后额外生成 <out>.ptd.sha256 校验单（密文 SHA-256 十六进制 + 文件名）；
                    等价 YAML 开关 write_sha256（默认关闭），本选项针对单次任务强制开启。
  --rename           -R 配合：把 .ptd 自身原地重命名为 <原始名>.ptd（内容不变，目标已存在则拒绝以防覆盖）。
  --as <name>        -L add 配合：导入密钥的库内唯一名称
  --alias <text>     -L add 配合：展示用别名
  --notes <text>     -L add 配合：单行备注（存入索引）
  --watermark        加密时追加尾部水印（默认关闭）
  --no-watermark     显式关闭水印（默认行为）
  --wm-sign <file>   --watermark 配合：ML-DSA-65 私钥 PEM（--no-pqc 为 RSA），对水印做签名；
                     不给私钥只写未签名记录，不会因缺少私钥而加密失败
  --wm-verify <file> --watermark-extract 配合：对应公钥 PEM，用于验签（自动识别 ML-DSA / RSA）
  --pqc             使用后量子密码（默认，等价于不写）
  --no-pqc           经典算法：X25519/X448 收件人 + RSA 水印签名

密钥来源优先级（对称模式）：-k 密钥文件 > --key-stdin（stdin 管道） > ENCRYPTOR_KEY 环境变量 > 交互式输入（须 ≥6 字符）。
非对称模式：加密用 -r 收件人公钥（公钥字符串或公钥文件）；解密用 -k <私钥文件> 传入身份私钥，**绝不走环境变量 / stdin**。

# 生成 X25519 密钥对：公钥打到 stdout（可重定向），私钥落到文件
FileEncryptorCLI -g -o ./keys > pubkey.txt

# 由密码派生密钥对（密码经 stdin 传入；同密码 + 同盐永远得到同一对密钥）
FileEncryptorCLI -G -o ./keys --key-stdin > pubkey.txt
# 用已有的盐 + 同一个密码重新派生出同一对密钥（私钥文件丢了也能找回）
FileEncryptorCLI -G -o ./keys --key-stdin --salt ./keys/rage_derive_salt.txt

# 由私钥反推公钥（私钥文件为 FEPK1 加密容器，需 FE_KEY_PASS / FE_KEY_FILE 或交互输入口令）
FE_KEY_PASS=... FileEncryptorCLI -Y -k ./keys/rage_private.txt

# 非对称加密：直接用公钥字符串，或给公钥文件
FileEncryptorCLI -e secret.docx -m x25519 -r age1... -o ./out
FileEncryptorCLI -e secret.docx -m x25519 -r ./recipients.txt -o ./out

# 解密：私钥以文件形式经 -k 传入（FEPK1 加密容器同样支持，口令来源见 -g 说明）
FE_KEY_PASS=... FileEncryptorCLI -d secret.docx.ptd -m x25519 -k ./keys/rage_private.txt -o ./out

# 密钥库：导入 / 查看 / 派生缓存公钥 / 按名称使用
FileEncryptorCLI -L add ./keys/rage_private.txt --as backup --alias "异地备份" --notes "offsite"
FileEncryptorCLI -L list
FileEncryptorCLI -L pub backup                 # 派生并缓存公钥（索引可见）
FileEncryptorCLI -e secret.docx -m x25519 -K backup -o ./out
FileEncryptorCLI -d secret.docx.ptd -m x25519 -K backup -o ./out
FileEncryptorCLI -L export backup ./out        # 导出 FEPK1 加密材料（强制 Argon2id，跨机器可解）
FileEncryptorCLI -L export backup ./out --key-export-plain   # 显式导出明文（给 age/rage 等第三方工具）
FileEncryptorCLI -L remove backup

续传：单文件（`-e`/`-d`）与批量（`-be`/`-bd`）模式均默认自动；中断后重跑同一命令，若存在同名 `.progress` 即从中断点继续，无需额外开关。
```

示例：

```bash
# 交互式输入密码，加密单个文件（默认 XChaCha20）
FileEncryptorCLI secret.docx

# 用 AEGIS-256 批量加密目录（并发数写进 fileencryptor.yaml 的 worker_threads），成功后删除源
FileEncryptorCLI -be ./docs -m aegis256 -de

# 用密钥文件非交互加密
FileEncryptorCLI -e secret.docx -k ./key.bin -o ./out

# 用环境变量解密（与上方加密使用同一密钥材料）
ENCRYPTOR_KEY=@raw-key-material FileEncryptorCLI -d secret.docx.ptd -o ./out

# 中断后续传解密（重跑即可，自动续传）
FileEncryptorCLI -bd ./encrypted_dir -o ./decrypted
```

## 退出码

脚本里判断成功只看 0，但**失败不止一种**，别再一律当成 1：

| 码 | 含义 |
|---|---|
| 0 | 成功 |
| 1 | 一般失败（没归到下面任何一类） |
| 2 | 参数用法错（未知选项、缺必填、取值非法） |
| 3 | 口令或密钥不对 / 密文认证失败 |
| 4 | 文件读写失败（路径、权限、磁盘空间、目标已存在） |
| 5 | 部分成功（一部分文件没处理成，其余成功） |
| 6 | 用户中止 |

两个容易踩的：

- `--force-decrypt`（`-fd`）抢救出来的半成品算 **5**，不是 0。产物落在 `<输出名>.partial`，最终文件名不会被占，stderr 会打 `UNTRUSTED output`。口令对了重来即可，源密文没动。
- 批量（`-be` / `-bd`）和入盘：只要有文件成功就算部分成功，报 **5**；一个都没成才是 **4**。

---

## YAML 配置（运维参数）

所有运维类参数**仅**由配置文件提供，CLI 不可覆盖（见上文设计原则）。复制 `fileencryptor.yaml.example` 为 `fileencryptor.yaml` 放到以下任一位置即生效（优先级从高到低）：

1. 环境变量 `FILEENCRYPTOR_CONFIG` 指向的路径；
2. 运行目录（CWD，即启动程序时所在的目录）；
3. 可执行文件所在目录；
4. 用户配置目录（Windows `%APPDATA%\FileEncryptor\` / Linux `~/.config/FileEncryptor/`）。

常用项（详见配置文件内联注释）：

| 项 | 默认 | 说明 |
|---|---|---|
| `log_file` | `""` | 留空 = 仅控制台进度；非空 = 写入指定文件 |
| `log_level` | `INFO` | `ERROR` / `WARN` / `INFO` / `DEBUG` |
| `worker_threads` | `0` | `0` = 自动（CPU 核数） |
| `max_open_files` | `256` | 批量并发线程数上限 = `max_open_files / 3`（防句柄耗尽） |
| `io_buffer_size` | `1MB` | 内部流式缓冲（1024 进制，可写 `512KB` / `2MB` 等） |
| `max_speed` | `0` | 进程级总吞吐上限；`0` = 不限；如 `10MB/s`、`1.5GB/s` |
| `max_path_length` | `0` | UTF-8 字节上限；`0` = 不限 |
| `path_whitelist_enabled` | `false` | 是否启用路径白名单 |
| `progress_rotation` | `true` | 覆盖 `.progress` 前先备份 `.progress.bak` |
| `obfuscate_names` | `true` | 输出文件名混淆（v1.7.0+） |
| `min_password_length` | `8` | 交互式加密 / `-G` 派生的最小密码长度（非交互密钥源只做 ≥6 兜底） |
| `min_password_classes` | `2` | 密码至少包含的字符类别数（大写 / 小写 / 数字 / 符号）；非 ASCII 密码直接放行 |
| `kdf_preset` | `standard` | 新密文 KDF 强度：`fast`(ops3/mem64MB) / `standard`(ops4/mem128MB) / `strong`(ops6/mem512MB) |
| `write_sha256` | `false` | 加密后是否默认生成 `<out>.ptd.sha256` 校验单 |

---

## 发布与供应链

- **`Dockerfile`**：基于 Debian 的多阶段镜像，可在容器内完成构建与运行，便于 CI 复现。
- **`scripts/build-release.sh`**：一键产出各平台**静态二进制**与零依赖 `DEB`/`RPM`。
- **`scripts/sign-release.sh`**：对发布产物生成 `SHA256SUMS` 并可用 GPG 签名。

---

## 非对称加密（X25519 / X448）

非对称模式（`-m x25519` / `-m x448`）采用**混合加密**：每个文件用随机 DEK 加密，再用收件人公钥（X25519 或 X448）把 DEK 封装进 `.ptd` v6 容器的收件人条目区。无需与对方共享密码，只需交换公钥；可指定多个收件人（每人都能独立解密），同一容器可混合两种曲线。底层由 OpenSSL `EVP_PKEY` 完成 ECDH。

- **私钥全文加密（FEPK1）**：`-g` / `-G` / `--wm-keygen` / `-L add` 写出的私钥文件一律为 `FEPK1` 加密容器（magic `FEPK1` + XChaCha20-Poly1305）。Windows 默认 DPAPI CurrentUser（无口令、绑定本机本用户）；设置 `FE_KEY_PASS`（口令）或 `FE_KEY_FILE`（口令文件，适合 CI 无人值守）时走 Argon2id（3 ops / 64 MiB）；两个环境变量在进程内首次读取后立即从进程环境抹除（与 `ENCRYPTOR_KEY` 同款），值仅保留于进程内存缓存；Linux 无环境变量时交互输入两次。读取端（`-k`、`--identity`、`-L add/pub/export`、`--wm` 签名）按文件头自动识别并解密，旧明文私钥仍可读取但会告警建议重新加密保存。口令错误或文件被篡改会明确报错（AEAD 认证失败）。
- **密钥对生成**：`-g`（`-x448` 切到 X448）——**公钥打印到 stdout**（便于重定向 / 管道给 `-r`），**公钥同时写入 `-o <dir>/rage_public.txt`**、**私钥写入 `-o <dir>/rage_private.txt`**（FEPK1 加密，同名覆盖保护同私钥）；提示信息一律走 stderr，保证 stdout 是干净的一行公钥。
- **加密**：`-r <pub|file>` 给收件人公钥——可直接是 `age1...` / `X448-...` 字符串，也可以是公钥文件（每行一个，可空行 / `#` 注释 / `publickey:` 前缀），输出 `<名>.ptd`。
- **解密**：**必须**用私钥文件：`-k <私钥文件>`（内容为 `AGE-SECRET-KEY-...` / `X448SEC-...`，自动去除首尾空白 / 换行）。身份私钥不再经 stdin 传入，**绝不走环境变量**。

### 密钥派生（`-G`）与公钥导出（`-Y`）

这两个动作是纯本地计算（Argon2id + X25519 + Bech32），不依赖非对称加密是否启用。

- **`-G` 密码派生**：`Argon2id(密码, 盐) → 32 字节 → X25519 钳位 → 密钥对`。
  输出与 `-g` 一致（公钥到 stdout、私钥到 `<dir>/rage_private.txt`），额外写出 **`<dir>/rage_derive_salt.txt`**（16 字节随机盐的 hex）。
  **同一密码 + 同一盐永远得到同一对密钥**，所以记住密码即可代替保存私钥文件；但**盐必须一并保存**，否则无法再次派生。
  用 `--salt <hex|file>` 传入已保存的盐即可复现；密码可来自 `--key-stdin`（推荐，GUI 走此通道）、`-k <文件>`、`ENCRYPTOR_KEY` 或交互输入（≥6 字符）。
  已存在同名密钥文件时拒绝覆盖，除非带 `-y`。
- **`-Y` 公钥导出**：读取 `-k <私钥文件>` 中的 `AGE-SECRET-KEY-...`，反推出 `age1...` 公钥并打印到 stdout。用于私钥还在、公钥丢失的场景。
- **Bech32 实现注意事项**：age 的身份私钥串是 `bech32_encode(HRP="AGE-SECRET-KEY-")` 之后整体大写，其**校验和按小写 HRP 展开计算**。若按大写 HRP 展开，age 会拒绝该串（`invalid Bech32 encoding`）。

### 密钥库（`-L` / `-K`）

本机 age 身份与收件人公钥的统一管理层，存放于**用户配置目录**下的 `keys/` 子目录（Windows 为 `%APPDATA%\FileEncryptor\keys`，Linux 为 `~/.config/fileencryptor/keys`）。目录内含索引 `library.yaml`（仅元数据：名称 / 类型 / 别名 / 备注 / 创建时间 / 缓存公钥）与每把密钥一个 `<名称>.key` 材料文件。GUI 与 CLI 共用同一布局，任一端导入的密钥对另一端立即可见。

- **`-L add <密钥文件> --as <名称> [--alias ...] [--notes ...]`**：复制材料入库并按内容自动识别类型（`AGE-SECRET-KEY-...` 前缀为身份，`age1...` 为收件人）。导入身份时会立即派生对应公钥缓存进索引，之后加密不再需要接触私钥。重名拒绝导入；材料文件写入后权限收紧为仅拥有者可读。
- **`-L list` / `-L show <名称>`**：查看库内容与条目详情；密钥材料永不打印，需用 `-L export` 导出。
- **`-L pub <名称|文件>`**：从身份私钥派生公钥并打印；参数为库名称时会同时把结果缓存进索引（`-K` 加密即依赖此缓存）。
- **`-L export <名称> [目录]`**：把材料文件复制出库；目标同名文件已存在时拒绝覆盖。
- **`-L remove <名称>`**：删除索引条目与材料文件。
- **加密用 `-K <name>[,...]`**：按名称把库内条目解析为收件人（身份条目用缓存公钥，收件人条目读材料文件），可与 `-r` 叠加使用，重复公钥自动去重。
- **解密用 `-K <name>`**：等价于 `-k <库内私钥文件>`，脚本化调用不必再手写长路径。

### OpenSSL 依赖

X25519 / X448、ML-KEM-768、ML-DSA-65 与 SM4-GCM 由静态链接的 OpenSSL（`Third Party/openssl/`）提供。构建时未找到 OpenSSL 不会中断，`FE_WITH_OPENSSL` 不定义，非对称与 SM4 相关调用返回明确错误，`--features` 报告 `sm4=0`（PQC 不在 `-features` 里显式分档时按 OpenSSL 可用性判定，见 [后量子密码（PQC）](#后量子密码pqc)）。

---

## 后量子密码（PQC）

OpenSSL 4.x 自带 ML-KEM / ML-DSA，**默认开启**（等价于显式写 `--pqc`）；`--no-pqc` 退回经典算法。
`--features` 输出 `pqc=1` 表示当前构建支持 PQC，`pqc=0` 时 `MLKEM1-` 串会被判为非法公钥。

- **收件人密钥（X25519 ‖ ML-KEM-768）**：`RECIP_ALGO_MLKEM`（盘面算法号 3）。公钥 1216 字节、私钥 2432 字节（= X25519 的 32 字节前缀 ‖ ML-KEM 段），串前缀 `MLKEM1-` / `MLKEM1SEC-` + base64。封装时 ML-KEM 侧取共享密钥、X25519 侧用临时密钥对做 ECDH，两个 32 字节共享密钥经 HMAC-SHA256 合流出 KEK，再以零 nonce 的 XChaCha20-Poly1305 封装 DEK；解密端反向解裹，盘面只多出一段 ML-KEM 封装密文。
- **水印签名（ML-DSA-65）**：`--wm-keygen <priv.pem>` 一把生成密钥对（公钥走 stdout），`--wm-sign` 默认读 ML-DSA-65 私钥 PEM，`--no-pqc` 仍可给 RSA 私钥。签名长度约 3300 字节，记录长度字段按实际签名长度写入，验签端按公钥类型自动选择算法。
- **兼容**：`age1...` / `AGE-SECRET-KEY-...`（X25519）与 `X448-` / `X448SEC-`（X448）原样可用；同一容器仍可混合多种收件人，经典产物用 `--no-pqc` 重新加密或照常解密均可。

```bash
# 默认：混合（抗量子）密钥对
FileEncryptorCLI -g -o ./keys > pubkey.txt          # MLKEM1-...（公钥 1216B）
FileEncryptorCLI -Y -k ./keys/rage_private.txt      # 由混合私钥反推公钥

# 经典：X25519（--no-pqc 时 -g 输出的公钥是 age1...）
FileEncryptorCLI -g --no-pqc -o ./keys > pubkey.txt
```

---

## 文件尾部水印（--watermark）

加密时可在密文**末尾**追加一条水印记录，用于事后泄露溯源。**默认关闭**（`--watermark` 才启用，`--no-watermark` 显式关）。

- **写在尾部而非头部**：不改动 256 字节固定头，`header_hmac` 覆盖范围不变；`peek_name_footer_len` 会把长度字段计入尾部总长，因此带水印的文件解密、`-H` 查看、`-V` 校验均与不带水印时一致。**水印不参与载荷认证**，删掉水印区不会影响文件解密（防篡改靠签名，不靠完整性校验）。
- **机器指纹**：`网卡 MAC` + `主板序列号` 拼接后取 Blake2b 前 16 字节（hex 32 位）。Windows 主板串取 WMI `Win32_BaseBoard.SerialNumber`，失败回退 SMBIOS 注册表键；Linux 读 `/sys/class/dmi/id/*`。任一来源缺失只丢弃该项（flags 标位记录 MAC / 主板是否命中），指纹仍可生成。指纹不含任何可复原的明文主机标识。
- **签名（`--wm-sign <ML-DSA-65 私钥.pem>`）**：默认 ML-DSA-65，加 `--no-pqc` 回到 RSA-3072（PKCS#1 v1.5 + SHA-256）；签名对象为 48 字节水印记录的 SHA-256 摘要（含签名长度字段，故改一个字节的指纹 / 时间戳 / 签名长度都会验签失败）。**私钥由调用方显式传入**（密钥对可长期复用、可用 HSM / KMS 托管，首次自动生成落盘不在本工具职责内）。**不给私钥时只写未签名记录，加密不会失败**。
- **查看与验签**：`--watermark-extract <file>` 只读尾部，不需密码；加 `--wm-verify <公钥.pem>` 时验签（通过退出码 0，验签失败 / 无水印均为 1）。不给公钥则只展示内容（`signature: not checked`）。验签端按公钥实际类型选择算法，用 ML-DSA 公钥验 `--no-pqc` 签的文件同样成立。

```bash
# 生成签名密钥对（一次）
FileEncryptorCLI --wm-keygen wm_priv.pem > wm_pub.pem        # ML-DSA-65
FileEncryptorCLI --wm-keygen wm_rsa.pem --no-pqc > wm_rsa_pub.pem

# 加密时带签名的水印
FileEncryptorCLI -e secret.txt -o . --watermark --wm-sign wm_priv.pem

# 事后追溯：验签 + 查看机器指纹
FileEncryptorCLI --watermark-extract secret.txt.ptd --wm-verify wm_pub.pem
```

尾部布局（自后向前）：`[FENX 魔数 + name_len][加密名信封][水印长度 4B][水印记录 + 签名]`；
水印长度位于加密名信封起点前 4 字节，故解析端仅靠末部 8 字节即可定位整段，无需重算密文长度。

---

## 与 GUI 项目的协作

GUI 项目位于仓库同级目录 `../GUI-Qt/` 与 `../GUI-WinUI/`，编译产出 `FileEncryptorGUI(.exe)`。要让 GUI 能正常调用本 CLI：

- **开发期**：把本项目 build 出的 `FileEncryptorCLI.exe` 复制到 GUI 项目的 build 输出目录（或设置 `FILEENCRYPTOR_EXE` 环境变量指向 CLI exe 的绝对路径）。
- **打包发布**：把 `FileEncryptorGUI(.exe)` 与 `FileEncryptorCLI(.exe)` 放到同一目录，GUI 启动时会自动在同目录、env、PATH 中依次查找。

详见 `../GUI-Qt/README.md` 与 `../GUI-WinUI/README.md`。

---

## English Version

# FileEncryptor CLI

A cross-platform (Windows / Linux / macOS) command-line file encryption tool, built on [libsodium](https://doc.libsodium.org/) to provide high-strength, tamper-resistant, resumable chunked encryption.

- The default on-disk file format version is **v6** (extensible encrypted container; v4/v5 are written on demand; all of v1~v6 can be decrypted directly, and old files require no re-encryption).
- Program version **3.3.0**.

---

## Project Positioning

This project is the **standalone FileEncryptor CLI subproject**: it builds into `FileEncryptorCLI(.exe)`, with all encryption / decryption / resume / path-safety / YAML configuration logic statically linked into this executable, resulting in **zero external runtime dependencies** (both libsodium and yaml-cpp are compiled statically into the binary).

The companion graphical user interface projects are located at `../GUI-Qt/` (Qt6, cross-platform) and `../GUI-WinUI/` (Windows WinUI3) — the GUI launches this CLI program via `QProcess` to perform the actual encryption and decryption, and does not itself link any encryption code.

| Project | Artifact | Dependencies | Relationship |
|---|---|---|---|
| **This project** (CLI) | `FileEncryptorCLI(.exe)` | libsodium (static) + yaml-cpp (static) | Fully standalone, can be released independently |
| `../GUI-Qt/`, `../GUI-WinUI/` (GUI) | `FileEncryptorGUI(.exe)` | Qt6 (static) / WinUI3 + this CLI as a runtime child process | GUI depends on CLI; CLI does not depend on GUI |

> Why the GUI does not link this project's `core/` code directly: the official Qt6 builds only provide `/MD` (dynamic CRT), while the libsodium static library uses `/MT`, so the two CRTs conflict (LNK2038). The correct architecture is **process-level isolation**: the GUI launches this CLI exe via `QProcess`.

---

## Features

- **Algorithms**
  - `XChaCha20-Poly1305` (default, IETF variant) — requires no hardware acceleration, suitable for both mobile and server use.
  - `AEGIS-256` — extremely high performance on CPUs with **AES-NI** support (AEAD with a 32-byte nonce / 32-byte tag).
  - `AES-256-GCM` is used **only for decrypting legacy v1/v2 files**; it is no longer used for new encryption.
  - `SM4-GCM` (`-m sm4`) — 16-byte key / 12-byte nonce / 16-byte tag, provided by OpenSSL and requiring OpenSSL to be enabled at build time.
  - Asymmetric (`-m x25519` / `-m x448`) — a random DEK is wrapped via ECDH with the recipient public key (X25519 / X448) and written into the `.ptd` container; supports multiple recipients and requires no shared passphrase.
- **Key derivation**: Argon2id (default `opslimit=4` / `memlimit=128 MB`), with parameters persisted in the file header so they can be strengthened losslessly in the future.
- **Integrity protection**
  - A fresh `salt` + `iv` is generated randomly for each file; the per-chunk `nonce = sodium_increment(iv)` increments chunk by chunk, eliminating nonce reuse.
  - A **Blake2b** hash of the plaintext is written into the file header, then recomputed and compared after decryption for end-to-end integrity verification.
  - The progress file `.progress` carries **HMAC-SHA512/256** authentication to prevent resume hijacking.
  - Audit JSONL (optional, `FE_AUDIT_LOG`): protected mode uses an HMAC-SHA256 hash chain + monotonic sequence numbers + external anchors; `--audit-keygen` generates the key, `--audit-verify` verifies the first breakpoint, and `--audit-anchor` writes an anchor (WebDAV can be configured). The content remains plaintext — it only guarantees that tampering is detectable, not confidentiality. Strict mode (`--audit-strict` or `FE_AUDIT_STRICT=1`) refuses to fall back to a plaintext log when no audit key is present (init fails with exit code 4); the key file path can also be supplied via the `FE_AUDIT_KEY` environment variable.
- **Resumable encryption / decryption**: after an interruption, rerunning continues from the interruption point (including algorithm/mode consistency checks; if the breakpoint is corrupted or the mode does not match, it safely restarts from the beginning).
- **Batch processing**: supports recursive directory traversal, multi-threaded parallelism (concurrency configured via YAML `worker_threads`), source file deletion (`-de`), forced overwrite (`-y`), and resume (a rerun automatically continues from `.progress`).
- **Defense against file-header tampering (v4 header HMAC security envelope)**: v4 appends a 32-byte `header_hmac` to the v3 header, using a "metadata authentication key" (derived separately from the master key domain, label `FE_header_auth_v4`) to independently authenticate the first 77 bytes of the file header (magic / version / mode / Argon2 parameters / salt / iv) with HMAC-SHA512/256. Tampering that replaces header fields such as salt / iv / mode is rejected on the decryption side (only a generic error is returned, with no detail leakage), making the file header a "security envelope".
- **Key memory safety (RAII SecureBuffer)**: all passwords / keys / derived intermediate keys are held uniformly by `SecureBuffer` (the constructor calls `sodium_mlock` to lock pages; the destructor automatically calls `sodium_memzero` + `sodium_munlock`); copying is forbidden and moving is allowed (ownership transfer avoids double-zeroing), so no normal-return or exception-unwinding path ever leaves plaintext keys on the heap.
- **Double protection for the resume progress file (anti-replay)**: the `.progress` HMAC additionally binds the "source file identity" via `compute_progress_binding` (normalized path + size + mtime), so a previously valid `.progress` cannot be replayed against a different file (any change in path / mtime / size causes an HMAC mismatch), while a legitimate interrupted resume still recovers normally.
- **Precise error handling and information-leak protection (`-v`)**: by default (without `-v` and without DEBUG logging), all authentication failures (wrong passphrase / modified file header / plaintext hash mismatch / corrupted progress) return only a generic error; only `-v` exposes the specific reason on stderr.
- **Path handling and resource-exhaustion defense**: `validate_io_paths` first calls `path_has_traversal` to reject any `..` component, then uses `normalize_path_lexical` (resolving `.` / `..` and unifying separators) for whitelist prefix and length comparisons; the new YAML setting `max_open_files` (default 256) caps the concurrent thread count at `max_open_files / 3` for batch / high-concurrency runs.
- **File footer watermark (optional, `--watermark`, disabled by default)**: a record is appended to the end of the ciphertext containing a "machine fingerprint (MAC + motherboard serial number hash) + timestamp + random nonce + post-quantum signature (ML-DSA-65; RSA in classic mode)", which can be verified with the public key after a leak to trace its origin; the machine fingerprint contains no plaintext host identifier. See [File Footer Watermark](#file-footer-watermark---watermark).
- **Post-quantum cryptography (enabled by default, `--pqc` / `--no-pqc`)**: asymmetric recipient keys become an "X25519 ‖ ML-KEM-768" hybrid key (quantum-resistant + classic fallback) and watermark signatures become ML-DSA-65; `--no-pqc` falls back to X25519/X448 + RSA. Old files and old key strings remain decryptable as usual. See [Post-Quantum Cryptography (PQC)](#post-quantum-cryptography-pqc).
- **Output filename obfuscation (enabled by default since v1.7.0)**: encryption produces files named like `<16 hex digits>.<3 lowercase letters>.ptd`, with the original filename encrypted and appended to the end of the ciphertext (a `FENX` envelope), so multilingual filenames can be restored correctly; it can be disabled via YAML `obfuscate_names: false`.

---

## Dependencies

- A **C++17** compiler (MSVC / g++ / Clang).
- **CMake ≥ 3.15**.
- **libsodium ≥ 1.0.19** (required for AEGIS-256; 1.0.22 or later recommended). A prebuilt library is included in the repository at `../Third Party/libsodium/` and CMake prefers it by default; a system installation (Linux distribution package / vcpkg) serves as a fallback. CMake validates the version during configuration and reports a clear error if it is too old.
- **yaml-cpp** (YAML configuration parsing, required since v1.7.2). Source code and a prebuilt static library (/MT) are included in the repository at `../Third Party/yaml-cpp/` (`include/` + `src/` + `lib/yaml-cpp.lib`), which CMake prefers by default; a system installation may also be used (Linux `libyaml-cpp-dev`; on Windows, a standard layout or a path specified via `YAMLCPP_ROOT`).

---

## Building

### Linux (producing self-contained DEB / RPM packages)

libsodium is **statically linked** by default, so the resulting installation packages **require no third-party library downloads at install time**.

```bash
# 1) Install build and packaging tools (one time)
sudo apt install cmake ninja-build pkg-config fakeroot rpm libyaml-cpp-dev
#    libsodium must be >= 1.0.19; install from source to /usr/local (CMake prefers it):
sudo apt remove libsodium-dev            # remove an old apt build first if present
curl -sSL https://github.com/jedisct1/libsodium/releases/download/1.0.22-RELEASE/libsodium-1.0.22.tar.gz | tar xz
cd libsodium-1.0.22 && ./configure && make -j && sudo make install
sudo ldconfig

# 2) Configure + build (clear the old build dir first to avoid stale artifacts)
rm -rf out/build/linux-release
cmake --preset linux-release
cmake --build --preset linux-release
# Automatically after the build:
#   - copy to out/Ubuntu-26.04/build/linux-release/bin/FileEncryptorCLI-3.3.0-cmd-Linux
#   - cpack produces out/packages/file-encryptor-cli-3.3.0-Linux.deb and .rpm
```

> If multiple libsodium installations exist on the system (e.g., an old apt version plus a newer one under `/usr/local`), you can specify one explicitly:
> `cmake -S . -B build -DSODIUM_ROOT=/usr/local ...`

End-user installation:

```bash
sudo dpkg -i file-encryptor-cli-3.3.0-Linux.deb
# or
sudo rpm -ivh file-encryptor-cli-3.3.0-Linux.rpm
```

### Windows (prebuilt libsodium + MSVC)

The prebuilt package is included in the repository at **`../Third Party/libsodium/`**; CMake uses it directly by default, so no installation is needed.
To use a different version, override it by passing `-DSODIUM_ROOT=<root directory>` (a relative path such as `../Third Party/libsodium` also works).
CMake automatically locates the static library under `x64/Release/v143/static/` and performs static linking (no DLL required):

```powershell
# Option 1: Visual Studio "Open Folder" loads CMakePresets; pick windows-vs2026-release / windows-vs2026-debug
# Option 2: command line (from a VS x64 Developer Command Prompt)
cmake --preset windows-vs2026-release
cmake --build --preset windows-vs2026-release --config Release
# Artifact: out\build\windows-vs2026-release\bin\Release\FileEncryptorCLI.exe
#     (libsodium + yaml-cpp embedded; single-file distribution)
```

- When static linking, CMake automatically switches the runtime library to `/MT` (static CRT), keeping it consistent with the libsodium static library
  to avoid `LNK2038` CRT mismatches; it also defines `SODIUM_STATIC` to avoid unresolved `__imp_` symbols (`LNK2019`).
- vcpkg can also be used: after `vcpkg install libsodium`, enable the vcpkg toolchain and CMake will locate it automatically during configuration.

#### PGO (Profile-Guided Optimization, optional for MSVC)

On top of the existing LTO (`/GL` + `/LTCG`), optimization based on training samples can be applied (two phases, same build directory):

```powershell
# Phase 1: instrumented build
cmake -B out/build/pgo-windows -DFE_PGO=INSTRUMENT
cmake --build out/build/pgo-windows
# Run representative training workloads (encrypt and decrypt samples; common modes and compression levels)
# -> out/build/pgo-windows/bin/ contains FileEncryptorCLI.pgd and training *.pgc files
# Phase 2: reconfigure + relink in the same directory (merge .pgc at link time)
cmake -B out/build/pgo-windows -DFE_PGO=OPTIMIZE
cmake --build out/build/pgo-windows
```

Leaving `FE_PGO` empty disables it (the default); non-MSVC compilers do not support it and silently ignore it.
Note that Phase 2 must reuse the Phase 1 build directory (`.pgd`/`.pgc` are adjacent under `bin/` by default).

**Training data**: the project provides `scripts/pgo_train.ps1`, which performs 50 representative runs to simulate the real path of an ordinary user
invoking the CLI via the GUI `QProcess` (the key is injected via stdin, and the arguments match `CliArgBuilder::buildArguments`).
It covers high-frequency scenarios including single-file encryption/decryption (small / medium / large files), batch encryption/decryption (including filename restoration), zstd compression
(multiple levels), AEGIS-256, asymmetric encryption, key management, rewrap, verify, and source-file disposition.
The profile-optimized binary is about 2.59 MB (a normal Release is about 2.70 MB), with the core hot paths (KDF / AEAD / chunk loop)
laid out and inlined according to profile guidance. The instrumented runtime requires `pgort140.dll` (CMake copies it next to the exe automatically).

### macOS

```bash
brew install libsodium yaml-cpp cmake ninja
cmake --preset macos-release
cmake --build --preset macos-release
# Artifact: out/build/macos-release/bin/FileEncryptorCLI
```

---

## Usage

```
FileEncryptorCLI <action> <input paths...> [options]

Actions:
  File encryption / decryption:
    -e                Encrypt a single file (default action, may be omitted)
    -d                Decrypt a single file (input must be .ptd)
    -be               Batch-encrypt directories / files
    -bd               Batch-decrypt directories / files
    -h / --help / -?  Display help
  Key management (asymmetric):
    -g                Randomly generate a key pair (use -x448 for X448) (public key -> stdout and <dir>/rage_public.txt, private key -> <dir>/rage_private.txt)
    -G                Deterministically derive an X25519 key pair from a passphrase (Argon2id); same output as -g, plus <dir>/rage_derive_salt.txt
    -Y                Recover and print the corresponding public key from a private key file (-k)
    -L / --keylib     Manage the local key library: list | add | remove | show | pub | export
    --salt <hex|file> Salt used by -G (16 bytes; random if omitted)
  Read-only / operations:
    -H / --info          Read-only view of ciphertext header metadata (version / algorithm / Argon2 parameters / salt / iv / plaintext hash / whether a filename envelope is present); does not decrypt or verify key correctness
    -V / --verify        Integrity check (verify only, no decryption, no plaintext written to disk); symmetric mode uses a passphrase file, asymmetric mode (-m x25519/x448) uses an identity private key; prints OK on success and FAILED on failure
    -R / --recover-name  Offline recovery of obfuscated filenames from a passphrase (for asymmetric mode, use an identity private key; a key string beginning with AGE-SECRET-KEY- / MLKEM1SEC- / X448SEC- is automatically treated as asymmetric) (prints the original name; with --rename, renames the .ptd in place to <original name>.ptd)
    --watermark-extract  Read-only extraction of the watermark record (no passphrase needed): prints the machine fingerprint / fingerprint source / timestamp / nonce;
                         with --wm-verify, also verifies the signature (exit code 0 on success, 1 on failure / no watermark)

Options:
  <input path>        Single file: one positional argument; batch: specified with -i <directory> (may be repeated)
  -o <dir>           Output directory (default: same directory as the input)
  -i <dir>           Batch input directory (may be repeated; only for -be/-bd)
  -m <mode>          Encryption mode: xchacha20 (default) | aegis256 | aes-gcm | sm4 | x25519 | x448 (the last two are asymmetric)
  -z / --compress    Enable per-chunk zstd compression for symmetric encryption (-e/-be) (on-disk format v5; without compression it remains v4).
                     The default level is 1 when --compression-level is not explicitly given
  --compression-level <N>, -cl <N>
                     zstd compression level: 1..22 regular (higher is slower with better compression), -1..-5 fast tiers;
                     specifying it alone enables compression; the decryption direction rejects it.
                     Builds without zstd integration report an error and exit when compression is requested.
                     Decryption needs no parameters: the format is detected from the ciphertext header and decompressed automatically; legacy formats (v1~v4) are unaffected.
  -r <pub|file>      Recipient public key for asymmetric encryption: an age1... / X448-... public key string,
                     or a public key file (one per line, with # comments / blank lines / a publickey: prefix supported)
  -K <name>[,...]    Reference keys from the key library (managed with -L) by name, asymmetric mode only:
                     for encryption, a comma-separated list of recipient names (can be combined with -r; duplicate public keys are deduplicated);
                     for decryption, a single identity name (equivalent to -k <private key file in library>)
  --key-stdin        Read the passphrase from stdin until EOF (binary-safe, symmetric mode only); the GUI uses this channel by default in symmetric mode
  -de                Delete the source file after successful encryption (encryption only)
  -y / --force       Overwrite an existing output (no further prompt)
  -k <keyfile>       Read key material from a file (non-interactive; alternative: the ENCRYPTOR_KEY environment variable);
                     for asymmetric decryption this file must be an identity private key file (AGE-SECRET-KEY-... / X448SEC-...)
  -v / --verbose     Show detailed reasons for authentication failures (by default only a generic error is returned, to prevent information leakage)
  --restore-name, -rn  Restore the full original filename during symmetric decryption (including batch); disabled by default, which keeps only the extension
                    (disabling it saves one Argon2id KDF per file, significantly speeding up batch decryption)
                    Asymmetric containers do not store a filename envelope, so an obfuscated original name cannot be recovered; this switch has no effect on them
  --obfuscate-name, -on  Asymmetric only: obfuscate the output filename to <16 hex digits>.<obfuscated extension>.ptd.
                    Note: asymmetric mode has no encrypted filename envelope, so once obfuscated the original filename is **unrecoverable**,
                    which is why it must be enabled explicitly (it does not follow YAML obfuscate_names); when disabled, the output name is plaintext.
  --sha256            After successful encryption, additionally generate a <out>.ptd.sha256 checksum receipt (hex SHA-256 of the ciphertext + filename);
                     equivalent to the YAML switch write_sha256 (disabled by default), this option force-enables it for a single task.
  --rename           Used with -R: rename the .ptd itself in place to <original name>.ptd (contents unchanged; refuses to overwrite if the target exists).
  --as <name>        Used with -L add: the unique in-library name of the imported key
  --alias <text>     Used with -L add: a display alias
  --notes <text>     Used with -L add: a single-line note (stored in the index)
  --watermark        Append a footer watermark when encrypting (disabled by default)
  --no-watermark     Explicitly disable the watermark (default behavior)
  --wm-sign <file>   Used with --watermark: an ML-DSA-65 private key PEM (RSA with --no-pqc) used to sign the watermark;
                     if no private key is given, an unsigned record is written and encryption does not fail because of a missing private key
  --wm-verify <file> Used with --watermark-extract: the corresponding public key PEM for signature verification (ML-DSA / RSA auto-detected)
  --pqc              Use post-quantum cryptography (default, equivalent to omitting the flag)
  --no-pqc           Classic algorithms: X25519/X448 recipients + RSA watermark signatures

Key source priority (symmetric mode): -k key file > --key-stdin (stdin pipe) > ENCRYPTOR_KEY environment variable > interactive input (must be >=6 characters).
Asymmetric mode: encryption uses -r recipient public key (a public key string or public key file); decryption uses -k <private key file> to pass the identity private key and **never uses the environment variable / stdin**.

# Generate an X25519 key pair: the public key goes to stdout (can be redirected), the private key to a file
FileEncryptorCLI -g -o ./keys > pubkey.txt

# Derive a key pair from a passphrase (passed via stdin; the same passphrase + the same salt always yields the same key pair)
FileEncryptorCLI -G -o ./keys --key-stdin > pubkey.txt
# Re-derive the same key pair with an existing salt and the same passphrase (recoverable even if the private key file is lost)
FileEncryptorCLI -G -o ./keys --key-stdin --salt ./keys/rage_derive_salt.txt

# Recover a public key from a private key (the private key file is an FEPK1 encrypted container; requires FE_KEY_PASS / FE_KEY_FILE or interactive passphrase input)
FE_KEY_PASS=... FileEncryptorCLI -Y -k ./keys/rage_private.txt

# Asymmetric encryption: use a public key string directly or provide a public key file
FileEncryptorCLI -e secret.docx -m x25519 -r age1... -o ./out
FileEncryptorCLI -e secret.docx -m x25519 -r ./recipients.txt -o ./out

# Decryption: the private key is passed as a file with -k (an FEPK1 encrypted container is also supported; see the -g notes for the passphrase source)
FE_KEY_PASS=... FileEncryptorCLI -d secret.docx.ptd -m x25519 -k ./keys/rage_private.txt -o ./out

# Key library: import / view / derive and cache public keys / use by name
FileEncryptorCLI -L add ./keys/rage_private.txt --as backup --alias "异地备份" --notes "offsite"
FileEncryptorCLI -L list
FileEncryptorCLI -L pub backup                 # Derive and cache the public key (visible in the index)
FileEncryptorCLI -e secret.docx -m x25519 -K backup -o ./out
FileEncryptorCLI -d secret.docx.ptd -m x25519 -K backup -o ./out
FileEncryptorCLI -L export backup ./out        # Export the FEPK1 encrypted material (forced Argon2id, decryptable across machines)
FileEncryptorCLI -L export backup ./out --key-export-plain   # Explicitly export plaintext (for third-party tools such as age/rage)
FileEncryptorCLI -L remove backup

Resume: enabled automatically by default in both single-file (-e/-d) and batch (-be/-bd) modes; after an interruption, rerun the same command and, if a .progress file with the same name exists, it continues from the interruption point — no extra switch needed.
```

Examples:

```bash
# Interactively enter a passphrase and encrypt a single file (default XChaCha20)
FileEncryptorCLI secret.docx

# Batch-encrypt a directory with AEGIS-256 (concurrency set via worker_threads in fileencryptor.yaml), deleting the source on success
FileEncryptorCLI -be ./docs -m aegis256 -de

# Non-interactive encryption with a key file
FileEncryptorCLI -e secret.docx -k ./key.bin -o ./out

# Decrypt with an environment variable (using the same key material as the encryption above)
ENCRYPTOR_KEY=@raw-key-material FileEncryptorCLI -d secret.docx.ptd -o ./out

# Resume a decryption after an interruption (just rerun; resume is automatic)
FileEncryptorCLI -bd ./encrypted_dir -o ./decrypted
```

## Exit Codes

Scripts should test for 0 on success, but **failure is not a single value**:

| Code | Meaning |
|---|---|
| 0 | Success |
| 1 | Generic failure (not covered by any of the codes below) |
| 2 | Bad usage (unknown option, missing argument, invalid value) |
| 3 | Wrong passphrase or key / ciphertext authentication failed |
| 4 | File I/O failure (path, permissions, disk space, target already exists) |
| 5 | Partial success (some files were not processed, the rest succeeded) |
| 6 | Cancelled by the user |

Two that tend to trip people up:

- `--force-decrypt` (`-fd`) salvages a partial plaintext, and that reports **5**, not 0. The bytes land in `<output>.partial`, the final output name stays free, and stderr prints `UNTRUSTED output`. The source ciphertext is untouched, so retrying with the right password just works.
- Batch (`-be` / `-bd`) and vault import: as long as one file succeeded the run is partial and reports **5**; only a run where nothing succeeded reports **4**.

---

## YAML Configuration (Operational Parameters)

All operational parameters are provided **only** via the configuration file and cannot be overridden by the CLI (see the design principle above). Copy `fileencryptor.yaml.example` to `fileencryptor.yaml` and place it in any of the following locations to take effect (highest priority first):

1. The path pointed to by the `FILEENCRYPTOR_CONFIG` environment variable;
2. The working directory (CWD, i.e., the directory from which the program is launched);
3. The directory containing the executable;
4. The user configuration directory (Windows `%APPDATA%\FileEncryptor\` / Linux `~/.config/FileEncryptor/`).

Common settings (see the inline comments in the configuration file for details):

| Setting | Default | Description |
|---|---|---|
| `log_file` | `""` | Empty = console progress only; non-empty = write to the specified file |
| `log_level` | `INFO` | `ERROR` / `WARN` / `INFO` / `DEBUG` |
| `worker_threads` | `0` | `0` = automatic (number of CPU cores) |
| `max_open_files` | `256` | Upper limit on batch concurrency threads = `max_open_files / 3` (prevents handle exhaustion) |
| `io_buffer_size` | `1MB` | Internal streaming buffer (1024-based; `512KB` / `2MB`, etc., are accepted) |
| `max_speed` | `0` | Process-wide total throughput cap; `0` = unlimited; e.g., `10MB/s`, `1.5GB/s` |
| `max_path_length` | `0` | UTF-8 byte-length limit; `0` = unlimited |
| `path_whitelist_enabled` | `false` | Whether to enable the path whitelist |
| `progress_rotation` | `true` | Back up `.progress` to `.progress.bak` before overwriting it |
| `obfuscate_names` | `true` | Output filename obfuscation (v1.7.0+) |
| `min_password_length` | `8` | Minimum passphrase length for interactive encryption / `-G` derivation (non-interactive key sources only get a ≥6 fallback) |
| `min_password_classes` | `2` | Minimum number of character classes a passphrase must contain (uppercase / lowercase / digit / symbol); non-ASCII passphrases are allowed outright |
| `kdf_preset` | `standard` | KDF strength for new ciphertexts: `fast` (ops3/mem64MB) / `standard` (ops4/mem128MB) / `strong` (ops6/mem512MB) |
| `write_sha256` | `false` | Whether to generate a `<out>.ptd.sha256` checksum receipt by default after encryption |

---

## Release and Supply Chain

- **`Dockerfile`**: a Debian-based multi-stage image that can build and run inside the container for reproducible CI.
- **`scripts/build-release.sh`**: one-command production of **static binaries** and dependency-free `DEB`/`RPM` packages for all platforms.
- **`scripts/sign-release.sh`**: generates `SHA256SUMS` for release artifacts and can sign them with GPG.

---

## Asymmetric Encryption (X25519 / X448)

Asymmetric mode (`-m x25519` / `-m x448`) uses **hybrid encryption**: each file is encrypted with a random DEK, which is then wrapped with the recipient public key (X25519 or X448) into the recipient entry area of the `.ptd` v6 container. No passphrase needs to be shared with the other party — only public keys are exchanged; multiple recipients can be specified (each able to decrypt independently), and a single container may mix both curves. The underlying ECDH is performed by OpenSSL `EVP_PKEY`.

- **Private keys fully encrypted (FEPK1)**: private key files written by `-g` / `-G` / `--wm-keygen` / `-L add` are always `FEPK1` encrypted containers (magic `FEPK1` + XChaCha20-Poly1305). On Windows the default is DPAPI CurrentUser (no passphrase, bound to the local machine and user); setting `FE_KEY_PASS` (a passphrase) or `FE_KEY_FILE` (a passphrase file, suitable for unattended CI) switches to Argon2id (3 ops / 64 MiB); both environment variables are erased from the process environment immediately after their first read (as with `ENCRYPTOR_KEY`), with the values retained only in an in-process memory cache; on Linux, without environment variables, the passphrase is entered interactively twice. The read side (`-k`, `--identity`, `-L add/pub/export`, `--wm` signing) automatically detects the format from the file header and decrypts accordingly; legacy plaintext private keys can still be read but trigger a warning recommending re-encryption. A wrong passphrase or a tampered file produces an explicit error (AEAD authentication failure).
- **Key pair generation**: `-g` (use `-x448` to switch to X448) — the **public key is printed to stdout** (easy to redirect / pipe into `-r`), the **public key is also written to `-o <dir>/rage_public.txt`**, and the **private key is written to `-o <dir>/rage_private.txt`** (FEPK1-encrypted; overwrite protection applies to the same private key with the same name); all informational messages go to stderr so that stdout contains exactly one clean public-key line.
- **Encryption**: pass the recipient public key with `-r <pub|file>` — either an `age1...` / `X448-...` string or a public key file (one per line, with blank lines / `#` comments / a `publickey:` prefix allowed); output is `<name>.ptd`.
- **Decryption**: a private key file is **required**: `-k <private-key-file>` (contents are `AGE-SECRET-KEY-...` / `X448SEC-...`, with leading/trailing whitespace and newlines stripped automatically). Identity private keys are no longer passed via stdin and **never via environment variables**.

### Key Derivation (`-G`) and Public Key Export (`-Y`)

Both actions are purely local computations (Argon2id + X25519 + Bech32) and do not depend on whether asymmetric encryption is enabled.

- **`-G` passphrase derivation**: `Argon2id(passphrase, salt) → 32 bytes → X25519 clamping → key pair`.
  The output matches `-g` (public key to stdout, private key to `<dir>/rage_private.txt`), with an additional **`<dir>/rage_derive_salt.txt`** (the hex encoding of a 16-byte random salt).
  **The same passphrase + the same salt always yield the same key pair**, so remembering the passphrase can replace storing the private key file; however, **the salt must be saved as well**, otherwise derivation cannot be repeated.
  Pass the saved salt via `--salt <hex|file>` to reproduce it; the passphrase may come from `--key-stdin` (recommended; the GUI uses this channel), `-k <file>`, `ENCRYPTOR_KEY`, or interactive input (≥6 characters).
  If a key file with the same name already exists, overwrite is refused unless `-y` is given.
- **`-Y` public key export**: reads the `AGE-SECRET-KEY-...` from `-k <private-key-file>`, derives the `age1...` public key and prints it to stdout. Used when the private key is still available but the public key has been lost.
- **Bech32 implementation note**: an age identity private key string is produced by `bech32_encode(HRP="AGE-SECRET-KEY-")` and then uppercased in full, but its **checksum is computed by expanding the lowercase HRP**. If the uppercase HRP is used for expansion, age rejects the string (`invalid Bech32 encoding`).

### Key Library (`-L` / `-K`)

A unified management layer for local age identities and recipient public keys, stored in the `keys/` subdirectory of the **user configuration directory** (on Windows, `%APPDATA%\FileEncryptor\keys`; on Linux, `~/.config/fileencryptor/keys`). The directory contains an index `library.yaml` (metadata only: name / type / alias / notes / creation time / cached public key) and one `<name>.key` material file per key. The GUI and CLI share the same layout, so keys imported from either side are immediately visible to the other.

- **`-L add <keyfile> --as <name> [--alias ...] [--notes ...]`**: copies the material into the library and auto-detects its type from the contents (`AGE-SECRET-KEY-...` prefix means an identity, `age1...` means a recipient). When importing an identity, the corresponding public key is derived immediately and cached in the index, so later encryption no longer needs to touch the private key. Duplicate names are refused; after the material file is written, its permissions are tightened to owner-read-only.
- **`-L list` / `-L show <name>`**: view library contents and entry details; key material is never printed and must be exported with `-L export`.
- **`-L pub <name|file>`**: derives a public key from an identity private key and prints it; when the argument is a library name, the result is also cached in the index (`-K` encryption relies on this cache).
- **`-L export <name> [directory]`**: copies a material file out of the library; overwrite is refused if a file with the same name already exists at the destination.
- **`-L remove <name>`**: deletes the index entry and the material file.
- **`-K <name>[,...]` for encryption**: resolves library entries to recipients by name (identity entries use the cached public key, recipient entries read the material file); can be combined with `-r`, with duplicate public keys automatically deduplicated.
- **`-K <name>` for decryption**: equivalent to `-k <private-key-file-in-library>`, so scripted calls no longer need to spell out long paths.

### OpenSSL Dependency

X25519 / X448, ML-KEM-768, ML-DSA-65, and SM4-GCM are provided by statically linked OpenSSL (`Third Party/openssl/`). If OpenSSL is not found at build time, the build does not fail; `FE_WITH_OPENSSL` is left undefined, asymmetric and SM4-related calls return explicit errors, and `--features` reports `sm4=0` (when PQC is not explicitly tiered in `-features`, it is determined by OpenSSL availability; see [Post-Quantum Cryptography (PQC)](#post-quantum-cryptography-pqc)).

---

## Post-Quantum Cryptography (PQC)

OpenSSL 4.x ships with ML-KEM / ML-DSA, which is **enabled by default** (equivalent to explicitly writing `--pqc`); `--no-pqc` falls back to classic algorithms.
`--features` outputs `pqc=1` to indicate that the current build supports PQC; when `pqc=0`, `MLKEM1-` strings are rejected as invalid public keys.

- **Recipient keys (X25519 ‖ ML-KEM-768)**: `RECIP_ALGO_MLKEM` (on-disk algorithm number 3). The public key is 1216 bytes and the private key 2432 bytes (= the 32-byte X25519 prefix ‖ the ML-KEM segment), with string prefixes `MLKEM1-` / `MLKEM1SEC-` + base64. During encapsulation, the ML-KEM side produces a shared secret and the X25519 side performs ECDH with an ephemeral key pair; the two 32-byte shared secrets are combined via HMAC-SHA256 to derive a KEK, which then wraps the DEK with XChaCha20-Poly1305 using a zero nonce; the decryption side unwraps in reverse, and the on-disk format only gains one extra ML-KEM encapsulation ciphertext segment.
- **Watermark signatures (ML-DSA-65)**: `--wm-keygen <priv.pem>` generates a key pair in one step (public key to stdout), `--wm-sign` reads an ML-DSA-65 private key PEM by default, and an RSA private key can still be supplied with `--no-pqc`. The signature is about 3300 bytes long, the record length field is written according to the actual signature length, and the verifier automatically selects the algorithm based on the public key type.
- **Compatibility**: `age1...` / `AGE-SECRET-KEY-...` (X25519) and `X448-` / `X448SEC-` (X448) work as-is; a single container can still mix multiple recipient types, and classic artifacts can either be re-encrypted with `--no-pqc` or decrypted as usual.

```bash
# Default: hybrid (quantum-resistant) key pair
FileEncryptorCLI -g -o ./keys > pubkey.txt          # MLKEM1-... (public key 1216B)
FileEncryptorCLI -Y -k ./keys/rage_private.txt      # Derive the public key from the hybrid private key

# Classic: X25519 (with --no-pqc, the public key output by -g is age1...)
FileEncryptorCLI -g --no-pqc -o ./keys > pubkey.txt
```

---

## File Footer Watermark (--watermark)

During encryption, a watermark record can be appended to the **end** of the ciphertext for post-leak traceability. It is **disabled by default** (enabled only with `--watermark`; `--no-watermark` disables it explicitly).

- **Written at the end rather than the head**: the 256-byte fixed header is unchanged and the `header_hmac` coverage remains the same; `peek_name_footer_len` includes the length field in the total footer length, so decryption, `-H` inspection, and `-V` verification of watermarked files behave identically to files without a watermark. **The watermark is not part of payload authentication**, so removing the watermark area does not affect decryption (tamper resistance comes from the signature, not the integrity check).
- **Machine fingerprint**: the `NIC MAC` and `motherboard serial number` are concatenated and the first 16 bytes of their Blake2b hash are taken (32 hex digits). On Windows the motherboard string comes from WMI `Win32_BaseBoard.SerialNumber`, falling back to the SMBIOS registry key on failure; on Linux it is read from `/sys/class/dmi/id/*`. If either source is missing, only that item is dropped (flags record whether the MAC / motherboard was found) and the fingerprint is still generated. The fingerprint contains no plaintext host identifier that could be recovered.
- **Signing (`--wm-sign <ML-DSA-65 private key.pem>`)**: ML-DSA-65 by default; adding `--no-pqc` switches back to RSA-3072 (PKCS#1 v1.5 + SHA-256). The signed object is the SHA-256 digest of the 48-byte watermark record (including the signature length field, so changing a single byte of the fingerprint / timestamp / signature length causes verification to fail). **The private key is supplied explicitly by the caller** (the key pair can be reused long-term and hosted in an HSM / KMS; automatic first-time generation to disk is outside this tool's scope). **If no private key is given, only an unsigned record is written and encryption does not fail**.
- **Viewing and verification**: `--watermark-extract <file>` reads only the footer and requires no passphrase; adding `--wm-verify <public key.pem>` performs signature verification (exit code 0 on success, 1 on verification failure or no watermark). Without a public key, only the contents are displayed (`signature: not checked`). The verifier selects the algorithm based on the actual public key type; verifying a file signed with `--no-pqc` using an ML-DSA public key also works.

```bash
# Generate a signing key pair (once)
FileEncryptorCLI --wm-keygen wm_priv.pem > wm_pub.pem        # ML-DSA-65
FileEncryptorCLI --wm-keygen wm_rsa.pem --no-pqc > wm_rsa_pub.pem

# Encrypt with a signed watermark
FileEncryptorCLI -e secret.txt -o . --watermark --wm-sign wm_priv.pem

# Post-hoc traceability: verify the signature and view the machine fingerprint
FileEncryptorCLI --watermark-extract secret.txt.ptd --wm-verify wm_pub.pem
```

Footer layout (from back to front): `[FENX magic + name_len][encrypted name envelope][watermark length 4B][watermark record + signature]`;
the watermark length sits 4 bytes before the start of the encrypted name envelope, so the parser can locate the entire segment using only the last 8 bytes, without recomputing the ciphertext length.

---

## Collaboration with the GUI Projects

The GUI projects are located in sibling directories of this repository at `../GUI-Qt/` and `../GUI-WinUI/`, and build into `FileEncryptorGUI(.exe)`. To let the GUI call this CLI properly:

- **During development**: copy the `FileEncryptorCLI.exe` built by this project into the GUI project's build output directory (or set the `FILEENCRYPTOR_EXE` environment variable to the absolute path of the CLI exe).
- **Packaging and release**: place `FileEncryptorGUI(.exe)` and `FileEncryptorCLI(.exe)` in the same directory; on startup, the GUI automatically searches the same directory, then the environment, then PATH, in that order.

See `../GUI-Qt/README.md` and `../GUI-WinUI/README.md` for details.
