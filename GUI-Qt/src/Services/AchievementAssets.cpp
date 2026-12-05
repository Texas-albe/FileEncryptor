#include "AchievementAssets.h"

#include <QCoreApplication>
#include <QDir>
#include <QFile>

#if defined(Q_OS_WIN)
#include <windows.h>
#include <mmsystem.h>
#endif

namespace {

QString sfxPath()
{
    return QDir(QCoreApplication::applicationDirPath())
        .filePath(QStringLiteral("achievements/assets/sfx/pling.wav"));
}

}  // namespace

namespace AchievementAssets {

QPixmap icon(const QString& id)
{
    if (id.isEmpty()) return QPixmap();
    const QDir base(QCoreApplication::applicationDirPath());
    // 图标是 MC 像素画，源图 16x16。放大只能整数倍最近邻，
    // 插值会把像素颗粒抹平，看着像马赛克贴纸不像游戏里的方块物品。
    // 所以放大档是预先生成的，取的时候直接挑对应的那张，别在运行时缩放。
    const QStringList candidates{
        QStringLiteral("achievements/assets/icons@32/"),
        QStringLiteral("achievements/assets/icons/"),
    };
    for (const QString& sub : candidates) {
        const QString path = base.filePath(sub + id + QStringLiteral(".png"));
        if (!QFile::exists(path)) continue;
        QPixmap pix(path);
        if (!pix.isNull()) return pix;
    }
    return QPixmap();
}

void playUnlock()
{
#if defined(Q_OS_WIN)
    const QString path = sfxPath();
    if (!QFile::exists(path)) return;
    // SND_ASYNC 不卡 UI SND_NODEFAULT 别拿系统哔声糊弄
    PlaySound(reinterpret_cast<const wchar_t*>(path.utf16()), nullptr,
              SND_FILENAME | SND_ASYNC | SND_NODEFAULT);
#else
    // Linux 静态 Qt 没带 Multimedia 先静默 图标照常
#endif
}

}  // namespace AchievementAssets
