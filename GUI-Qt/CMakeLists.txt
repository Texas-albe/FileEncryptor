cmake_minimum_required(VERSION 3.16)

# 必须在 project() 之前钉住链接器：CMakeFindBinUtils 会在 project() 里搜 CMAKE_LINKER，
# 若 PATH 里混着 MinGW/Strawberry 的 ld.exe（Git Bash 起 VS 常有），CMake 会把它当 MSVC
# 链接器，随后每一次链接测试都拿 /nologo 去问 ld，报一堆 "cannot find /nologo" 直接 configure 失败。
find_program(FE_CL_EXECUTABLE NAMES cl.exe
             HINTS "$ENV{VCToolsInstallDir}/bin/Hostx64/x64"
                   "$ENV{VCToolsInstallDir}/bin/Hostx86/x64"
                   "$ENV{VCINSTALLDIR}Tools/MSVC")
if(FE_CL_EXECUTABLE)
  get_filename_component(FE_CL_DIR "${FE_CL_EXECUTABLE}" DIRECTORY)
  set(CMAKE_LINKER "${FE_CL_DIR}/link.exe"
      CACHE FILEPATH "MSVC 链接器（不按 PATH 搜索）" FORCE)
endif()

project(FileEncryptorGUI VERSION 3.3.0 LANGUAGES CXX)

# FileEncryptor GUI - Qt6 图形界面（Windows + Linux 双平台；Windows 另有 WinUI3 版本）

# Windows MSVC：smelibs 静态 Qt6 用 /MT 构建，全局统一静态 CRT
if(MSVC AND WIN32)
  set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded")
endif()

# 输出文件名框架标识
set(FE_GUI_FRAMEWORK "Qt")

# Qt6 来源：
#   Windows 用 ../Third Party/smelibs（静态 Qt 随仓库走，/MT，产物不依赖系统 Qt）
#   Linux 用系统动态 Qt6 —— 静态的 /opt/smelibs 只有 qtbase，没有 QtMultimedia，
#   而音乐播放器的出声后端正是 QtMultimedia。静态 QtCore 跟动态 libQt6Multimedia
#   混用会符号冲突（Qt 官方明确不支持静态/动态混链），所以 Linux 这边走动态。
#   代价是产物依赖系统 Qt6，这些依赖在下面 CPack 段按实际实现声明。
# 其它位置用 -DCMAKE_PREFIX_PATH=... 覆盖。
if(WIN32)
  list(APPEND CMAKE_PREFIX_PATH "${CMAKE_CURRENT_SOURCE_DIR}/../Third Party/smelibs")
endif()

# Concurrent：目录规模统计（递归扫描）放到工作线程，避免大目录扫描卡住界面。
# 下限 6.3：TaskHistory 用 QStringConverter::setEncoding（6.3 引入），6.2 会编译失败
find_package(Qt6 6.3 COMPONENTS Widgets Concurrent Network REQUIRED)

# Multimedia：音乐播放器的出声后端（Linux/macOS 走 QMediaPlayer，Windows 走 MCI）。
# Windows 不找这模块 —— 仓库里的静态 Qt 只有 qtbase，没有 QtMultimedia，
# 就算系统里装着 Qt 也不能混链（静态 QtCore + 动态 libQt6Multimedia 符号冲突）。
# Linux/macOS 走系统动态 Qt，找得到就能用。
# 是可选的：没装多媒体模块的机器照样能出包，只是播放器会显示"不支持播放"。
# 装法：Ubuntu qt6-multimedia-dev / Fedora qt6-qtmultimedia-devel
set(FE_HAVE_QT_MULTIMEDIA OFF)
if(NOT WIN32)
  find_package(Qt6 QUIET COMPONENTS Multimedia)
  if(Qt6Multimedia_FOUND)
    set(FE_HAVE_QT_MULTIMEDIA ON)
    message(STATUS "Qt6::Multimedia 找到，Linux/macOS 音乐播放器可用")
  else()
    message(WARNING "没找到 Qt6::Multimedia，音乐播放器在 Linux/macOS 上放不了声。\n"
                    "  Ubuntu: sudo apt install -y qt6-multimedia-dev\n"
                    "  Fedora: sudo dnf install -y qt6-qtmultimedia-devel")
  endif()
endif()

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_AUTOMOC ON)
set(CMAKE_AUTORCC ON)
set(CMAKE_AUTOUIC ON)

