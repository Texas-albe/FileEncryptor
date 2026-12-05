// Windows 音频后端：MCI（Media Command Interface）
// MCI 是 Windows 自带的媒体命令接口，优点是不用引第三方库。
// 缺点是只能播 Windows 认识的那几种格式，而且状态得靠轮询问。
#include "AudioBackend.h"

#include <QDir>
#include <QString>

#if defined(Q_OS_WIN)
#  include <windows.h>
#  include <mmsystem.h>
#endif

namespace {

#if defined(Q_OS_WIN)

constexpr const wchar_t* kAlias = L"feMusic";

// 跑 MCI 命令
bool runMci(const QString& cmd) {
    MCIERROR err = mciSendStringW(reinterpret_cast<const wchar_t*>(cmd.utf16()), nullptr, 0, nullptr);
    return err == 0;
}

QString mciString(const QString& cmd) {
    wchar_t buf[256] = {};
    MCIERROR err = mciSendStringW(reinterpret_cast<const wchar_t*>(cmd.utf16()), buf, 255, nullptr);
    if (err != 0) return QString();
    return QString::fromWCharArray(buf);
}

#endif

class MciBackend final : public AudioBackend {
public:
    bool available() const override {
#if defined(Q_OS_WIN)
        return true;
#else
        return false;
#endif
    }

    bool open(const QString& path) override {
#if defined(Q_OS_WIN)
        close();
        const QString native = QDir::toNativeSeparators(path);
        const QString cmd = QStringLiteral("open \"%1\" type mpegvideo alias feMusic").arg(native);
        if (!runMci(cmd)) return false;
        runMci(QStringLiteral("set feMusic time format ms"));
        m_open = true;
        return true;
#else
        Q_UNUSED(path);
        return false;
#endif
    }

    void close() override {
#if defined(Q_OS_WIN)
        if (m_open) {
            runMci(QStringLiteral("close feMusic"));
            m_open = false;
        }
#endif
    }

    void play() override {
#if defined(Q_OS_WIN)
        runMci(QStringLiteral("play feMusic"));
#endif
    }

    void pause() override {
#if defined(Q_OS_WIN)
        runMci(QStringLiteral("pause feMusic"));
#endif
    }

    void seek(qint64 ms) override {
#if defined(Q_OS_WIN)
        if (ms < 0) ms = 0;
        runMci(QStringLiteral("seek feMusic to %1").arg(ms));
#endif
    }

    bool isPlaying() const override {
#if defined(Q_OS_WIN)
        return mciString(QStringLiteral("status feMusic mode")) == QStringLiteral("playing");
#else
        return false;
#endif
    }

    // MCI 播完会自动 close，mode 从 playing 变成 stopped；
    // 用户暂停是 paused。两者能分开，所以能判准"播完了"。
    bool finished() const override {
#if defined(Q_OS_WIN)
        if (!m_open) return false;
        return mciString(QStringLiteral("status feMusic mode")) == QStringLiteral("stopped");
#else
        return false;
#endif
    }

    qint64 position() const override {
#if defined(Q_OS_WIN)
        return mciInt(QStringLiteral("status feMusic position"));
#else
        return 0;
#endif
    }

    qint64 duration() const override {
#if defined(Q_OS_WIN)
        return mciInt(QStringLiteral("status feMusic length"));
#else
        return 0;
#endif
    }

private:
#if defined(Q_OS_WIN)
    static qint64 mciInt(const QString& cmd) {
        const QString s = mciString(cmd);
        bool ok = false;
        const qint64 v = s.toLongLong(&ok);
        return ok ? v : 0;
    }
    bool m_open = false;
#endif
};

}  // namespace

std::unique_ptr<AudioBackend> createMciBackend() {
    return std::make_unique<MciBackend>();
}
