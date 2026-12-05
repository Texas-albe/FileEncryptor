// QtMultimedia 音频后端：Linux / macOS 用
// QMediaPlayer 在 Linux 底下是 GStreamer 套壳。好处是 API 干净、
// 跨平台统一，将来 Windows 那边想换过来也是同一套。
#include "AudioBackend.h"

#if defined(FE_HAVE_QT_MULTIMEDIA) && !defined(Q_OS_WIN)

#include <QMediaPlayer>
#include <QAudioOutput>
#include <QObject>
#include <QString>
#include <QUrl>

namespace {

class QtMultimediaBackend final : public AudioBackend {
public:
    QtMultimediaBackend() {
        m_output = new QAudioOutput;
        m_player = new QMediaPlayer;
        m_player->setAudioOutput(m_output);
        // 解码器缺失（gstreamer 插件没装）或者文件坏，
        // 这边只会报个 error，媒体状态直接变 InvalidMedia。
        // 不带 context 的 connect —— 这个类不是 QObject 子类。
        QObject::connect(m_player, &QMediaPlayer::errorOccurred,
                         [this](QMediaPlayer::Error, const QString&) { m_failed = true; });
        QObject::connect(m_player, &QMediaPlayer::mediaStatusChanged,
                         [this](QMediaPlayer::MediaStatus st) {
                             if (st == QMediaPlayer::InvalidMedia) {
                                 m_failed = true;
                             } else if (st == QMediaPlayer::EndOfMedia) {
                                 // 播到头了。记下来，别靠"位置接近末尾"去猜。
                                 m_finished = true;
                             }
                         });
    }

    ~QtMultimediaBackend() override {
        delete m_player;
        delete m_output;
    }

    bool available() const override { return true; }

    bool failed() const override { return m_failed; }

    bool open(const QString& path) override {
        close();
        m_failed = false;
        m_finished = false;
        m_player->setSource(QUrl::fromLocalFile(path));
        return true;
    }

    void close() override {
        m_player->stop();
        m_player->setSource(QUrl());
    }

    void play() override { m_player->play(); }

    void pause() override { m_player->pause(); }

    void seek(qint64 ms) override {
        if (ms < 0) ms = 0;
        m_player->setPosition(static_cast<qint64>(ms));
    }

    bool isPlaying() const override {
        return m_player->playbackState() == QMediaPlayer::PlayingState;
    }

    bool finished() const override { return m_finished; }

    qint64 position() const override { return m_player->position(); }

    qint64 duration() const override { return m_player->duration(); }

    // 播放器出问题时上层要能知道 —— MCI 那侧是轮询问出来的，
    // 这边直接给信号
    QMediaPlayer* player() const { return m_player; }

private:
    QMediaPlayer* m_player = nullptr;
    QAudioOutput* m_output = nullptr;
    bool m_failed = false;
    bool m_finished = false;
};

}  // namespace

std::unique_ptr<AudioBackend> createQtMultimediaBackend() {
    return std::make_unique<QtMultimediaBackend>();
}

#else  // 没装 QtMultimedia，或者这平台用 MCI

std::unique_ptr<AudioBackend> createQtMultimediaBackend() {
    return nullptr;
}

#endif