# 源码含 UTF-8 中文注释与字符串：MSVC 默认按系统代码页解析会触发 C4819 并可能吞掉代码，强制 /utf-8（读取与执行字符集均为 UTF-8）；GNU/Clang 同理用 -finput-charset/-fexec-charset。
if(MSVC)
  add_compile_options(/utf-8)
elseif(CMAKE_CXX_COMPILER_ID MATCHES "GNU|Clang")
  add_compile_options(-finput-charset=UTF-8 -fexec-charset=UTF-8)
endif()

# Windows 下启用 RC 资源编译（图标嵌入 exe 所需）
if(WIN32)
  enable_language(RC)
endif()

# 让 MSVC_RUNTIME_LIBRARY 目标属性生效（用于 Windows 静态链接时切换 /MT）
if(POLICY CMP0091)
  cmake_policy(SET CMP0091 NEW)
endif()

# ---------- 外壳源文件 ----------
# src/ 按职责分目录：Core 主窗口与基础设施、Services 后台服务、
# Dialogs 弹窗、Panels 嵌入主窗口的控件。跟 WinUI / Android 端对得上，
# 三边对着改同一个功能时不用来回翻目录名。
set(SHELL_SOURCES
    src/Core/main.cpp
    src/Core/MainWindow.cpp
    src/Core/ThemeManager.cpp
    src/Core/I18n.cpp
    src/Core/FontBootstrap.cpp
    src/Core/RuntimeLog.cpp
    src/Core/OsHarden.cpp
    src/Core/MusicPlayer.cpp
    src/Core/AudioBackendMci.cpp
    src/Core/AudioBackendQtMultimedia.cpp
    src/Core/AudioBackendFactory.cpp
    src/Services/CliArgBuilder.cpp
    src/Services/ProcessCommandExecutor.cpp
    src/Services/TaskHistory.cpp
    src/Services/AchievementService.cpp
    src/Services/AchievementToast.cpp
    src/Services/AchievementAssets.cpp
    src/Services/EtaEstimator.cpp
    src/Services/FileEncryptorLocator.cpp
    src/Services/PasswordStrength.cpp
    src/Dialogs/PasswordDialog.cpp
    src/Dialogs/ViewSettingsDialog.cpp
    src/Dialogs/SettingsDialog.cpp
    src/Dialogs/PreviewDialog.cpp
    src/Dialogs/CliNotFoundDialog.cpp
    src/Dialogs/TaskHistoryDialog.cpp
    src/Dialogs/TaskSummaryDialog.cpp
    src/Dialogs/AchievementDialog.cpp
    src/Dialogs/TutorialDialog.cpp
    src/Dialogs/MusicPlayerDialog.cpp
    src/Dialogs/AboutDialogs.cpp
    src/Dialogs/MsgBox.cpp
    src/Panels/BatchProgressPanel.cpp)

set(SHELL_HEADERS
    src/Core/MainWindow.h
    src/Core/ThemeManager.h
    src/Core/I18n.h
    src/Core/FontBootstrap.h
    src/Core/RuntimeLog.h
    src/Core/OsHarden.h
    src/Core/MusicPlayer.h
    src/Core/AudioBackend.h
    src/Services/CliArgBuilder.h
    src/Services/ProcessCommandExecutor.h
    src/Services/ICommandExecutor.h
    src/Services/TaskHistory.h
    src/Services/AchievementService.h
    src/Services/AchievementToast.h
    src/Services/AchievementAssets.h
    src/Services/EtaEstimator.h
    src/Services/FileEncryptorLocator.h
    src/Services/PasswordStrength.h
    src/Services/secure_zero.h
    src/Services/TempFileShred.h
    src/Dialogs/PasswordDialog.h
    src/Dialogs/ViewSettingsDialog.h
    src/Dialogs/SettingsDialog.h
    src/Dialogs/PreviewDialog.h
    src/Dialogs/CliNotFoundDialog.h
    src/Dialogs/TaskHistoryDialog.h
    src/Dialogs/TaskSummaryDialog.h
    src/Dialogs/AchievementDialog.h
    src/Dialogs/TutorialDialog.h
    src/Dialogs/MusicPlayerDialog.h
    src/Dialogs/AboutDialogs.h
    src/Dialogs/MsgBox.h
    src/Panels/BatchProgressPanel.h)

