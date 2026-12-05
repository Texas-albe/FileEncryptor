# ChangeLog - FileEncryptor GUI (WinUI 3 / Windows)

本文件记录 **FileEncryptor GUI (WinUI 3)** 子项目的变更。Linux Qt6 版本的变更记录见 [`../GUI-Qt/CHANGELOG.md`](../GUI-Qt/CHANGELOG.md)，CLI 见 [`../CLI/CHANGELOG.md`](../CLI/CHANGELOG.md)，自动更新器见 [`../Updater/CHANGELOG.md`](../Updater/CHANGELOG.md)。

格式参考 [Keep a Changelog](https://keepachangelog.com/)，版本号遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

## [GUI-WinUI 3.3.0] - 2026-11-21
### Removed
- 设置页材质下面那段 109 字的 Acrylic/Mica/Solid 说明删了：滑块旁边写着「浓度」，字面意思已经够用，再补一段讲 Windows 模糊强度改不了纯属凑字数。

### Added
- 成就 Toast：恢复成就图标，文字精简为「成就已达成!」+ 成就标题两行；修复解锁后弹窗到点不自动消失（计时器挂 Composition 完成事件失效，改直接起表 + 15 秒硬超时兜底）。
- 新手教程：五页文案改为口语短句；修复英文/俄文界面正文未翻译（词条 key 用错，已按中文正文对齐）。
- 安装包：WinFsp 安装后自动以 SYSTEM 权限运行其自带 bin\diag.bat，诊断输出写入安装目录 winfsp-diag.log。
- Minecraft 风格成就系统：解锁 Toast（Composition 关键帧回弹），状态栏「成就...」列表面板。
- 新手教程（v1）：首次启动弹出五页向导，覆盖加解密、口令密钥、加密库与安全习惯；状态栏「新手教程...」可随时重看。
- 真实操作触发：加解密成功、挂载、解密失败、后量子加密成功、快照备份、分享密文；成就状态本地持久化。
- 音乐播放器：设置页内嵌，`Musics/` 随包曲目，支持单曲循环/随机与进度拖动；解锁「初次播放」「听完一整曲」成就。
- 密码过短在密码框下方实时提示：加密类任务输入短密码时显示策略原因并禁用确定按钮，不再把错误写进终端（解密/解包等输入既有密码的场景不拦截）。
- 多开防护：已有实例在跑时，再次启动把它拉到前台并退出新进程。

### Changed
- 材质区的滑块改叫「浓度」，量程 0-90：0 为不加盖、材质原样透出，90 为盖到九成、只剩一层模糊。拖动过程中不再回写滑块自己的值（WinUI 的 Slider 一被程序改写 Value 就会把滑块重新锚到指针位置，于是每拖一格跳一次，最后顶死在上限）；也不再每格重建全部卡片的 Mica 合成对象并写一次配置文件。纯色档不再把滑块整条禁用。材质名固定英文（Acrylic / Mica / Solid），不随界面语言翻译。
- 注释里被切碎的句子补齐（文件头说明、字段说明等一批）。
- 成就模型与规则改为两端共用：模型挪到 `shared/csharp/AchievementModels.cs`、规则挪到 `shared/csharp/AchievementLogic.cs`，Android 与 WinUI 引用同一份；两端服务文件相似度从 0.888 降到 0.126。
- 成就触发事件名集中到 `shared/csharp` 的 `AdvEvents` 常量：此前散在两端代码里各写一遍字面量，与 pack.json 对不上就静默不触发。三端（Qt / WinUI / Android）的常量表必须跟 pack.json 对得上，改了一边不同步就会红。
- 背景音乐改从 `shared/musics/` 取。原来 WinUI 端自己存了一份 `Musics/`，跟 Android 端那份内容一模一样，白占一份空间；而且三端只有 Android 那份进了版本库，Qt 和 WinUI 这两份是构建必需却没入库，换台机器拉代码就编不出来。现在一份就够，构建时拷到输出目录。
- 更新流程不再传签名地址。
  自动更新器那边并没有实现 minisign 校验（仓库发布产物走的是 Authenticode），留着这个参数只是让人以为在校验。现在整个 `--sig-url` 链路删掉，安装包完整性由 release 资产的 SHA-256 摘要把关，摘要缺失一律拒绝安装。
- 窗口底和左右两个面板真的用上系统材质了。
  之前 `BackgroundMode` 枚举叫 `FullAcrylic` / `SystemAcrylic`，实际实现的却是 Mica，面板级更是直接刷实色 —— 名字骗人，Acrylic 一次都没用上。现在窗口底走 DWM 系统 Acrylic（透出桌面壁纸），卡片改用 2.5.1 新增的 `SystemBackdropElement`（Mica），两层采样叠出层次；根节点不再刷 AcrylicBrush 挡住窗口底那层，否则材质全白设。自定义背景图时材质正确关闭。
- 标签条也跟着透材质：选中的标签块默认是实心色（`TabViewItemHeaderBackgroundSelected` → `SolidBackgroundFillColorTertiaryBrush`），窗口底都走材质了就它一块死色杵在标签条里。改成透明，选中态靠文字主色区分。注意这个覆盖得挂在 `TabView.Resources` 上 —— 写在 App 级资源里压不住控件自带的主题资源，控件模板优先用自己的 generic.xaml。
- 卡片外边距收紧：窗口底换成真 Acrylic 之后，16px 外边距第一次显形，卡片看着像缩了一圈、和窗口边框隔着距离（3.3.0 那版窗口底是不透明 Mica，卡片和底糊成一片同色，看不出来）。主页 / 加密盘 / 设置三个页面统一收到 8px。
- 「文件选择」区和右边的「任务设置」对齐：列表行原本自带 8px 左内边距，比右卡整块内缩一格（标题在内容边线上，列表项却在它右边 8px）；卡片内边距也从 16px 收到 12px。现在左卡标题、文件列表与右卡的标题、字段标签在同一条内容起始线上。标题留在卡片左上角（与右卡「任务设置」同构），文件列表直接放在卡片里，不再套一层底块；「添加文件...」「添加目录...」并排占同一整行、各撑一半宽度。
- 底部命令预览条加回来：它原本是 TabView 下面那条独立表面（2026-11-21 那次大改连同旧状态栏一起被删了），现在恢复显示当前将要执行的命令行，`ViewModel.CommandPreview` 的逻辑一直在，只是没人显示它。命令预览改放在主页底部横跨两列，只在主页出现，不再占所有标签页的公共底栏。
- 材质区加「浓度」滑块：调的是盖在系统材质上的那层色调。量程 0-90，0 = 不加盖、材质原样透出（桌面壁纸看得清），90 = 盖到九成、只剩一层模糊。系统材质（DWM 亚克力 / 云母）本身没有调透明度的接口，模糊强度由 Windows 定死，改不了。材质名固定英文（Acrylic / Mica / Solid），不随界面语言翻译。
- 状态栏精简：删掉「成就...」和「新手教程...」两个按钮（成就面板与新手教程在设置页里都有入口）。右下角现在只剩「校验审计...」和「任务历史...」。
- 批量任务的进度改成程序窗口内弹出：以前只在底部状态栏留一行文字，现在窗口中央浮出一张卡片（标题、进度条、已完成计数、取消按钮），单文件加密不弹（跑完太快，闪一下更烦）。
- 设置页分区标题（外观 / 安全 / 成就 / 关于 / 诊断 / 作者的小巧思）右移 13px，与卡片内文字同一条起始线。原来标题贴在滚动区最左（x=16），卡片里的字在 x=29，标题比它自己那组的正文还靠左一截。
- Windows App SDK 1.5 → 2.5.1，目标框架 net8.0 → net10.0（net8.0 的 LTS 支持 2026-11 到期）。2.5.1 起是拆分包结构，BuildTools 必须跟 Base 2.0.4 要求的 `10.0.26100.4654` 对齐，写低版本会报 NU1605 降级错误。
- 字体栈钉死：新增 `Services/FontStack.cs`，界面字体显式给出回退链（Segoe UI Variable Text → Segoe UI → 微软雅黑 UI → Segoe UI Emoji），等宽文本（终端、日志、文件预览）补上 `Microsoft YaHei Mono`。此前中文落到哪个字体全看系统自动回退，WinUI / Qt / Android 三端观感对不上；终端里中文还可能挑到比例字体把列排歪。
- 成就图标不再拉伸 16x16 的源图，改用预先生成的 32x32 整数倍放大件，像素颗粒保持原样。
- 界面文案重写：设置页与新手教程的说明改成平实话，删掉解释腔和多余的括号补充（原来的「云母只采样窗口自身、更沉稳」这类），三端教程的中英俄文案同步更新。
- 注释按仓库的赶工风格收拾了一遍：标签式注释和 `=====` 分隔删了，长解释压成短糙句；顺手清了半截句子、残留的需求编号（`P1-2` / `P2-3`）和误导性注释台账里过期的路径。Qt 和 FE-Mounter 那边一样。

### Fixed
- 成就 Toast 解锁后死活不弹：`AchievementService.Unlocked` 从后台线程触发，回调里直接 `new` XAML 控件撞上 `0x8001010E`（RPC_E_WRONG_THREAD），异常还被 try/catch 吞了，日志里只有 unlock 没有 toast。启动时先存 UI 线程的 DispatcherQueue，显示时 `TryEnqueue` 回 UI 线程再建控件。
- Toast 弹出来了但不动：WinUI 3 的 `Visual` 根本没有 `Translation` 属性（那是 Windows.UI.Composition 22H2+ 才有的），`StartAnimation` 直接报 "property was not found"，关键帧全废。属性名换成 `Offset`。
- Toast 从独立 Window 挪进程序窗口：现在做成 UserControl 挂在 MainWindow 的 AchievementOverlay 上，卡片在右上角堆叠，关的时候从父容器摘掉。
- PQC 勾选框切到解密/密钥生成时被强制清零，切回加密就变关着。现在只隐藏不清零，默认一直开着，想关自己关。
- 设置页又删了五处小字：语言「切换后立即生效」、校验审计重复句、成就进度、关于标语、CLI 重检说明。滑块旁边已经写了数值，再补一段就是凑字数。
- 三端都写 runtime.log，只记短标签和数字，不碰路径和口令，1MB 滚动。WinUI 落在 `%LOCALAPPDATA%/FileEncryptor/GUI/`，启动、配置读写、成就、Toast、任务退出码都记一笔，查问题不用再靠猜。

- 材质浓度滑块拖不动、还越拖越飞：滑块值在拖动过程中被程序回写，WinUI 的 Slider 一旦被改写 Value 就会把滑块重新锚到指针位置，于是每拖一格跳一次、最后顶死在上限（切到纯色再切回来后手感全废）。现在只在值确实不同时才回写，拖动时一律不回写。
- 切到纯色（Solid）后浓度滑块被整条禁用：纯色档同样有色调层可调，不该禁用。三个材质档现在都能拖。
- 浓度滑块每拖一格都重建全部卡片的 Mica 合成对象并写一次配置文件，拖动明显发涩。改成只刷新色调层、不动材质，落盘挪到松手时。
- 安装器工程改名：VS 里「生成解决方案」报「无法修改源自导入文件 `WixToolset.Util.wixext.targets` 的计算对象」。两个安装器工程在同一个解决方案里同名（都叫 `FileEncryptorGUI.Installer.wixproj`），VS 按项目名而非路径识别，同名工程进同一节点，WiX 扩展的 targets 被导入两次，去重时碰到「item 来自导入文件、不能改」的硬限制。改成 `FileEncryptorGUI.WinUI.Installer.wixproj` 与 `FileEncryptorGUI.Qt.Installer.wixproj`，MSI 产物名不变。
- 安装器工程名改回 `FileEncryptorGUI.Installer.wixproj`：上一条的根因认错了。真正惹事的是 VS 里装的 WiX v3 扩展（"WiX v3 - Visual Studio 2022 Extension"）按 `.wixproj` 后缀接管工程，跟本项目用的 WiX v4 SDK 打架；同名只是让它撞得更狠。禁用 v3 扩展后，同名工程进同一节点也不再出「无法修改源自导入文件」——解决方案与两个 MSI 都已重新构建验证通过。
- 安装包装的还是旧二进制：`installer/FileEncryptorGUI.WinUI.Installer.wixproj` 与 `scripts/_gen_winui_wxs.py` 里都写死了 `net8.0` 的输出目录，而程序本轮已经升到 net10.0。结果 MSI 照旧目录打包，装出来的是中午那版陈旧程序（首次启动的教程每次都弹、设置不落盘、命令预览条也没有）。两个地方改成从 GUI 工程的 `TargetFramework` 取路径，以后升框架不会再漏。
- 安装时弹 cmd 窗口：安装器的三个自定义动作（装 WinFSP、跑 WinFSP 诊断、清理安装目录）都用 `cmd.exe /c` 拉起，安装期间会弹一个可见控制台窗口（实测 993x519，标题 `C:\WINDOWS\system32\cmd.exe`），还会挂在后台跑十几秒。改成 `powershell.exe -WindowStyle Hidden`，不再弹窗。
- 安装结束不再自动拉起 GUI：那个自定义动作在提权的 msiexec 里执行，程序被以提权身份启动，留一个后台实例；而且提权环境下 WinUI 起不来（`ItemsSource` 赋值时 WinRT 投影初始化抛 `NullReferenceException`，文件列表直接空掉）。去掉自动拉起，交互安装由 WixUI 退出页的「启动 FileEncryptor GUI」勾选框负责（那个是普通权限）。
- 新手教程的首启判定太早：窗口还没加载好时 `XamlRoot` 是空的，`ShowAsync` 抛异常被 `catch { }` 吞掉，而「已首启」的标记已经写盘 —— 结果是教程一次都没出现过。改成轮询等 `XamlRoot` 就位再弹。
- MSI 修复：SDK 更新后 `mscordaccore_amd64_amd64_*.dll` 版本号对不上导致打包失败（对齐当前实际版本）；补收 `System.Numerics.Vectors.dll`。
- 新手教程按钮顺序：改为上一页、下一页、跳过（跳过固定最右），文案同步「上一页/下一页」。
- 文件列表拖放无效：`DragOver` 缺 `e.Handled` 标记（WinUI 3 必须显式标记已处理，否则系统判定不接收）；拖放失败与取消选择文件夹现在写状态栏，不再静默。
- 成就根节点此前永远解锁不了：pack.json 约定 `fileencryptor:tick` 应用启动时触发一次，两端都没发这个事件；现在启动时补发。
- 升级到 net10.0 后所有设置静默失效：net10 起默认禁用反射式 `JsonSerializer`，`SettingsService` 的 `Deserialize` 直接抛 `InvalidOperationException`，又被 `catch { }` 吞掉。结果是背景模式、主题、语言、窗口尺寸全部不保存、每次启动回落默认值，任务历史与成就状态同样不落盘。已显式打开 `JsonSerializerIsReflectionEnabledByDefault`（WinUI 与 Android 两个工程都要，Android 端同样是 net10）。
- DWM 材质常量错位：之前 Mica 写 1、Acrylic 写 2，两个值都不对（实际 `DWMSBT_MAINWINDOW=2`、`DWMSBT_TRANSIENTWINDOW=3`、`DWMSBT_NONE=1`），材质经常设不上去或设成另一种。
- 卡片内容内缩量随主题重刷滚大：`BackdropService` 接材质时把卡片内边距搬到内容的 `Margin` 上，用的是累加（`Margin += pad`），而主题重刷会让 style 里的 `Padding` 重新生效，累加就多缩一截。左侧「文件选择」卡因此被缩了两份（24px），右侧「任务设置」只有 12px，两个标题错开一行、看着像没对齐。改成把内边距放进内容的 `Padding`（材质层是 host 的兄弟节点，不受影响），并且一律按绝对值写，不再累加。

## [GUI-WinUI 3.2.0] - 2026-11-15
- **内置终端修复**：批量任务不再出现重复滚屏、中文错位、跑久了卡死；进度与日志分区显示，状态栏“完成 x / 共 N”实时刷新。
- **安装包瘦身**：MSI 62.8→42.6 MB（裁掉用不到的框架组件），功能不变。
- **卸载走系统界面**：开始菜单「卸载」改调 Windows Installer，安装包不再捆绑 180MB 的独立卸载器；卸载时自动关闭占用进程并清理安装目录。

### Security
- 任务历史里的文件路径改为加密存储，磁盘上不再有明文路径；旧记录兼容。
- 状态栏新增「校验审计...」：选择审计日志与密钥即可校验日志是否被改动。

### Added
- 加密盘快照：备份 / 校验 / 恢复，以及把盘内单个文件分享给指定联系人。
- 云端（WebDAV）只读浏览与下载，密码不落盘。
- 批量任务支持「排除模式」与「跳过隐藏文件」。
- 「加密盘 → 重建索引...」：索引与盘面不一致时，从盘内文件头找回文件。
- 「暂时不锁定」：选暂停时长（2 分钟～24 小时），到期自动恢复锁定。

### Changed
- 口令最低要求提高到 12 位且含 3 类字符（与 CLI 对齐）。
- 「本机免密」开关移到挂载对话框：勾选后本机解锁此盘不再输密码。

### Fixed
- 加密盘页底部按钮被裁切、无法滚动。
- 批量任务不再弹出黑色控制台窗口，输出都在内置终端里。
- 覆盖安装后还是旧版的问题（安装包改为先删旧文件再复制）。
- 普通加密不再要求输两次密码（仅新建加密盘设密码时二次确认）。
- 文件预览报「文件不存在」/「预览失败」的问题。
- 看电影、阅读时被自动锁断的问题。
- 「暂时不锁定」此前设了立即失效。
## [GUI-WinUI 3.0.1] - 2026-10-06

### Added
- **「工具 → 加密盘」新增「卸载磁盘」与「格式化加密盘」**（与 Qt 前端同源，现共十项入口）：卸载走挂载组件的 `ipc-call eject`，由持有盘符的后台进程停服务退出后释放盘符，不强杀进程（避免跳过索引落盘等收尾）；格式化调用 CLI `--vault-format` 清空盘内全部文件，执行前有不可撤销确认并要求输入盘密码，盘身份与密码保留。
- 挂载盘在资源管理器中的卷标改为「加密磁盘」（此前误按字符数填写长度，中文标签被截成半个字）；属性页「文件系统」一行恢复为产品标识 `FE-Vault`；「容量」按盘内实际内容大小显示（含 `.feindex` 与 `vault.meta` 占用），不再显示空闲余量。

### Fixed
- **挂载后看不到新入盘的文件**：挂载进程持有的索引不再与磁盘同步，现在会随 `.feindex` 变化自动重载，GUI 往盘里加密文件后无需重新挂载即可看到。
- **命令行窗口进度刷出多余新行**：帧渲染留出 1 列余量避免终端自动换行导致光标错位，入盘过程中的告警改为帧结束后统一输出。
- **主任务「■取消」失效**：系统控制台模式下此前经 `cmd.exe /c fe_run_xxx.cmd` 间接启动 CLI，`Cancel()` 的 `Kill` 只能杀掉 `cmd.exe`、杀不掉其后的 CLI 子进程，表现为点取消后任务仍在后台跑、进度纹丝不动。现改为直接以 CLI 路径启动并传 UTF-16 精确参数（同时消除临时 `.cmd` 的 OEM 代码页中文乱码），`Cancel()` 可即时终止 CLI。
- **空闲自动锁长时间不触发**：挂载参数 `PostCleanupWhenModifiedOnly=1` 会让 WinFsp 只为「被修改/删除」的文件投递 `Cleanup` 回调，纯浏览、读取这类未修改的打开收不到回调，导致占用句柄计数只增不减、空闲超时永不满足（表现为开着盘不用，几分钟甚至更久都不自动锁）。现关闭该项优化使 `Cleanup` 必定投递；同时目录句柄不再计入占用（资源管理器文件夹视图会长期持有目录变更通知句柄），并在句柄被长期持有时增加一倍超时宽限，保证最坏 2 分钟必定锁定。附带修复每次只读打开泄漏的 `FeCtx`。
- **入加密盘结束后 GUI 统计全为 0**：入盘路径此前从不写 `FILEENCRYPTOR_STATS_FILE` 统计 JSON（该写入只在批量加/解密 `process_files` 里），导致 GUI 退出时读到空文件、完成面板 `完成/跳过/失败/共` 全部显示 0。现已在入盘收尾补写同样格式的统计（含 `files_done/files_failed/files_skipped/total_files/total_bytes`），GUI 末态统计准确。
- **入加密盘目录树丢失（跨盘源）**：入盘 rel_path 此前对外部/跨盘源用 `std::filesystem::relative` 做规范化，跨盘时返回带 `..` 前缀或被判定异常后回退成纯文件名，整棵目录树被拍平（如 `D:\temp\aaa\x.txt` 落盘成 `x.txt`）。现改用 `lexically_relative` 并显式保留盘符作顶层目录：外部源 `D:\temp\aaa\x.txt` 入盘后 rel_path 为 `D/temp/aaa/x.txt`，挂载盘里即 `Z:\D\temp\aaa\x.txt`，多层与中文子目录均正确保留。

### Changed
- **窗口标题构建时间戳（诊断用，已撤销）**：曾临时在标题附构建时间（形如 `FileEncryptorGUI 3.0.1 · 10-11 08:30`）用于排查「同版本覆盖安装不替换文件导致跑旧构建」的问题；部署链路确认无误后已移除，标题恢复为纯版本号。
- 配合 CLI 3.0.1：勾选「入加密盘」加密时，命令行窗口按并行核心数显示多条进度（帧式输出每线程一行）。
- 版本号随 CLI 同步升至 3.0.1。
- 配合 CLI / 共享挂载组件 FE-Mounter 3.0.1 热修：挂载盘默认开启预读缓存（文件较多的加密盘在资源管理器里滑动不再逐帧卡顿）；空闲自动锁改为仅在「无程序占用且达 1 分钟上限」时触发；入盘若仅个别文件失败、其余成功，不再误报「程序执行失败」。

### Security / Performance
- **挂载盘枚举大幅提速**：底层 `vdisk.dll` 新增派生索引缓存（路径 → 下标 O(1)、父目录 → 子项 O(子项数)、目录集合 O(1)、容量统计 O(1)），并把 `.feindex` 变更检测从每次调用改为 200ms 轮询节流。挂载含数千加密文件的加密盘时，资源管理器滑动列表不再卡成 PPT（基准实测枚举约 23× 提速）。
- **修复挂载进程目录缓冲区栈溢出（高危）**：`wf_ReadDirectory` 的固定 512-WCHAR 栈缓冲此前按实际文件名字节数填写大小，超长文件名会越界写穿栈帧；已加超长名跳过守卫。
- **加固加密盘索引路径穿越（中危）**：索引解析拒绝绝对路径 / 盘符 / `.` / `..` 组件，`.ptd` 落盘路径对 `..` 直接拒绝，防止伪造索引条目把密文写到库外。
- **挂载盘支持重命名 / 移动**：此前挂载的加密盘改名报「MSDOS 功能无效」（挂载层无 Rename 回调），现底层 `vdisk.dll` 与 FE-Mounter 均已补齐——文件改名、目录改名（含递归子项批量改索引路径并搬运各自的 `.ptd`）可用；目标已存在返回冲突而非覆盖。**热修（2026-10-21）**：WinFSP 驱动对 Rename 的 `FileName` 与移动目标父目录段做大写归一化，而索引存原始大小写，导致改名 / 移动一律报「找不到项目」、移入子目录时目录大小写分裂、异形大小写路径无法打开。`vdisk.dll` 已修复（查找键统一大小写不敏感、`.ptd` 路径按索引原始大小写拼接、目录 readdir 幽灵自嵌套），需随新版 `vdisk.dll` 一并更新。
- **挂载盘里拷入 / 新建文件夹也保留目录树**：此前挂载层把目录当成 0 字节文件写索引，导致整层文件夹在资源管理器里「消失」、无法进入。现索引条目加 `is_dir` 一等公民，挂载层改走目录感知的创建接口——`mkdir` / 往盘里拖文件夹只登记目录条目（不建无意义的 `.ptd`），列目录 / 查属性 / 判定目录全部认这个标志。
- **「入加密盘」索引写入去掉 O(N²) 重加密**：批量入盘每追加一条就整体重加密整份索引（2100 文件约 5+ 分钟），现改为 O(1) 摊销追加 + 末尾一次性落盘，入盘总时长随文件数线性增长。

## [GUI-WinUI 3.0.0] - 2026-10-05

配套 CLI 期望版本 3.0.0。

### Added

- **加密盘图形操作入口**：加密面板新增「入加密盘」勾选与库目录浏览（能力不可用时整行隐藏并清空残留路径）；「工具 → 加密盘」提供新建加密盘 / 查看盘内文件 / 修改加密盘密码 / 生成恢复码 / 用恢复码找回密码 / 挂载为磁盘 / 暂时锁定 / 重新解锁共八项入口，菜单项名称采用通俗易懂的措辞；内部维护类动作（重建索引 / 库内重加密 / 删除恢复密钥）不暴露给用户。底层能力由配套 CLI 3.0.0 的 M0–M6 承担，详见 `../CLI/CHANGELOG.md`。
- **挂载为磁盘**：将加密盘挂载为盘符，由后台挂载进程持有；无操作满 1 分钟自动锁定，挂载对话框中已注明此行为。盘符默认 `Z:`，并记忆上次所用盘符——下次打开对话框即预填该值，不修改则沿用，修改后生效；加密盘目录也默认落在上次使用的位置。
- **安装包自带 WinFSP 运行时**：`winfsp-x64.dll` 与 `launcher-x64.exe` 随挂载组件一同安装。FE-Mounter 静态依赖该 DLL，缺失时进程将无法启动，表现为「挂载盘不可用」且无任何报错；现于挂载前先做自检，缺失时直接说明原因并提示重新安装。
- **措辞统一**：全界面把「口令」改称「密码」，并同步英 / 俄译文。

### Changed

- **检查更新同时显示 GUI 与 CLI 版本号**：「发现新版本」与「已是最新」两种提示都带上当前 GUI 与配套 CLI 的版本号，避免只看 GUI 号对不上实际 CLI。英文 / 俄文界面同步。
- 版本号 2.1.3 → 3.0.0。
- **「入加密盘」可以直接指定已有加密盘**：目标里选一个现成的加密盘目录即可往里加文件；选到空目录会自动将其初始化为新加密盘，目录非空且尚非加密盘时先询问确认，避免将普通文件夹误转为加密盘。
- **任务历史记录「入加密盘」与「打包为一个文件」**：存任务时一并记下这两个选项，从历史恢复任务时自动回填。

### Fixed

- **中文文件名不再变成乱码**：勾选「显示命令行窗口」时，参数先写进一个临时批处理文件再交给 `cmd.exe`；该文件现在按控制台编码写出，参数里若含有该编码表示不了的字符（emoji、生僻字），自动改走不经过批处理的方式，保证参数原样传给命令行程序。
- **挂载后能看到文件、也能直接打开/执行**：依赖共享挂载组件（FE-Mounter）的修复，详见 `../CLI/CHANGELOG.md` 同版本 Fixed 条目。
- **添加文件/目录后的勾选框默认勾选且生效**：文件列表中每项前的勾选框此前仅「逻辑上选中」而界面未显示勾选，看似未生效，易被误认为需手动勾选。现于加载时将其对齐为默认勾选，勾选/取消也正常参与后续任务的文件筛选。
- **加密盘锁定后盘符仍能打开**：锁定状态下访问挂载盘（`Z:`）原本返回「设备未就绪」，易被误判为可重试错误而误以为仍可访问。现锁定状态一律返回「拒绝访问」：盘符仍在、可见，但双击无法打开、文件无法读取，真正实现「锁定即拒访」。
- **「入加密盘」选项进加密模式即时可见**：此前要切到别的模式再切回来，「入加密盘」才出现（加密盘能力探测是异步子进程，完成时刻可能落在界面初次布局之后，只靠属性变更通知会漏掉一次重算）。现在探测完成后除了属性通知，还会按固定间隔兜底重算几次显隐，一进加密模式就能看到该选项。
- **加密盘里的 `.ptd` 外部删除被拦、经盘符删除正常**：依赖共享挂载组件（FE-Mounter）的修复。占用保护此前因打开时访问权取 0 而完全无效（零权限句柄不参与 Windows 共享冲突仲裁），现在改为只读打开且不共享 `DELETE`，机制说明详见 `../CLI/CHANGELOG.md` 同版本条目。
- **1 分钟空闲自动锁真的会触发**：依赖共享挂载组件（FE-Mounter）的修复。超时判定原本按「距上次读写」算，被系统持续轮询目录与属性不断重置；且判定是惰性的，用户不动就永远不检查。现在只有真正的读写 / 新建 / 删除 / 改大小才算「使用」，挂载进程另有后台定时器主动上锁。
- **PQC（后量子）默认勾选确认**：加密模式下 PQC 选项默认勾选；当配套 CLI 支持 `pqc=1` 时保持默认启用，本次一并复核确认。

## [GUI-WinUI 2.1.3] - 2026-10-04

配套 CLI 期望版本 2.9.0。本版本的批量任务更快，也更省内存。

### Added

- **新增「包装密钥 / 解开密钥」两个动作**：动作区多了一组单选，跟「生成密钥对」并列，不另起窗口 —— 沿用现有的文件选择区、输出密码和密码框，填入一份 32 字节的密钥文件，选好算法（KWP / AES-KW / 收件人公钥）即可。包装的是密钥而不是文件内容，所以加密模式、压缩、水印、分卷这些加密专属选项会一并收起。配套命令行程序没启用该能力时，这两个单选自动置灰。
- **新增 AES-256-GCM 算法选项**：加密模式与「文件算法」下拉里都能选了。依赖 CPU 的 AES-NI 指令，启动时跟着命令行程序的能力探测自动置灰。

### Fixed

- **密钥包装的两个动作点得动了**：此前按下「包装密钥 / 解开密钥」后，单选钮的选中标记会立刻自己弹回去，看起来像没反应 —— 界面倒是切到了对应的参数面板。现在正常点亮，与「生成密钥对」那组互斥的逻辑也修对了。
- **包装区块的行距与上方对齐了**：包装参数那几行挤在一起，与加密参数区的疏密不一致。现在行距与其它区域统一。
- **解密时密码只需输入一次**：加解密原本共用同一个密码对话框，解密时也要把密码再输一遍确认，而且沿用加密那套强度门槛校验 —— 旧版本里设过的密码未必满足现在的策略，照着填反而会把自己锁在门外。现在解密只校验非空，一次输入即过；加密仍保留确认框与强度提示。

### Changed

- **配套命令行程序升级到 2.9.0**。
- **批量加解密更快、更省内存**：图形界面的批量任务走的是同一套命令行内核。这版把「密码派生」和「数据加解密」分成两个阶段来调度，不再让十几个线程挤在一起抢派生名额，同时给派生阶段封了并发上限。实测 8 个 64MB 文件的批量加密从 3.4 秒降到 2.5 秒，峰值内存从约 1.5 GB 降到约 523 MB。
- **随附的更新器收紧了传输安全**：内置的自动更新器（Updater）只走 HTTPS（不再接受明文 `http`，杜绝降级绕过），下载跟随 GitHub 的 302 时每一跳都重新核对白名单，Windows 上证书吊销列表因网络环境不可达而握手失败时自动放宽重试一次（证书链与域名校验照旧），并且调用方没给 SHA256 摘要时一律拒绝安装。完整条目见 `../Updater/CHANGELOG.md`。
- **密钥包装与「后量子 PQC」两处界面问题**：包装动作下这个勾选框不再出现 —— 包装的是密钥，不经过载荷封装与水印签名那两步，留在界面上只是个按了没用的控件；另外「密钥包装」这个分组标签此前漏了翻译条目，英文与俄文下会直接露出中文，现在三语齐了。
- **下拉框的悬停提示在英文、俄文下不再是中文**：翻译逻辑对每个控件只走一个分支就返回，下拉框（ComboBox）命中自己的分支后跳过了提示处理，于是「包装密钥的算法」「文件载荷加密算法」等提示一直漏翻。现在所有控件的悬停提示统一兜底翻译。

## [GUI-WinUI 2.1.2] - 2026-10-03

配套 CLI 期望版本 2.8.0。本版本新增自动清理旧版命令行程序与就地下载入口，并修好了检查更新在部分网络环境下必然失败的问题。

### Added

- **自动清理旧版命令行程序**：命令行程序的文件名里带版本号，每装一次新版目录里就多一份，都留着白占地方。现在每次探测到命令行程序时会把目录里版本号低于目标版本的那几份删掉，同版本与更新的版本一律不动，你手动换过的版本也不会被误删。
- **找不到命令行程序时可以就地下载**：未检测到时弹窗里在「重试」与「关闭」之间多了一个「下载 CLI」，自动认与本 GUI 配套的确切版本，下到程序目录并校验完整性，不用自己去 GitHub 翻。
- **打包为单个容器**：选项行新增「打包为单个容器」，把一整个目录树或一批文件收进单个 `.ptd`，解密时自动展开回原来的目录结构。源文件不动。
- **命令行问「是否继续」时弹窗询问**：命令行遇到「是否覆盖已存在文件」这类询问，以往界面这边没人应答，任务会直接以退出码 1 秒退。现在界面读出命令行具体在问什么，弹窗把选项摆出来，你答完它接着跑 —— 控制台模式与重定向模式都一样。
- **删源目录前先问一句**：输入里有目录、又选了删除 / 安全擦除 / 移至回收站时，运行前会列出待删目录请你确认（超过 5 个折叠成「另有 N 个」）；取消就什么都不做。选「保留源文件」时不会有任何打扰。
- **分卷输出**：选项行新增「分卷输出」，勾上后填分卷大小、单位（MB / GB / TB 任选），密文会切成 `.001`、`.002` 这样的多卷，方便塞进 FAT32、邮件附件或分段上传；解密时随便挑一卷都行，程序自己把同组的卷找齐合并。默认不勾，行为和以前一样。
- **老版本命令行程序不再被「打包」坑到**：「打包为单个文件」此前是不管三七二十一直接发给命令行程序的，遇到不支持的旧版本就撞上「未知参数」，任务白跑。现在启动探测时先问一句它支不支持，不支持就把这个勾选框灰掉并取消勾选。

### Fixed

- **命令行要答案时不再自己判成拒绝**：密码是通过标准输入喂进去的，写完就把输入通道关了；命令行随后想问你一句是否继续，读到的却是「没有输入」，于是当成你答了「否」并退出。界面与命令行之间现在改走一条独立的应答通道，问答不再受密码通道影响。
- **检查更新不再必然失败**：此前证书吊销检查过严，在拦吊销列表的网络环境下所有 HTTPS 请求都握手失败，界面只显示「检查失败：network_failed」；现在改用系统证书库并放宽吊销检查，同时自动沿用你在系统里设置的代理。
- **分卷大小输入框不再看不清输入的数字**：填写分卷大小时，数字框右侧的增减按钮会压在输入区上，打进去的字符被按钮挡住看不见。现在把按钮挪到输入区外侧并加宽输入框，边输边看得到。
- **预览解密的中文不再乱码**：预览是边收边显示的，一个汉字正好被切成两半送到界面，此前每一块都单独解码，切在汉字中间的那块就变成一串问号。现在跨着块接着解码，完整显示。
- **水印私钥不再明文摊在临时目录里**：用了「签名水印」又往密码框里粘私钥时，私钥会落一个临时文件。现在这个文件收紧到只有当前用户能读、且用完即删；每个任务各自一份，不会互相覆盖（将来并行跑多个任务也不会拿错钥匙）。唯一残留风险是程序被强杀或崩溃，那一刻来不及删。
- **切换加密 / 解密时滚动条不再莫名消失**：在加密与解密之间来回切，选项区右侧的滚动条有时会自己不见，再切一次又好了。现在每次切换后都重新算一遍布局，滚动条老实待着。
- **「删源目录」的提示改得和实际动作一致**：实际删的是目录里的文件、目录本身留着（默认输出到源目录时密文就落在目录里，目录也不会空），提示却写成「源目录将被删除」，容易让人以为整棵目录树连根拔起。现在如实说明「源目录中的文件将被……（目录本身保留）」。

## [GUI-WinUI 2.1.1] - 2026-10-02

配套 CLI 期望版本 2.7.1。本版本新增预览解密，主题切换收进「视图」菜单并跟随系统，窗口底改用 Mica，找不到 CLI 时可直接下载，浅色模式的混排问题一并修掉；另补齐英文与俄文界面的漏翻文案，修正长文本横排溢出与下拉框回落成中文的问题。

### Added

- **预览解密**：文件列表旁新增「预览...」，选好密文后弹出密码，在新窗口里看到内容前若干字节，不必真的解密出文件；支持「下一个文件」连续查看，字节数可调。
- **主题切换收进「视图」菜单**：不再每次启动都强制深色，改为「视图 → 主题」里选浅色 / 深色 / 跟随系统，选择即生效并记住；任务历史与任务汇总弹窗也跟着换配色。
- **窗口底改用 Mica**：此前试过 Acrylic，实际效果是窗口整体发黑、几乎不透底，改用系统的 Mica 材质，透出桌面壁纸而不糊成一片。背景调节项从「视图」菜单移除，不再给用户一堆难以预期的旋钮。
- **找不到 CLI 时可以直接下载**：未检测到命令行程序时，弹窗里在「重试」与「关闭」之间多了一个「下载 CLI」，自动认与本 GUI 配套的确切版本，下到程序目录并校验完整性，不用自己去 GitHub 翻。

### Changed

- **后量子开关不再误报**：命令行程序不支持时，「后量子 PQC」勾选框会自动关闭，不会再向它发送不认识的选项。
- **含特殊字符的路径不再被改写**：控制台方式运行命令行程序时，参数逐项写入临时脚本再执行，路径里的 `%`、`!`、`&` 等字符保持原样。
- **多收件人临时文件更稳**：写入失败会直接取消任务并说明原因，不会把含逗号的原文当作收件人列表发出去。
- **国庆配色柔和了**：各层底色的明度差收窄，靠描边而不是靠色相分层，红底上的白字也更清楚；跟随系统时按系统实际的深浅取色。

### Fixed

- **浅色模式不再黑白字混排**：主题在界面加载前就定好，之前一半控件换配色、一半仍取旧值；对话框与任务汇总也跟随所选主题，不再一律深色。
- **红底上的字看得见了**：运行/取消按钮与勾选框的强调色文字保持白色，之前被刷成国旗红，变成红底红字。
- **英文 / 俄文漏翻补齐**：后量子密码、使用 X448 曲线、签名水印、水印签名密钥、私钥 PEM 提示、压缩级别等文案补上英 / 俄译文。
- **鼠标悬停提示跟随当前语言**：此前提示文字写死成中文，切换语言后不跟着变。
- **英文下拉框里的选项回落到中文**：下拉框的本地化分支被通用分支抢先匹配，已调整顺序。
- **长文本不再横着顶出窗口**：英文 / 俄文下动作、密钥管理、选项三行改为上下排列并换行显示。
- **中文弱密码不再被放行**：此前只要含非 ASCII 字符就直接判为合格，重复同一汉字的密码也能通过；现在非 ASCII 只算一类字符，全同字符密码一律拒绝，与 Qt 版判定一致。
- **任务历史收紧到仅本人可读**：历史目录此前沿用继承权限，现在目录与文件都改为仅当前用户可访问，与 Qt 版一致。

## [GUI-WinUI 2.1.0] - 2026-10-02

配套 CLI 期望版本 2.7.0。本版本把后量子密码、签名水印、SM4-GCM 与 X448 曲线接进界面，修正了一批选项显示、命令预览与布局问题，界面与 Qt 版保持一致，版本号一并升到 2.1.0。

### Added
- **后量子开关**：「选项」行新增「后量子 PQC」勾选框，默认开启——非对称收件人改用「X25519 + ML-KEM-768」混合密钥，水印签名改用 ML-DSA-65；取消勾选则回到经典 X25519 / X448 + RSA 路径。当前 CLI 不支持时该勾选框自动关闭。
- **签名水印**：新增「签名水印」勾选框，勾选后出现签名密钥行（密码框 + 浏览按钮），可粘贴密钥内容或读取密钥文件。不填密钥也能加密，只是写入未签名水印记录。
- **水印密钥不在界面上出现**：签名密钥在密码框中输入、不回显明文；命令预览里的密钥参数一律显示为 `<private-key>`，历史记录只存占位符，从历史恢复任务时需重新输入。
- **文件算法下拉**：选中「X25519 非对称」时，模式框右侧出现「文件算法：」下拉（XChaCha20-Poly1305 / AEGIS-256 / SM4-GCM），指定文件本身的加密强度，非对称部分只负责保护会话密钥。
- **SM4-GCM 算法**：加密模式下拉新增「SM4-GCM」。
- **使用 X448 曲线**：新增同名勾选框，勾选后非对称封装与「生成密钥对」改用 X448 曲线；解密时按容器内的收件人条目自动匹配，无需设置。
- **任务历史记录新增字段**：历史开始保存后量子、水印、水印密钥与文件算法，老记录按默认值读取，从历史恢复任务时一并还原。
- **下载 CLI 入口**：「CLI 未找到」对话框与工具菜单均可按当前版本拉取配套 CLI，下载后校验 SHA256 并自动替换，完成后重新探测。

### Changed
---

- **选项区改为横向勾选框排列**：后量子、使用 X448、签名水印与「覆盖已存在文件」「生成校验单」同排，签名私钥独立成行，勾选后才出现。
- **加密模式统一写作「X25519 非对称」**：曲线由「使用 X448」勾选框决定。
- **动作与密钥管理互斥**：选中其中一组会自动清掉另一组的勾选，不会出现两个动作同时点亮。
- **参数下发顺序与命令预览格式**与 Qt 版一致，私钥参数一律遮蔽。
- **版本号升到 2.1.0**（配套 CLI 2.7.0）：程序集版本、推荐下载的 CLI 文件名与下载标签一并跟随。

- **安装包各装各的目录**：Qt 版装到 `FileEncryptor (Qt)`，WinUI 版装到 `FileEncryptor (WinUI)`，两个版本可以同时装在机器上互不覆盖；开始菜单按目录分开，桌面快捷方式各自带框架标注。
- **参数逐项传递与超时兜底**：调用更新器时参数按列表逐项下发，更新器起不来、没有输出或超时都会被捕获并提示，不会静默无反应。

### Fixed
- **命令预览不再显示私钥明文**：勾选签名水印并填入密钥（或「浏览…」读进来）后，预览与输出日志里原本跟着私钥正文，现在一律只显示 `<private-key>`。
- **窗口启动即退出**：勾选框初值改在代码里设置，XAML 不再写 `IsChecked`，避免解析 XAML 时失败；崩溃时的异常与调用栈写入 `crash.log`，下次启动可直接查看。
- **密钥管理三项下不再显示加密专属字段**：选「生成密钥对 / 密码派生 / 导出公钥」时隐藏加密模式、压缩、源文件处置、生成校验单与签名水印，并清掉对应勾选，CLI 不会收到对当前动作无意义的开关。
- **解密与批量解密下不再残留「加密模式」与「压缩」行**：两处改为整行收起（含标签与级别输入）。
- **非对称模式不再误用 SM4 参数**：此前模式索引错位，选到非对称却下发 `-m sm4`。
- **非对称模式现在也能压缩**：CLI 本就支持非对称压缩，此前界面把非对称排除在外。
- **构建前请保持工程目录干净**：工程目录下如果残留 `MainWindow.xaml` 一类的副本会被一并编译，构建前顺手清掉即可。
- **更新器起不来不再一直转圈**：检查请求 60 秒、下载 5 分钟未返回结果就中止更新器进程并提示；更新器进程本身起不来时立刻提示，不会干等它结束。
- **检查失败能看出原因**：网络不通、DNS 解析失败、连接超时、TLS 证书、GitHub 限流、找不到对应 release、下载域名未放行等情况各有对应说明，并附更新器返回的原始信息。
- **英文 / 俄文界面不再漏翻**：「后量子 PQC」「使用 X448」「签名水印」「水印签名密钥」及其提示、压缩级别标签此前仍显示中文，补齐中 / 英 / 俄词条后三语一致。
- **悬停提示跟着语言切换**：后量子、使用 X448、签名水印、文件算法的悬停说明此前不参与翻译，切换语言后照旧显示中文。
- **英文 / 俄文下文字不再被裁掉**：「动作」「密钥管理」「选项」三行控件在英文与俄文下比中文长得多，横排会超出卡片宽度；非中文界面改为逐行排列，文字完整可见，中文保持一行排开。
- **下载按文件大小校验**：从更新结果里取到的文件大小会一并传给更新器，落盘后比对，缺失 SHA256 时也不会把错误页当安装包。
- **MSI 的版本号跟着程序走**：安装包此前固定标成 2.0.1，和程序的 2.1.0 对不上。现在版本号只在 `installer/FileEncryptorGUI.Installer.wixproj` 里写一次，MSI 的版本号与安装文件名会一起跟着变。
- **更新器随安装包一起装进程序目录**：安装包里带上 Updater.exe，装完就能直接用「检查更新」，不用另外去拷一个更新器文件。

## English Version

# ChangeLog - FileEncryptor GUI (WinUI 3 / Windows)

This file records changes to the **FileEncryptor GUI (WinUI 3)** subproject. For the Linux Qt6 version, see [`../GUI-Qt/CHANGELOG.md`](../GUI-Qt/CHANGELOG.md); for the CLI, see [`../CLI/CHANGELOG.md`](../CLI/CHANGELOG.md); for the auto-updater, see [`../Updater/CHANGELOG.md`](../Updater/CHANGELOG.md).

The format follows [Keep a Changelog](https://keepachangelog.com/) and version numbers follow [Semantic Versioning](https://semver.org/).

## [GUI-WinUI 3.3.0] - 2026-11-21
### Added
- Minecraft-style achievement system: unlock toasts (Composition keyframe bounce-back) and an "Achievements..." list panel in the status bar.
- Quick start (v1): a five-page first-run wizard covering encryption, passwords/keys, vaults and safe habits; reopen it from the status bar.
- Triggered by real actions: successful encryption/decryption, mounting, decryption failure, successful post-quantum encryption, snapshot backup, and ciphertext sharing; achievement state is persisted locally.
- Music player: embedded in Settings, plays bundled tracks from `Musics/`, with repeat-one / playlist-loop / shuffle and seeking; unlocks the first-play and listen-through achievements.
- Too-short passwords now show an inline hint under the password box: policy reasons are shown live and the OK button disabled for encryption-type tasks, instead of the error ending up in the terminal (entering an existing password for decryption/unpack is not blocked).
- Single-instance guard: launching again raises the existing window and exits the new process.

### Fixed
- Achievement toasts never showed up: `AchievementService.Unlocked` fires on a background thread, and creating a XAML control there throws 0x8001010E (RPC_E_WRONG_THREAD) -- which the try/catch swallowed, so the log had `unlock` but no toast. Cache the UI thread's DispatcherQueue at startup and marshal the show call back with TryEnqueue.
- Toasts appeared but never animated: WinUI 3's `Visual` has no `Translation` property (that is Windows.UI.Composition 22H2+), so `StartAnimation` failed with "property was not found" and every keyframe was dead. Renamed the property to `Offset`.
- Toast moved from a standalone Window into the main window: it is now a UserControl on MainWindow's AchievementOverlay, stacked in the top-right and removed from its parent on close.
- PQC checkbox no longer resets when switching to decrypt or key generation; it is hidden, not cleared, so switching back to encrypt leaves it on by default.
- Trimmed five more bits of filler from Settings: the "takes effect immediately" note under language, a duplicate audit line, achievement progress, the about blurb, and the CLI recheck note.
- Added runtime.log: short tags and numbers only, no paths or passwords, 1MB rollover. WinUI writes to `%LOCALAPPDATA%/FileEncryptor/GUI/`; startup, config, achievements, toasts and task exit codes all get a line.

- MSI fix: `mscordaccore_amd64_amd64_*.dll` version mismatch after SDK updates broke packaging (aligned with the actual file); added the missing `System.Numerics.Vectors.dll`.
- Drag-and-drop onto the file list did nothing: `DragOver` now sets `e.Handled` (required on WinUI 3); failed drops and cancelled folder pickers now show a status message instead of staying silent.

## [GUI-WinUI 3.2.0] - 2026-11-15
- **Built-in terminal fixes**: batch tasks no longer show duplicate scrolling, misaligned Chinese text, or hang after running for a long time; progress and logs are shown in separate areas, and the status bar "Completed x / of N" refreshes in real time.
- **Installer package slimmer**: MSI reduced from 62.8 to 42.6 MB (unused framework components removed), with no change in functionality.
- **Uninstall via the system UI**: the Start menu "Uninstall" entry now invokes Windows Installer; the installer package no longer bundles a separate 180 MB uninstaller; uninstalling automatically closes processes holding files and cleans up the installation directory.

### Security
- File paths in task history are now stored encrypted, so no plaintext paths remain on disk; legacy records remain compatible.
- Added "Verify Audit..." to the status bar: select an audit log and a key to check whether the log has been altered.

### Added
- Vault snapshots: backup / verification / restore, plus sharing an individual file inside the vault with a designated contact.
- Read-only browsing and download from cloud storage (WebDAV), with the passphrase never written to disk.
- Batch tasks support exclusion patterns and "skip hidden files."
- "Vault → Rebuild Index...": when the index is inconsistent with the vault contents, recover files from the in-vault file headers.
- "Temporarily Do Not Lock": choose a pause duration (2 minutes to 24 hours); locking automatically resumes when it expires.

### Changed
- Minimum passphrase requirement raised to 12 characters containing 3 character classes (aligned with the CLI).
- The "Password-free on This Machine" toggle moved to the mount dialog: when checked, unlocking this vault on this machine no longer requires a passphrase.

### Fixed
- Buttons at the bottom of the vault page were clipped and could not be scrolled to.
- Batch tasks no longer pop up a black console window; all output goes to the built-in terminal.
- Issue where an upgrade install still left the old version (the installer package now deletes old files before copying).
- Regular encryption no longer requires entering the passphrase twice (confirmation is only required when setting a passphrase for a new vault).
- Issue where file preview reported "file not found" / "preview failed."
- Issue where the vault auto-locked while watching movies or reading.
- "Temporarily Do Not Lock" previously expired immediately after being set.
## [GUI-WinUI 3.0.1] - 2026-10-06

### Added
- **Added "Eject Disk" and "Format Vault" to "Tools → Vault"** (shared with the Qt front end, now ten entries in total): eject uses the mounter component's `ipc-call eject`, where the background process holding the drive letter stops its service and exits to release the letter, without force-killing the process (so finalization such as flushing the index to disk is not skipped); formatting calls the CLI `--vault-format` to clear all files in the vault, with an irreversible confirmation and a prompt for the vault passphrase beforehand; the vault identity and passphrase are preserved.
- The volume label of the mounted drive in File Explorer was changed to "Encrypted Disk" (previously the length was mistakenly set by character count, cutting the Chinese label in half a character); the "File system" row on the Properties page was restored to the product identifier `FE-Vault`; "Capacity" is shown based on the actual content size inside the vault (including the space used by `.feindex` and `vault.meta`), rather than free space remaining.

### Fixed
- **Newly added files not visible after mounting**: the index held by the mount process was no longer synchronized with the disk; it now automatically reloads when `.feindex` changes, so files encrypted into the vault by the GUI appear without remounting.
- **Extra newlines printed in the command-line window progress**: frame rendering now leaves a one-column margin to avoid cursor misalignment caused by terminal auto-wrapping, and warnings during vault import are now emitted together after the frame ends.
- **Main task "■ Cancel" not working**: in system-console mode the CLI was previously launched indirectly via `cmd.exe /c fe_run_xxx.cmd`, so `Cancel()`'s `Kill` could only terminate `cmd.exe` and not the CLI child process behind it — clicking Cancel left the task running in the background with the progress bar frozen. The CLI is now launched directly by path with exact UTF-16 arguments (also eliminating OEM-codepage garbling of Chinese text in temporary `.cmd` files), and `Cancel()` can terminate the CLI immediately.
- **Idle auto-lock not triggering for a long time**: the mount parameter `PostCleanupWhenModifiedOnly=1` made WinFsp deliver the `Cleanup` callback only for files that were "modified/deleted"; plain browsing or reading (unmodified opens) received no callback, so the open-handle count only increased and never decreased, and the idle timeout was never met (the vault stayed unlocked for minutes or longer while unused). This optimization is now disabled so `Cleanup` is always delivered; directory handles are no longer counted as usage (File Explorer folder views hold directory-change notification handles for long periods), and the timeout grace period is doubled when handles are held for a long time, guaranteeing a lock within at most 2 minutes. Also fixed a `FeCtx` leak on each read-only open.
- **GUI statistics all zero after vault import**: the vault-import path previously never wrote the `FILEENCRYPTOR_STATS_FILE` statistics JSON (that write existed only in the batch encrypt/decrypt `process_files` routine), so the GUI read an empty file on exit and the completion panel showed 0 for `completed/skipped/failed/total`. The import finalization now writes statistics in the same format (including `files_done/files_failed/files_skipped/total_files/total_bytes`), so the GUI's final statistics are accurate.
- **Vault-import directory tree lost (cross-drive sources)**: the import rel_path previously normalized external/cross-drive sources with `std::filesystem::relative`, which returned a `..` prefix or fell back to a bare file name when judged abnormal, flattening the whole directory tree (e.g. `D:\temp\aaa\x.txt` landed as `x.txt`). It now uses `lexically_relative` and explicitly preserves the drive letter as the top-level directory: an external source `D:\temp\aaa\x.txt` is imported with rel_path `D/temp/aaa/x.txt`, i.e. `Z:\D\temp\aaa\x.txt` on the mounted drive, correctly preserving nested and Chinese subdirectory names.

### Changed
- **Window title build timestamp (diagnostic, reverted)**: a build timestamp was temporarily appended to the title (e.g. `FileEncryptorGUI 3.0.1 · 10-11 08:30`) to investigate the issue where an upgrade install of the same version did not replace files and kept running an old build; after the deployment pipeline was confirmed correct it was removed, and the title reverted to the plain version number.
- Paired with CLI 3.0.1: when "Import to Vault" is checked for encryption, the command-line window shows multiple progress lines according to the number of parallel cores (frame-based output, one line per thread).
- Version number raised to 3.0.1 in sync with the CLI.
- Paired with the CLI / shared mount component FE-Mounter 3.0.1 hotfix: read-ahead caching is enabled by default for mounted drives (scrolling in File Explorer no longer stutters frame by frame on vaults with many files); idle auto-lock now triggers only when "no program is holding the drive and the 1-minute limit is reached"; a vault import in which only individual files fail while the rest succeed no longer falsely reports "program execution failed."

### Security / Performance
- **Mounted-drive enumeration greatly accelerated**: the underlying `vdisk.dll` adds derived index caches (path → index O(1), parent directory → child entries O(number of children), directory set O(1), capacity statistics O(1)) and throttles `.feindex` change detection from every call to 200 ms polling. When a vault containing thousands of encrypted files is mounted, scrolling the list in File Explorer no longer stutters like a slideshow (benchmarks show roughly a 23× enumeration speedup).
- **Fixed a stack overflow in the mount process's directory buffer (high severity)**: `wf_ReadDirectory`'s fixed 512-WCHAR stack buffer previously filled in the size using the byte length of the actual file name; an overlong file name could write past the buffer and smash the stack frame; a guard now skips overlong names.
- **Hardened vault index against path traversal (medium severity)**: index parsing rejects absolute paths, drive letters, and `.` / `..` components, and `.ptd` output paths reject `..` outright, preventing forged index entries from writing ciphertext outside the vault.
- **Mounted drives support rename / move**: renaming a mounted vault previously reported "MSDOS function invalid" (the mount layer had no Rename callback); both the underlying `vdisk.dll` and FE-Mounter now implement it — file renames and directory renames (including recursively updating index paths for child entries and moving their respective `.ptd` files) work; an existing target returns a conflict rather than being overwritten. **Hotfix (2026-10-21)**: the WinFSP driver uppercases the Rename `FileName` and the parent-directory segment of the move target, while the index stores the original case, causing all rename/move operations to report "item not found," directory case splitting when moving into a subdirectory, and failure to open paths with mixed case. `vdisk.dll` has been fixed (case-insensitive unified lookup keys, `.ptd` paths assembled using the index's original case, and removal of phantom self-nesting in directory readdir); it must be updated together with the new `vdisk.dll`.
- **Copying in / creating folders on the mounted drive also preserves the directory tree**: the mount layer previously wrote directories to the index as zero-byte files, causing entire folder levels to "disappear" in File Explorer and become inaccessible. Index entries now treat `is_dir` as a first-class citizen, and the mount layer uses a directory-aware creation interface — `mkdir` / dragging a folder into the drive registers only a directory entry (no meaningless `.ptd` is created); directory listing, property queries, and directory checks all honor this flag.
- **Removed O(N²) re-encryption from vault-import index writes**: batch import previously re-encrypted the entire index on every appended entry (about 5+ minutes for 2,100 files); it now uses O(1) amortized appends plus a single write at the end, so total import time grows linearly with the number of files.

## [GUI-WinUI 3.0.0] - 2026-10-05

Expected paired CLI version: 3.0.0.

### Added

- **Graphical operation entries for vaults**: the encryption panel adds an "Import to Vault" checkbox and vault-directory browser (the entire row is hidden and any stale path cleared when the capability is unavailable); "Tools → Vault" provides eight entries — create a vault / view files in a vault / change a vault's passphrase / generate a recovery code / recover a passphrase with a recovery code / mount as a drive / temporarily lock / unlock again — with user-friendly wording for the menu items; internal maintenance actions (rebuild index / re-encrypt within the vault / delete recovery key) are not exposed to users. The underlying capabilities are handled by M0–M6 of the paired CLI 3.0.0; see `../CLI/CHANGELOG.md` for details.
- **Mount as a drive**: a vault is mounted as a drive letter, held by a background mount process; it auto-locks after 1 minute of inactivity, as noted in the mount dialog. The drive letter defaults to `Z:` and remembers the last used letter — the dialog pre-fills it next time; leaving it unchanged reuses it, changing it takes effect; the vault directory also defaults to the last used location.
- **Installer package bundles the WinFSP runtime**: `winfsp-x64.dll` and `launcher-x64.exe` are installed together with the mount component. FE-Mounter statically depends on this DLL; if it is missing the process cannot start, appearing as "mounted drive unavailable" with no error at all; a self-check now runs before mounting, and if it is missing the cause is stated directly with a prompt to reinstall.
- **Unified terminology**: the whole UI now uses "password" instead of "passphrase," with English / Russian translations updated accordingly.

### Changed

- **Update check shows both GUI and CLI version numbers**: both the "new version available" and "already up to date" prompts now include the current GUI and paired CLI versions, avoiding a mismatch between the GUI number and the actual CLI. English / Russian UI updated accordingly.
- Version number 2.1.3 → 3.0.0.
- **"Import to Vault" can target an existing vault directly**: choose an existing vault directory as the target to add files to it; selecting an empty directory automatically initializes it as a new vault, while a non-empty directory that is not yet a vault triggers a confirmation first, to avoid accidentally converting an ordinary folder into a vault.
- **Task history records "Import to Vault" and "Package into a Single File"**: these two options are saved with a task and automatically restored when the task is recalled from history.

### Fixed

- **Chinese file names no longer turn into garbled text**: when "Show command-line window" is checked, arguments are first written to a temporary batch file and handed to `cmd.exe`; the file is now written in the console encoding, and if arguments contain characters that encoding cannot represent (emoji, rare characters), execution automatically falls back to a non-batch path, ensuring arguments reach the command-line program unchanged.
- **Files are visible and can be opened/executed directly after mounting**: depends on fixes in the shared mount component (FE-Mounter); see the Fixed entries for the same version in `../CLI/CHANGELOG.md`.
- **Checkboxes after adding files/directories are checked by default and effective**: the checkbox before each file-list entry was previously "logically selected" but not visually shown as checked, appearing ineffective and easily mistaken as requiring manual checking. It is now aligned to a default checked state on load, and checking/unchecking properly participates in file filtering for subsequent tasks.
- **Drive letter still opens after the vault is locked**: accessing the mounted drive (`Z:`) in the locked state previously returned "device not ready," easily misread as a retryable error and taken to mean the drive was still accessible. The locked state now always returns "access denied": the letter remains present and visible, but double-clicking cannot open it and files cannot be read, truly enforcing "locked means access denied."
- **"Import to Vault" option immediately visible upon entering encryption mode**: previously it appeared only after switching to another mode and back (vault-capability detection is an asynchronous child process that may complete after the initial UI layout, so relying solely on property-change notifications missed one recalculation). Now, after detection completes, visibility is recalculated a few more times at fixed intervals as a fallback, so the option is visible as soon as you enter encryption mode.
- **External deletion of `.ptd` files inside a vault is blocked, while deletion via the drive letter works normally**: depends on fixes in the shared mount component (FE-Mounter). The in-use protection was previously completely ineffective because the access right on open was set to 0 (a zero-permission handle does not participate in Windows sharing-conflict arbitration); it now opens read-only without sharing `DELETE`; see the same-version entry in `../CLI/CHANGELOG.md` for the mechanism.
- **The 1-minute idle auto-lock actually triggers**: depends on fixes in the shared mount component (FE-Mounter). Timeout was previously measured from "last read/write" and was continuously reset by the system polling directories and attributes; the check was also lazy, so it never ran while the user was idle. Now only genuine read/write / create / delete / resize counts as "usage," and the mount process has a separate background timer that proactively locks the vault.
- **PQC (post-quantum) default-checked confirmation**: in encryption mode the PQC option is checked by default; it remains enabled by default when the paired CLI supports `pqc=1`, reconfirmed in this release.

## [GUI-WinUI 2.1.3] - 2026-10-04

Expected paired CLI version: 2.9.0. Batch tasks in this release are faster and use less memory.

### Added

- **Added two actions, "Wrap Key / Unwrap Key"**: a new pair of radio buttons appears in the action area alongside "Generate Key Pair," with no extra window — reusing the existing file-selection area, output passphrase, and passphrase box; supply a 32-byte key file, choose an algorithm (KWP / AES-KW / recipient public key). What is wrapped is a key rather than file content, so encryption-specific options (encryption mode, compression, watermark, volume splitting) are all collapsed. When the paired command-line program does not enable this capability, the two radio buttons are automatically disabled.
- **Added the AES-256-GCM algorithm option**: now selectable both in the encryption mode and in the "File Algorithm" drop-down. It depends on the CPU's AES-NI instructions and is automatically disabled at startup according to the command-line program's capability detection.

### Fixed

- **The two key-wrapping actions are now clickable**: previously, after clicking "Wrap Key / Unwrap Key," the radio button's selected marker immediately bounced back, looking unresponsive — although the UI did switch to the corresponding parameter panel. They now light up normally, and the mutual-exclusion logic with the "Generate Key Pair" group has been corrected.
- **Line spacing in the wrapping section aligned with the area above**: the wrapping parameter rows were cramped together, inconsistent with the spacing of the encryption parameter area. Line spacing is now uniform with the other areas.
- **Passphrase entered only once when decrypting**: encryption and decryption previously shared one passphrase dialog, so decryption also required re-entering the passphrase for confirmation and applied the same strength-threshold validation as encryption — a passphrase set in an older version might not meet the current policy, and entering it as-is could lock the user out. Decryption now only checks for non-empty input and proceeds in one entry; encryption keeps the confirmation box and strength hints.

### Changed

- **Paired command-line program upgraded to 2.9.0**.
- **Faster, more memory-efficient batch encryption/decryption**: the GUI's batch tasks use the same command-line core. This release schedules "passphrase derivation" and "data encryption/decryption" as two separate phases, so a dozen-plus threads no longer contend for derivation slots, and a concurrency cap is set for the derivation phase. In tests, batch encryption of 8 × 64 MB files dropped from 3.4 s to 2.5 s, and peak memory from about 1.5 GB to about 523 MB.
- **Bundled updater tightens transport security**: the built-in updater (Updater) now uses HTTPS only (no more plaintext `http`, eliminating downgrade bypasses), re-checks the whitelist on every hop when following GitHub 302 redirects, automatically relaxes and retries once when a handshake fails because the certificate revocation list is unreachable on Windows (certificate-chain and domain validation remain in force), and refuses installation whenever the caller provides no SHA256 digest. See `../Updater/CHANGELOG.md` for the full entry.
- **Two UI issues with key wrapping and "Post-Quantum PQC"**: the checkbox no longer appears under wrapping actions — wrapping handles a key and does not go through payload encapsulation or watermark signing, so leaving it on screen was just a useless control; also the "Key Wrapping" group label previously lacked a translation entry and showed Chinese in English and Russian, now all three languages are complete.
- **Combo-box tooltips are no longer Chinese in English / Russian**: the translation logic returned after a single branch per control, so a ComboBox hit its own branch and skipped tooltip handling, leaving tooltips such as "wrapping key algorithm" and "file payload encryption algorithm" untranslated. Tooltips for all controls now use a unified fallback translation.

## [GUI-WinUI 2.1.2] - 2026-10-03

Expected paired CLI version: 2.8.0. This release adds automatic cleanup of old command-line programs and an in-place download entry, and fixes the issue where the update check always failed in certain network environments.

### Added

- **Automatic cleanup of old command-line programs**: the CLI executable's file name includes its version, so every new install left another copy in the directory, wasting space. Each time the CLI is detected, copies with a version lower than the target version are now deleted; the same version and newer versions are left untouched, and versions you replaced manually are never mistakenly removed.
- **In-place download when the CLI is not found**: when not detected, the dialog now has a "Download CLI" button between "Retry" and "Close," automatically identifying the exact version paired with this GUI, downloading it to the program directory, and verifying its integrity — no need to hunt on GitHub.
- **Package into a single encrypted container**: the options row adds "Package into a Single Container," which packs an entire directory tree or a batch of files into a single `.ptd` and automatically expands it back to the original directory structure on decryption. Source files are untouched.
- **Dialog prompt when the CLI asks "Continue?"**: when the CLI encountered a prompt such as "overwrite existing file?", the UI previously gave no answer and the task exited immediately with code 1. The UI now reads exactly what the CLI is asking, presents the choices in a dialog, and resumes once you answer — in both console and redirected modes.
- **Confirmation before deleting source directories**: when the input contains directories and you selected delete / secure erase / move to recycle bin, the directories to be deleted are listed for confirmation before running (more than 5 are collapsed into "and N more"); canceling does nothing. Choosing "Keep source files" causes no interruption.
- **Split-volume output**: the options row adds "Split Volumes"; when checked, you specify a volume size and unit (MB / GB / TB), and the ciphertext is split into multiple volumes such as `.001` and `.002`, convenient for FAT32, e-mail attachments, or segmented uploads; for decryption any volume works — the program finds and merges all volumes of the same set. Unchecked by default, so behavior is unchanged.
- **Older CLI versions no longer tripped up by "packaging"**: "Package into a Single File" was previously sent to the command-line program unconditionally, so an older version without support hit "unknown argument" and the task was wasted. Startup detection now checks whether it is supported; if not, the checkbox is disabled and cleared.

### Fixed

- **CLI answers are no longer mistaken for a rejection**: the passphrase was fed through standard input and the input channel was closed after writing; when the CLI then tried to ask whether to continue, it read "no input" and treated that as a "no," exiting. The UI and CLI now use a separate answer channel, so the Q&A is unaffected by the passphrase channel.
- **Update check no longer always fails**: certificate revocation checking was previously too strict, so in networks that blocked the revocation list all HTTPS requests failed the handshake and the UI only showed "check failed: network_failed"; it now uses the system certificate store with relaxed revocation checking and automatically honors the proxy configured in the system.
- **Volume-size input no longer hides the entered number**: when entering a volume size, the increment/decrement buttons overlapped the input area, hiding typed characters. The buttons are now moved outside the input area and the field widened, so the number is visible as you type.
- **Chinese text in preview decryption no longer garbled**: the preview is displayed as data arrives, and a Chinese character could be split in half across chunks; each chunk was previously decoded independently, so the chunk containing half a character became a string of question marks. Decoding now continues across chunk boundaries for complete display.
- **Watermark private key no longer sits in plaintext in the temp directory**: using "Signed Watermark" and pasting a private key into the passphrase box wrote the key to a temporary file. That file is now restricted to the current user only and deleted immediately after use; each task gets its own copy so they cannot overwrite each other (and parallel tasks in the future cannot pick up the wrong key). The only residual risk is a force-kill or crash before deletion.
- **Scrollbar no longer vanishes when switching encryption / decryption**: switching back and forth between encryption and decryption sometimes made the scrollbar on the right of the options area disappear, only to reappear after another switch. Layout is now recalculated after every switch so the scrollbar stays put.
- **"Delete source directory" prompt now matches the actual action**: what is actually deleted is the files inside the directory, while the directory itself remains (with default output to the source directory, the ciphertext lands inside it so it is not empty), but the prompt said "the source directory will be deleted," making it seem the whole tree would be uprooted. It now accurately says "files in the source directory will be ... (the directory itself is preserved)."

## [GUI-WinUI 2.1.1] - 2026-10-02

Expected paired CLI version: 2.7.1. This release adds preview decryption, moves theme switching into the "View" menu with a Follow System option, switches the window backdrop to Mica, allows direct download when the CLI is not found, and fixes the mixed-color issue in light mode; it also fills in missing English and Russian translations and corrects horizontal overflow of long text and combo boxes falling back to Chinese.

### Added

- **Preview decryption**: a "Preview..." button is added next to the file list; after selecting ciphertext you are prompted for the passphrase and can view the first few bytes of the content in a new window without actually decrypting a file; supports "Next File" for continuous viewing, with an adjustable byte count.
- **Theme switching moved into the "View" menu**: instead of forcing dark mode on every startup, you now choose Light / Dark / Follow System under "View → Theme"; the choice takes effect immediately and is remembered; the task history and task-summary dialogs follow the same theme.
- **Window backdrop switched to Mica**: Acrylic was previously tried, but it made the whole window dark and almost opaque; the system Mica material is now used, letting the desktop wallpaper show through without blurring into a smear. Background-adjustment items were removed from the "View" menu, sparing users a bunch of unpredictable knobs.
- **Direct download when the CLI is not found**: when the command-line program is not detected, the dialog now has a "Download CLI" button between "Retry" and "Close," automatically identifying the exact version paired with this GUI, downloading it to the program directory, and verifying integrity — no need to hunt on GitHub.

### Changed

- **Post-quantum toggle no longer misreports**: when the command-line program does not support it, the "Post-Quantum PQC" checkbox is automatically turned off, so unrecognized options are no longer sent to it.
- **Paths with special characters are no longer rewritten**: when running the CLI in console mode, arguments are written item by item into a temporary script before execution, and characters such as `%`, `!`, and `&` in paths are preserved as-is.
- **More robust multi-recipient temporary files**: a write failure now cancels the task outright and explains the cause, instead of sending raw text containing commas as a recipient list.
- **National Day color scheme softened**: the lightness differences between background layers were narrowed, layering by outlines rather than hue, and white text on red is clearer; Follow System now uses the system's actual light/dark colors.

### Fixed

- **No more mixed black-and-white text in light mode**: the theme is now determined before the UI loads, whereas previously half the controls had new colors and half still used old values; dialogs and task summaries also follow the selected theme instead of always being dark.
- **Text on red backgrounds is now visible**: the accent text on Run/Cancel buttons and checkboxes stays white; it was previously painted the flag's red, resulting in red text on a red background.
- **Missing English / Russian translations filled in**: text for post-quantum cryptography, using the X448 curve, signed watermark, watermark signing key, private-key PEM hints, compression level, and more now have English / Russian translations.
- **Tooltips follow the current language**: tooltip text was previously hard-coded to Chinese and did not change when the language was switched.
- **Options in English combo boxes falling back to Chinese**: the localization branch of the combo box was preempted by a generic branch; the order has been adjusted.
- **Long text no longer pushes out of the window horizontally**: in English / Russian the three rows (actions, key management, options) are now stacked vertically with word wrapping.
- **Weak Chinese passphrases no longer accepted**: previously any non-ASCII character automatically qualified, so a passphrase repeating the same Chinese character passed; non-ASCII now counts as just one character class, and all-identical-character passphrases are rejected, matching the Qt version's logic.
- **Task history restricted to the current user only**: the history directory previously used inherited permissions; both the directory and its files are now accessible only to the current user, matching the Qt version.

## [GUI-WinUI 2.1.0] - 2026-10-02

Expected paired CLI version: 2.7.0. This release integrates post-quantum cryptography, signed watermarks, SM4-GCM, and the X448 curve into the UI, fixes a set of option-display, command-preview, and layout issues, keeps the interface consistent with the Qt version, and raises the version number to 2.1.0.

### Added
- **Post-quantum toggle**: the "Options" row adds a "Post-Quantum PQC" checkbox, enabled by default — asymmetric recipients use a "X25519 + ML-KEM-768" hybrid key and watermark signing uses ML-DSA-65; unchecking returns to the classic X25519 / X448 + RSA path. The checkbox turns itself off when the current CLI does not support it.
- **Signed watermark**: adds a "Signed Watermark" checkbox; checking it reveals a signing-key row (passphrase box + Browse button), where you can paste key content or read a key file. Encryption works without a key too, but writes an unsigned watermark record.
- **Watermark key never appears in the UI**: the signing key is entered in a passphrase box and never echoed in plaintext; key parameters in the command preview are always shown as `<private-key>`, history stores only a placeholder, and recalling a task from history requires re-entering it.
- **File algorithm drop-down**: when "X25519 Asymmetric" is selected, a "File Algorithm:" drop-down (XChaCha20-Poly1305 / AEGIS-256 / SM4-GCM) appears to the right of the mode box, specifying the encryption strength of the file itself, while the asymmetric part only protects the session key.
- **SM4-GCM algorithm**: "SM4-GCM" added to the encryption-mode drop-down.
- **Use the X448 curve**: adds a checkbox of the same name; when checked, asymmetric encapsulation and "Generate Key Pair" use the X448 curve; decryption automatically matches based on the recipient entries in the container, so no setting is needed.
- **New fields in task history**: history now records post-quantum, watermark, watermark key, and file algorithm; older records are read with default values and all fields are restored when a task is recalled.
- **Download CLI entry**: both the "CLI Not Found" dialog and the Tools menu can fetch the paired CLI for the current version; after download it verifies SHA256 and replaces it automatically, then re-detects.

### Changed
- **Options area changed to a horizontal checkbox layout**: post-quantum, use X448, signed watermark, "Overwrite Existing Files," and "Generate Checksum Manifest" are in one row, with the signing private key on its own row, appearing only when checked.
- **Encryption mode standardized as "X25519 Asymmetric"**: the curve is determined by the "Use X448" checkbox.
- **Actions and key management are mutually exclusive**: selecting one group automatically clears the other's checkbox, so two actions are never lit at once.
- **Parameter dispatch order and command-preview format** are consistent with the Qt version, with private-key parameters always masked.
- **Version raised to 2.1.0** (paired CLI 2.7.0): assembly version, recommended CLI download file name, and download label all follow suit.

- **Installer packages use separate directories**: the Qt version installs to `FileEncryptor (Qt)` and the WinUI version to `FileEncryptor (WinUI)`, so both can coexist on the same machine without overwriting each other; the Start menu is separated by directory and desktop shortcuts each carry a framework label.
- **Arguments passed item by item with timeout fallback**: when invoking the updater, arguments are passed as a list item by item; a failure to start, no output, or a timeout are all caught and prompted, never silently ignored.

### Fixed
- **Command preview no longer shows the private key in plaintext**: after checking "Signed Watermark" and entering a key (or reading one via "Browse..."), the preview and output logs previously included the private key text; they now always show only `<private-key>`.
- **Window exited immediately on startup**: checkbox initial values are now set in code and XAML no longer specifies `IsChecked`, avoiding XAML parsing failures; on a crash the exception and call stack are written to `crash.log` for review at the next launch.
- **Encryption-specific fields no longer shown under the three key-management items**: selecting "Generate Key Pair / Derive Key from Passphrase / Export Public Key" hides encryption mode, compression, source-file disposition, checksum-manifest generation, and signed watermark, and clears the corresponding checkboxes so the CLI receives no switches irrelevant to the current action.
- **No leftover "Encryption Mode" and "Compression" rows under decryption and batch decryption**: both are now collapsed as whole rows (including labels and level inputs).
- **Asymmetric mode no longer misuses SM4 parameters**: a previous mode-index mismatch sent `-m sm4` even when asymmetric was selected.
- **Asymmetric mode can now be compressed**: the CLI already supported asymmetric compression, but the UI previously excluded it.
- **Keep the project directory clean before building**: leftover copies such as `MainWindow.xaml` in the project directory get compiled too; simply remove them before building.
- **Updater failure no longer spins forever**: if a check request returns nothing within 60 seconds or a download within 5 minutes, the updater process is terminated and a prompt is shown; if the updater process itself cannot start, a prompt appears immediately instead of waiting idly for it to finish.
- **Check failures now show the cause**: network unreachable, DNS resolution failure, connection timeout, TLS certificate, GitHub rate limiting, no matching release, download domain not whitelisted, and other cases each have a corresponding explanation, along with the raw message returned by the updater.
- **No missing translations in English / Russian UI**: "Post-Quantum PQC," "Use X448," "Signed Watermark," "Watermark Signing Key," and their tooltips, plus the compression-level label, previously still showed Chinese; after adding Chinese / English / Russian entries all three languages are consistent.
- **Tooltips follow the language switch**: tooltips for post-quantum, use X448, signed watermark, and file algorithm previously did not participate in translation and still showed Chinese after switching languages.
- **Text no longer clipped in English / Russian**: the "Actions," "Key Management," and "Options" rows are much longer in English and Russian than in Chinese and overflowed the card width when arranged horizontally; non-Chinese UIs now stack rows line by line so text is fully visible, while Chinese keeps the single-line layout.
- **Downloads verified by file size**: the file size from the update result is passed to the updater and compared after writing to disk, so an error page is not mistaken for an installer package even when SHA256 is missing.
- **MSI version follows the program**: the installer package was previously fixed at 2.0.1, not matching the program's 2.1.0. The version is now written only once in `installer/FileEncryptorGUI.Installer.wixproj`, so the MSI version and installer file name change together.
- **Updater installed into the program directory with the installer package**: the installer package includes Updater.exe, so "Check for Updates" works right after installation with no need to copy an updater file separately.
