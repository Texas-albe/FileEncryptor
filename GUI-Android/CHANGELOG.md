# ChangeLog - FileEncryptor for Android

格式参考 [Keep a Changelog](https://keepachangelog.com/)，版本号遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

## [GUI-MAUI 1.3.0] - 2026-11-21
### Added
- 加密库文本可编辑：点文本文件多出「文本编辑」项。左侧行号列，JSON / XML / YAML / Shell / Python 按语法上色；一行太长折行时，续行不重复编号、用 ↳ 标出。点某一行弹输入框改，改完「保存」写回密文（改短了会截断，尾部不留旧内容）。文件按 400 行一页翻，未保存时返回会先问一句。
- 成就 Toast：恢复成就图标，文字精简为「成就已达成!」+ 成就标题两行。
- 新手教程：按钮顺序改为上一页 | 下一页 | 跳过；五页文案改为口语短句，三语同步。
- 加密库：新建目录改用与库管理一致的卡片浮层（原系统原生弹窗），支持回车创建、重名与非法名提示。
- Minecraft 风格成就系统：解锁 Toast、设置页「成就」入口与列表面板，补齐中英俄文案。
- 新手教程（v1）：首次启动弹出五页向导，覆盖加解密、口令密钥、加密库与安全习惯；设置页「新手教程」可随时重看。
- 真实操作触发：加解密成功、解密失败、后量子保护启用、播放器开始播放/听完整曲、导出独立 .ptd 视为分享密文。
- 多开防护：启动模式改 SingleTask，跨任务复用已有实例。
- 新手教程界面重做：对话框卡片式布局、页点指示器、正文可滚动。

### Changed
- 换主题后不再自己跳回主页：重建 Shell 会清空导航栈，原来靠外层再 `GoToAsync` 补跳，跟 Shell 自己的「回主页」抢先后，结果主题一换就跳回主页。改成目标路由交给新的 Shell 自己消费。
- 界面动画改成单条时间轴驱动：淡入和位移原来各自起一个计时器抢同一元素的动画通道，帧与帧对不齐，看着一顿一顿的。现在两条并到同一个 `Animation` 里；浮层收起也补上对称的位移。
- 注释里被切碎的句子补齐（文件头说明、字段说明、thunk 说明等一批）。
- 运行时换主题后重建界面：样式里的 `AppThemeBinding` 只在套样式那一刻取值，不重建的话深色下卡片还是白的、标题在深底上看不见；顺带解决换主题瞬间页面被量成一条的问题（重建前等一帧，窗口尺寸定下来再换）。设置页的语言/空闲锁定两个选择器改成有上下限的宽度，窄屏上不再把左边说明文字挤成一条。
- 新手教程的文案重写：说明改成平实话，删掉解释腔，中英俄三语同步更新。WinUI 和 Qt 端一样。
- 成就模型与规则改为两端共用：模型挪到 `shared/csharp/AchievementModels.cs`、规则挪到 `shared/csharp/AchievementLogic.cs`，Android 与 WinUI 引用同一份；两端服务文件相似度从 0.888 降到 0.126。
- 成就触发事件名集中到 `shared/csharp` 的 `AdvEvents` 常量：此前散在两端代码里各写一遍字面量，与 pack.json 对不上就静默不触发。三端（Qt / WinUI / Android）的常量表必须跟 pack.json 对得上，改了一边不同步就会红。
- 背景音乐改从 `shared/musics/` 取。原来三端各存一份 `Musics/`，内容一模一样，白占三倍空间；而且只有 Android 那份进了版本库，Qt 和 WinUI 这两份是构建必需却没入库，换台机器拉代码就编不出来。现在一份就够，三端各自拷到运行时读的位置。
- 成就图标不再拉伸 16x16 的源图，改用预先生成的 32x32 整数倍放大件，像素颗粒保持原样。
- 弱文字在浅色底上发虚：对比度只有 3.52:1，压到了 4.65:1。同时清掉了模板自带的十几个没人用的色值（Magenta、OffBlack、Gray 系列、Tertiary 等），标题样式改用语义色，不再用模板的 MidnightBlue。

### Removed
- 文本文件的「文本预览」入口删了：编辑器自带只读查看，两个入口干的是同一件事。编辑器顺带认 UTF-16 了（保存按原编码写回，编码不会被改成 UTF-8），二进制文件则直接提示改用十六进制预览。

### Fixed
- 加 runtime.log：落在 FilesDir，只记短标签和数字，不记路径和口令，1MB 滚动。启动、成就、Toast 有埋点，查问题不用翻崩溃日志猜。

- 八条界面文案没进英/俄词条表，英文和俄文界面会露中文：成就面板的解锁计数与空态、「打开编辑器失败」、加密库格式化相关的两条、native ABI 版本不匹配与保留目录名两条报错，以及编辑器的二进制提示。
- 成就根节点此前永远解锁不了：pack.json 约定 `fileencryptor:tick` 应用启动时触发一次，两端都没发这个事件；现在启动时补发。

## [GUI-MAUI 1.1.0] - 2026-11-15

### Security
- 设置页补充审计日志说明：桌面端审计用哈希链与外部锚点，移动端不写审计日志；同步中英俄三语文案。

正式版（补齐水印签名与格式化加密库）。配套 CLI 3.1.1，versionCode 8。

### Added
- 大部分功能与桌面端一致，具体请见桌面端功能列表 `../GUI-Qt/CHANGELOG.md`。
- 视频边导边播：统一把视频导到临时明文文件边导边播，起播前预填末尾 8MB；空间不够或导出失败时自动退回库内直读。GB 级别的大视频不再等全量导出，播放结束或锁库即删临时明文。
- 局域网共享：加密库可临时在本机开 HTTPS 共享，限速、访问日志与锁库即停都齐全。
- 批量移动：底层提供一次刷新、逐项改名、一次提交的批量接口，几十个项目一起移动比逐项处理快得多，进度页逐项显示，切到后台也不会被误锁。
- 水印签名：加密时可附带签名水印（ML-DSA-65 后量子签名或 RSA-3072 签名），用你的私钥给密文签名；事后用「工具 → 校验水印」选 .ptd 并（可选）提供对方公钥即可校验来源与完整性，并查看机器 ID、时间戳、随机数等元数据。
- 格式化加密库：在库菜单的「格式化加密库」可一键清空库内全部文件与文件夹，库密码、身份与加密设置保持不变。

### Changed
- 口令策略最低长度从 8 位提高到 12 位（保留常见弱密码表、纯数字/纯字母拒绝），与桌面端及 CLI 3.2.0 对齐；强度不足仍允许显式确认后继续。
- 性能：主题与静态文案缓存、下拉选项复用、资源占用采样移到后台、体积格式化免分配；底层分片索引只重写受影响的目录，段缓存淘汰改为常数时间，预读窗口按文件大小自适应。锁库时仍会清空内存里的明文索引，这一项没有为速度让步。

---

## English Version

The format follows [Keep a Changelog](https://keepachangelog.com/), and version numbers follow [Semantic Versioning](https://semver.org/lang/zh-CN/).

## [GUI-MAUI 1.3.0] - 2026-11-21
### Added
- Vault text editing: text files now offer a "文本编辑" entry. A line-number column on the left, syntax coloring for JSON / XML / YAML / Shell / Python, and soft-wrapped continuation lines marked with ↳ instead of a repeated number. Tap a line to edit it in a pop-up, then "保存" writes it back into the ciphertext (shortened files are truncated, so no stale tail is left behind). Files page at 400 lines each, and leaving with unsaved changes asks first.
- Minecraft-style achievement system: unlock Toasts, an "Achievements" entry on the settings page and a list panel, with complete Chinese, English, and Russian copy.
- Quick start (v1): a five-page first-run wizard covering encryption, passwords/keys, vaults and safe habits; reopen it from Settings.
- Triggered by real operations: successful encryption/decryption, decryption failure, post-quantum protection enabled, the player starting playback / listening to a full track, and exporting a standalone .ptd counting as sharing ciphertext.
- SingleTask launch mode: reuses the running instance across launcher tasks.
- Tutorial UI redesigned: dialog-style card layout, page-dot indicator, scrollable body.

### Changed
- Switching the theme no longer jumps back to the home page: rebuilding the Shell clears the navigation stack, and the outer code used to re-navigate afterwards, racing the Shell's own "go home" so a theme switch landed on the home page. The target route is now consumed by the new Shell itself.
- UI animations run on a single timeline: the fade-in and the slide used to start separate timers on the same element's animation channel, so frames did not line up and the motion looked stuttery. Both now live in one `Animation`; dismissing an overlay got the matching slide as well.
- Comment fragments cut off mid-sentence were completed (file headers, field descriptions, thunk notes and a batch of others).
- The UI is rebuilt after a runtime theme switch: `AppThemeBinding` in styles is resolved when the style is applied, so without a rebuild cards stay white in dark mode and headings vanish against the dark background. Switching the theme also used to measure the page down to a sliver (wait a frame for the window size before rebuilding). The language and idle-lock pickers on the settings page now have bounded widths, so narrow screens no longer squash the label on the left into a single line.
- Shared achievement model and rules: the model moved to `shared/csharp/AchievementModels.cs` and the rules to `shared/csharp/AchievementLogic.cs`, referenced by both Android and WinUI; the similarity between the two service files dropped from 0.888 to 0.126.
- Achievement event names centralized in the `AdvEvents` constants under `shared/csharp`: they used to be written out as literals on both sides, and a mismatch against pack.json silently stopped the trigger. The constant tables of all three clients (Qt / WinUI / Android) have to agree with pack.json.
- Background music now comes from `shared/musics/`. Each client used to keep its own copy of `Musics/`, identical content taking up three times the space; only the Android copy was in the repository, so a fresh clone could not build the Qt and WinUI clients. One copy is enough now, and each client copies it where it reads it at runtime.
- Achievement icons are no longer stretched from 16x16 sources; pre-rendered 32x32 integer-scaled versions keep the pixel grain intact.
- Faint text was washed out on light backgrounds: contrast was 3.52:1 and is now 4.65:1. A dozen unused template colors (Magenta, OffBlack, the Gray family, Tertiary and others) were dropped, and heading styles use semantic colors instead of the template's MidnightBlue.

### Removed
- The "文本预览" entry for text files: the editor already shows the file read-only, so the two entries did the same thing. The editor also handles UTF-16 now (saving writes back in the original encoding, so it never turns into UTF-8), and binary files are pointed at the hex preview instead.

### Fixed
- Added runtime.log: written to FilesDir, short tags and numbers only, no paths or passwords, 1MB rollover. Startup, achievements and toasts are logged, so diagnostics no longer depend on the crash log.

- Eight UI strings were missing from the English and Russian tables, so those interfaces showed Chinese: the achievement unlock count and its empty state, "打开编辑器失败", the two vault-formatting messages, the native ABI version mismatch and reserved-folder-name errors, and the editor's binary-file notice.
- The root achievement could never be unlocked: pack.json declares `fileencryptor:tick` to fire once at app start, and neither client sent the event; it is now sent on startup.

## [GUI-MAUI 1.1.0] - 2026-11-15

### Security
- Added audit log explanation on the settings page: desktop auditing uses hash chains and external anchors, while the mobile side does not write audit logs; synchronized the Chinese, English, and Russian copy.

Stable release (completing watermark signatures and the formatted vault). Paired with CLI 3.1.1, versionCode 8.

### Added
- Most features are consistent with the desktop version; for details see the desktop feature list at `../GUI-Qt/CHANGELOG.md`.
- Video export-and-play: uniformly export videos to a temporary plaintext file and play while exporting, prefilling the last 8 MB before playback begins; automatically fall back to direct in-vault reading when space is insufficient or export fails. GB-scale large videos no longer wait for a full export, and the temporary plaintext is deleted when playback ends or the vault is locked.
- LAN sharing: the vault can temporarily enable HTTPS sharing on the local machine, complete with rate limiting, access logs, and automatic stop when the vault is locked.
- Batch move: the underlying layer provides a batch API with a single refresh, per-item renaming, and a single commit; moving dozens of items together is much faster than handling them one by one, the progress page displays each item, and switching to the background does not cause accidental locking.
- Watermark signature: when encrypting, a signature watermark can be attached (ML-DSA-65 post-quantum signature or RSA-3072 signature), signing the ciphertext with your private key; afterwards, use "Tools → Verify Watermark" to select a .ptd and (optionally) provide the other party's public key to verify origin and integrity, and view metadata such as machine ID, timestamp, and nonce.
- Format vault: "Format Vault" in the vault menu can clear all files and folders in the vault with one click, while the vault password, identity, and encryption settings remain unchanged.

### Changed
- Password policy minimum length raised from 8 to 12 characters (retaining the common weak password list and rejection of all-digit/all-letter passwords), aligned with the desktop version and CLI 3.2.0; insufficient strength still allows proceeding after explicit confirmation.
- Performance: theme and static copy caching, dropdown option reuse, resource usage sampling moved to the background, size formatting without allocation; the underlying chunk index only rewrites affected directories, segment cache eviction changed to constant time, and the prefetch window adapts to file size. When the vault is locked, the in-memory plaintext index is still cleared — no compromise was made on this point for speed.