# Windows 图标资源（嵌入 exe；Linux/macOS 无 .rc，图标经窗口图标设置）
set(SHELL_RESOURCES )
if(WIN32)
    list(APPEND SHELL_RESOURCES "${CMAKE_CURRENT_SOURCE_DIR}/FileEncryptorGUI.rc")
endif()
# Qt 资源（图标嵌入 exe，供 setWindowIcon 在三端标题栏统一渲染）
list(APPEND SHELL_RESOURCES "${CMAKE_CURRENT_SOURCE_DIR}/icons.qrc")
# 多语言资源（Updates/007 i18n）：en-US 翻译 .qm 嵌入 exe（.ts 为翻译源，重新生成见 translations/ 注释）
list(APPEND SHELL_RESOURCES "${CMAKE_CURRENT_SOURCE_DIR}/i18n.qrc")

# 字体资源（仅非 Windows 嵌入）：Linux/macOS 默认字体常不含 CJK 字形致中文方块，运行时 FontBootstrap 从 :/fonts/ 加载内嵌 Noto Sans SC 兜底；Windows 由系统 YaHei 覆盖，不嵌入以控体积。
if(NOT WIN32)
  list(APPEND SHELL_RESOURCES "${CMAKE_CURRENT_SOURCE_DIR}/fonts.qrc")
endif()

add_executable(FileEncryptorGUI WIN32 ${SHELL_SOURCES} ${SHELL_HEADERS} ${SHELL_RESOURCES})

# src/ 拆了子目录，头文件还是平铺 include（#include "I18n.h"），所以子目录都要挂上去
target_include_directories(FileEncryptorGUI PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}/src
    ${CMAKE_CURRENT_SOURCE_DIR}/src/Core
    ${CMAKE_CURRENT_SOURCE_DIR}/src/Services
    ${CMAKE_CURRENT_SOURCE_DIR}/src/Dialogs
    ${CMAKE_CURRENT_SOURCE_DIR}/src/Panels)
target_link_libraries(FileEncryptorGUI PRIVATE Qt6::Widgets Qt6::Concurrent Qt6::Network)

# 音乐播放器的出声后端。只有装了 Qt6::Multimedia 的机器才有 QMediaPlayer 那条路，
# 没装的话 AudioBackendQtMultimedia.cpp 走空实现，播放器提示"不支持播放"。
if(FE_HAVE_QT_MULTIMEDIA)
    target_compile_definitions(FileEncryptorGUI PRIVATE FE_HAVE_QT_MULTIMEDIA=1)
    target_link_libraries(FileEncryptorGUI PRIVATE Qt6::Multimedia)
endif()

# OsHarden 用 SetEntriesInAclW / SetSecurityInfo（ACL API 在 advapi32）。
# 虽通常属 MSVC 默认库，显式链接以免静态 Qt 场景下解析不到符号。
if(WIN32)
    target_link_libraries(FileEncryptorGUI PRIVATE advapi32 crypt32 winmm)
endif()

if(MSVC)
    # CFG：与 CLI/Updater 对齐；Qt 是静态库，CFG 按模块生效，本目标自身加编译+链接位
    target_compile_options(FileEncryptorGUI PRIVATE /guard:cf)
    target_link_options(FileEncryptorGUI PRIVATE /guard:cf)
endif()

# Qt 静态构建：Qt6::Widgets 等目标已通过 INTERFACE_LINK_LIBRARIES 把 Qt6Bundled*（Freetype/Harfuzz/Libjpeg/Libpng/Pcre2 等）依赖传递进来，无需手动 link。
# 平台抽象与图像格式插件经 main.cpp 的 Q_IMPORT_PLUGIN 静态导入，运行时无需 Qt6*.dll 与 platforms/qwindows.dll。

# 命名规范：<原名称>-<版本号>-<框架>-<平台>（如 FileEncryptorGUI-2.0.0-Qt-Linux）；版本号取自 PROJECT_VERSION。
get_target_property(FE_GUI_OUTPUT_NAME_BASE FileEncryptorGUI OUTPUT_NAME)
if(NOT FE_GUI_OUTPUT_NAME_BASE)
  set(FE_GUI_OUTPUT_NAME_BASE "FileEncryptorGUI")
endif()
if(WIN32)
  set(FE_GUI_PLATFORM "Windows")
else()
  set(FE_GUI_PLATFORM "Linux")
