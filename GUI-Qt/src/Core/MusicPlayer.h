#pragma once
#include <QObject>
#include <QString>
#include <QStringList>
#include <QTimer>

#include <memory>

// 这里必须 include 而不是前置声明：
// moc 生成的代码要析构 unique_ptr<AudioBackend>，
// 拿不到完整类型就编不过（sizeof 作用在不完整类型上）。
#include "AudioBackend.h"

class MusicPlayer : public QObject {
    Q_OBJECT
public:
    static MusicPlayer& instance();

    // 界面两态
    enum Mode { ModeSingle = 0, ModeShuffle = 1 };

    void ensureInitialized();

    // 曲目就绪
    bool hasTracks() const { return !m_paths.isEmpty(); }
    bool failed() const;
    // 这平台没有能出声的后端
    bool unsupported() const;
    bool isPlaying() const;
    // 应当出声
    bool wantsPlayback() const;
    QString title() const;
    qint64 position() const;
    qint64 duration() const;
    int mode() const { return m_mode; }

public slots:
    void togglePlayPause();
    void playNext();
    void cycleMode();
    void seekTo(qint64 ms);

signals:
    void changed();

private:
    explicit MusicPlayer(QObject* parent = nullptr);
    void tick();
    // 播完按模式接力
    void handleTrackEnded(int endedIndex);
    int pickRandom(int exclude) const;
    // 换源即换曲
    bool openSource(int idx);
    void closeSource();
    void firePlay();
    void fireComplete();
    void raiseChanged();

    QStringList m_paths;
    QTimer m_timer;
    // 出声后端。Windows 走 MCI，Linux 走 QtMultimedia。
    // 没装多媒体模块的话是 nullptr，这时界面显示"不支持播放"。
    std::unique_ptr<AudioBackend> m_backend;
    bool m_backendStarted = false;
    bool m_started = false;
    bool m_failed = false;
    bool m_unsupported = false;
    int m_index = 0;
    int m_mode = ModeSingle;
    int m_openIndex = -1;
    // 真出声后置位
    bool m_wasPlaying = false;
    bool m_endLatch = false;
    // 拖过这轮不算数
    bool m_seekedThisTrack = false;
};
