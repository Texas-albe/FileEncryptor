# ChangeLog - FileEncryptor GUI (Qt6 / Linux)

本文件记录 **FileEncryptor GUI (Qt6 / Linux)** 子项目的所有重要变更（图形界面 `FileEncryptorGUI(.exe)`）。
  
命令行子项目的变更记录请见 `../CLI/CHANGELOG.md`，Windows WinUI3 版本见 `../GUI-WinUI/CHANGELOG.md`，
  
自动更新器见 `../Updater/CHANGELOG.md`。

格式参考 [Keep a Changelog](https://keepachangelog.com/)，版本号遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

> **GUI 与 CLI 拆分子项目的边界（自 CLI 2.1.0 / GUI 1.0.0 起）**：
>
> - GUI 仅描述本项目自身的实现变更（界面、主题、图标、构建、依赖查找等）。
> - 加密核心 / 算法 / 磁盘格式 v4 / 续传 / YAML 配置 等行为变更请见 `../CLI/CHANGELOG.md`（CLI 是行为实现的承担者）。

## [GUI-Qt 3.3.0] - 2026-11-21
### Added
- 成就 Toast：恢复成就图标，文字精简为「成就已达成!」+ 成就标题两行。
- 新手教程：五页文案改为口语短句，中英俄三语同步。
- Minecraft 风格成就系统：`pack.json` + 每成就单文件定义，解锁 Toast（右上滑入/回弹/停留/右滑出），工具菜单「成就...」列表面板。
- 新手教程（v1）：首次启动弹出五页向导，覆盖加解密、口令密钥、加密库与安全习惯；「工具 → 新手教程...」可随时重看。
- 真实操作触发：加解密成功、挂载、解密失败、后量子加密成功、快照备份、分享密文；成就状态本地持久化。
- 音乐播放器：「工具 → 音乐播放器...」，`Musics/` 随包曲目，支持单曲循环/列表循环/随机与进度拖动；解锁「初次播放」「听完一整曲」成就。
- 密码过短在密码框下方实时提示：加密类任务输入短密码时显示策略原因并禁用确定按钮；解密/解包等输入既有密码的场景不再误拦。
- 多开防护：已有实例在跑时，再次启动把它拉到前台并退出新进程（QLocalServer 单实例）。

### Changed
- 注释里被切碎的句子补齐（面板半透、分卷单位、打包开关可见性、盘符记忆等一批）。WinUI / Android / FE-Mounter 那边一样。
- 新手教程的文案重写：说明改成平实话，删掉解释腔，中英俄三语同步更新。WinUI 和 Android 端一样。
- 注释收拾了一遍：残留的需求编号（`P1-2` / `P2-3`）删了，改成说清楚这行在干什么。WinUI 和 FE-Mounter 那边一样。
- src/ 拆了子目录：core（主窗口、主题、字体）、services（成就、命令拼装、任务历史等）、dialogs（各类对话框）、panels（批量进度面板）；跟 WinUI / Android 的分层对齐，源码没动。
- 子目录名改成完整单词加首字母大写：core → Core、services → Services、dialogs → Dialogs、panels → Panels，跟 WinUI 和 Android 端的命名对得上。
- 背景音乐改从 `shared/musics/` 取。原来 Qt 端自己存了一份 `Musics/`，跟 Android 端那份内容一模一样，白占一份空间；而且三端只有 Android 那份进了版本库，Qt 和 WinUI 这两份是构建必需却没入库，换台机器拉代码就编不出来。现在一份就够，构建时拷到输出目录。
- 成就触发事件名不再散着写字面量，统一到 `src/Services/AchievementEvents.h`；启动时补发 `fileencryptor:tick`，根成就「加密世界的入口」此前永远解锁不了。
- 主题色从蓝 `#2F7DBF` 换成品牌紫蓝 `#4A72C8`，三端统一；中性色阶换成暖灰，跟自定义背景图更协调。
- 按钮上的字在深色主题下看不清：强调色在深色下是浅的，文字却还是白的，对比度只有 3.05:1。现在深色下文字跟着变深（5.78:1），浅色下悬停也不再往浅了走（原来一悬停就掉到 3.05:1）。占位文字、提示条底色、滚动条手柄的对比度一并调到位。
- 页签选中态自己画了，不再用 Qt 默认的系统强调色 —— 深色底下默认蓝会跟面板撞色。菜单、提示条、状态栏、对话框按钮盒也一并补齐。
- Linux 编译不过了：音乐播放器整份建在 Windows 的 MCI 上，头文件无条件 include 了 `windows.h`。现在 MCI 那层加了平台守卫，非 Windows 下留个空实现（曲还能列，放不了声），Linux 重新能出 deb/rpm 包。
- Linux 上音乐播放器现在真能出声了。出声那一层抽成 `AudioBackend` 接口，Windows 走 MCI，Linux/macOS 走 `QMediaPlayer`；播放器本体只管曲目表、播放模式和成就触发，两边行为对得上。格式白名单收窄成只放行 MP3 —— 随包的就是 MP3，其他格式后端不一定解得了，列出来却放不了更膈应。
- Linux 改链系统的动态 Qt6，不再链静态那套。静态的只有 qtbase，拿不到 `QtMultimedia`，而播放器要的正是它；静态 QtCore 跟动态 `libQt6Multimedia` 混链会符号冲突（Qt 官方不支持）。GUI 产物因此从 38.7 MB 降到 10.2 MB，代价是运行时依赖系统 Qt6 —— deb/rpm 里按实际链接的库逐个声明了（`libqt6core6t64 | libqt6core6`、`libqt6gui6`、`libqt6widgets6`、`libqt6network6`、`libqt6concurrent6`、`libqt6multimedia6`）。MP3 解码靠 QtMultimedia 自带的 ffmpeg 后端插件，那个插件就在 `libqt6multimedia6` 包里，不用额外装 gstreamer。
- 「听完一整曲」的判定不再靠「播放位置接近末尾」去猜 —— 用户暂停在末尾附近会被误判成播完，白白触发一次成就。改成问后端「播完了没」：`QMediaPlayer` 用 `EndOfMedia` 状态，MCI 用 `status` 问出来的 mode 标志。
- 成就图标不再拉伸 16x16 的源图，改用预先生成的 32x32 整数倍放大件，像素颗粒保持原样。

- 临时文件擦除只留一份实现。
  `CliArgBuilder.cpp` 与 `MainWindow.cpp` 各有一份逐字节相同的擦除函数，现抽到 `TempFileShred.h` 共用。

### Fixed
- 音乐播放器拖进度条时时间显示小了一千倍：slider 给的是秒，`fmt()` 吃的是毫秒，原来直接把 value 传进去。现在乘 1000 再格式化。
- PQC 勾选框切到解密/密钥生成时被清零，切回加密就关着。只隐藏不清零，默认一直开着。
- 加 runtime.log：只记短标签和数字，路径口令一个不写，1MB 滚动。Windows 下跟 WinUI 同一个目录（%LOCALAPPDATA%/FileEncryptor/GUI/），Linux 走 QStandardPaths。启动、语言、任务、挂载、成就都记一笔。

- 安装器工程改名：与 WinUI 侧的安装器在同一个解决方案里同名（都叫 `FileEncryptorGUI.Installer.wixproj`），VS 里「生成解决方案」会报「无法修改源自导入文件 `WixToolset.Util.wixext.targets` 的计算对象」——VS 按项目名而非路径识别项目，同名工程进同一节点，WiX 扩展的 targets 被导入两次，去重时撞上「item 来自导入文件、不能改」的硬限制。改成 `FileEncryptorGUI.Qt.Installer.wixproj`（WinUI 侧同步改为 `FileEncryptorGUI.WinUI.Installer.wixproj`），MSI 产物名不变。
- 安装器工程名改回 `FileEncryptorGUI.Installer.wixproj`：上一条根因认错了。真正惹事的是 VS 里装的 WiX v3 扩展按 `.wixproj` 后缀接管工程，跟本项目用的 WiX v4 SDK 打架；同名只是让它撞得更狠。禁用 v3 扩展后同名也不再报错，解决方案与 MSI 已重新构建验证通过。
- MSI 补收成就资源（`pack.json` 与 `achievements/` 目录）与 `Musics/` 目录：安装版此前缺这些文件，成就面板为空、音乐无法播放。

## [GUI-Qt 3.2.0] - 2026-11-15

### Security
- 任务历史里的文件路径改为加密存储（Windows 用系统账户凭据，Linux 用系统密钥环，不可用时自动降级）；磁盘上不再有明文路径，旧记录兼容。
- 「工具 → 校验审计日志...」：选择审计日志与密钥即可校验日志是否被改动。

### Added
- 加密盘菜单新增：快照备份 / 校验快照 / 从快照恢复 / 分享盘内单个文件。
- 工具菜单新增云端（WebDAV）只读浏览与下载；密码不落盘。
- 批量加密/解密支持「排除模式」与「跳过隐藏文件」。

### Changed
- 口令最低要求提高到 12 位且含 3 类字符（与 CLI 对齐）。

### Fixed
- 普通加密不再要求输两次密码（仅新建加密盘设密码时才二次确认）。
- 开始菜单「卸载」改调 Windows Installer 标准界面，安装包不再附带独立卸载器。
## [GUI-Qt 3.0.1] - 2026-10-06

### Added
- **「工具 → 加密盘」新增「卸载磁盘」与「格式化加密盘」**（与 WinUI 前端同源，现共十项入口）：卸载走挂载组件的 `ipc-call eject`，由持有挂载点的后台进程退出后释放挂载点；格式化调用 CLI `--vault-format` 清空盘内全部文件，执行前有不可撤销确认并要求输入盘密码，盘身份与密码保留。

### Fixed
- **挂载后看不到新入盘的文件**：挂载进程持有的索引不再与磁盘同步，现在会随 `.feindex` 变化自动重载，往盘里加密文件后无需重新挂载即可看到。
- **进度面板刷出多余新行**：帧渲染留出 1 列余量避免终端自动换行导致光标错位，入盘过程中的告警改为帧结束后统一输出。

### Changed
- 配合 CLI 3.0.1：勾选「入加密盘」加密时，进度面板按并行核心数显示多条进度（帧式输出每线程一行）。
- 版本号随 CLI 同步升至 3.0.1。

## [GUI-Qt 3.0.0] - 2026-10-05

配套 CLI 期望版本 3.0.0。

### Added

- **加密盘图形操作入口**：加密面板新增「入加密盘」勾选与库目录选择（仅当配套 CLI 支持加密盘时显示）；「工具 → 加密盘」提供新建加密盘 / 查看盘内文件 / 修改加密盘密码 / 生成恢复码 / 用恢复码找回密码 / 挂载为磁盘 / 暂时锁定 / 重新解锁共八项入口，菜单项名称采用通俗易懂的措辞；内部维护类动作（重建索引 / 库内重加密 / 删除恢复密钥）不暴露给用户。底层加密盘能力（随机块读、索引、挂载、恢复密钥、可写挂载）由配套 CLI 3.0.0 的 M0–M6 承担，详见 `../CLI/CHANGELOG.md`。
- **挂载为磁盘**：将加密盘挂载为盘符（Linux 下挂载为目录），由后台进程持有；无操作满 1 分钟自动锁定，挂载对话框中已注明此行为。盘符（或目录）默认 `Z:`，并记忆上次所用位置——下次打开对话框即预填，不修改则沿用，修改后生效；加密盘目录也默认落在上次使用的位置。
- **安装包自带 WinFSP 运行时**：`winfsp-x64.dll` 与 `launcher-x64.exe` 随挂载组件一同安装。FE-Mounter 静态依赖该 DLL，缺失时进程将无法启动，表现为「挂载盘不可用」且无任何报错；现于挂载前先做自检，缺失时直接说明原因并提示重新安装。

### Changed

- **检查更新同时显示 GUI 与 CLI 版本号**：「发现新版本」与「已是最新」两种提示都带上当前 GUI 与配套 CLI 的版本号，避免只看 GUI 号对不上实际 CLI。英文 / 俄文界面同步。
- 版本号 2.1.3 → 3.0.0。
- **「入加密盘」可以直接指定已有加密盘**：目标里选一个现成的加密盘目录即可往里加文件；选到空目录会自动将其初始化为新加密盘，目录非空且尚非加密盘时先询问确认，避免将普通文件夹误转为加密盘。
- **任务历史记录「入加密盘」与「打包为一个文件」**：存任务时一并记下这两个选项，从历史恢复任务时自动回填。

### Fixed

- **加密盘锁定后盘符仍能打开**：锁定状态下访问挂载盘（`Z:`）原本返回「设备未就绪」，易被误判为可重试错误而误以为仍可访问。现锁定状态一律返回「拒绝访问」：盘符仍在、可见，但双击无法打开、文件无法读取，真正实现「锁定即拒访」。
- **「入加密盘」选项进加密模式即时可见**：此前要切到别的模式再切回来，「入加密盘」才出现（能力探测与界面默认动作落定时序不一致）。现在加密盘能力探测完成后会重算一次显隐，一进加密模式就能看到该选项。
- **「入加密盘」不再接受盘符**：盘符（`Z:`）只是加密盘的挂载视图，不是数据实际存放的位置，填盘符的输入分支已移除。现仅接受磁盘上的真实存储目录（如 `E:\Disks`）；填写盘符时会明确说明原因与应填内容，而非抛出含义模糊的命令行报错。底层 CLI 同样拒绝盘符根目录，避免将盘符误作普通目录而导致重复加密、污染索引。
- **1 分钟空闲自动锁真的会触发**：此前超时判定按「距上次读写」算，而系统会持续轮询盘里的目录与属性，每次都把计时重置回来，空闲锁永远等不到；同时判定是「有操作才检查」，用户完全不动就永远不检查。现在只有真正的读写 / 新建 / 删除 / 改大小才算「使用」，单纯浏览目录不重置计时；挂载进程另有后台定时器主动上锁，不依赖用户操作。机制说明详见 `../CLI/CHANGELOG.md` 同版本条目。
- **挂载目录 / 盘符被记住**：上次挂载用的加密盘目录与盘符会落盘保存，下次打开挂载对话框已经填好，不用重新翻目录。
- **PQC（后量子）默认勾选确认**：加密模式下 PQC 选项默认勾选；当配套 CLI 支持 `pqc=1` 时保持默认启用，本次一并复核确认。

## [GUI-Qt 2.1.3] - 2026-10-04

配套 CLI 期望版本 2.9.0。本版本的批量任务更快，也更省内存。

### Added

- **新增「包装密钥 / 解开密钥」两个动作**：动作区多了一组单选，跟「生成密钥对」并列，不另起窗口 —— 沿用现有的文件选择区、输出密码和密码框，填入一份 32 字节的密钥文件，选好算法（KWP / AES-KW / 收件人公钥）即可。包装的是密钥而不是文件内容，所以加密模式、压缩、水印、分卷这些加密专属选项会一并收起。配套命令行程序没启用该能力时，这两个单选自动置灰。
- **新增 AES-256-GCM 算法选项**：加密模式与「文件算法」下拉里都能选了。依赖 CPU 的 AES-NI 指令，启动时跟着命令行程序的能力探测自动置灰，不可用时给出明确提示而不是让任务失败。

### Fixed

- **「分卷输出」和「打包为单个容器」两个勾选框外观统一了**：它们和同一排的其它选项用的是系统默认样式，边框、圆角、内边距都跟旁边不一致，看着像另一个控件。现在与「覆盖已存在文件」等同款，分卷大小的单位下拉也一并对齐。
- **密钥包装区块的两个输入框不再长得像外来控件**：密钥文件与输出路径用的还是系统默认样式，边框、圆角、底色都跟同一排的其它输入框不一致。现在与「输出密码」「密钥文件」等同款；水印私钥输入框也一并对齐，之前它同样是漏的。
- **「压缩数据」不再在命令行程序探测偶发失败时永久置灰**：压缩开关原先只在探测成功时才放开，一旦探测进程没能成功完成（被杀软拦截或启动超时），开关就一直点不动。压缩是命令行程序的核心能力、各版本都支持，现在改成「明确声明不支持才禁用」，并补了启动失败兜底，探测偶发失败也不再影响使用。
- **「入加密盘」填挂载盘符能正确落到存储目录**：界面原本把盘符（如 `Z:`）原样传给命令行，新版本命令行已拒绝盘符、会直接报错。现在界面记住每次挂载的「盘符 → 存储目录」映射，填盘符时自动解析回真正的加密盘目录再下发。目录输入框提示改为「加密盘存储目录（如 E:\Disks）；也可填本程序挂载过的盘符（如 Z:）」。
- **挂载后能看到文件、也能直接打开/执行**：依赖共享挂载组件（FE-Mounter）的修复，详见 `../CLI/CHANGELOG.md` 同版本 Fixed 条目。

### Changed

- **配套命令行程序升级到 2.9.0**。
- **批量加解密更快、更省内存**：图形界面的批量任务走的是同一套命令行内核。这版把「密码派生」和「数据加解密」分成两个阶段来调度，不再让十几个线程挤在一起抢派生名额，同时给派生阶段封了并发上限。实测 8 个 64MB 文件的批量加密从 3.4 秒降到 2.5 秒，峰值内存从约 1.5 GB 降到约 523 MB。
- **随附的更新器收紧了传输安全**：内置的自动更新器（Updater）只走 HTTPS（不再接受明文 `http`，杜绝降级绕过），下载跟随 GitHub 的 302 时每一跳都重新核对白名单，Windows 上证书吊销列表因网络环境不可达而握手失败时自动放宽重试一次（证书链与域名校验照旧），并且调用方没给 SHA256 摘要时一律拒绝安装。完整条目见 `../Updater/CHANGELOG.md`。
- **打包开关先探测再下发**：内置 CLI 探测（`--features`）新增 `pack` 项。配套 CLI 不支持 `--pack`（2.8.0 之前）时，界面直接隐藏「打包为单个文件」勾选框并清掉已勾状态，不再把旧 CLI 不认识的 `-p` 发过去导致整个任务被拒。
- **英俄文下选项不再一律竖排**：动作区与选项行此前只看语言判定方向，英文、俄文即便窗口拉得够宽也逐行显示。现在实测整行需要的宽度，放得下就横排；首屏、拉宽窗口、切语言都按真实宽度重新判定（不再一上来就强制竖排）。

## [GUI-Qt 2.1.2] - 2026-10-03

配套 CLI 2.8.0。本版本在每次探测命令行程序时顺手清掉安装目录里版本过低的旧版程序，不至于越攒越多占地方。

### Added

- **分卷大小输入框不再看不清输入的数字**：数字框右侧的增减按钮会压在输入区上，打进去的字符被挡住看不见；同时原先固定挂着「MB」后缀，选 GB / TB 时显示的却还是 MB。现在按钮挪到输入区外侧、加宽输入框，单位只由下拉决定。
- **分卷输出**：选项行新增「分卷输出」，勾上后填分卷大小、单位（MB / GB / TB 任选），密文会切成 `.001`、`.002` 这样的多卷，方便塞进 FAT32、邮件附件或分段上传；解密时随便挑一卷都行，命令行会自己把同组的卷找齐合并。默认不勾，行为和以前一样。
- **自动清理旧版命令行程序**：命令行程序的文件名里带版本号，每装一次新版目录里就多一份，都留着白占地方。现在每次探测到命令行程序时会把目录里版本号低于目标版本的那几份删掉，同版本与更新的版本一律不动，你手动换过的版本也不会被误删。
- **打包为单个容器**：选项行新增「打包为单个容器」，把一整个目录树或一批文件收进单个 `.ptd`，解密时自动展开回原来的目录结构。源文件不动。
- **命令行问「是否继续」时弹窗询问**：命令行遇到「是否覆盖已存在文件」这类询问，以往界面这边没人应答，任务会直接以退出码 1 秒退。现在界面读出命令行具体在问什么，弹窗把选项摆出来，你答完它接着跑。
- **删源目录前先问一句**：输入里有目录、又选了删除 / 安全擦除 / 移入回收站时，运行前会列出待删目录请你确认（超过 5 个折叠成「另有 N 个」）；取消就什么都不做。选「保留源文件」时不会有任何打扰。

### Fixed

- **命令行要答案时不再自己判成拒绝**：密码是通过标准输入喂进去的，写完就把输入通道关了；命令行随后想问你一句是否继续，读到的却是「没有输入」，于是当成你答了「否」并退出。界面与命令行之间现在改走一条独立的应答通道，问答不再受密码通道影响。

### Changed

- **「删源目录」的提示改得和实际动作一致**：实际删的是目录里的文件、目录本身留着（默认输出到源目录时密文就落在目录里，目录也不会空），提示却写成「源目录将被删除」，容易让人以为整棵目录树连根拔起。现在如实说明「源目录中的文件将被……（目录本身保留）」。

## [GUI-Qt 2.1.1] - 2026-10-02

配套 CLI 2.7.1。本版本新增预览解密，主题切换收进「视图」菜单并跟随系统，补齐英文与俄文界面的漏翻文案，修正长文本横排溢出，并收紧中文弱密码判定。

### Added

- **预览解密**：文件列表旁新增「预览...」，选好密文后弹出密码，在新窗口里看到内容前若干字节，不必真的解密出文件；支持「下一个文件」连续查看，字节数可调。
- **主题切换收进「视图」菜单**：原先挤在标题栏右上角的主题下拉与「视图设置」按钮都移进「视图」菜单，主题新增「跟随系统」一档（系统主题变化时自动跟随），与 WinUI 版一致。
- **国庆配色中性化**：各层底色不再铺红系，红只落在强调处，靠明度差与描边分层，红底上的白字更清楚。

### Fixed

- **英文与俄文界面补齐**：任务历史里的动作名（加密 / 解密 / 批量加密 / 批量解密 / 生成密钥对 / 密码派生 / 导出公钥）在两种外语下不再显示中文；后量子 PQC、使用 X448 曲线、签名水印、压缩级别等新加文案补上英文译文。
- **长文本不再横着顶出窗口**：英文 / 俄文模式下动作、密钥管理、选项三行自动改成上下排列并换行显示。
- **「已找到 CLI 程序」换行写法修正**：提示里的换行转义写成了 `/n`，实际会连成一行。
- **中文弱密码不再被放行**：此前只要含非 ASCII 字符就直接判为合格，重复同一汉字的密码也能通过；现在非 ASCII 只算一类字符，全同字符密码一律拒绝。
- **密码强度提示补上英 / 俄译文**：强度等级、字符种类与密码过弱的提示此前没有译入翻译文件，英文界面下显示的是中文。
- **任务完成只弹一次窗**：此前汇总对话框关掉后还会再弹一次消息框。
- **临时文件任务结束即清理**：收件人公钥临时文件与统计 JSON 此前要等到关闭窗口或下次调用才删除。
- **Linux 下自动下载的 CLI 可直接运行**：此前安装时未设执行位，下载完的 CLI 跑不起来（Windows 不受影响）。
- **构建要求的 Qt 版本修正为 6.3**：代码用了 6.3 才有的编码接口，此前声明 6.2，在 6.2 环境会编译失败。

## [GUI-Qt 2.1.0] - 2026-10-02

配套 CLI 2.7.0。本版本把后量子密码、签名水印、SM4-GCM 与 X448 曲线接进界面，新增一键下载 CLI 入口，并修掉了一批选项显示与命令拼装的问题。加密模式、参数顺序与提示文本与 Windows 版保持一致。

### Added

- **后量子开关**：「选项」行新增「后量子 PQC」勾选框，默认开启——非对称收件人改用「X25519 + ML-KEM-768」混合密钥，水印签名改用 ML-DSA-65；取消勾选则回到经典 X25519 / X448 + RSA 路径。当前 CLI 不支持时开关自动置灰。
- **签名水印**：新增「签名水印」勾选框，勾选后出现签名密钥行，可粘贴密钥内容或用「浏览…」读取密钥文件。不填密钥也能加密，只是写入未签名水印记录。
- **水印密钥不在界面上出现**：签名密钥在密码框中输入、不回显明文；命令预览里的密钥参数一律显示为 `<private-key>`；历史记录只存占位符，从历史恢复任务时需重新输入。
- **文件算法下拉**：选中「X25519 非对称」时，模式框右侧出现「文件算法：」下拉（XChaCha20-Poly1305 / AEGIS-256 / SM4-GCM），指定文件本身的加密强度，非对称部分只负责保护会话密钥。
- **SM4-GCM 算法**：加密模式下拉新增「SM4-GCM」。当前 CLI 不支持时该项禁用并回落到 XChaCha20，运行前给出提示。
- **使用 X448 曲线**：新增同名勾选框，勾选后非对称封装与「生成密钥对」改用 X448 曲线；解密时按容器内的收件人条目自动匹配，无需设置。
- **收件人支持 ML-KEM 与 X448 公钥**：收件人框按逗号分隔多个公钥，除 `age1...` 外也识别 `MLKEM1-` 与 `X448-` 开头的串。
- **任务历史记录新增字段**：历史开始保存后量子、水印、水印密钥与文件算法，老记录按默认值读取，从历史恢复任务时一并还原。
- **一键下载 CLI**：「工具 → 下载 CLI...」按当前版本拉取配套 CLI，下载后校验 SHA256 并自动替换，完成后重新探测。
- **Windows 版提供 MSI 安装包**：`GUI-Qt/installer/`（WiX v4 工程）产出 `FileEncryptorGUI-<版本>-Qt-Windows.msi`，主程序与更新器一并装进 `Program Files\FileEncryptor (Qt)`，带开始菜单与桌面快捷方式，升级时自动替换旧版本。Qt 版与 WinUI 版各装各的目录，两个版本可以同时装在机器上互不覆盖；版本号与程序版本同源，改 wixproj 一处即可。MSI 工程已挂进 VS 解决方案（`/GUI-Qt/` 下），右键「生成」即出安装包，无需先手动编一遍 Qt；命令行可用 `dotnet build` 直接构建 `GUI-Qt/installer/FileEncryptorGUI.Installer.wixproj`。

### Changed

- **选项区重排**：后量子、签名水印、使用 X448 三个勾选项与「强制覆盖」「生成校验单」等同排，不再各占一行。
- **加密模式统一写作「X25519 非对称」**：曲线由「使用 X448」勾选框决定。
- **窗口默认 16:9**：主窗口默认尺寸 1351×759（以宽度为准按 16:9 推算高度）。
- **参数下发顺序固定**：动作 → 输出目录 → 源文件处置 → 加密模式 → 压缩 → 后量子 → 水印 → 校验单 → 收件人 → 输入路径；开关类参数统一排在 `--` 之前，不会被当成文件名。
- **命令预览格式**：选项不加引号，取值一律加引号（含纯数字）。
- **提示文本精简为一句**：压缩、压缩级别、源文件处置、校验单、密钥轮换等项的悬停提示都压成一句，说清这个开关管什么。
- **非对称分组排版**：导出公钥时标题、私钥行与说明同处一组，两块之间不再空一大段。
- **下载只允许 GitHub 官方四个域名**。
- **配套 CLI 版本追踪到 2.7.0**。

### Fixed

- **解密不再要求先选加密模式**：解密与批量解密改为填「私钥文件」即可解密 `.ptd`；进入解密时若模式框停在「非对称」会自动切回 XChaCha20，免得下一次对称解密不弹密码框。没填私钥会在运行前直接提示。
- **「加密模式」「压缩」不再留下只带标签的空行**：选「生成密钥对 / 密码派生 / 导出公钥」或进入解密时，整行随标签一并收起。
- **解密与密钥管理下隐藏用不到的选项**：源文件处置、压缩、生成校验单、签名水印只在加密时出现，此前显示却点不动。
- **压缩对非对称同样生效**：CLI 本就支持非对称压缩，此前界面把非对称排除在外；当前 CLI 不支持压缩时勾选框禁用。
- **非对称分组标题不再压到内容**：组高与其余字段行一致，宽度照旧铺满整行。
- **「CLI 未找到」对话框版式**：叉号图标与两行说明同一行，去掉「详细信息」与「检测结果：」小标题，预置文件名、程序目录与环境变量说明平铺为正文。
- **「密钥轮换」与「浏览…」按钮样式**统一到其余按钮。
- **检查更新不再一直转圈**：检查请求 60 秒、下载 5 分钟未返回结果就中止更新器进程并提示；更新器进程本身起不来（文件缺失或被拦截）时立刻弹提示，不再只等它结束的信号。
- **检查失败能看出原因**：网络不通、DNS 解析失败、连接超时、TLS 证书、GitHub 限流、找不到对应 release、下载域名未放行等情况各有对应说明，并附更新器返回的原始信息；更新器没输出任何结果时也给出明确提示。
- **下载按文件大小校验**：从更新结果里取到的文件大小会一并传给更新器，落盘后比对，避免缺失 SHA256 时把错误页或截断文件当成安装包。
- **英文界面下的换行笔误**：「已找到 CLI 程序」的译文把换行写成了字面量 `/n`，现改为正常换行。
- **英文 / 俄文下文字不再被裁掉**：「动作」「密钥管理」「选项」三行控件在英文与俄文下比中文长得多，横排会超出列宽；非中文界面改为逐行排列，文字完整可见，中文保持一行排开。

## [GUI-Qt 2.0.3] - 2026-09-30

配套 CLI 2.4.5。本版本集成自动更新器与多语言框架，新增节日窗口限定配色，并按桌面惯例重排菜单栏。

### Added

- **自动更新器（集成 Updates/009）**：新增「关于 → 检查更新...」菜单项，调用 `Updater` 工具查询 GitHub Releases 最新版本（按 GUI 框架/平台匹配资产：Qt/Windows → `*Qt*Windows*.exe`、Qt/Linux → `*Qt*Linux`），支持下载并以 SHA256 校验后安装；进度实时反馈于进度对话框。实现为静态链接 bundled libcurl（Windows Schannel / Linux OpenSSL TLS）+ 内置纯 C++ SHA-256 与最小 JSON 解析，零外部动态库依赖（详见 `../Updater/CHANGELOG.md`）。
- **多语言（集成 Updates/007 i18n，zh-CN / en-US）**：全部界面文本经 Qt Linguist 提取（lupdate），英文译文编译为 `translations/gui_en_US.qm` 并经 qrc 嵌入二进制（防外置翻译文件被篡改）；首次启动跟随系统语言（zh* 中文、其余英文），译文缺失自动回退中文源文。
- **「工具 → 语言」子菜单**：简体中文（默认）/ English 单选；切换保存设置并提示「立即重启 / 稍后」，重启后全局一致生效（Qt Widgets 不自动刷新已构建文本，重启是全局一致的切换方式）。
- **节日窗口限定配色（每年 10/1–10/7 自动启用）**：节日窗口内整界面换成中国国旗红系——主窗口 `#F7DDD9`、区块面板 `#F0C4BE`（半透明以透出自定义背景图）、输入框 `#FDEEEC`、按钮与下拉 `#F2BDB5`、边框 `#D99A92`、正文 `#3A1512`，选中高亮为国旗红 `#DE2910`；深色模式对应深国旗红（`#3A1210` / `#4A1A16` / `#2A0E0C` / `#5C2222`）。配色统一由 `ThemeManager::ui()` 提供，调色板、样式表与 HTML 内容共用同一来源，避免两处硬编码漂移；非节日窗口完全回到原中性灰白，区块底色恢复透明。仅覆盖主色调，密码强度条与警告值等语义色保持原样，避免信息误读。启动期判定，跨天需重启。
- **俄文（Русский）界面翻译**：新增 `translations/gui_ru_RU.ts`（281 条，全部译出）与编译产物 `gui_ru_RU.qm`（经 qrc 嵌入二进制，防外置文件被篡改）；「工具 → 语言」子菜单新增 `Русский` 单选，重启后全局生效；切换提示框（语言 / 立即重启 / 稍后）同步俄化。

### Changed

- **菜单栏与 WinUI 版完全一致**：顺序定为 编辑 → 视图 → 工具 → 关于（功能类在前、信息类最后）。新增「视图（\&V）→ 视图设置...」菜单项，与顶栏已有的视图设置按钮同源；原「帮助」菜单并入「关于」，检查更新排在鸣谢与 README 摘要之前；任务历史留在「工具」首位。
- **配套 CLI 版本追踪 2.4.4 → 2.4.5**：`FileEncryptorLocator::version()` 与下载 tag（`GUI2.0.3_CLI2.4.5`）随 CLI 更新；CLI 侧新增的国庆节祝福输出见 `../CLI/CHANGELOG.md`。
- **README 摘要英文版**：摘要对话框正文原先固定为中文，英文界面下出现中英混排。现按当前语言整段切换中/英模板（标题、核心特性、命令行用法、密钥来源优先级、许可证与脚注），英文措辞与 WinUI 版译文保持一致。
- **主操作按钮节日配色**：运行 / 取消按钮在节日窗口统一走红系（运行 亮 `#C0392B` / 深 `#DE2910`，取消 亮 `#8A1E13` / 深 `#7A1A12`），靠深浅区分而非绿 / 红对比；其余按钮、选项框、滚动条（handle / hover）与禁用态文字一并纳入同一套配色，节日窗口内不再残留灰、绿色块。

### Fixed

- **英文界面残留中文（密码强度 / 任务历史 / 更新提示）**：`PasswordStrength` 的强度等级（未输入 / 弱 / 中 / 强）、字符种类、详细说明与两条密码不达标原因，`TaskHistory` 的七个动作名与三条历史读写错误，以及更新提示里的「是否现在下载并安装？」都是硬编码中文。现全部改走翻译（新增 `PasswordStrength`、`TaskHistory` 两个翻译上下文），英文界面显示 `Weak / Medium / Strong`、`Length %1 | character types %2 | entropy ~%3 bits | %4`、`Passphrase too short (at least %1 characters).` 等。
- **动作名的英文译文不再附 CLI 参数**：任务历史里的动作原本是「批量加密 (-be)」这种带参数的形式，英文照译会变成 `Batch encrypt (-be)`。现英文只保留动作本身（`Batch encrypt` / `Decrypt` / `Generate key pair` / `Derive passphrase` / `Export public key`），中文界面仍保留参数后缀。
- **历史记录的动作名按当前语言重新生成**：`TaskHistory::fromJson()` 原先沿用记录里存的 `actionLabel`（写入时的语言），切换语言后新旧记录会中英混排。现一律由动作 key 重新生成，跨语言切换后历史列表语言统一。
- **命令预览在英文界面仍是中文**：`>>> 命令预览: ` 前缀以及输出区的 `--- 执行开始 ---`、`--- 密钥轮换（载荷密文不动） ---` 三处没有走翻译，直接硬编码中文；`CliArgBuilder::buildPreview()` 拼接的收件人数（` %1 个收件人`）与密钥来源说明（`[派生密码经 stdin 注入]` / `[私钥来自 -k 文件]`）同样如此，而同一函数里另两条说明却是英文，中英混排。现统一改为走翻译（源文中文 + 英文译文，中文界面保持原样），英文界面输出 `>>> Command preview: ...` / `--- Starting execution ---` / `--- Key rotation (payload ciphertext unchanged) ---` / ` N recipients` / `[password via stdin]` 等。
- **主题偏好重启后丢失（语言切换后必现）**：`ThemeManager::persist()` 写入的是枚举值（`Light=0` / `Dark=1`），而 `load()` 却按早期「1=浅色 / 2=深色」解读，深色存进去读回来永远是浅色。切换语言需要重启，于是表现为「切完语言主题变回默认」。现改为存 `dark` / `light` 字符串（数字含义漂移过，字符串无歧义），并兼容旧数字值 1 / 2 视为深色。
- **鸣谢对话框英文界面仍为中文**：正文是硬编码的中文 HTML（角色、链接文字、libsodium 说明），与已翻译的窗口标题不一致。现按当前语言整段切换中/英模板（Development / Testing / Promotion、Homepage / Sponsor、结尾说明），贡献者姓名保持原文，英文措辞与 WinUI 版译文一致。
- **国庆祝福语的英文措辞**：`ThemeManager::birthdayMessage()` 原先固定输出中文。现按当前语言切换，英文统一为 `Happy <年龄>th Birthday to the People's Republic of China! May it always prosper!`（与 WinUI 版译文逐字一致），中文保持「祝祖国…岁生日快乐！永远繁荣昌盛！」。
- **下载 CLI 只认精确配套的版本**：此前取不到精确版本时会退而求其次挑最高的兼容包，装上的未必是配套版本。现在只认 `GUI<GUI版本>_CLI<CLI版本>` 标签，找不到就说明要求的具体标签并中止下载。
- **CLI 期望版本跟着实际产物走**：`FileEncryptorLocator::version()` 与下载标签此前停留在旧版本，和 CMake 实际产出的 `FileEncryptorCLI-2.4.4-cmd-Windows.exe` 对不上，「未找到 CLI」对话框会认不出或下错版本；现在候选文件名与下载标签都由 `version()` 统一派生，自动命中真实资产。
- **命令预览说明随界面语言切换**：`CliArgBuilder::buildPreview()` 中的 `[密码经 stdin 注入]` / `[私钥来自 -k 文件]` 等说明串改为内联字面量 `QCoreApplication::translate("CliArgBuilder", "...")`（此前经辅助函数转发变量，`lupdate` 提取不到），补全英文与俄文译文后 zh / en / ru 三种界面均正确显示。
- **「简体中文」菜单项不再被翻译**：语言选项始终以其本名显示，改为字面量 `简体中文`（与 English / Русский 一致），任何界面语言下都不再被译成其它语言。
- **默认窗口改为 16:9**：主窗口默认尺寸由 `1200×760` 调整为 `1351×760`（保持高度不变，宽度按 16:9 计算），首次启动与无保存几何信息时生效。
- **命令预览不再漏出私钥明文**：水印私钥临时文件落盘失败、改回写 PEM 明文时，预览里会把私钥正文原样拼出来。现在只要取值本身是密钥材料（含 `PRIVATE KEY`），或紧跟在 `--wm-sign` / `--wm-verify` 之后，一律只显示 `<private-key>`。

## [GUI-Qt 2.0.2] - 2026-09-27

配套 CLI 2.4.4。本版本聚焦安全审计整改，收紧临时文件与下载链路的权限及完整性校验。

### Fixed

- **密钥轮换临时密码文件**：新密码写入临时文件时显式收紧为仅所有者可读写，并改用操作系统随机生成的不可预测文件名；任务结束、取消或窗口关闭时立即删除，避免明文新密码残留在共享临时目录。
- **自动下载 CLI 完整性校验**：下载 CLI 二进制时仅允许从 GitHub 官方下载域名获取，先写入与程序同目录的隐藏临时文件，在比对随 Release 提供的 SHA256 校验值通过后才原子移动到目标路径；校验值缺失时跳过校验并在界面提示，校验不匹配则拒绝安装。
- **密码临时缓冲清零**：密码对话框内对临时 UTF-8 字节缓冲改用不可被编译器优化消除的逐字节安全写零，避免密码残留在堆上。
- **任务历史文件权限**：任务历史记录文件收紧为仅所有者可读写，历史目录限制为仅所有者可进入，防止同机其他用户读取其中记录的输入文件与私钥路径。
- **临时文件命名**：多收件人公钥文件与批量统计文件改用随机生成的临时文件名，替代原先固定的进程号模板，降低共享临时目录下的符号链接抢占风险。
- **任务历史裁剪方向**：修正历史记录超出上限时错误保留最旧记录、新记录反被裁掉的问题，现在正确保留最近的记录。

> 备注：密码在转为字节缓冲前会短暂存在于 Qt 内部字符串对象中，Qt 不提供安全擦除接口，这是图形界面层的固有限制，已在代码注释中标注。

## [GUI-Qt 2.0.1] - 2026-09-27

配套 CLI 2.4.4。本版本补齐任务完成反馈与 CLI 获取体验，统一关于页面格式，并修正若干界面细节。

### Added

- **任务完成提醒**：批量任务结束时，若主窗口有焦点则弹出汇总对话框（用时、平均速度、加密后大小）；若窗口在后台则通过系统托盘发桌面通知，不打断当前工作。
- **CLI 下载入口**：未检测到 CLI 时，对话框内新增下载按钮，自动从 GitHub Releases 检索与当前 GUI 版本匹配的最新 CLI 资产并下载，无需手动找页面。

### Changed
- **关于对话框**：鸣谢与 README 摘要两页的排版与内容和 WinUI 版对齐。
- **压缩数据选项**：从纯文本外观改为与其他选项一致的可勾选样式。
- **产物命名**：框架标识 `-Qt` 移至平台标识之前，格式为 `FileEncryptorGUI-<版本>-Qt-<平台>`。
- **版本号**：升至 2.0.1，配套 CLI 期望版本 2.4.3。

## [GUI-Qt 2.0.0] - 2026-09-26（与 Windows 侧 WinUI 版本号对齐）

版本号与 Windows 侧（WinUI 3）对齐，产物命名加入框架标识（配套 CLI 期望版本 2.4.2）。

### Changed
- **版本号**：升至 2.0.0。
- **产物命名**：Linux 可执行文件改为 `FileEncryptorGUI-2.0.0-Qt-Linux`，DEB/RPM 包名改为 `file-encryptor-gui-qt`。

## [GUI-Qt 1.4.1] - 2026-09-25

GUI 本体性能与代码质量优化（配套 CLI 期望版本仍为 2.4.1）。

### Performance
- **输出区无限增长限制**：拟 cmd 输出文档设 `setMaximumBlockCount(5000)`，长批量任务下不再无限累积文本拖慢渲染。
- **CLI 能力探测异步化**：`probeZstdSupport` 由主线程同步 `waitForFinished` 改为 QProcess `finished` 信号 + 单发 1s 超时定时器，避免界面卡顿（原超时 3s+kill 等待，现 1s）。
- **目录扫描缓存改为共享快照**：`scanInputs` 入参由值传递 `QHash` 改为 `shared_ptr<const QHash>`，每轮只增引用计数、不再整表拷贝（快照不可变，无竞态）。
- **进程清理等待降至 200ms**：`ProcessCommandExecutor::cleanup` 的 `waitForFinished(1000)` 降为 200ms，限制取消/析构路径阻塞。

### Fixed
- **进度帧锚点抗裁剪**：`renderFrameLine` 改用 `QTextBlock` 句柄锚定帧首块（随文档裁剪自动前移，块被裁掉则回退追加），修复 `setMaximumBlockCount` 裁剪后字符偏移锚点失效导致的残影/重复帧。
- **收件人临时文件仅运行时写入**：`resolveRecipients` 由 `collectOptions`（含 pending 扫描调用）移至 `onRunClicked` 运行时调用，避免非运行时残留临时公钥文件；预览在多收件人时显示「N 个收件人」而非临时文件路径。

### Refactored
- **`secure_zero` 抽到公共头**（新增 `src/secure_zero.h`），`MainWindow` 与 `PasswordDialog` 共用，消除两处重复实现。
- **`applyPanelTransparency` 抽公共字段 QSS 模板** `fieldCss`，输入框/输出框/数值框复用同一基础样式。
- **`AboutDialogs` 改用命名参数**（`%{bodyFg}` 等）替代位置占位符 `%1..%7`，提升可维护性。
- **`TaskHistory::append` 后自动 `prune(1000)`** 控制历史体积；删除 `filePath()` 冗余的 `d.isEmpty()` 检查。
- **`closeEvent` 兜底清理 `m_rewrapTempKey`**（轮换被中途关闭时不再残留临时密钥文件）。

### Build
- Linux 构建现在和 CLI 一样，链接完成后自动把规范命名的二进制拷到 `out/Ubuntu-26.04/build/linux-release/bin/`，并跑 cpack 产出 DEB/RPM 到 `out/packages/`，不用再手动进构建目录敲 cpack。经 VS+WSL 构建时产物直接落到 E 盘可见目录。
- Qt6 的查找路径按平台分开了：Windows 走仓库里的 `../third_party/smelibs`，WSL/Linux 优先 `/opt/smelibs`（没有就回退系统 Qt）。之前两边都塞同一条 Windows 路径，WSL 里会误捡到 moc.exe 导致构建失败。
- CPack 配置不再包在 `if(UNIX)` 里，和 CLI 保持一致；`install()` 补了执行权限，打出来的包装上后二进制可直接运行。
- CMakePresets 新增 `windows-vs2026-release` / `windows-vs2026-debug`，VS2026 打开文件夹选这两个预设就能直接编译调试，不用再走 Ninja。

## [GUI-Qt 1.4.0] - 2026-09-24

配套 CLI 2.4.0：新增密钥轮换界面、源文件安全处理选项、AEGIS-256 非交互弹窗警告与实时批量进度，修复解密流程若干问题。

### Added
- **「密钥轮换 (Rewrap)」动作**：运行按钮行新增「密钥轮换」按钮，依次弹出旧密码与新密码输入框，经临时密钥文件把两者交予 CLI `--rewrap`（payload 不动，仅重裹 DEK）；运行结束后删除该临时文件。
- **源文件处理选项组**：加密动作下新增「加密后处理源文件」——可选项为「保留」「删除到回收站」「安全擦除」。对应 CLI `--recycle-source` / `--wipe-source`（保留 `-de` 直接删除）。
- **AEGIS-256 非交互弹窗警告**：选中 AEGIS-256 但本机 `--features` 探测到 `aegis=0` 时，启动前弹出 `QMessageBox::warning` 明确告知「当前 CPU 不支持 AES-NI，AEGIS-256 会极慢且抗侧信道能力弱，请改用 XChaCha20」，并中止任务；与 CLI 非交互「明确拒绝、不自动降级」行为保持一致。
- **zstd 压缩开关与级别解耦**：「压缩 (zstd)」勾选后下发布尔开关 `-zstd`（不带任何参数值，对应 CLI 新增的布尔别名），仅在级别非默认时追加 `--compression-level <N>`。此前只下发取值型 `--compression-level`，不存在布尔开关，导致"开关型压缩参数"在 GUI 侧无从表达。
- **状态栏实时计数条（常驻右侧）**：运行中以「当前: `<文件>` | 完成 `<x>/<y>` | 跳过 `<n>` | 失败 `<n>`」实时刷新；解析 CLI 批量进度帧末行 `FILES done/total SKIP n FAIL n` 与每线程槽位行（当前文件）、以及单文件模式的 `Encrypting:/Decrypting:`、`Skipped:`、`Failed: ... (skipped, continuing ...)`、`Skipped N non-.ptd file(s)` 行；空闲时展示「待处理: N 个文件 / 体积」（复用 `EtaEstimator::formatBytes`）。
- **目录规模统计异步化**：`recomputePending()` 改为"防抖登记 + `QtConcurrent` 工作线程递归扫描"，新增 `QFutureWatcher<ScanResult>`、`std::shared_ptr<std::atomic<bool>>` 跨线程取消标志、按输入路径的目录扫描结果缓存 `m_dirCache`；勾选/取消条目等高频输入变化经 180ms 防抖合并为一次扫描，命中缓存的输入直接复用，不再重复递归遍历整个目录（此前上万文件目录同步扫描会卡住界面数百毫秒以上）。
- **批量进度帧节流渲染**：CLI 每 40ms 一帧，GUI 合并到 ~120ms 渲染一次（`m_frameTimer` 单发 120ms），避免高频整帧替换 + 滚动把界面拖慢（表现为"程序在跑但界面半天无响应"）。

### Fixed
- **命令预览不刷新 / 停止刷新**：`refreshCommandPreview()` 原先用「输出区文本是否以 `>>>` 开头」作文本嗅探判据，一旦输出区先落盘了非预览内容（如任务历史写入失败警告），预览会永久停止刷新。改为运行态之外一律整块重绘预览。
- **`updateAsymVisibility()` 不再漏刷新**：该函数会改变压缩行显隐、模式、动作等影响 argv 的状态，但自身不触发预览重绘，各调用点需各自补一次——「手动重试 CLI 检测」就漏了，导致重定位 CLI 后预览仍显示旧路径。现改为在函数末尾统一触发一次 `refreshCommandPreview()`。
- **解密失败不中断整批任务 + 实时可见**：密码错误文件经 CLI 打印红色 `Failed: ... (skipped, continuing with remaining files)` 并继续后续文件，GUI 实时累加「失败」计数，不再让界面看似卡死。
- **任务结束终态汇总**：`onCommandFinished` 在收尾前刷出节流中最后一帧，并在摘要行追加 `（完成 x / 跳过 y / 失败 z）`；源文件集合变化（部分被删/移回收站）后作废扫描缓存并重新统计待处理规模。
- **任务历史落盘计数为准**：`filesDone` 优先采用帧/逐文件精确计数（`m_doneFiles`），无帧场景回退到文件开始标记数。

### Changed
- **版本号提升至 1.4.0**（配套 CLI 期望版本同步为 2.4.0）。
- 链接新增 `Qt6::Concurrent`（静态库，随 `third_party/smelibs` 分发）；`find_package` 补 `Concurrent` 组件。
- `MainWindow` 析构中先置扫描取消标志再 `waitForFinished()`，避免工作线程在窗口析构后访问已释放对象。

## [GUI-Qt 1.3.0] - 2026-09-19

本次版本重构批量进度的呈现方式，并下线密钥库 GUI（功能改由 CLI 密钥库 `-L` 承担），配套 CLI 2.3.0。

### Added
- **批量进度面板拟命令行上部固定展示**：新增 `BatchProgressPanel`（独立文件，与 CLI `core/progress_frame.cpp` 格式化 / 列宽算法一一对应），仅在批量模式（`-be` / `-bd`）可见，固定在输出区上部。其汇总行 + 每线程行结构与 CLI 终端帧完全一致：字段顺序、分隔符（` | `）、自适应单位（B / KB / MB / GB / TB）与空闲行占位均对齐，GUI 直接整帧渲染 CLI 输出的进度帧（不进输出区，避免刷屏）。
- **扩展名收敛（与 CLI 一致）**：任务历史 `tasks.jsonl` → `tasks.log`、密钥库索引 `library.yml`；配置文件按 CLI 行为搜索 `fileencryptor.yml`（旧 `fileencryptor.yaml` 读取时回退）。
- **YAML 文件后缀回归 `.yaml`（与 CLI 同步）**：配置编辑入口优先查找 `fileencryptor.yaml`，新写默认配置同样生成 `.yaml`（旧 `.yml` 名读取时仍兼容）。
- **「生成校验单 (--sha256)」选项**：加密动作向 CLI 下发 `--sha256`，成功后生成 `<输出名>.ptd.sha256` 校验单（CLI 侧后缀同步恢复）；解密动作不下发。
- **目录输入自动转批量**：单文件动作（`-e` / `-d`）下加入目录（拖放或选择）时，自动切换为对应批量动作（`-be` / `-bd`）并提示，避免 CLI 以目录输入拒绝整次任务。
- **任务历史回放恢复输入路径**：历史记录保存输入文件 / 文件夹的原路径，回放（双击回填）时将它们恢复到输入列表原位，命令补全即用；旧记录无路径字段，行为不变。
- **压缩行显示逻辑与级别框可用性修复**：行首标题「压缩 (zstd)」此前未纳入显隐逻辑，解密 / 批量解密 / 密钥动作下残留显示，现整行（标题 + 勾选框 + 级别框）仅随「加密 / 批量加密」（对称模式）显示；级别框不再随勾选态或 zstd 探测结果禁用，行可见即可直接键入修改（CLI 无 zstd 时仅以 tooltip 提示，参数不下发由 `CliArgBuilder` 兜底）；数值框移除上下按钮，保留键入与键盘 ↑/↓ 微调，样式与输入框一致。
- **zstd 压缩开关 + 级别选择**：中部新增「压缩 (zstd)」行（`-z` 勾选框 + 级别 SpinBox，范围 `-5..22`、默认 3，级别范围与 CLI `--compression-level` 一致：1..22 常规 / -1..-5 快速档）。仅对称加密动作显示，解密 / 非对称 / 密钥动作自动隐藏（含行首标题）；启动与手动重试 CLI 检测时经 `FileEncryptorCLI --features` 探测 zstd 能力（解析 `zstd=1/0`），CLI 无 zstd 时以 tooltip 提示更换 CLI（控件保持可用，压缩参数不下发）。勾选后 `CliArgBuilder` 仅在「对称 + 加密」场景向 CLI 下发 `--compression-level <N>`（命令预览同步展示，纯整数值不加引号），与 CLI 校验规则双重兜底。

### Changed
- **工具菜单精简为「任务历史」**：移除「密钥库管理」与「批量 ETA」两项。批量 ETA 不再作为任务列表的一部分，改由批量进度面板在上部区域实时呈现；任务历史面板不再内嵌 ETA 预估区。
- **批量进度帧内嵌到拟 cmd 输出区（独立面板下线）**：帧式进度（汇总行 + 每线程一行）直接写入拟 cmd 输出流，随执行过程逐帧覆盖刷新，不再渲染在输出区上方的独立 `BatchProgressPanel`；空闲态不再显示「TOTAL 0 B / ETA --:--」占位行，进度只在执行过程中出现。帧定位采用文档字符区间（替换前自校验帧首字符，失效时自动回退为追加），避免光标锚点随文本编辑漂移导致进度行越刷越多；帧块与后续普通输出以换行隔离，COLUMNS 帧宽按输出区等宽字符宽度注入。
- **拟 cmd 滚动条样式**：输出框的部分样式表会让 `QAbstractScrollArea` 的原生滚动条退化为样式表基元绘制（Windows 上表现为滑块与箭头按钮重叠），现显式接管滚动条样式：移除箭头按钮，仅保留圆角滑块，配色随主题联动。
- **拟 cmd 显示优化**：输出区禁止自动折行（超宽行横向滚动兜底），最小高度提升至 360px、垂直分割默认比例调整为 520:380，容纳「1 汇总行 + N 线程行」整帧；路径缩写由 CLI 侧配合（只缩目录、完整保留文件名，极端情况才缩短文件名并保留扩展名）。
- **批量 ETA 口径调整**：运行中的 ETA 由 CLI 进度帧直接给出（内嵌于输出区帧内）；空闲态预估不再展示。

### Removed
- **下线 GUI 密钥库（`KeyLibrary` / `KeyLibraryDialog`）**：密钥库管理入口整体移除（中部「密钥库...」按钮、工具菜单项、路由与全部源文件），相关死代码一并清除。密钥库管理改由 CLI `-L` 子命令承担；GUI 任务历史配置目录改用与 CLI 同源的用户配置根（不再依赖 `KeyLibrary::dir()`）。

## [GUI-Qt 1.2.2] - 2026-09-18

本次为功能与交互增强版本（GUI 自身版本序列保持 1.2.2，配套 CLI 2.2.0，见 `../CLI/CHANGELOG.md`）。

### Added
- **密钥库 / 身份管理**：新增密钥库管理（「密钥管理」行「密钥库...」按钮常显 + 工具菜单「密钥库管理...」入口，不再藏于默认隐藏的非对称组内），集中管理本机 age 身份与收件人：列出名称 / 类型 / 别名 / 创建时间 / 备注 / 缓存公钥，支持导入（自动识别身份与收件人，身份导入时经 CLI `-Y` 自动派生并缓存公钥）、移除、导出与一键复制公钥；选中条目可直接「应用为收件人」（公钥串并入收件人框，配合多收件人通道）或「应用为身份」（私钥文件路径填入身份框）。存储与 CLI 共用 `<用户配置目录>/keys/`（索引 `library.yaml` + 每密钥一个材料文件），两端任一端导入的密钥对另一端立即可见；材料文件权限收紧为仅拥有者可读。
- **文件 / 目录拖放加入输入列表**：把文件或目录从资源管理器拖进主窗口即加入左侧文件列表（自动去重、默认勾选、刷新命令预览），目录同样支持（配合批量动作 `-be` / `-bd`）。
- **多收件人输入**：非对称加密的收件人框支持逗号 / 分号分隔的多个 `age1...` 公钥串，GUI 自动写出临时公钥文件走 CLI 的 `-r` 文件通道（文件内容仅公钥，非机密，退出时清理）；单条目行为不变（公钥串或公钥文件路径二选一）。
- **取消保留已完成输出并汇总**：点击「取消」后不再只显示退出码——按 CLI 的文件开始标记统计，明确提示"已保留 N 个已完成文件的输出，重跑同一任务将从 `.progress` 续传未完成部分"，避免用户误以为已完成的文件也被丢弃。
- **任务历史面板**：新增 `TaskHistory`（持久化层）与 `TaskHistoryDialog`（界面），记录每次运行的任务 id、起止时间、耗时、动作（`-e/-d/-be/-bd/-g/-G/-Y`）、加密模式、输入路径数、输入字节总量（目录递归统计）、已完成文件数、输出目录、退出码、是否取消、错误信息与结果（成功 / 失败 / 已取消）。存储为 `<用户配置目录>/history/tasks.jsonl`（JSONL 追加写，每行一条独立 JSON，单条损坏不影响其余条目；路径与密钥库同根并统一为系统原生分隔符）。面板按时间倒序列出全部记录并显示吞吐与统计（成功 / 失败 / 取消计数），支持刷新、清空（二次确认）与**双击回放**（把该次任务的动作、加密模式、输出目录回填主窗口，输入路径仍需用户自行选择）。入口：工具菜单「任务历史与批量 ETA...」+ 输出区标题行「任务历史...」按钮。
- **批量 ETA 面板**：新增 `EtaEstimator`——取历史中「完整成功」记录的吞吐**中位数**（抗单次异常值），按 `动作+模式 → 动作 → 全体` 三级分层取样（最多最近 10 条）预估当前输入的处理时间；运行中再按「已完成文件数 / 总数」实时外推，并与历史预估按进度加权融合，每秒刷新。样本不足时明示「暂无历史样本」而非给出臆测数字。界面两处呈现：输出区标题行右侧 ETA 指示条（空闲=历史预估，运行中=已用时间 / 完成数 / 剩余），以及任务历史面板顶部的 ETA 预估区（数据量、预估耗时、参考吞吐、样本数）。

### Fixed
- **密钥库路径分隔符统一为系统原生格式**：`KeyLibrary::dir()` / `indexPath()` 及全部密钥材料路径拼接结果统一经 `QDir::toNativeSeparators()` 归一化；消除 `%APPDATA%`（原生反斜杠）与代码拼接 `/` 混用产生的混合分隔符路径（与 CLI 侧 `to_native_path()` 修复配套，两端共用同一密钥库目录）。
- **「密钥库...」按钮纳入主题化按钮样式**：该按钮此前未被纳入 `applyPanelTransparency()` 的按钮样式循环，浅色主题下回落默认深色渲染，与整体主题不符；现已与浏览/设置等按钮一致随浅色 / 深色主题正确着色（初始化与主题切换时均会刷新）。
- **命令预览引号策略重写**：原先靠"参数字符串与 ShellOptions 成员逐一比对"决定是否加引号，既会在等值撞车时重复判定，也无法覆盖未来新增的取值 flag；改为按位置判断（上一项是 `-o` / `-i` / `-k` / `-r` / `--salt` 则当前项为路径值）并统一对含空格、制表符或内嵌双引号的参数加引号与转义。实际执行仍走 `buildArguments()` 由 `QProcess` 逐参数传递，不经过引号层。
- **密码输入框回归标准 QLineEdit**：删除自绘的 `EyeLineEdit`（完全接管 `paintEvent` 会绕开输入法预编辑、选区高亮、长文本滚动与 RTL，深色主题还需自配文字色）；「小眼睛」改用 `QLineEdit::addAction(TrailingPosition)` 尾部动作，由控件自行排布并处理文本避让，替换原先把 QHBoxLayout 塞进 QLineEdit 加手工 `setTextMargins` 的写法。掩码字符随系统主题（圆点），点击眼睛在显示 / 隐藏间切换。
- **`finished` 信号防重复发射**：崩溃等场景下 `errorOccurred` 与 `finished` 可能先后到达、`errorOccurred` 亦可能多次触发，此前每条路径都会走 `emitFinished`，上层把一次任务当成两次结束（进度条提前归零、取消按钮状态错乱）。现以 `m_finishedEmitted` 保证每次 `execute()` 至多发一次。
- **HTML 调色板从 QPalette 派生**：正文 / 背景 / 代码块 / 弱化文字色此前在 `buildXxxPalette()`（QColor）与 `htmlPalette()`（十六进制串）各维护一份，已出现 `mutedFg` 与 `PlaceholderText` 漂移；现统一从 QPalette 生成，仅深色下刻意更亮的强调色（标题绿 / 蓝、链接）保留独立定义。
- **版本号单一来源**：`main.cpp`（1.2.1）、`MainWindow` 标题（1.2.1）、`AboutDialogs`（1.0.1）三处兜底版本互不一致；新增 `FileEncryptorLocator::guiVersion()` 作为唯一来源，三处统一读取；CLI 期望版本与候选文件名同样收敛到 `getExpectedNames()`（由 `version()` 派生），`locate()` 不再维护第二份硬编码列表。

### Changed
- **密钥库入口改为常显**：原「密钥库...」按钮放在非对称加密组内，而该组默认隐藏，只有切到非对称模式才能看到。现移至「密钥管理」行常显，并在「工具」菜单增加「密钥库管理...」入口。
- **静态 Qt 随仓库分发**：smelibs 静态 Qt 分发放入仓库根 `third_party/smelibs/`，Windows 构建的 `CMAKE_PREFIX_PATH` 优先使用该目录，回退 `C:/Program Files/smelibs`。
- **GUI 版本号保持 1.2.2（沿用自身版本序列，不与 CLI 对齐）**：`project(FileEncryptorGUI VERSION 1.2.2)`、`FileEncryptorLocator::guiVersion()`；CLI 探测期望版本维持 2.2.0（`version()`）。

## [GUI-Qt 1.2.1] - 2026-09-12

### Changed
- **统一弹窗模块 `MsgBox`**：封装警告 / 提示 / 错误 / 确认四类弹窗，提供 `title + content + 可选回调` 的可复用调用（`warn/info/error/confirm/show/showAsync`），风格与 ThemeManager 一致，项目内复用、调用方式统一（替换散落的 `QMessageBox::*`）。
- **密码改为运行时安全弹窗输入（PIN 风格）**：移除主页面常驻密码框；点击「运行」后经 `PasswordDialog` 输入——密码框右侧（框内）放置「小眼睛」按钮（透明背景与文本框一致），**按住显示明文、松开恢复掩码**，掩码以 `*` 表示（`EyeLineEdit` 自绘：QLineEdit 无 `setPasswordCharacter` 接口），图标在睁眼 / 闭眼间切换；加密 / 派生要求二次确认并校验密码策略，密码不经 QString 常驻、用完即擦除，经 stdin 注入子进程不落盘。
- **移除主页面独立密码提示区**：删除右栏「密码」提示面板，中央选项面板自然占满横向空间，布局更连贯；密钥文件占位文案同步更新为「运行弹窗输入」。
- **清理无用代码**：删除 `CliArgBuilder` 中不可达的 `KeyGen`/`Derive`/`PubKey` switch 分支（上方已提前 return）；移除从未赋值的 `ShellOptions::password` 字段及其预览占位逻辑。
- **命令预览路径统一加双引号**：`buildPreview` 对程序路径与全部路径类参数（`-o`/`-i`/`-k`/`-r` 值）无条件用双引号包裹，不再仅对含空格路径加引号，规范且防路径注入/歧义。

### Fixed
- **补齐密码策略并对 GUI 路径生效**：`PasswordStrength::meetsPolicy` 与 CLI 策略对齐（最小长度 8、至少 2 类字符或 ≥16；非 ASCII 放行），GUI 提交前校验，拒绝弱密码与两次不一致。
- **修复模拟 CMD 进度条显示异常**：`ProcessCommandExecutor` 按 `\r` 切分进度帧、`OutputLine` 新增 `isProgress`，GUI 原地刷新上一行而非重复追加，消除末尾进度行重复堆积 / 清屏异常。
- **收紧密码内存处理**：密码存于 `std::vector<unsigned char>`（非锁页 QString），`accept` 后清空输入框明文、`takePassword` 移动出缓冲，运行后擦除 stdin 副本，降低被 dump 风险。
- **密码擦除改为抗优化写入**：`std::memset` 紧跟 `clear()` 会被编译器判定为 dead store 而整段优化掉（审计问题 9）；改用 `secure_zero()`（volatile 逐字节写零）擦除 `PasswordDialog` 内部缓冲与 `MainWindow` 的密码向量。`QByteArray::clear()` 只减引用不清零，`stdinData` 释放前先逐字节写零。
- **CLI 版本探测同步至 2.1.2**：`FileEncryptorLocator::version()` 与候选文件名更新，避免旧探测名优先命中已被隔离的旧版 CLI。

## [GUI-Qt 1.2.0] - 2026-09-12

### Added
- **「密码派生密钥对 (-G)」动作**：用右侧密码经 Argon2id 确定性派生 X25519 密钥对；密码经子进程 stdin 管道注入（不经 argv / 环境变量），需要 ≥6 字符。输出公钥打印到输出面板，私钥与随机盐分别写入 `rage_private.txt` / `rage_derive_salt.txt`。
- **「导出公钥 (-Y)」动作**：选择已有私钥文件，反推并打印对应 `age1...` 公钥（等价 `rage-keygen -y`）。
- **非对称（age / X25519 混合）加密模式**：模式下拉新增「非对称加密 (age / X25519)」，加密填收件人公钥文件、解密填身份私钥文件。
- **「Generate keypair (-g)」动作**：选中后无需输入文件 / 密码，只需输出目录；公钥打印在输出面板，私钥写入该目录的 `rage_private.txt`。

### Changed
- **版本号同步至 1.2.0**：`project(FileEncryptorGUI VERSION 1.2.0)`、`setApplicationVersion("1.2.0")`。
- **移除主题切换中的"跟随系统"选项**：主题下拉框仅保留「浅色 / 深色」两态；默认主题改为浅色，旧"跟随系统"持久化值（0）自动迁移为浅色；`ThemeManager` 移除 `System` 枚举值与 `detectSystemDark()` 系统暗色探测逻辑。
- **非对称加密界面浏览按钮中文化并适配主题**：收件人公钥 / 身份私钥的浏览按钮文案由 `Browse...` 改为中文 `浏览...`，并将这两个按钮纳入主题样式循环，确保随浅色 / 深色主题正确着色。
- **rage 相关文案改回中文**：模式项改为「非对称 rage（X25519 + ChaCha20-Poly1305）」，非对称分组、公钥/私钥行标签与占位提示、文件选择框、缺密钥等校验提示全部中文化；原理说明改为中文（随机文件密钥用 X25519 公钥封装，加密只要公钥、解密才要私钥）。
- **三个 rage 密钥动作共用同一说明区**：`-g` / `-G` / `-Y` 的说明分组标题与正文随选中动作动态切换，并按动作只显示需要的输入行（`-Y` 只留私钥行），同时禁用与动作无关的「加密模式」下拉。
- **非对称解密改用 `-k` 传私钥**：不再把身份私钥内容读入后写入子进程 stdin，改为把私钥文件路径作为 `-k` 传给 CLI；非对称模式下不再向子进程注入任何 stdin 数据。

### Security
- **GUI 不再经环境变量注入密钥**：对称密码与非对称身份私钥一律经子进程 **stdin 管道** 注入（CLI 侧 `--key-stdin` 读取），避免被 `/proc` 或环境窥探；`CliArgBuilder::buildEnvironment` 仅返回系统环境，不再写入 `ENCRYPTOR_KEY`。

## [GUI-Qt 1.0.1] - 2026-09-06

### Added
- **菜单栏新增"编辑"菜单**：顶层菜单（与"关于"同处一行），"编辑 YAML 配置..."按 CLI 的搜索顺序（`FILEENCRYPTOR_CONFIG` 环境变量 → CWD → CLI exe 目录 → 用户配置目录）定位 `fileencryptor.yaml`，未找到时在 CWD 生成与 CLI 一致的默认模板，再经 `QDesktopServices::openUrl` 调用系统默认编辑器打开。
- **根目录新增项目概览 README**（`../README.md`）：项目用途、CLI/GUI 目录结构、快速构建与跨平台要点。

### Changed
- **主题切换与视图设置移入菜单栏**：原独立顶部工具栏（导航栏）取消，"主题"下拉框（跟随系统/浅色/深色）与"视图设置"按钮经 `QMenuBar::setCornerWidget` 置于菜单栏右上角，与"关于"同一行显示。
- **版本号同步至 1.0.1**：`project(FileEncryptorGUI VERSION 1.0.1)`、`setApplicationVersion`、窗口标题、鸣谢/README 摘要对话框兜底值、README 程序版本声明。

## [GUI-Qt 1.0.0] - 2026-09-05（GUI 独立子项目首版）

> **版本号重置说明**：GUI 拆分为独立子项目后版本序列重新开始（2.0.0 → 1.0.0），1.0.0 为 `GUI/` 独立子项目的首个正式版本，与 `../CLI/` 版本号解耦、不再跟随 CLI 同步升级。

### Changed
- **项目独立化为 GUI 单一子项目**：本仓库原为「CLI + GUI 统一项目」（共享 `core/`），现拆分为两个独立构建单元：CLI 在 `../CLI/` 独立编译产出 `FileEncryptorCLI(.exe)`；GUI 在本目录独立编译产出 `FileEncryptorGUI(.exe)`，运行时通过 `QProcess` 调用 CLI。本 GUI 不再包含 `add_subdirectory(gui)` / 顶层 libsodium / yaml-cpp 查找逻辑，CMakeLists/CMakePresets/README/LICENSE 各自维护。
- **Qt6 改为完全静态链接**：原项目依赖系统 Qt6（动态 `.dll` / `.so`）；现改为链接静态 Qt6（`C:/Program Files/smelibs` 这种预编译静态 Qt 分发，`Qt6::Core` 等为 `STATIC IMPORTED`）。Qt6Core / Qt6Gui / Qt6Widgets 主库及 Qt6Bundled* 捆绑依赖（Qt6BundledFreetype / Qt6BundledHarfbuzz / Qt6BundledLibjpeg / Qt6BundledLibpng / Qt6BundledPcre2）全部静态链接进 exe。
- **Qt 平台插件与图像格式插件静态导入**：`src/main.cpp` 通过 `#include <QtPlugin>` + `Q_IMPORT_PLUGIN` 静态导入 `QWindowsIntegrationPlugin`（Windows 平台抽象）、`QJpegPlugin` / `QGifPlugin` / `QICOPlugin`（图标 / 资源加载所需图像格式）。运行时无需 `platforms/qwindows.dll` / `imageformats/qjpeg.dll` 等任何 Qt 插件 DLL。
- **CLI 查找路径简化**：`FileEncryptorLocator` 不再向上多级查找 `../bin/`、`../../bin/`、`../build_test/` 等统一项目布局路径，改为三段查找：`FILEENCRYPTOR_EXE` 环境变量 → GUI exe 同目录 → `PATH`。适配 CLI/GUI 独立项目结构。
- **CMakePresets 简化**：移除无关的 Linux / macOS Ninja 预设的 cacheVariables，VS2026 预设默认 `CMAKE_PREFIX_PATH="C:/Program Files/smelibs"`（用户提供的静态 Qt 分发）。
- **版本号同步至 1.0.0**：`project(FileEncryptorGUI VERSION 1.0.0)`、`setApplicationVersion("1.0.0")`、窗口标题 `FileEncryptorGUI 1.0.0`、鸣谢 / README 摘要对话框的版本号兜底值、README 程序版本声明。
- **鸣谢名单角色调整**：Twilight飞友 由「测试」改为「宣传」；「测试」项下保留 就不错了我。
- **Qt 插件静态导入加 `QT_STATIC` 守卫**：`src/main.cpp` 的 `Q_IMPORT_PLUGIN(...)` 原只按 `Q_OS_WIN` / `Q_OS_LINUX` / `Q_OS_MACOS` 区分，在 **共享 Qt**（Linux 发行版默认）下会因找不到插件类而编译失败。现统一用 `#ifdef QT_STATIC` 包裹：静态 Qt（如 smelibs）下照旧编译期链入平台 / 图像插件，共享 Qt 下由 Qt 运行时加载插件，同一份源码两端都能构建。
- **子进程输出按 UTF-8 解码**：`ProcessCommandExecutor` 原用 `QString::fromLocal8Bit` 解析 CLI 输出，Windows 下按系统代码页（GBK）、Linux 下按 locale 解码，会把 CLI 的 UTF-8 中文提示解成乱码。改为 `QString::fromUtf8`（CLI 已 `SetConsoleOutputCP(CP_UTF8)` 且全程 UTF-8 输出）。
- **`CMAKE_PREFIX_PATH` 不再无条件追加 Windows 静态 Qt 路径**：`CMakeLists.txt` 仅在 `WIN32 AND EXISTS "C:/Program Files/smelibs"` 时加入该前缀，Linux 下用系统 / 发行版 Qt（`CMAKE_PREFIX_PATH=/usr/lib/x86_64-linux-gnu/cmake` 等）。
- **对话框 HTML 字体族补充 Linux 中文字体**：`"Microsoft YaHei"` 之后追加 `"Noto Sans CJK SC"`，避免 Linux 下中文回退到无 CJK 字形的字体。

- **导航栏主题切换（原"视图"菜单移除）**：顶部新增导航栏（QToolBar），以 `QComboBox` 提供「跟随系统 / 浅色 / 深色」三模式切换，替代原"视图(&V)"菜单中的主题选项（已删除）。`ThemeManager` 改为单例（`instance()`），`setTheme` 时发射 `themeChanged(bool)` 信号，导航栏下拉框与面板半透明底色随之同步。
- **自定义背景图（视图设置）**：新增 `ViewSettingsDialog`，用户可选图片作主窗口背景（预览 + 清除）。主窗口以铺满底图（QLabel，`KeepAspectRatioByExpanding`）+ 面板半透明（`rgba` 约 0.82，随主题变底色）呈现；选定图片后窗口按图片比例拉伸/缩小（约束在屏幕 90% 内、高 480–900）。背景图路径（键 `backgroundImage`）与窗口几何（`saveGeometry`/`restoreGeometry`，键 `geometry`）经 QSettings 持久化，重启后保持生效。

### Fixed
- **Linux 下界面中文显示为方块（豆腐块）**：Linux 最小化 / 无中文字体环境里，Qt 默认字体（DejaVu Sans 等）不含 CJK 字形，中文全渲染成 □。新增 `src/FontBootstrap.{h,cpp}`：启动期依次尝试「环境变量 `FILEENCRYPTOR_UI_FONT` 显式指定 → 系统默认字体已含中文（Windows/macOS 走此分支）→ 系统候选清单挑含中文字体 → 构建期嵌入的 Noto Sans SC（`GUI/fonts.qrc` 仅非 Windows 嵌入 exe）」，命令输出窗口经 `FontBootstrap::monoFont()` 取含中文的等宽字体（无则退回界面字体，宁可不等宽也不出方块）。嵌入字体文件 `GUI/fonts/NotoSansSC-Regular.otf`（Noto Sans SC，SIL OFL 许可）仅 Linux/macOS 构建打进 exe，Windows 由系统 YaHei 覆盖故不嵌入以控制体积。

- **CLI 重命名后 GUI 识别不到**：`FileEncryptorLocator::locate()` 原仅按固定名 `FileEncryptorCLI(.exe)` 查找，重命名 CLI（如改为 `FileEncryptor.exe`/`fe.exe`）即失效。现按候选名列表 `FileEncryptorCLI` / `FileEncryptor` / `file-encryptor-cli` / `fe`（Windows 加 `.exe`）在"同目录 + PATH"两段依次探测，任一命中即返回。

### Added
- **CPack 打包 DEB / RPM**：`CMakeLists.txt` 在 `if(UNIX)` 下加入 CPack 配置（与 CLI 对齐）：包名 `file-encryptor-gui`、安装前缀 `/usr`、生成器 `DEB;RPM`；DEB 关闭 `CPACK_DEBIAN_PACKAGE_SHLIBDEPS` 且 `Depends` 清空，RPM 关闭 `AUTOREQ`/`AUTOREQPROV`，确保静态 Qt6 + 嵌入字体下包零运行时依赖声明（自包含）。DEB/RPM 为 Unix 专属，配置用 `if(UNIX)` 守护，Windows 构建不受影响。生成命令：`cmake --build --preset linux-release` 后于构建目录 `cpack`。

## [GUI-Qt 2.0.0] - 2026-09-05（统一项目时代，随 CLI 2.0.0 同步）

> 统一项目时代的 GUI 主版本号升级（1.7.2 → 2.0.0，与上一节拆分后的 2.0.0 同号不同时）。GUI 行为零变更（仅是项目结构 / 图标 / 主题 / 版本号层面的里程碑）。

### Added
- **颜色主题切换**：新增 `ThemeManager`，支持「跟随系统 / 浅色 / 深色」三态切换，经 QSettings 持久化用户偏好，启动期在主窗口构造前应用。深色调色板文字对比度满足 WCAG AA（stdout #E6E6E6 对 #1E1E1E 底 ≈ 13:1，stderr #FF8A80 ≈ 5.4:1），修复此前深色模式下文字与背景过近不可读的问题。
- **应用图标**：`logogui.ico` 嵌入 GUI exe（Windows .rc 资源）；GUI 经 Qt 资源（`:/icons/app.ico`）`setWindowIcon` 设置窗口标题栏图标，三端统一渲染。

### Changed
- **全量版本号同步至 2.0.0**：`FE_VERSION_*` 宏、`project(FileEncryptorGUI VERSION 2.0.0)`、`setApplicationVersion`、`FileEncryptorGUI 2.0.0` 窗口标题、关于对话框（鸣谢 / README 摘要标题均含版本号，取自 `qApp->applicationVersion()` 单一真相源）、README 程序版本声明。
- **命令输出窗口高度优化**：下部命令浏览窗口高度缩减为原来的一半，给主功能区更多空间。

## [GUI-Qt 1.7.2] - 2026-09-05（GUI 行为无变更）

> GUI 项目版本号随 CLI 同步升级（1.7.1 → 1.7.2）。本期无 GUI 行为变更，仅跟随 CLI 版本号。

## [GUI-Qt 1.7.0] - 2026-09-04（GUI 行为无变更）

> GUI 项目版本号随 CLI 同步升级（1.6.0 → 1.7.0）。本期无 GUI 行为变更。

## [GUI-Qt 1.6.0] - 2026-08-27（GUI 行为无变更）

> GUI 项目版本号随 CLI 同步升级。本期无 GUI 行为变更。

## [1.0.0-rc1] - 2026-08-20（首版 GUI 引入 / 整合为统一项目）

> GUI 子项目首版。架构设计：CLI + GUI 整合为统一项目，共享 `core/` 加密核心；GUI 通过 `QProcess` 调用 `FileEncryptorCLI.exe` 执行实际加解密。

### Added
- **CLI + GUI 整合为统一项目**：项目重构为 `core/`（共享加密核心：FileEncryptor.cpp / config.cpp / secure_buffer.hpp）+ `cli/`（命令行入口 main.cpp）+ `gui/`（Qt6 图形界面）三子目录。`FileEncryptorCLI.exe` 链接 core 全部加密逻辑（libsodium + yaml-cpp 静态，完全独立自包含）；`FileEncryptorGUI.exe` 通过 QProcess 调用 CLI 执行实际加解密。加密核心零重复（只在 core/），CLI 完全独立不依赖 Qt，GUI 运行时依赖 FileEncryptorCLI.exe。此架构由 Qt6 /MD 与 libsodium /MT 的 CRT 冲突（LNK2038）决定。
- **Qt6 跨平台图形界面**：五区域布局（顶栏「关于/视图」菜单 + 左侧文件选择 + 中部功能区 + 右侧密码框 + 下部只读命令输出）。`ICommandExecutor` 抽象 + `ProcessCommandExecutor`（QProcess 异步按行捕获 stdout/stderr，支持 CancellationToken 取消 kill）；`CliArgBuilder` 将 GUI 参数 1:1 映射为与 main.cpp 参数解析一致的 argv；密钥经 `ENCRYPTOR_KEY` 环境变量注入子进程（不入 argv、不留盘）。窗口大小自适应（QSplitter 可拖动调比例）。
- **VS2026 一键编译**：`CMakePresets.json` 新增 `windows-vs2026-release` / `windows-vs2026-debug` 预设（generator="Visual Studio 18 2026"），VS2026 Community 打开文件夹即识别一键编译调试。

### Notes
- GUI 运行时依赖 `FileEncryptorCLI.exe`：CLI 须位于 GUI exe 同目录，或通过 `FILEENCRYPTOR_EXE` 环境变量指向，或在 PATH 中可找到。
- GUI 不链接任何加密代码：所有加解密逻辑均在 CLI 中实现。

> 早期版本（v0.x、1.0.x）的 GUI 行为变更记录不在此文件维护，详见 Git 提交记录。

---

## English Version

# ChangeLog - FileEncryptor GUI (Qt6 / Linux)

This file records all significant changes to the **FileEncryptor GUI (Qt6 / Linux)** subproject (the graphical interface `FileEncryptorGUI(.exe)`).
  
For the change log of the command-line subproject, see `../CLI/CHANGELOG.md`; for the Windows WinUI3 version, see `../GUI-WinUI/CHANGELOG.md`,
  
for the automatic updater, see `../Updater/CHANGELOG.md`.

The format follows [Keep a Changelog](https://keepachangelog.com/), and version numbers follow [Semantic Versioning](https://semver.org/lang/zh-CN/).

> **Boundary of the GUI / CLI subproject split (since CLI 2.1.0 / GUI 1.0.0)**:
>
> - The GUI describes only implementation changes within this project itself (interface, theme, icons, build, dependency lookup, etc.).
> - For behavioral changes to the encryption core / algorithms / disk format v4 / resume / YAML configuration, see `../CLI/CHANGELOG.md` (the CLI is the bearer of behavior implementation).

## [GUI-Qt 3.3.0] - 2026-11-21
### Added
- Minecraft-style achievement system: `pack.json` + one definition file per achievement, unlock Toast (slide-in from top-right / bounce / dwell / slide-out to the right), and an "Achievements..." list panel in the Tools menu.
- Quick start (v1): a five-page first-run wizard covering encryption, passwords/keys, vaults and safe habits; reopen it from Tools > Quick start.
- Music player: "Tools > Music player...", plays bundled tracks from `Musics/`, with repeat-one / playlist-loop / shuffle and seeking; unlocks the first-play and listen-through achievements.
- Too-short passwords now show an inline hint under the password box: policy reasons are shown live and the OK button disabled for encryption-type tasks; entering an existing password for decryption/unpack is no longer over-blocked.
- Single-instance guard: launching again raises the existing window and exits the new process (QLocalServer based).

### Fixed
- Music seek time was off by 1000x: the slider reports seconds but `fmt()` eats milliseconds; the raw value was passed straight in. Multiply by 1000 before formatting.
- PQC checkbox no longer resets when switching to decrypt or key generation; hidden, not cleared, so it stays on by default.
- Added runtime.log: short tags and numbers only, no paths or passwords, 1MB rollover. Windows shares `%LOCALAPPDATA%/FileEncryptor/GUI/` with WinUI; Linux uses QStandardPaths. Startup, language, tasks, mounts and achievements are all logged.

- MSI now ships the achievement assets (`pack.json` and the `achievements/` tree) and the `Musics/` folder: installed builds used to miss these files.
- Triggered by real operations: successful encryption/decryption, mount, decryption failure, successful post-quantum encryption, snapshot backup, sharing ciphertext; achievement state is persisted locally.

## [GUI-Qt 3.2.0] - 2026-11-15

### Security
- File paths in the task history are now stored encrypted (using system account credentials on Windows and the system keyring on Linux, with automatic fallback when unavailable); there are no longer plaintext paths on disk, and old records remain compatible.
- "Tools → Verify Audit Log...": select an audit log and a key to verify whether the log has been altered.

### Added
- Added to the vault menu: snapshot backup / verify snapshot / restore from snapshot / share an individual file inside the vault.
- Added read-only cloud (WebDAV) browsing and downloading to the Tools menu; passphrases are not written to disk.
- Batch encrypt/decrypt now supports "exclude patterns" and "skip hidden files".

### Changed
- Raised the minimum passphrase requirement to 12 characters containing 3 character classes (aligned with the CLI).

### Fixed
- Normal encryption no longer requires entering the passphrase twice (confirmation is only required when setting a passphrase for a new vault).
- The Start menu "Uninstall" now invokes the standard Windows Installer interface; the installation package no longer ships a separate uninstaller.
## [GUI-Qt 3.0.1] - 2026-10-06

### Added
- **Added "Eject disk" and "Format vault" to "Tools → Vault"** (same source as the WinUI front end, now ten entries in total): ejection uses the mounter component's `ipc-call eject`, releasing the mount point when the background process holding it exits; formatting calls the CLI's `--vault-format` to clear all files in the vault, with an irreversible-confirmation prompt and a request for the vault passphrase before execution; the vault identity and passphrase are preserved.

### Fixed
- **Files newly added to the vault not visible after mounting**: the index held by the mounting process was no longer synchronized with the disk; it now automatically reloads when `.feindex` changes, so files become visible after being encrypted into the vault without remounting.
- **Extra blank rows appearing in the progress panel**: frame rendering now leaves one column of margin to avoid cursor misalignment caused by terminal auto-wrapping, and warnings during vault ingestion are now emitted uniformly after the frame ends.

### Changed
- In concert with CLI 3.0.1: when "Add to vault" is checked during encryption, the progress panel displays multiple progress lines by the number of parallel cores (frame-style output, one line per thread).
- Version number raised to 3.0.1 in sync with the CLI.

## [GUI-Qt 3.0.0] - 2026-10-05

Expected bundled CLI version: 3.0.0.

### Added

- **Graphical operation entries for vaults**: the encryption panel adds an "Add to vault" checkbox and vault directory selection (shown only when the bundled CLI supports vaults); "Tools → Vault" provides eight entries — create vault / view files in vault / change vault passphrase / generate recovery code / recover passphrase with recovery code / mount as disk / temporarily lock / unlock again — with menu item names using plain, easy-to-understand wording; internal maintenance actions (rebuild index / re-encrypt within vault / delete recovery key) are not exposed to users. The underlying vault capabilities (random block reads, indexing, mounting, recovery keys, writable mounts) are handled by M0–M6 of the bundled CLI 3.0.0; see `../CLI/CHANGELOG.md` for details.
- **Mount as disk**: mounts the vault as a drive letter (as a directory on Linux), held by a background process; automatically locks after 1 minute of inactivity, as noted in the mount dialog. The drive letter (or directory) defaults to `Z:` and remembers the last used location — pre-filled the next time the dialog opens, kept if unchanged, and effective once changed; the vault directory also defaults to the last used location.
- **Installation package ships the WinFSP runtime**: `winfsp-x64.dll` and `launcher-x64.exe` are installed together with the mounter component. FE-Mounter statically depends on this DLL; when it is missing the process fails to start, appearing as "mounted disk unavailable" with no error message; a self-check is now performed before mounting, and when missing it directly explains the cause and prompts reinstallation.

### Changed

- **Update check shows both GUI and CLI version numbers**: both the "new version found" and "already up to date" prompts include the current GUI and bundled CLI version numbers, avoiding a mismatch where only the GUI number is visible but not the actual CLI. Synchronized in the English / Russian interfaces.
- Version number 2.1.3 → 3.0.0.
- **"Add to vault" can directly specify an existing vault**: select an existing vault directory as the target to add files into it; selecting an empty directory automatically initializes it as a new vault, and when the directory is non-empty and not yet a vault, confirmation is requested first to avoid accidentally converting a normal folder into a vault.
- **Task history records "Add to vault" and "Package as a single file"**: these two options are recorded when a task is saved and automatically restored when a task is recalled from history.

### Fixed

- **Drive letter still openable after the vault is locked**: accessing the mounted drive (`Z:`) while locked originally returned "device not ready", which could be misjudged as a retryable error and mistaken as still accessible. Now a locked state always returns "access denied": the drive letter remains and is visible, but double-clicking cannot open it and files cannot be read, truly implementing "locked means access denied".
- **"Add to vault" option immediately visible upon entering encryption mode**: previously the option appeared only after switching to another mode and back (a timing inconsistency between capability detection and settling of the UI's default action). Now visibility is recomputed once vault capability detection completes, so the option is visible as soon as encryption mode is entered.
- **"Add to vault" no longer accepts a drive letter**: a drive letter (`Z:`) is only the mounted view of the vault, not where data is actually stored; the input branch accepting drive letters has been removed. Now only real storage directories on disk are accepted (e.g. `E:\Disks`); when a drive letter is entered, the reason and what to enter are explained explicitly rather than throwing an ambiguous command-line error. The underlying CLI likewise rejects drive-letter root directories, avoiding misinterpreting a drive letter as a normal directory that would cause duplicate encryption and pollute the index.
- **1-minute idle auto-lock now actually triggers**: previously the timeout was measured from "last read/write", but the system continuously polls directories and attributes on the drive, resetting the timer each time, so the idle lock never arrived; additionally the check only ran "when there was activity", so if the user did nothing it was never checked. Now only genuine read/write/create/delete/resize operations count as "use", and merely browsing directories does not reset the timer; the mounting process also has a background timer that actively locks, independent of user actions. See the corresponding entry in `../CLI/CHANGELOG.md` for mechanism details.
- **Mount directory / drive letter are remembered**: the vault directory and drive letter used in the last mount are saved to disk, so the next time the mount dialog opens they are already filled in, with no need to browse for the directory again.
- **PQC (post-quantum) checked by default — confirmed**: in encryption mode the PQC option is checked by default; it remains enabled by default when the bundled CLI supports `pqc=1`, re-verified and confirmed in this release.

## [GUI-Qt 2.1.3] - 2026-10-04

Expected bundled CLI version: 2.9.0. Batch tasks in this release are faster and use less memory.

### Added

- **Added two actions, "Wrap key / Unwrap key"**: a new group of radio buttons appears in the action area, alongside "Generate key pair", with no separate window — reusing the existing file selection area, output passphrase, and passphrase box; just supply a 32-byte key file and select an algorithm (KWP / AES-KW / recipient public key). What is wrapped is the key, not the file content, so encryption-specific options such as encryption mode, compression, watermark, and splitting are all collapsed. When the bundled command-line program does not enable this capability, the two radio buttons are automatically greyed out.
- **Added the AES-256-GCM algorithm option**: it can now be selected both in the encryption mode and in the "File algorithm" dropdown. It depends on the CPU's AES-NI instructions; at startup it is automatically greyed out according to the command-line program's capability detection, and when unavailable it gives a clear prompt rather than letting the task fail.

### Fixed

- **"Split output" and "Package as a single container" checkboxes now look consistent**: they previously used the system default style, with borders, rounded corners, and padding differing from adjacent options, making them look like a different control. They now match "Overwrite existing files" and friends, and the unit dropdown for split size has been aligned as well.
- **The two input fields in the key-wrapping section no longer look like foreign controls**: the key file and output path fields still used the system default style, with borders, rounded corners, and background differing from other fields in the same row. They now match "Output passphrase" / "Key file" and friends; the watermark private key field has been aligned too, as it was similarly out of step.
- **"Compress data" no longer stays permanently greyed out when command-line detection occasionally fails**: the compression toggle was previously enabled only when detection succeeded; if the detection process failed to complete (blocked by antivirus or startup timeout), the toggle stayed unclickable. Since compression is a core capability of the command-line program supported in all versions, it is now disabled only when support is explicitly declared absent, and a startup-failure fallback has been added so occasional detection failures no longer affect usage.
- **"Add to vault" with a mounted drive letter now resolves correctly to the storage directory**: the UI previously passed the drive letter (e.g. `Z:`) verbatim to the command line, which new CLI versions reject with an error. The UI now remembers the "drive letter → storage directory" mapping for each mount and automatically resolves a drive letter back to the real vault directory before dispatch. The directory field hint is changed to "Vault storage directory (e.g. E:\Disks); you may also enter a drive letter previously mounted by this program (e.g. Z:)".
- **Files visible after mounting and directly openable/executable**: depends on fixes to the shared mounter component (FE-Mounter); see the Fixed entries of the same version in `../CLI/CHANGELOG.md`.

### Changed

- **Bundled command-line program upgraded to 2.9.0**.
- **Faster, memory-efficient batch encrypt/decrypt**: the GUI's batch tasks use the same command-line core. This release schedules "passphrase derivation" and "data encryption/decryption" as two separate stages, no longer having a dozen threads compete for derivation slots, while capping concurrency in the derivation stage. In tests, batch encryption of 8 files of 64MB dropped from 3.4 s to 2.5 s, and peak memory fell from about 1.5 GB to about 523 MB.
- **Bundled updater tightens transfer security**: the built-in automatic updater (Updater) uses HTTPS only (no longer accepting plaintext `http`, eliminating downgrade bypass); when following GitHub 302 redirects, the whitelist is re-checked at every hop; on Windows, when the certificate revocation list is unreachable due to network conditions and the handshake fails, it automatically relaxes and retries once (certificate chain and domain validation remain in force); and installation is always refused when the caller provides no SHA256 digest. See `../Updater/CHANGELOG.md` for the full entry.
- **Packaging toggle probed before dispatch**: built-in CLI detection (`--features`) adds a `pack` item. When the bundled CLI does not support `--pack` (before 2.8.0), the UI hides the "Package as a single file" checkbox and clears its checked state, no longer sending the unrecognized `-p` to an old CLI and causing the whole task to be rejected.
- **Options are no longer always stacked vertically in English/Russian**: the action area and option rows previously decided orientation based solely on language, so English and Russian displayed line by line even when the window was wide enough. The required width for a whole row is now measured, and if it fits the options are laid out horizontally; on first display, after widening the window, and after switching language, the decision is recomputed from the real width (no longer forcing vertical layout up front).

## [GUI-Qt 2.1.2] - 2026-10-03

Bundled CLI 2.8.0. This release also cleans up outdated old programs in the installation directory each time the command-line program is probed, so they do not accumulate and take up space.

### Added

- **Split-size field no longer obscures the entered number**: the increment/decrement buttons to the right of the numeric field overlapped the input area, hiding typed characters; additionally the "MB" suffix was fixed, so selecting GB / TB still displayed MB. The buttons have now been moved outside the input area, the field widened, and the unit is determined solely by the dropdown.
- **Split output**: the option row adds "Split output"; when checked, enter the split size and unit (MB / GB / TB), and the ciphertext is split into multiple parts such as `.001` and `.002`, convenient for FAT32, email attachments, or segmented uploads; for decryption any part will do, as the command line automatically finds and merges all parts of the same group. Unchecked by default, with behavior unchanged.
- **Automatic cleanup of old command-line programs**: the command-line program's filename includes its version number, so each new installation adds another copy to the directory, all lingering and wasting space. Now, each time the command-line program is detected, copies in the directory whose version is lower than the target version are deleted; the same version and newer versions are left untouched, and versions you manually replaced are never mistakenly deleted.
- **Package as a single container**: the option row adds "Package as a single container", collecting an entire directory tree or a batch of files into a single `.ptd`, which automatically expands back to the original directory structure on decryption. Source files are left unchanged.
- **Prompt dialog when the command line asks "Continue?"**: when the command line encountered prompts such as "overwrite existing files?", the UI previously did not respond, so the task exited immediately with code 1. Now the UI reads exactly what the command line is asking and presents the options in a dialog; after you answer, it continues.
- **Ask before deleting source directories**: when the input contains directories and Delete / Secure wipe / Move to recycle bin is selected, the directories to be deleted are listed for confirmation before running (more than 5 are collapsed into "N others"); cancelling does nothing. Choosing "Keep source files" causes no interruption.

### Fixed

- **No longer self-judging as "no" when the command line asks for an answer**: the passphrase was fed via standard input, and the input channel was closed after writing; when the command line then asked whether to continue, it read "no input" and treated it as a "no" answer, exiting. A separate response channel is now used between the UI and the command line, so Q&A is no longer affected by the passphrase channel.

### Changed

- **"Delete source directory" prompt now matches the actual action**: what is actually deleted is the files inside the directory while the directory itself remains (with the default output to the source directory, the ciphertext lands inside it so the directory is not empty), yet the prompt read "the source directory will be deleted", making it easy to think the whole directory tree would be removed root and all. It now accurately states "files in the source directory will be ... (the directory itself is preserved)".

## [GUI-Qt 2.1.1] - 2026-10-02

Bundled CLI 2.7.1. This release adds preview decryption, moves theme switching into the "View" menu with follow-system support, fills in missing English and Russian translations, fixes horizontal overflow of long text, and tightens weak-passphrase detection for Chinese.

### Added

- **Preview decryption**: a "Preview..." button is added next to the file list; after selecting a ciphertext and entering the passphrase, the first several bytes of the content are shown in a new window without actually decrypting a file; supports consecutive viewing with "Next file", and the byte count is adjustable.
- **Theme switching moved into the "View" menu**: the theme dropdown and "View Settings" button previously crowded into the top-right of the title bar are both moved into the "View" menu, and a "Follow system" option is added (automatically following system theme changes), consistent with the WinUI version.
- **National Day color scheme neutralized**: background colors at all layers are no longer red-tinted; red is used only for accents, layering relies on lightness differences and outlines, and white text on red backgrounds is clearer.

### Fixed

- **English and Russian interfaces completed**: action names in task history (encrypt / decrypt / batch encrypt / batch decrypt / generate key pair / derive passphrase / export public key) no longer display Chinese in the two foreign languages; new strings such as post-quantum PQC, use X448 curve, signature watermark, and compression level have received English translations.
- **Long text no longer pushes out of the window horizontally**: in English / Russian modes the three rows (actions, key management, options) automatically switch to vertical arrangement with word wrapping.
- **"CLI program found" line-break fix**: the line-break escape in the prompt was written as `/n`, which actually joined the text into one line.
- **Weak Chinese passphrases no longer accepted**: previously any passphrase containing non-ASCII characters was automatically considered acceptable, so a passphrase repeating the same Chinese character could pass; now non-ASCII counts as only one character class, and passphrases consisting entirely of identical characters are always rejected.
- **English / Russian translations added for passphrase strength hints**: strength levels, character classes, and weak-passphrase messages were previously not included in the translation files and appeared in Chinese in the English interface.
- **Task-completion dialog appears only once**: previously a message box appeared again after the summary dialog was closed.
- **Temporary files cleaned up when the task ends**: the recipient public-key temporary file and statistics JSON previously waited until the window closed or the next invocation to be deleted.
- **Auto-downloaded CLI directly runnable on Linux**: previously the execute bit was not set during installation, so the downloaded CLI could not run (Windows unaffected).
- **Build Qt version requirement corrected to 6.3**: the code uses encoding APIs available only in 6.3; it was previously declared as 6.2, causing build failures in a 6.2 environment.

## [GUI-Qt 2.1.0] - 2026-10-02

Bundled CLI 2.7.0. This release integrates post-quantum cryptography, signature watermarks, SM4-GCM, and the X448 curve into the interface, adds a one-click CLI download entry, and fixes a number of option-display and command-assembly issues. Encryption modes, argument order, and prompt text are kept consistent with the Windows version.

### Added

- **Post-quantum toggle**: the "Options" row adds a "Post-quantum PQC" checkbox, enabled by default — asymmetric recipients use a "X25519 + ML-KEM-768" hybrid key, and watermark signatures use ML-DSA-65; unchecking returns to the classic X25519 / X448 + RSA path. The toggle is automatically greyed out when the current CLI does not support it.
- **Signature watermark**: adds a "Signature watermark" checkbox; when checked, a signing-key row appears where you can paste key content or use "Browse..." to read a key file. Encryption works without a key, only writing an unsigned watermark record.
- **Watermark key never appears in the UI**: the signing key is entered in a passphrase box without echoing plaintext; key arguments in the command preview are always shown as `<private-key>`; history records store only a placeholder, and restoring a task from history requires re-entering it.
- **File algorithm dropdown**: when "X25519 asymmetric" is selected, a "File algorithm:" dropdown appears to the right of the mode box (XChaCha20-Poly1305 / AEGIS-256 / SM4-GCM), specifying the encryption strength of the file itself, while the asymmetric part only protects the session key.
- **SM4-GCM algorithm**: the encryption mode dropdown adds "SM4-GCM". When the current CLI does not support it, the item is disabled and falls back to XChaCha20, with a prompt before running.
- **Use X448 curve**: adds a checkbox of the same name; when checked, asymmetric encapsulation and "Generate key pair" use the X448 curve; during decryption it is matched automatically from the recipient entries in the container, requiring no setting.
- **Recipients support ML-KEM and X448 public keys**: the recipient field accepts multiple public keys separated by commas; in addition to `age1...`, strings beginning with `MLKEM1-` and `X448-` are also recognized.
- **New fields in task history**: history now stores post-quantum, watermark, watermark key, and file algorithm; old records are read with default values, and all are restored when a task is recalled from history.
- **One-click CLI download**: "Tools → Download CLI..." fetches the bundled CLI for the current version, verifies SHA256 after download and replaces it automatically, then re-probes when complete.
- **MSI installer provided for the Windows version**: `GUI-Qt/installer/` (a WiX v4 project) produces `FileEncryptorGUI-<version>-Qt-Windows.msi`, installing the main program and updater together into `Program Files\FileEncryptor (Qt)`, with Start menu and desktop shortcuts, automatically replacing the old version on upgrade. The Qt and WinUI versions install into separate directories, so both can coexist on the same machine without overwriting each other; the version number shares a single source with the program version, requiring a single edit in the wixproj. The MSI project is included in the VS solution (under `/GUI-Qt/`); right-click "Build" to produce the installer without manually building Qt first; from the command line use `dotnet build` on `GUI-Qt/installer/FileEncryptorGUI.Installer.wixproj`.

### Changed

- **Options area rearranged**: the three checkboxes (post-quantum, signature watermark, use X448) are placed on the same row as "Force overwrite" / "Generate checksum file", instead of each occupying its own row.
- **Encryption mode standardized as "X25519 asymmetric"**: the curve is determined by the "Use X448" checkbox.
- **Default window 16:9**: the main window's default size is 1351×759 (height derived from width at 16:9).
- **Fixed argument dispatch order**: action → output directory → source file handling → encryption mode → compression → post-quantum → watermark → checksum file → recipient → input paths; switch-type arguments are uniformly placed before `--` so they are not mistaken for filenames.
- **Command preview format**: options are not quoted, while values are always quoted (including pure numbers).
- **Hints condensed to one sentence**: hover hints for compression, compression level, source file handling, checksum file, key rotation, etc. are condensed to a single sentence explaining what each switch does.
- **Asymmetric group layout**: when exporting a public key, the title, private-key row, and description are in the same group, with no large gap between the two blocks.
- **Downloads restricted to the four official GitHub domains**.
- **Bundled CLI version tracking updated to 2.7.0**.

### Fixed

- **Decryption no longer requires selecting an encryption mode first**: decryption and batch decryption now only require filling in the "Private key file" to decrypt `.ptd`; when entering decryption, if the mode box is on "Asymmetric" it automatically switches back to XChaCha20, so the next symmetric decryption still prompts for the passphrase. If no private key is entered, a prompt appears before running.
- **"Encryption mode" and "Compression" no longer leave label-only empty rows**: when selecting "Generate key pair / Derive passphrase / Export public key" or entering decryption, the whole row is collapsed along with its label.
- **Unused options hidden under decryption and key management**: source file handling, compression, generate checksum file, and signature watermark appear only during encryption; previously they were displayed but unclickable.
- **Compression works for asymmetric too**: the CLI already supports asymmetric compression, but the UI previously excluded it; the checkbox is disabled when the current CLI does not support compression.
- **Asymmetric group title no longer overlaps content**: the group height matches other field rows, and the width still spans the full row.
- **"CLI not found" dialog layout**: the cross icon and the two-line description are on the same line; the "Details" and "Detection results:" subheadings are removed, and the preset filename, program directory, and environment-variable notes are laid out as plain body text.
- **"Key rotation" and "Browse..." button styles** unified with the other buttons.
- **Update check no longer spins forever**: if the check request does not return within 60 seconds or the download within 5 minutes, the updater process is terminated and a prompt is shown; if the updater process itself fails to start (file missing or blocked), a prompt appears immediately instead of merely waiting for its exit signal.
- **Check failures now show the reason**: network unreachable, DNS resolution failure, connection timeout, TLS certificate, GitHub rate limiting, no matching release, download domain not allowed, and other cases each have corresponding explanations, along with the raw information returned by the updater; a clear prompt is also given when the updater outputs no result at all.
- **Download verified by file size**: the file size obtained from the update result is passed to the updater and compared after writing to disk, avoiding treating an error page or truncated file as the installer when SHA256 is absent.
- **Line-break typo in the English interface**: the translation of "CLI program found" wrote the line break as the literal `/n`; it is now a proper line break.
- **Text no longer clipped in English / Russian**: the controls in the "Actions", "Key management", and "Options" rows are much longer in English and Russian than in Chinese, so horizontal layout overflowed the column width; non-Chinese interfaces now use one control per row so text is fully visible, while Chinese keeps a single row.

## [GUI-Qt 2.0.3] - 2026-09-30

Bundled CLI 2.4.5. This release integrates the automatic updater and a multilingual framework, adds a holiday-window-limited color scheme, and rearranges the menu bar according to desktop conventions.

### Added

- **Automatic updater (integrates Updates/009)**: adds a "About → Check for updates..." menu item that calls the `Updater` tool to query the latest version from GitHub Releases (matching assets by GUI framework/platform: Qt/Windows → `*Qt*Windows*.exe`, Qt/Linux → `*Qt*Linux`), supports downloading and installing after SHA256 verification, with real-time progress shown in a progress dialog. Implemented with a statically linked bundled libcurl (Windows Schannel / Linux OpenSSL TLS) plus a built-in pure C++ SHA-256 and minimal JSON parser, with zero external dynamic library dependencies (see `../Updater/CHANGELOG.md`).
- **Multilingual (integrates Updates/007 i18n, zh-CN / en-US)**: all UI text is extracted with Qt Linguist (lupdate); the English translation is compiled into `translations/gui_en_US.qm` and embedded in the binary via qrc (to prevent tampering with external translation files); the first launch follows the system language (zh* → Chinese, otherwise English), and missing translations automatically fall back to the Chinese source text.
- **"Tools → Language" submenu**: radio choices of Simplified Chinese (default) / English; switching saves the setting and prompts "Restart now / Later", taking effect globally and consistently after restart (Qt Widgets does not automatically refresh already-constructed text, so restarting is the way to switch globally and consistently).
- **Holiday-window-limited color scheme (automatically enabled each year from 10/1–10/7)**: during the holiday window the entire interface switches to a Chinese national flag red palette — main window `#F7DDD9`, section panels `#F0C4BE` (semi-transparent to let a custom background image show through), input fields `#FDEEEC`, buttons and dropdowns `#F2BDB5`, borders `#D99A92`, body text `#3A1512`, with selection highlight in flag red `#DE2910`; dark mode uses corresponding deep flag reds (`#3A1210` / `#4A1A16` / `#2A0E0C` / `#5C2222`). Colors are provided uniformly by `ThemeManager::ui()`, with palettes, stylesheets, and HTML content sharing the same source to avoid drift between two hardcoded places; outside the holiday window everything returns fully to the original neutral gray-white and section backgrounds become transparent. Only the main tones are overridden; semantic colors such as the passphrase-strength bar and warning values remain unchanged to avoid misreading information. Determined at startup; crossing midnight requires a restart.
- **Russian (Русский) interface translation**: adds `translations/gui_ru_RU.ts` (281 entries, all translated) and the compiled artifact `gui_ru_RU.qm` (embedded in the binary via qrc to prevent tampering with external files); the "Tools → Language" submenu adds a `Русский` radio choice, effective globally after restart; the switching prompt (Language / Restart now / Later) is likewise translated into Russian.

### Changed

- **Menu bar fully consistent with the WinUI version**: the order is set to Edit → View → Tools → About (functional items first, informational items last). A new "View (\&V) → View Settings..." menu item is added, sharing its source with the existing top-bar view-settings button; the former "Help" menu is merged into "About", with Check for updates placed before Acknowledgments and the README summary; Task History remains first in "Tools".
- **Bundled CLI version tracking 2.4.4 → 2.4.5**: `FileEncryptorLocator::version()` and the download tag (`GUI2.0.3_CLI2.4.5`) are updated with the CLI; the new National Day greeting output on the CLI side is documented in `../CLI/CHANGELOG.md`.
- **English version of the README summary**: the summary dialog body was previously fixed in Chinese, producing mixed Chinese/English in the English interface. It now switches the entire Chinese/English template according to the current language (title, core features, command-line usage, key-source priority, license, and footnote), with English wording consistent with the WinUI version's translation.
- **Holiday coloring for main action buttons**: the Run / Cancel buttons use the red palette during the holiday window (Run light `#C0392B` / dark `#DE2910`, Cancel light `#8A1E13` / dark `#7A1A12`), distinguished by lightness rather than green/red contrast; other buttons, option boxes, scrollbars (handle / hover) and disabled-state text are included in the same palette, so no gray or green blocks remain during the holiday window.

### Fixed

- **Residual Chinese in the English interface (passphrase strength / task history / update prompts)**: the strength levels (not entered / weak / medium / strong), character classes, detailed descriptions and two failure reasons in `PasswordStrength`, the seven action names and three history read/write errors in `TaskHistory`, and the "Download and install now?" update prompt were all hardcoded Chinese. All now use translations (new `PasswordStrength` and `TaskHistory` translation contexts), with the English interface showing `Weak / Medium / Strong`, `Length %1 | character types %2 | entropy ~%3 bits | %4`, `Passphrase too short (at least %1 characters).`, etc.
- **English action names no longer include CLI arguments**: actions in task history were originally in a form with arguments such as "Batch encrypt (-be)", which when literally translated became `Batch encrypt (-be)`. English now keeps only the action itself (`Batch encrypt` / `Decrypt` / `Generate key pair` / `Derive passphrase` / `Export public key`), while the Chinese interface retains the argument suffix.
- **History action names regenerated in the current language**: `TaskHistory::fromJson()` previously reused the stored `actionLabel` (the language at write time), so after switching languages old and new records mixed Chinese and English. They are now always regenerated from the action key, keeping the history list consistent in language across switches.
- **Command preview still Chinese in the English interface**: the `>>> 命令预览: ` prefix and the output area's `--- 执行开始 ---` and `--- 密钥轮换（载荷密文不动） ---` were three hardcoded Chinese strings not passed through translation; likewise the recipient count (` %1 个收件人`) and key-source notes (`[派生密码经 stdin 注入]` / `[私钥来自 -k 文件]`) concatenated in `CliArgBuilder::buildPreview()`, while two other notes in the same function were in English, producing mixed text. All are now translated (Chinese source + English translation; the Chinese interface remains unchanged), with the English interface showing `>>> Command preview: ...` / `--- Starting execution ---` / `--- Key rotation (payload ciphertext unchanged) ---` / ` N recipients` / `[password via stdin]`, etc.
- **Theme preference lost after restart (always occurs after a language switch)**: `ThemeManager::persist()` wrote enum values (`Light=0` / `Dark=1`), while `load()` interpreted them per the earlier "1=light / 2=dark" scheme, so dark stored and read back was always light. Switching language requires a restart, so it appeared as "theme reverts to default after switching language". It now stores the strings `dark` / `light` (numeric meanings had drifted; strings are unambiguous) and treats legacy numeric values 1 / 2 as dark.
- **Acknowledgments dialog still Chinese in the English interface**: the body was hardcoded Chinese HTML (roles, link text, libsodium description), inconsistent with the already-translated window title. It now switches the entire Chinese/English template by current language (Development / Testing / Promotion, Homepage / Sponsor, closing note), with contributor names kept as-is and English wording consistent with the WinUI version's translation.
- **English wording of the National Day greeting**: `ThemeManager::birthdayMessage()` previously always output Chinese. It now switches by current language, with English uniformly `Happy <age>th Birthday to the People's Republic of China! May it always prosper!` (word-for-word consistent with the WinUI version's translation), while Chinese keeps "祝祖国…岁生日快乐！永远繁荣昌盛！".
- **CLI download only accepts the exact bundled version**: previously, when the exact version was unavailable, it fell back to the highest compatible package, which might not be the bundled version. Now only the `GUI<GUI version>_CLI<CLI version>` tag is accepted; if not found, the required specific tag is stated and the download is aborted.
- **Expected CLI version follows the actual artifact**: `FileEncryptorLocator::version()` and the download tag previously stayed at an old version, mismatching the `FileEncryptorCLI-2.4.4-cmd-Windows.exe` actually produced by CMake; the "CLI not found" dialog would fail to recognize it or download the wrong version. Now candidate filenames and the download tag are both derived uniformly from `version()`, automatically hitting the real asset.
- **Command preview notes switch with the interface language**: note strings such as `[password via stdin]` / `[private key from -k file]` in `CliArgBuilder::buildPreview()` were changed to inline literals `QCoreApplication::translate("CliArgBuilder", "...")` (previously forwarded via helper-function variables, which `lupdate` could not extract); after completing the English and Russian translations, all three interfaces zh / en / ru display correctly.
- **"简体中文" menu item is no longer translated**: the language option always displays in its own name, changed to the literal `简体中文` (consistent with English / Русский), so it is no longer translated into other languages under any interface language.
- **Default window changed to 16:9**: the main window's default size changed from `1200×760` to `1351×760` (height unchanged, width calculated at 16:9), effective on first launch and when no saved geometry exists.
- **Command preview no longer leaks private-key plaintext**: when writing the watermark private-key temporary file failed and it fell back to writing PEM plaintext, the preview concatenated the private key body verbatim. Now, whenever a value itself is key material (containing `PRIVATE KEY`) or immediately follows `--wm-sign` / `--wm-verify`, only `<private-key>` is shown.

## [GUI-Qt 2.0.2] - 2026-09-27

Bundled CLI 2.4.4. This release focuses on security audit remediation, tightening permissions and integrity checks for temporary files and the download chain.

### Fixed

- **Key-rotation temporary passphrase file**: when writing the new passphrase to a temporary file, permissions are explicitly tightened to owner-read/write only, and an unpredictable filename randomly generated by the OS is used; it is deleted immediately when the task ends, is cancelled, or the window closes, avoiding plaintext new passphrases lingering in the shared temp directory.
- **Automatic CLI download integrity check**: when downloading the CLI binary, only GitHub's official download domains are allowed; it is first written to a hidden temporary file in the same directory as the program, and only after the SHA256 digest provided with the Release is compared successfully is it atomically moved to the target path; when the digest is missing, verification is skipped with a UI prompt, and a mismatch refuses installation.
- **Passphrase temporary buffer zeroing**: the temporary UTF-8 byte buffer in the passphrase dialog now uses byte-by-byte secure zeroing that cannot be optimized away by the compiler, avoiding passphrase residue on the heap.
- **Task history file permissions**: the task history file is tightened to owner-read/write only and the history directory to owner-access only, preventing other users on the same machine from reading recorded input-file and private-key paths.
- **Temporary file naming**: multi-recipient public-key files and batch statistics files now use randomly generated temporary filenames instead of the previous fixed process-ID template, reducing the risk of symlink squatting in the shared temp directory.
- **Task history trimming direction**: fixed the issue where, when history exceeded its limit, the oldest records were wrongly kept and new records were trimmed instead; the most recent records are now correctly retained.

> Note: before being converted to a byte buffer, the passphrase briefly exists in Qt's internal string objects, and Qt provides no secure-erase interface; this is an inherent limitation of the GUI layer, noted in code comments.

## [GUI-Qt 2.0.1] - 2026-09-27

Bundled CLI 2.4.4. This release completes task-completion feedback and the CLI acquisition experience, unifies the About page format, and fixes several UI details.

### Added

- **Task-completion notification**: when a batch task ends, if the main window has focus a summary dialog appears (elapsed time, average speed, post-encryption size); if the window is in the background, a desktop notification is sent via the system tray, without interrupting current work.
- **CLI download entry**: when no CLI is detected, a download button is added to the dialog, automatically searching GitHub Releases for the latest CLI asset matching the current GUI version and downloading it, with no need to find the page manually.

### Changed
- **About dialog**: the layout and content of the Acknowledgments and README summary pages are aligned with the WinUI version.
- **Compress data option**: changed from a plain-text appearance to a checkable style consistent with other options.
- **Artifact naming**: the framework identifier `-Qt` is moved before the platform identifier, in the format `FileEncryptorGUI-<version>-Qt-<platform>`.
- **Version number**: raised to 2.0.1, with expected bundled CLI version 2.4.3.

## [GUI-Qt 2.0.0] - 2026-09-26 (aligned with the Windows-side WinUI version number)

The version number is aligned with the Windows side (WinUI 3), and the framework identifier is added to artifact names (expected bundled CLI version 2.4.2).

### Changed
- **Version number**: raised to 2.0.0.
- **Artifact naming**: the Linux executable is changed to `FileEncryptorGUI-2.0.0-Qt-Linux`, and the DEB/RPM package name to `file-encryptor-gui-qt`.

## [GUI-Qt 1.4.1] - 2026-09-25

Performance and code-quality optimizations of the GUI itself (expected bundled CLI version remains 2.4.1).

### Performance
- **Unbounded output-area growth limited**: the pseudo-cmd output document sets `setMaximumBlockCount(5000)`, so long batch tasks no longer accumulate text indefinitely and slow down rendering.
- **Asynchronous CLI capability probing**: `probeZstdSupport` changed from synchronous `waitForFinished` on the main thread to the QProcess `finished` signal plus a single-shot 1s timeout timer, avoiding UI stalls (previously a 3s timeout plus kill wait, now 1s).
- **Directory scan cache changed to a shared snapshot**: the `scanInputs` parameter changed from pass-by-value `QHash` to `shared_ptr<const QHash>`, incrementing only the reference count each round instead of copying the whole table (the snapshot is immutable, with no race).
- **Process cleanup wait reduced to 200ms**: `ProcessCommandExecutor::cleanup`'s `waitForFinished(1000)` is reduced to 200ms, limiting blocking on cancel/destruct paths.

### Fixed
- **Progress-frame anchor resilient to trimming**: `renderFrameLine` now uses a `QTextBlock` handle to anchor the frame's first block (automatically moving forward as the document is trimmed, falling back to appending if the block is removed), fixing ghost/duplicate frames caused by character-offset anchors becoming invalid after `setMaximumBlockCount` trimming.
- **Recipient temporary files written only at runtime**: `resolveRecipients` moved from `collectOptions` (which includes pending scan calls) to `onRunClicked` at runtime, avoiding leftover temporary public-key files outside of runs; the preview shows "N recipients" instead of the temporary file path when there are multiple recipients.

### Refactored
- **`secure_zero` extracted to a common header** (new `src/secure_zero.h`), shared by `MainWindow` and `PasswordDialog`, eliminating two duplicate implementations.
- **`applyPanelTransparency` extracts a common field QSS template** `fieldCss`, so input/output/numeric fields reuse the same base style.
- **`AboutDialogs` switched to named parameters** (`%{bodyFg}`, etc.) instead of positional placeholders `%1..%7`, improving maintainability.
- **`TaskHistory::append` automatically calls `prune(1000)`** to control history size; removed the redundant `d.isEmpty()` check in `filePath()`.
- **`closeEvent` fallbacks to cleaning up `m_rewrapTempKey`** (no leftover temporary key file when rotation is closed mid-way).

### Build
- Linux builds, like the CLI's, now automatically copy the canonically named binary to `out/Ubuntu-26.04/build/linux-release/bin/` after linking, and run cpack to produce DEB/RPM into `out/packages/`, with no need to enter the build directory and run cpack manually. When building via VS+WSL, artifacts land directly in a visible directory on the E drive.
- Qt6 search paths are now separated by platform: Windows uses `../third_party/smelibs` in the repository, while WSL/Linux prefers `/opt/smelibs` (falling back to system Qt if absent). Previously both used the same Windows path, causing WSL to pick up moc.exe mistakenly and fail the build.
- CPack configuration is no longer wrapped in `if(UNIX)`, consistent with the CLI; `install()` adds execute permission so the installed binary runs directly.
- CMakePresets adds `windows-vs2026-release` / `windows-vs2026-debug`; with VS2026's Open Folder, selecting these presets builds and debugs directly without going through Ninja.

## [GUI-Qt 1.4.0] - 2026-09-24

Bundled CLI 2.4.0: adds a key-rotation interface, secure source-file handling options, an AEGIS-256 non-interactive popup warning, and real-time batch progress, and fixes several issues in the decryption flow.

### Added
- **"Key rotation (Rewrap)" action**: a "Key rotation" button is added to the Run button row, popping up the old-passphrase and new-passphrase input boxes in sequence; both are passed to the CLI's `--rewrap` via a temporary key file (the payload is untouched, only the DEK is rewrapped); the temporary file is deleted after the run.
- **Source-file handling option group**: under the encryption action, adds "Handle source files after encryption" — options are "Keep", "Move to recycle bin", and "Secure wipe". These correspond to the CLI's `--recycle-source` / `--wipe-source` ("Keep" uses `-de` for direct deletion).
- **AEGIS-256 non-interactive popup warning**: when AEGIS-256 is selected but local `--features` detection finds `aegis=0`, a `QMessageBox::warning` appears before starting, explicitly stating "the current CPU does not support AES-NI; AEGIS-256 will be very slow and has weak side-channel resistance; please use XChaCha20 instead", and the task is aborted; consistent with the CLI's non-interactive "explicitly refuse, do not auto-downgrade" behavior.
- **zstd compression toggle decoupled from level**: checking "Compress (zstd)" dispatches the boolean switch `-zstd` (with no argument value, corresponding to the CLI's new boolean alias), and `--compression-level <N>` is appended only when the level is non-default. Previously only the value-type `--compression-level` was dispatched and no boolean switch existed, so a "switch-type compression argument" could not be expressed on the GUI side.
- **Real-time status-bar counter (persistently on the right)**: during execution it refreshes in real time with "Current: `<file>` | Done `<x>/<y>` | Skipped `<n>` | Failed `<n>`"; it parses the last line of the CLI batch progress frame `FILES done/total SKIP n FAIL n` and per-thread slot lines (current file), as well as the single-file-mode lines `Encrypting:/Decrypting:`, `Skipped:`, `Failed: ... (skipped, continuing ...)`, `Skipped N non-.ptd file(s)`; when idle it shows "Pending: N files / size" (reusing `EtaEstimator::formatBytes`).
- **Asynchronous directory-size counting**: `recomputePending()` changed to "debounced registration + `QtConcurrent` worker-thread recursive scan", adding `QFutureWatcher<ScanResult>`, a `std::shared_ptr<std::atomic<bool>>` cross-thread cancellation flag, and a per-input-path directory scan result cache `m_dirCache`; high-frequency input changes such as checking/unchecking items are merged by 180ms debounce into one scan, and cache hits are reused directly without repeatedly traversing the whole directory recursively (previously a synchronous scan of a directory with tens of thousands of files froze the UI for hundreds of milliseconds or more).
- **Throttled rendering of batch progress frames**: the CLI emits a frame every 40ms, and the GUI merges them into one render about every 120ms (`m_frameTimer` single-shot 120ms), avoiding high-frequency full-frame replacement plus scrolling slowing the UI (appearing as "the program is running but the UI is unresponsive for ages").

### Fixed
- **Command preview not refreshing / stopping refresh**: `refreshCommandPreview()` previously used "whether output-area text starts with `>>>`" as a text-sniffing criterion; once non-preview content landed in the output area first (e.g. a task-history write-failure warning), the preview stopped refreshing permanently. It now always redraws the whole preview outside of the running state.
- **`updateAsymVisibility()` no longer misses a refresh**: this function changes state affecting argv — compression-row visibility, mode, action, etc. — but does not itself trigger a preview redraw, so each call site had to add one; "Manually retry CLI detection" missed it, leaving the preview showing the old path after relocating the CLI. It now uniformly triggers `refreshCommandPreview()` once at the end of the function.
- **Decryption failure does not interrupt the whole batch and is visible in real time**: for a file with a wrong passphrase, the CLI prints a red `Failed: ... (skipped, continuing with remaining files)` and continues with subsequent files; the GUI increments the "Failed" count in real time, no longer making the UI appear frozen.
- **Final-state summary at task end**: `onCommandFinished` flushes the last throttled frame before wrapping up and appends `(done x / skipped y / failed z)` to the summary line; after the source-file set changes (some deleted/moved to recycle bin), the scan cache is invalidated and the pending size is recounted.
- **Task-history persisted count takes precedence**: `filesDone` prefers the precise frame/per-file count (`m_doneFiles`), falling back to the file-start marker count when no frames are present.

### Changed
- **Version raised to 1.4.0** (expected bundled CLI version synchronized to 2.4.0).
- Linking adds `Qt6::Concurrent` (a static library distributed with `third_party/smelibs`); `find_package` adds the `Concurrent` component.
- `MainWindow`'s destructor sets the scan cancellation flag before `waitForFinished()`, preventing worker threads from accessing freed objects after window destruction.

## [GUI-Qt 1.3.0] - 2026-09-19

This release refactors the presentation of batch progress and retires the key-library GUI (the function is now handled by the CLI key library's `-L`), with bundled CLI 2.3.0.

### Added
- **Batch progress panel fixed at the top of the pseudo-command-line area**: adds `BatchProgressPanel` (a standalone file corresponding one-to-one with the CLI's `core/progress_frame.cpp` formatting and column-width algorithms), visible only in batch modes (`-be` / `-bd`), fixed at the upper part of the output area. Its summary line + per-thread line structure is fully consistent with the CLI terminal frames: field order, separators (` | `), adaptive units (B / KB / MB / GB / TB) and idle-line placeholders are all aligned; the GUI renders the CLI's progress frames as whole frames directly (without putting them in the output area, avoiding screen flooding).
- **Extension convergence (consistent with the CLI)**: task history `tasks.jsonl` → `tasks.log`, key-library index `library.yml`; the config file is searched as `fileencryptor.yml` per CLI behavior (with fallback to the old `fileencryptor.yaml` when reading).
- **YAML file suffix reverted to `.yaml` (in sync with the CLI)**: the config-edit entry prefers `fileencryptor.yaml`, and newly written default configs also use `.yaml` (the old `.yml` name remains readable for compatibility).
- **"Generate checksum file (--sha256)" option**: the encryption action dispatches `--sha256` to the CLI, generating a `<output name>.ptd.sha256` checksum file on success (the CLI-side suffix is restored in sync); the decryption action does not dispatch it.
- **Directory input automatically switches to batch**: when a directory is added (via drag-and-drop or selection) under a single-file action (`-e` / `-d`), it automatically switches to the corresponding batch action (`-be` / `-bd`) with a prompt, avoiding the CLI rejecting the whole task due to directory input.
- **Task-history replay restores input paths**: history records save the original paths of input files/folders, and on replay (double-click to refill) they are restored to their original positions in the input list so the command is complete and ready; old records have no path field, with behavior unchanged.
- **Compression-row visibility logic and level-field availability fixed**: the row's leading title "Compress (zstd)" was previously not included in visibility logic and remained displayed under decryption / batch decryption / key actions; now the whole row (title + checkbox + level field) is shown only for "Encrypt / Batch encrypt" (symmetric mode); the level field is no longer disabled by the checked state or zstd detection result — as long as the row is visible it can be typed into directly (when the CLI lacks zstd, only a tooltip hints at it, with argument dispatch handled by `CliArgBuilder` as a fallback); the numeric field's up/down buttons are removed, keeping typing and keyboard ↑/↓ fine-tuning, with styling consistent with input fields.
- **zstd compression toggle + level selection**: a "Compress (zstd)" row is added in the center (a `-z` checkbox + level SpinBox, range `-5..22`, default 3, matching the CLI's `--compression-level` range: 1..22 normal / -1..-5 fast). Shown only for symmetric encryption actions; automatically hidden for decryption / asymmetric / key actions (including the row title). At startup and manual CLI-detection retries, zstd capability is probed via `FileEncryptorCLI --features` (parsing `zstd=1/0`); when the CLI lacks zstd, a tooltip suggests changing the CLI (the control remains usable, and the compression argument is not dispatched). When checked, `CliArgBuilder` dispatches `--compression-level <N>` to the CLI only in the "symmetric + encryption" scenario (also shown in the command preview, with pure integer values unquoted), double-safeguarded with the CLI's validation rules.

### Changed
- **Tools menu trimmed to "Task History"**: the "Key Library Management" and "Batch ETA" items are removed. Batch ETA is no longer part of the task list, being presented in real time by the batch progress panel in the upper area; the task-history panel no longer embeds an ETA estimation section.
- **Batch progress frames embedded in the pseudo-cmd output area (standalone panel retired)**: frame-style progress (summary line + one line per thread) is written directly into the pseudo-cmd output stream, refreshed frame by frame as execution proceeds, instead of being rendered in a separate `BatchProgressPanel` above the output area; the idle state no longer shows a "TOTAL 0 B / ETA --:--" placeholder line, and progress appears only during execution. Frame positioning uses document character ranges (self-checking the first character of the frame before replacement and automatically falling back to appending if invalid), avoiding cursor anchors drifting with text edits and causing ever more progress lines; frame blocks are separated from subsequent normal output by newlines, and the COLUMNS frame width is injected according to the output area's monospace character width.
- **Pseudo-cmd scrollbar style**: some stylesheet rules for the output box caused `QAbstractScrollArea`'s native scrollbar to degrade to stylesheet-primitive rendering (on Windows appearing as overlapping slider and arrow buttons); the scrollbar style is now explicitly taken over: arrow buttons are removed, only a rounded slider is kept, and colors follow the theme.
- **Pseudo-cmd display optimization**: the output area disables auto-wrapping (falling back to horizontal scrolling for over-wide lines), its minimum height is raised to 360px, and the vertical split's default ratio is adjusted to 520:380 to accommodate a whole frame of "1 summary line + N thread lines"; path abbreviation is handled on the CLI side (only directories are shortened, filenames kept complete, shortening filenames and preserving extensions only in extreme cases).
- **Batch ETA basis adjusted**: the running ETA is given directly by the CLI progress frames (embedded in the output-area frames); idle-state estimation is no longer shown.

### Removed
- **GUI key library retired (`KeyLibrary` / `KeyLibraryDialog`)**: the key-library management entry is removed entirely (the center "Key Library..." button, Tools menu item, routes, and all source files), with related dead code cleared. Key-library management is now handled by the CLI's `-L` subcommands; the GUI task-history config directory now uses the same user-config root as the CLI (no longer relying on `KeyLibrary::dir()`).

## [GUI-Qt 1.2.2] - 2026-09-18

This is a feature and interaction enhancement release (the GUI's own version sequence remains 1.2.2, with bundled CLI 2.2.0; see `../CLI/CHANGELOG.md`).

### Added
- **Key library / identity management**: adds key-library management (the "Key Library..." button in the "Key Management" row is always visible, plus a "Key Library Management..." entry in the Tools menu, no longer hidden in the by-default-hidden asymmetric group), centrally managing local age identities and recipients: listing name / type / alias / creation time / notes / cached public key, and supporting import (automatically identifying identities and recipients, with identities derived and their public keys cached via the CLI's `-Y` on import), removal, export, and one-click public-key copy; selecting an entry allows direct "Apply as recipient" (merging the public key string into the recipient field, working with the multi-recipient channel) or "Apply as identity" (filling the private-key file path into the identity field). Storage shares `<user config directory>/keys/` with the CLI (index `library.yaml` + one material file per key); keys imported on either end are immediately visible on the other; material-file permissions are tightened to owner-read only.
- **File / directory drag-and-drop into the input list**: dragging a file or directory from File Explorer into the main window adds it to the left-side file list (automatic deduplication, checked by default, command preview refreshed); directories are supported too (working with batch actions `-be` / `-bd`).
- **Multi-recipient input**: the recipient field for asymmetric encryption supports multiple `age1...` public key strings separated by commas or semicolons; the GUI automatically writes a temporary public-key file to use the CLI's `-r` file channel (file content contains only public keys, non-confidential, cleaned up on exit); single-entry behavior is unchanged (either a public key string or a public-key file path).
- **Cancel preserves completed outputs and summarizes**: clicking "Cancel" no longer only shows the exit code — it counts by the CLI's file-start markers and explicitly states "outputs of N completed files have been preserved; rerunning the same task will resume unfinished parts from `.progress`", avoiding the misunderstanding that completed files were also discarded.
- **Task history panel**: adds `TaskHistory` (persistence layer) and `TaskHistoryDialog` (UI), recording each run's task id, start/end times, duration, action (`-e/-d/-be/-bd/-g/-G/-Y`), encryption mode, number of input paths, total input bytes (recursive directory count), number of completed files, output directory, exit code, whether cancelled, error messages, and result (success / failure / cancelled). Stored as `<user config directory>/history/tasks.jsonl` (JSONL, append-only, one independent JSON per line; a single corrupted record does not affect the rest; the path shares the same root as the key library and uses native system separators throughout). The panel lists all records in reverse chronological order with throughput and statistics (success / failure / cancellation counts), and supports refresh, clear (with confirmation) and **double-click replay** (refilling the main window with that task's action, encryption mode, and output directory; input paths must still be selected by the user). Entry: "Task History and Batch ETA..." in the Tools menu + the "Task History..." button on the output area's title row.
- **Batch ETA panel**: adds `EtaEstimator` — taking the **median** throughput of "fully successful" records in history (resistant to single outliers), sampled hierarchically at three levels `action+mode → action → all` (up to the most recent 10) to estimate processing time for the current input; during the run it extrapolates in real time by "completed files / total" and blends with the historical estimate weighted by progress, refreshing every second. When samples are insufficient it explicitly shows "No historical samples available" rather than giving speculative numbers. Presented in two places: an ETA indicator bar on the right of the output area's title row (idle = historical estimate, running = elapsed time / completed count / remaining), and an ETA estimation section at the top of the task-history panel (data size, estimated time, reference throughput, sample count).

### Fixed
- **Key-library path separators unified to native system format**: the results of `KeyLibrary::dir()` / `indexPath()` and all key-material path concatenations are normalized via `QDir::toNativeSeparators()`; mixed-separator paths arising from `%APPDATA%` (native backslashes) combined with code-appended `/` are eliminated (paired with the CLI-side `to_native_path()` fix, with both ends sharing the same key-library directory).
- **"Key Library..." button included in themed button styling**: this button was previously not included in `applyPanelTransparency()`'s button style loop and fell back to default dark rendering under the light theme, inconsistent with the overall theme; it now colors correctly with light / dark themes like other Browse/Settings buttons (refreshed both at initialization and on theme switch).
- **Command-preview quoting strategy rewritten**: previously it decided whether to quote by "comparing the argument string one by one with ShellOptions members", which both duplicated checks on value collisions and could not cover future value flags; it now judges by position (if the previous item is `-o` / `-i` / `-k` / `-r` / `--salt`, the current item is a path value) and uniformly quotes and escapes arguments containing spaces, tabs, or embedded double quotes. Actual execution still goes through `buildArguments()` with `QProcess` passing arguments one by one, not through the quoting layer.
- **Passphrase input reverts to standard QLineEdit**: removed the custom-drawn `EyeLineEdit` (fully taking over `paintEvent` bypassed IME pre-editing, selection highlighting, long-text scrolling, and RTL, and required manually configuring text color in dark themes); the "eye" now uses `QLineEdit::addAction(TrailingPosition)` as a trailing action, laid out and handled by the widget itself with text avoidance, replacing the previous approach of stuffing a QHBoxLayout into QLineEdit with manual `setTextMargins`. The mask character follows the system theme (a dot), and clicking the eye toggles between shown and hidden.
- **`finished` signal guarded against duplicate emission**: in crash scenarios `errorOccurred` and `finished` may arrive in sequence and `errorOccurred` may fire multiple times; previously every path went through `emitFinished`, and upper layers treated one task as two completions (progress bar zeroing early, cancel-button state confused). `m_finishedEmitted` now ensures at most one emission per `execute()`.
- **HTML palette derived from QPalette**: body / background / code-block / muted-text colors were previously maintained separately in `buildXxxPalette()` (QColor) and `htmlPalette()` (hex strings), and drift between `mutedFg` and `PlaceholderText` had appeared; they are now generated uniformly from QPalette, with only deliberately brighter accents in dark mode (title green / blue, links) keeping separate definitions.
- **Single source of truth for the version number**: `main.cpp` (1.2.1), the `MainWindow` title (1.2.1), and `AboutDialogs` (1.0.1) had three inconsistent fallback versions; a new `FileEncryptorLocator::guiVersion()` serves as the single source, read uniformly by all three; the expected CLI version and candidate filenames are likewise consolidated into `getExpectedNames()` (derived from `version()`), and `locate()` no longer maintains a second hardcoded list.

### Changed
- **Key-library entry made always visible**: the "Key Library..." button was originally placed inside the asymmetric-encryption group, which is hidden by default and only visible after switching to asymmetric mode. It is now moved to the "Key Management" row and always visible, with an added "Key Library Management..." entry in the "Tools" menu.
- **Static Qt distributed with the repository**: the smelibs static Qt distribution is placed in the repository root `third_party/smelibs/`; Windows builds' `CMAKE_PREFIX_PATH` prefers that directory, falling back to `C:/Program Files/smelibs`.
- **GUI version remains 1.2.2 (following its own version sequence, not aligned with the CLI)**: `project(FileEncryptorGUI VERSION 1.2.2)`, `FileEncryptorLocator::guiVersion()`; the expected CLI version for probing remains 2.2.0 (`version()`).

## [GUI-Qt 1.2.1] - 2026-09-12

### Changed
- **Unified dialog module `MsgBox`**: wraps four kinds of dialogs — warning / information / error / confirmation — providing reusable calls of `title + content + optional callback` (`warn/info/error/confirm/show/showAsync`), with styling consistent with ThemeManager, reused throughout the project with a uniform calling convention (replacing scattered `QMessageBox::*` calls).
- **Passphrase changed to secure runtime dialog input (PIN style)**: removed the persistent passphrase box on the main page; after clicking "Run", input goes through `PasswordDialog` — an "eye" button is placed on the right side of the passphrase box (inside it, with a transparent background matching the text field), **press and hold to show plaintext, release to restore the mask**, with `*` as the mask character (`EyeLineEdit` custom-drawn, since QLineEdit has no `setPasswordCharacter` API), and the icon toggles between open-eye / closed-eye; encryption / derivation requires confirmation and passphrase-policy validation; the passphrase does not persist as a QString and is wiped after use, injected into the subprocess via stdin without touching disk.
- **Removed the standalone passphrase hint area on the main page**: the right-column "Passphrase" hint panel is deleted, so the central options panel naturally fills the horizontal space for a more coherent layout; the key-file placeholder text is updated to "Enter in run dialog".
- **Dead code cleanup**: removed unreachable `KeyGen`/`Derive`/`PubKey` switch branches in `CliArgBuilder` (an earlier return already existed); removed the never-assigned `ShellOptions::password` field and its preview placeholder logic.
- **All command-preview paths wrapped in double quotes**: `buildPreview` unconditionally wraps the program path and all path-type arguments (`-o`/`-i`/`-k`/`-r` values) in double quotes, instead of quoting only paths containing spaces, standardizing output and preventing path injection/ambiguity.

### Fixed
- **Passphrase policy completed and applied to the GUI path**: `PasswordStrength::meetsPolicy` aligned with the CLI policy (minimum length 8, at least 2 character classes or ≥16; non-ASCII allowed), validated by the GUI before submission, rejecting weak passphrases and mismatched entries.
- **Fixed simulated-CMD progress-bar display**: `ProcessCommandExecutor` splits progress frames on `\r`, `OutputLine` gains `isProgress`, and the GUI refreshes the previous line in place instead of appending repeatedly, eliminating duplicate stacking / screen-clearing anomalies of trailing progress lines.
- **Tightened passphrase memory handling**: the passphrase is stored in `std::vector<unsigned char>` (not a page-locked QString); after `accept` the input field's plaintext is cleared, `takePassword` moves the buffer out, and the stdin copy is wiped after the run, reducing dump risk.
- **Passphrase wiping changed to optimization-resistant writes**: `std::memset` immediately followed by `clear()` was judged a dead store by the compiler and optimized away entirely (audit issue 9); `secure_zero()` (volatile byte-by-byte zeroing) is now used to wipe `PasswordDialog`'s internal buffer and `MainWindow`'s passphrase vector. `QByteArray::clear()` only decrements the reference count without zeroing, so `stdinData` is zeroed byte by byte before release.
- **CLI version detection synchronized to 2.1.2**: `FileEncryptorLocator::version()` and candidate filenames are updated, avoiding old detection names preferentially hitting already-quarantined old CLI versions.

## [GUI-Qt 1.2.0] - 2026-09-12

### Added
- **"Derive key pair from passphrase (-G)" action**: deterministically derives an X25519 key pair from the right-side passphrase via Argon2id; the passphrase is injected through the subprocess stdin pipe (not via argv / environment variables), and at least 6 characters are required. The public key is printed to the output panel, and the private key and random salt are written to `rage_private.txt` / `rage_derive_salt.txt` respectively.
- **"Export public key (-Y)" action**: select an existing private-key file, derive and print the corresponding `age1...` public key (equivalent to `rage-keygen -y`).
- **Asymmetric (age / X25519 hybrid) encryption mode**: the mode dropdown adds "Asymmetric encryption (age / X25519)"; for encryption, fill in the recipient public-key file, and for decryption, the identity private-key file.
- **"Generate keypair (-g)" action**: when selected, no input file / passphrase is needed, only an output directory; the public key is printed in the output panel and the private key is written to `rage_private.txt` in that directory.

### Changed
- **Version synchronized to 1.2.0**: `project(FileEncryptorGUI VERSION 1.2.0)`, `setApplicationVersion("1.2.0")`.
- **Removed the "Follow system" option from theme switching**: the theme dropdown keeps only two states, "Light / Dark"; the default theme becomes Light, and the old persisted "Follow system" value (0) is automatically migrated to Light; `ThemeManager` removes the `System` enum value and the `detectSystemDark()` system-dark detection logic.
- **Asymmetric-encryption Browse buttons localized to Chinese and theme-adapted**: the Browse button text for recipient public key / identity private key changed from `Browse...` to Chinese `浏览...`, and these two buttons are included in the theme style loop to ensure correct coloring with light / dark themes.
- **rage-related text reverted to Chinese**: the mode item is changed to "Asymmetric rage (X25519 + ChaCha20-Poly1305)"; the asymmetric group, public/private-key row labels and placeholder hints, file-selection box, and validation prompts such as missing key are all localized to Chinese; the principle description is also in Chinese (a random file key is encapsulated with an X25519 public key, encryption needs only the public key, decryption requires the private key).
- **Three rage key actions share one description area**: the description group title and body for `-g` / `-G` / `-Y` switch dynamically with the selected action, showing only the input rows needed for that action (`-Y` keeps only the private-key row), while disabling the unrelated "Encryption mode" dropdown.
- **Asymmetric decryption uses `-k` to pass the private key**: instead of reading the identity private-key content and writing it to the subprocess stdin, the private-key file path is passed to the CLI as `-k`; no stdin data is injected into the subprocess in asymmetric mode.

### Security
- **GUI no longer injects keys via environment variables**: symmetric passphrases and asymmetric identity private keys are always injected through the subprocess **stdin pipe** (read by the CLI's `--key-stdin`), avoiding probing via `/proc` or the environment; `CliArgBuilder::buildEnvironment` now returns only the system environment and no longer writes `ENCRYPTOR_KEY`.

## [GUI-Qt 1.0.1] - 2026-09-06

### Added
- **"Edit" menu added to the menu bar**: a top-level menu (on the same row as "About"); "Edit YAML Config..." locates `fileencryptor.yaml` following the CLI's search order (`FILEENCRYPTOR_CONFIG` environment variable → CWD → CLI exe directory → user config directory), and if not found generates a default template in the CWD consistent with the CLI, then opens it with the system default editor via `QDesktopServices::openUrl`.
- **Project-overview README added at the repository root** (`../README.md`): project purpose, CLI/GUI directory structure, quick build and cross-platform key points.

### Changed
- **Theme switching and view settings moved into the menu bar**: the former standalone top toolbar (navigation bar) is removed; the "Theme" dropdown (Follow system / Light / Dark) and the "View Settings" button are placed in the menu bar's top-right corner via `QMenuBar::setCornerWidget`, displayed on the same row as "About".
- **Version synchronized to 1.0.1**: `project(FileEncryptorGUI VERSION 1.0.1)`, `setApplicationVersion`, the window title, the fallback values in the Acknowledgments / README summary dialogs, and the README program version declaration.

## [GUI-Qt 1.0.0] - 2026-09-05 (first release of the standalone GUI subproject)

> **Version reset note**: after the GUI was split into a standalone subproject, its version sequence restarted (2.0.0 → 1.0.0); 1.0.0 is the first official release of the standalone `GUI/` subproject, decoupled from the `../CLI/` version number and no longer upgraded in sync with the CLI.

### Changed
- **Project made standalone as a GUI-only subproject**: this repository was originally a "CLI + GUI unified project" (sharing `core/`); it is now split into two independent build units: the CLI builds independently in `../CLI/` producing `FileEncryptorCLI(.exe)`, and the GUI builds independently in this directory producing `FileEncryptorGUI(.exe)`, calling the CLI via `QProcess` at runtime. This GUI no longer contains `add_subdirectory(gui)` / top-level libsodium / yaml-cpp lookup logic; CMakeLists/CMakePresets/README/LICENSE are each maintained separately.
- **Qt6 changed to fully static linking**: the original project depended on system Qt6 (dynamic `.dll` / `.so`); it now links static Qt6 (a prebuilt static Qt distribution such as `C:/Program Files/smelibs`, with `Qt6::Core` etc. as `STATIC IMPORTED`). The main libraries Qt6Core / Qt6Gui / Qt6Widgets and the bundled Qt6Bundled* dependencies (Qt6BundledFreetype / Qt6BundledHarfbuzz / Qt6BundledLibjpeg / Qt6BundledLibpng / Qt6BundledPcre2) are all statically linked into the exe.
- **Static import of Qt platform and image-format plugins**: `src/main.cpp` statically imports `QWindowsIntegrationPlugin` (Windows platform abstraction) and `QJpegPlugin` / `QGifPlugin` / `QICOPlugin` (image formats needed for icons/resources) via `#include <QtPlugin>` + `Q_IMPORT_PLUGIN`. No Qt plugin DLLs such as `platforms/qwindows.dll` / `imageformats/qjpeg.dll` are needed at runtime.
- **CLI lookup paths simplified**: `FileEncryptorLocator` no longer searches upward through multiple levels for unified project-layout paths such as `../bin/`, `../../bin/`, `../build_test/`; it now uses a three-step lookup: `FILEENCRYPTOR_EXE` environment variable → same directory as the GUI exe → `PATH`, suited to the standalone CLI/GUI project structure.
- **CMakePresets simplified**: removed irrelevant cacheVariables from the Linux / macOS Ninja presets; the VS2026 preset defaults to `CMAKE_PREFIX_PATH="C:/Program Files/smelibs"` (a user-provided static Qt distribution).
- **Version synchronized to 1.0.0**: `project(FileEncryptorGUI VERSION 1.0.0)`, `setApplicationVersion("1.0.0")`, the window title `FileEncryptorGUI 1.0.0`, the fallback version values in the Acknowledgments / README summary dialogs, and the README program version declaration.
- **Acknowledgments role adjustments**: Twilight飞友 changed from "Testing" to "Promotion"; 就不错了我 remains under "Testing".
- **`QT_STATIC` guard added to static Qt plugin imports**: `Q_IMPORT_PLUGIN(...)` in `src/main.cpp` was previously distinguished only by `Q_OS_WIN` / `Q_OS_LINUX` / `Q_OS_MACOS`, causing build failures under **shared Qt** (the default on Linux distributions) because plugin classes could not be found. It is now uniformly wrapped in `#ifdef QT_STATIC`: under static Qt (e.g. smelibs) platform / image plugins are still compiled in as before, while under shared Qt they are loaded by the Qt runtime, so the same source builds on both ends.
- **Subprocess output decoded as UTF-8**: `ProcessCommandExecutor` originally parsed CLI output with `QString::fromLocal8Bit`, decoding by the system codepage (GBK) on Windows and by locale on Linux, which turned the CLI's UTF-8 Chinese messages into garbled text. Changed to `QString::fromUtf8` (the CLI already calls `SetConsoleOutputCP(CP_UTF8)` and outputs UTF-8 throughout).
- **`CMAKE_PREFIX_PATH` no longer unconditionally appends the Windows static-Qt path**: `CMakeLists.txt` adds that prefix only when `WIN32 AND EXISTS "C:/Program Files/smelibs"`; on Linux the system / distribution Qt is used (`CMAKE_PREFIX_PATH=/usr/lib/x86_64-linux-gnu/cmake`, etc.).
- **Linux Chinese font added to dialog HTML font families**: `"Noto Sans CJK SC"` is appended after `"Microsoft YaHei"` to prevent Chinese on Linux from falling back to a font without CJK glyphs.

- **Navigation-bar theme switching (former "View" menu removed)**: a navigation bar (QToolBar) is added at the top, providing "Follow system / Light / Dark" switching via a `QComboBox`, replacing the theme options in the former "View(&V)" menu (deleted). `ThemeManager` is changed to a singleton (`instance()`), emitting `themeChanged(bool)` on `setTheme`, with the navigation-bar dropdown and panel semi-transparent background synchronized accordingly.
- **Custom background image (View Settings)**: adds `ViewSettingsDialog`, where the user can choose an image as the main window background (preview + clear). The main window presents a filled background image (QLabel, `KeepAspectRatioByExpanding`) plus semi-transparent panels (`rgba` about 0.82, with background color following the theme); after an image is chosen, the window stretches/shrinks to the image's aspect ratio (constrained within 90% of the screen and height 480–900). The background-image path (key `backgroundImage`) and window geometry (`saveGeometry`/`restoreGeometry`, key `geometry`) are persisted via QSettings, remaining effective after restart.

### Fixed
- **Chinese UI displayed as squares (tofu) on Linux**: in minimal / Chinese-font-less Linux environments, Qt's default fonts (DejaVu Sans, etc.) lack CJK glyphs, so all Chinese rendered as □. Added `src/FontBootstrap.{h,cpp}`: at startup it tries in order "explicit override via environment variable `FILEENCRYPTOR_UI_FONT` → system default font already contains Chinese (Windows/macOS take this branch) → pick a Chinese-capable font from a system candidate list → build-time embedded Noto Sans SC (`GUI/fonts.qrc` embeds it in the exe only on non-Windows)"; the command-output window uses `FontBootstrap::monoFont()` to get a Chinese-capable monospace font (falling back to the UI font if none, preferring non-monospace over squares). The embedded font file `GUI/fonts/NotoSansSC-Regular.otf` (Noto Sans SC, SIL OFL license) is packed into the exe only in Linux/macOS builds; on Windows the system YaHei covers it, so it is not embedded to control size.

- **GUI fails to recognize a renamed CLI**: `FileEncryptorLocator::locate()` originally looked only for the fixed name `FileEncryptorCLI(.exe)`; renaming the CLI (e.g. to `FileEncryptor.exe` / `fe.exe`) broke detection. It now probes in two stages ("same directory + PATH") against a candidate-name list `FileEncryptorCLI` / `FileEncryptor` / `file-encryptor-cli` / `fe` (with `.exe` on Windows), returning on any match.

### Added
- **CPack packaging for DEB / RPM**: `CMakeLists.txt` adds CPack configuration under `if(UNIX)` (consistent with the CLI): package name `file-encryptor-gui`, install prefix `/usr`, generators `DEB;RPM`; DEB disables `CPACK_DEBIAN_PACKAGE_SHLIBDEPS` and clears `Depends`, and RPM disables `AUTOREQ`/`AUTOREQPROV`, ensuring zero declared runtime dependencies for the static Qt6 + embedded font build (self-contained). DEB/RPM are Unix-only, with configuration guarded by `if(UNIX)`, so Windows builds are unaffected. Generation command: after `cmake --build --preset linux-release`, run `cpack` in the build directory.

## [GUI-Qt 2.0.0] - 2026-09-05 (unified-project era, in sync with CLI 2.0.0)

> The GUI's major version was upgraded in the unified-project era (1.7.2 → 2.0.0, same number as but a different time from the post-split 2.0.0 in the previous section). No GUI behavior changes (only a milestone at the project-structure / icon / theme / version-number level).

### Added
- **Color theme switching**: adds `ThemeManager`, supporting three states ("Follow system / Light / Dark"), persisting the user's preference via QSettings and applying it at startup before the main window is constructed. The dark palette's text contrast meets WCAG AA (stdout #E6E6E6 on #1E1E1E ≈ 13:1, stderr #FF8A80 ≈ 5.4:1), fixing the previous problem of text being too close to the background and unreadable in dark mode.
- **Application icon**: `logogui.ico` is embedded in the GUI exe (Windows .rc resource); the GUI sets the window title-bar icon via `setWindowIcon` using the Qt resource (`:/icons/app.ico`), rendered uniformly across all three platforms.

### Changed
- **All version numbers synchronized to 2.0.0**: the `FE_VERSION_*` macros, `project(FileEncryptorGUI VERSION 2.0.0)`, `setApplicationVersion`, the `FileEncryptorGUI 2.0.0` window title, the About dialog (Acknowledgments / README summary titles both include the version number, taken from the single source of truth `qApp->applicationVersion()`), and the README program version declaration.
- **Command output window height optimized**: the lower command-view window's height is reduced to half its previous size, giving more space to the main functional area.

## [GUI-Qt 1.7.2] - 2026-09-05 (no GUI behavior changes)

> The GUI project version was upgraded in sync with the CLI (1.7.1 → 1.7.2). No GUI behavior changes in this release; it only follows the CLI version number.

## [GUI-Qt 1.7.0] - 2026-09-04 (no GUI behavior changes)

> The GUI project version was upgraded in sync with the CLI (1.6.0 → 1.7.0). No GUI behavior changes in this release.

## [GUI-Qt 1.6.0] - 2026-08-27 (no GUI behavior changes)

> The GUI project version was upgraded in sync with the CLI. No GUI behavior changes in this release.

## [1.0.0-rc1] - 2026-08-20 (first GUI introduced / integrated into a unified project)

> First release of the GUI subproject. Architectural design: CLI + GUI integrated into a unified project sharing the `core/` encryption core; the GUI calls `FileEncryptorCLI.exe` via `QProcess` to perform the actual encryption/decryption.

### Added
- **CLI + GUI integrated into a unified project**: the project was restructured into three subdirectories: `core/` (shared encryption core: FileEncryptor.cpp / config.cpp / secure_buffer.hpp), `cli/` (command-line entry main.cpp), and `gui/` (Qt6 GUI). `FileEncryptorCLI.exe` links all the encryption logic in core (libsodium + yaml-cpp statically, fully independent and self-contained); `FileEncryptorGUI.exe` calls the CLI via QProcess to perform the actual encryption/decryption. The encryption core has zero duplication (only in core/), the CLI is fully independent with no Qt dependency, and the GUI depends on FileEncryptorCLI.exe at runtime. This architecture is dictated by the CRT conflict between Qt6 /MD and libsodium /MT (LNK2038).
- **Qt6 cross-platform GUI**: a five-area layout (top bar "About/View" menu + left-side file selection + center functional area + right-side passphrase box + lower read-only command output). `ICommandExecutor` abstraction plus `ProcessCommandExecutor` (QProcess asynchronously captures stdout/stderr line by line, supporting CancellationToken cancellation by kill); `CliArgBuilder` maps GUI arguments 1:1 to argv consistent with main.cpp's argument parsing; keys are injected into the subprocess via the `ENCRYPTOR_KEY` environment variable (not in argv, not left on disk). The window auto-sizes (QSplitter draggable to adjust proportions).
- **VS2026 one-click build**: `CMakePresets.json` adds `windows-vs2026-release` / `windows-vs2026-debug` presets (generator="Visual Studio 18 2026"); opening the folder in VS2026 Community immediately enables one-click build and debug.

### Notes
- The GUI depends on `FileEncryptorCLI.exe` at runtime: the CLI must be in the same directory as the GUI exe, or pointed to via the `FILEENCRYPTOR_EXE` environment variable, or discoverable on PATH.
- The GUI does not link any encryption code: all encryption/decryption logic is implemented in the CLI.

> GUI behavior-change records for earlier versions (v0.x, 1.0.x) are not maintained in this file; see the Git commit history.