endif()
# Windows 链接器自动追加 .exe，OUTPUT_NAME 不手动加（避免 ...Windows.exe.exe）。
set(FE_GUI_RENAMED_EXE "${FE_GUI_OUTPUT_NAME_BASE}-${PROJECT_VERSION}-${FE_GUI_FRAMEWORK}-${FE_GUI_PLATFORM}")

# 构建即按规范命名产出（链接器直接写出规范文件名），无需事后复制/重命名。
set_target_properties(FileEncryptorGUI PROPERTIES OUTPUT_NAME "${FE_GUI_RENAMED_EXE}")

# Linux 构建后复制到约定发布目录做副本分发（Windows 不做此步）。发布目录优先落 Windows 可见位置：
# 经 VS+WSL 构建时若 E: 盘以 DrvFS 挂载于 /mnt/e 且含本项目则写入 /mnt/e/...；纯 Linux 原生构建回落到源码树下同源目录。
if(NOT WIN32)
  get_filename_component(FE_GUI_SRC_LEAF "${CMAKE_SOURCE_DIR}" NAME)
  if(EXISTS "/mnt/e/FileEncryptor/${FE_GUI_SRC_LEAF}/CMakeLists.txt")
    set(FE_GUI_STAGE_BASE "/mnt/e/FileEncryptor/${FE_GUI_SRC_LEAF}")
  else()
    set(FE_GUI_STAGE_BASE "${CMAKE_SOURCE_DIR}")
  endif()
  set(FE_GUI_OUT_DIR "${FE_GUI_STAGE_BASE}/out/Ubuntu-26.04/build/linux-release/bin")
  add_custom_command(TARGET FileEncryptorGUI POST_BUILD
    COMMENT "Stage executable -> ${FE_GUI_OUT_DIR}/${FE_GUI_RENAMED_EXE}"
    COMMAND ${CMAKE_COMMAND} -E make_directory "${FE_GUI_OUT_DIR}"
    COMMAND ${CMAKE_COMMAND} -E copy "$<TARGET_FILE:FileEncryptorGUI>"
            "${FE_GUI_OUT_DIR}/${FE_GUI_RENAMED_EXE}"
    VERBATIM)

  # 构建后自动打包 DEB/RPM：VS+WSL、cmake --build 及 IDE --target 都只做 configure+build 不会执行 cpack，故挂 POST_BUILD；同 POST_BUILD 内命令按序执行天然保证复制→打包。包落到 Windows 可见目录。
  set(FE_GUI_PKG_DIR "${FE_GUI_STAGE_BASE}/out/packages")
  set(CPACK_PACKAGE_DIRECTORY "${FE_GUI_PKG_DIR}")
  if(EXISTS "${CMAKE_CURRENT_LIST_DIR}/cmake/package_linux.cmake")
    add_custom_command(TARGET FileEncryptorGUI POST_BUILD
      COMMENT "Packaging DEB/RPM -> ${FE_GUI_PKG_DIR}"
      COMMAND ${CMAKE_COMMAND}
              -DFE_PKG_BUILD_DIR=${CMAKE_BINARY_DIR}
              -DFE_PKG_OUT_DIR=${FE_GUI_PKG_DIR}
              -P "${CMAKE_CURRENT_LIST_DIR}/cmake/package_linux.cmake"
      VERBATIM)
  endif()
endif()

# ---------- PGO（Profile-Guided Optimization，MSVC 两阶段构建） ----------
set(FE_PGO "" CACHE STRING "MSVC PGO 阶段：INSTRUMENT（插桩）/ OPTIMIZE（优化）；留空=关闭")
if(FE_PGO)
  if(NOT MSVC)
    message(WARNING "FE_PGO 仅支持 MSVC，当前编译器不支持，已忽略。")
  elseif(FE_PGO STREQUAL "INSTRUMENT")
    set_target_properties(FileEncryptorGUI PROPERTIES INTERPROCEDURAL_OPTIMIZATION_RELEASE ON)
    target_link_options(FileEncryptorGUI PRIVATE /LTCG:PGINSTRUMENT)
    get_filename_component(_fe_gui_pgort_dir "${CMAKE_CXX_COMPILER}" DIRECTORY)
    find_file(FE_GUI_PGORT_DLL NAMES pgort140.dll HINTS "${_fe_gui_pgort_dir}")
    if(FE_GUI_PGORT_DLL)
      add_custom_command(TARGET FileEncryptorGUI POST_BUILD
        COMMAND ${CMAKE_COMMAND} -E copy_if_different "${FE_GUI_PGORT_DLL}"
                "$<TARGET_FILE_DIR:FileEncryptorGUI>/"
        VERBATIM)
    endif()
  elseif(FE_PGO STREQUAL "OPTIMIZE")
    set_target_properties(FileEncryptorGUI PROPERTIES INTERPROCEDURAL_OPTIMIZATION_RELEASE ON)
    target_link_options(FileEncryptorGUI PRIVATE /LTCG:PGOPTIMIZE /USEPROFILE)
  else()
    message(FATAL_ERROR "FE_PGO 取值无效：${FE_PGO}（应为 INSTRUMENT 或 OPTIMIZE）")
  endif()
