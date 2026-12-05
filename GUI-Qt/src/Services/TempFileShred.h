// 临时文件擦除：覆盖写零再删
#pragma once
#include <QFile>
#include <QString>

#ifdef Q_OS_WIN
#include <windows.h>
#else
#include <unistd.h>
#endif

// 覆盖一遍再删。单遍覆盖够用：文件很快被删，攻击者拿到的是旧盘块，
// 这里的重点是别让临时密钥明文直接躺在目录里等人捡。
inline void shredTempFile(const QString& path) {
    if (path.isEmpty()) return;
    QFile f(path);
    if (!f.exists()) return;
    if (f.open(QIODevice::ReadWrite)) {
        const qint64 n = f.size();
        if (n > 0) {
            f.write(QByteArray(static_cast<int>(n), '\0'));
            f.flush();
#ifdef Q_OS_WIN
            FlushFileBuffers(reinterpret_cast<HANDLE>(static_cast<intptr_t>(f.handle())));
#else
            fsync(f.handle());
#endif
        }
        f.close();
    }
    QFile::remove(path);
}
