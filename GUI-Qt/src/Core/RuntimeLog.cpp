#include "RuntimeLog.h"

#include <QCoreApplication>
#include <QDateTime>
#include <QDir>
#include <QFile>
#include <QStandardPaths>

namespace {

QString logDir() {
#ifdef Q_OS_WIN
    const QString base = QString::fromLocal8Bit(qgetenv("LOCALAPPDATA"));
    if (!base.isEmpty()) return QDir(base).filePath(QStringLiteral("FileEncryptor/GUI"));
#endif
    return QStandardPaths::writableLocation(QStandardPaths::AppLocalDataLocation);
}

}  // namespace

void RuntimeLog::write(const QString& tag, const QString& detail) {
    const QString dir = logDir();
    if (dir.isEmpty()) return;
    const QString path = QDir(dir).filePath(QStringLiteral("runtime.log"));
    if (QFile::exists(path) && QFileInfo(path).size() > (1 << 20)) {
        QFile::remove(path + QStringLiteral(".1"));
        QFile::rename(path, path + QStringLiteral(".1"));
    }
    QFile f(path);
    if (!f.open(QIODevice::WriteOnly | QIODevice::Append)) return;
    const QString line = QDateTime::currentDateTime().toString(QStringLiteral("HH:mm:ss"))
        + QStringLiteral(" ") + tag
        + (detail.isEmpty() ? QString() : QStringLiteral(" ") + detail)
        + QStringLiteral("\n");
    f.write(line.toUtf8());
}