endif()

# 安装 / 打包（DEB/RPM）时放置规范命名的二进制到 /usr/bin
install(TARGETS FileEncryptorGUI RUNTIME DESTINATION bin
        PERMISSIONS OWNER_EXECUTE OWNER_READ
                    GROUP_EXECUTE GROUP_READ
                    WORLD_EXECUTE WORLD_READ)

# 成就定义随包
add_custom_command(TARGET FileEncryptorGUI POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E copy_if_different
        ${CMAKE_CURRENT_SOURCE_DIR}/../shared/pack.json
        $<TARGET_FILE_DIR:FileEncryptorGUI>/pack.json
    COMMAND ${CMAKE_COMMAND} -E copy_directory
        ${CMAKE_CURRENT_SOURCE_DIR}/../shared/achievements
        $<TARGET_FILE_DIR:FileEncryptorGUI>/achievements)
install(FILES ${CMAKE_CURRENT_SOURCE_DIR}/../shared/pack.json DESTINATION bin)
install(DIRECTORY ${CMAKE_CURRENT_SOURCE_DIR}/../shared/achievements DESTINATION bin)

# 音乐随包。音频三端共用一份，放在 shared/musics/，构建时拷到输出目录。
# 运行时读的是输出目录下的 Musics/，所以源码放哪不影响。
add_custom_command(TARGET FileEncryptorGUI POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E copy_directory
        ${CMAKE_CURRENT_SOURCE_DIR}/../shared/musics
        $<TARGET_FILE_DIR:FileEncryptorGUI>/Musics)
install(DIRECTORY ${CMAKE_CURRENT_SOURCE_DIR}/../shared/musics DESTINATION bin)

# ---------- 安装与打包（DEB / RPM） ----------
set(CPACK_PACKAGE_NAME "file-encryptor-gui-qt")
set(CPACK_PACKAGE_VERSION "${PROJECT_VERSION}")
set(CPACK_PACKAGE_VENDOR "FileEncryptor")
set(CPACK_PACKAGE_CONTACT "maintainer@example.com")
# 描述里别再写 "static-linked" —— Linux 那边已经改成动态链 Qt6 了，
# 留着这句等于骗用户，apt 装的时候会因为找不到静态 Qt 而困惑。
if(WIN32)
  set(CPACK_PACKAGE_DESCRIPTION_SUMMARY "Cross-platform file encryption GUI (Qt6, statically linked)")
  set(CPACK_PACKAGE_DESCRIPTION
      "FileEncryptorGUI is the Qt6 Widgets frontend for FileEncryptor. It is statically linked \
against Qt6, so the installed package requires no external Qt6 runtime. The GUI drives the companion \
FileEncryptorCLI backend via QProcess for the actual encryption/decryption.")
else()
  set(CPACK_PACKAGE_DESCRIPTION_SUMMARY "Cross-platform file encryption GUI (Qt6)")
  set(CPACK_PACKAGE_DESCRIPTION
      "FileEncryptorGUI is the Qt6 Widgets frontend for FileEncryptor. It links against the system \
Qt6 shared libraries, including Qt6Multimedia which the built-in music player uses for MP3 decoding. \
The GUI drives the companion FileEncryptorCLI backend via QProcess for the actual encryption/decryption.")
endif()
set(CPACK_PACKAGE_LICENSE "AGPLv3")
if(EXISTS "${CMAKE_SOURCE_DIR}/LICENSE")
  set(CPACK_RESOURCE_FILE_LICENSE "${CMAKE_SOURCE_DIR}/LICENSE")
endif()

set(CPACK_GENERATOR "DEB;RPM")
set(CPACK_PACKAGING_INSTALL_PREFIX "/usr")

# —— DEB ——
set(CPACK_DEBIAN_PACKAGE_MAINTAINER "maintainer@example.com")
set(CPACK_DEBIAN_PACKAGE_SECTION "utils")
set(CPACK_DEBIAN_PACKAGE_PRIORITY "optional")
set(CPACK_DEBIAN_PACKAGE_SHLIBDEPS OFF)

# 依赖声明。按实际实现来，不按"希望是什么样"来：
#   Windows —— Qt6 静态链进本体（仓库里的 smelibs），不依赖系统 Qt。
#   Linux —— Qt6 是动态链的（静态那套只有 qtbase，没有 QtMultimedia），
#            所以 Widgets/Gui/Core/Network/Concurrent/Multimedia 全都要声明。
# 音乐播放器的 MP3 解码靠 QtMultimedia 自带的 ffmpeg 后端插件，
# 那个插件就在 libqt6multimedia6 包里，不用额外声明 gstreamer。
# 声明成 Depends 不是 Recommends —— 少了 Qt6 这程序根本起不来。
if(WIN32)
  set(CPACK_DEBIAN_PACKAGE_DEPENDS "")
  set(CPACK_RPM_PACKAGE_REQUIRES "")
else()
  set(CPACK_DEBIAN_PACKAGE_DEPENDS
      "libqt6core6t64 | libqt6core6, libqt6gui6, libqt6widgets6, libqt6network6, libqt6concurrent6, libqt6multimedia6")
  set(CPACK_RPM_PACKAGE_REQUIRES
      "qt6-qtbase-core qt6-qtbase-gui qt6-qtbase-widgets qt6-qtbase-network qt6-qtbase-concurrent qt6-qtmultimedia")
endif()

# —— RPM ——
set(CPACK_RPM_PACKAGE_LICENSE "AGPLv3")
set(CPACK_RPM_PACKAGE_GROUP "Applications/System")
# 依赖手写，不让 rpm 自动扫 —— 自动扫出来的名字（libQt6Core.so.6(...)）用户看不懂，
# 也未必对得上发行版的包名。手写的名字见上面那段。
set(CPACK_RPM_PACKAGE_AUTOREQ OFF)
set(CPACK_RPM_PACKAGE_AUTOREQPROV OFF)

set(CPACK_STRIP_FILES ON)
set(CPACK_PACKAGE_RELEASE "1")

# ---------- Windows 安装包（MSI） ----------
# 「打开文件夹」模式不会把 wixproj 当工程加载，VS 里点不到打包入口，
# 所以在 CMake 目标树里再挂一个 package-msi：构建它就出 .msi。
if(WIN32 AND EXISTS "${CMAKE_CURRENT_SOURCE_DIR}/installer/FileEncryptorGUI.Installer.wixproj")
  find_program(FE_MSBUILD_EXECUTABLE NAMES MSBuild.exe MSBuild
               HINTS "$ENV{MSBUILD_EXE_PATH}"
                     "E:/Microsoft Visual Studio/MSBuild/Current/Bin/amd64"
                     "E:/Microsoft Visual Studio/MSBuild/Current/Bin")
  if(FE_MSBUILD_EXECUTABLE)
    add_custom_target(package-msi
      COMMAND "${FE_MSBUILD_EXECUTABLE}"
              "${CMAKE_CURRENT_SOURCE_DIR}/installer/FileEncryptorGUI.Installer.wixproj"
              -t:Restore -p:Configuration=$<CONFIG> -p:Platform=x64 -nologo -v:m
      COMMAND "${FE_MSBUILD_EXECUTABLE}"
              "${CMAKE_CURRENT_SOURCE_DIR}/installer/FileEncryptorGUI.Installer.wixproj"
              -t:Build -p:Configuration=$<CONFIG> -p:Platform=x64 -nologo -v:m
      COMMENT "生成 Qt GUI 的 MSI 安装包"
      WORKING_DIRECTORY "${CMAKE_CURRENT_SOURCE_DIR}"
      VERBATIM)
  else()
    message(STATUS "[msi] 未找到 MSBuild：跳过 package-msi 目标，改用 scripts/build_qt_msi.ps1")
  endif()
endif()

include(CPack)
