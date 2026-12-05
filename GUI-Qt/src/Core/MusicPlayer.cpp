#include "MusicPlayer.h"
#include "AchievementEvents.h"
#include "AchievementService.h"

#include <QCoreApplication>
#include <QDir>
#include <QFileInfo>
#include <QRandomGenerator>

namespace {
constexpr int kTickMs = 400;
// 只放行 MP3。随包的就是 MP3，其他格式后端不一定解得了，
// 列出来却放不了更膈应。
const char* kAudioExts[] = { ".mp3" };
}  // namespace

MusicPlayer& MusicPlayer::instance() {
    static MusicPlayer s_inst;
    return s_inst;
}

MusicPlayer::MusicPlayer(QObject* parent) : QObject(parent) {
    m_timer.setInterval(kTickMs);
    connect(&m_timer, &QTimer::timeout, this, &MusicPlayer::tick);
}

bool MusicPlayer::isPlaying() const {
    return m_backend && m_backend->isPlaying();
}

bool MusicPlayer::wantsPlayback() const {
    return m_backend && m_backend->isPlaying();
}

// 后端报解码失败也算失败 —— 界面据此显示"音乐资源缺失"，
// 总不能让用户对着不动也不出声的进度条发呆。
bool MusicPlayer::failed() const {
    return m_failed || (m_backend && m_backend->failed());
}

QString MusicPlayer::title() const {
    if (m_paths.isEmpty() || m_index < 0 || m_index >= m_paths.size()) return QString();
    return QFileInfo(m_paths.at(m_index)).completeBaseName();
}

qint64 MusicPlayer::position() const {
    return m_backend ? m_backend->position() : 0;
}

qint64 MusicPlayer::duration() const {
    return m_backend ? m_backend->duration() : 0;
}

// 这平台压根没有能出声的后端（比如没装 QtMultimedia）
bool MusicPlayer::unsupported() const {
    return m_backendStarted && !m_backend;
}

void MusicPlayer::ensureInitialized() {
    if (m_started) return;
    m_started = true;
    m_backend = makeAudioBackend();
    m_backendStarted = true;
    if (!m_backend || !m_backend->available()) {
        // 没后端：列表还是列出来，但放不了声。界面据此显示"不支持播放"。
        m_unsupported = true;
        return;
    }
    const QString dir = QCoreApplication::applicationDirPath() + QStringLiteral("/Musics");
    QDir d(dir);
    if (d.exists()) {
        for (const QFileInfo& fi : d.entryInfoList(QDir::Files, QDir::Name | QDir::IgnoreCase)) {
            const QString suf = fi.suffix().toLower();
            for (const char* ext : kAudioExts) {
                if (suf == QLatin1String(ext + 1)) {
                    m_paths << fi.absoluteFilePath();
                    break;
                }
            }
        }
    }
    if (m_paths.isEmpty()) { emit changed(); return; }
    m_timer.start();
    emit changed();
}

void MusicPlayer::firePlay() {
    AchievementService::instance().observe(AchievementEvents::MusicPlay);
}

void MusicPlayer::fireComplete() {
    AchievementService::instance().observe(AchievementEvents::MusicComplete);
}

void MusicPlayer::raiseChanged() { emit changed(); }

void MusicPlayer::tick() {
    if (m_paths.isEmpty() || !m_backend) return;
    const bool playing = m_backend->isPlaying();
    if (playing && !m_wasPlaying) {
        firePlay();
    }
    m_wasPlaying = playing;
    // 播完判位交给后端 —— 别用"位置接近末尾"去猜，
    // 用户暂停在末尾附近会被误判，白白触发一次成就。
    // 手动切歌不算播完 —— 跟 Android 端对齐（那边只认自动过渡）。
    if (!playing && m_backend->finished() && !m_endLatch) {
        m_endLatch = true;
        if (!m_seekedThisTrack) fireComplete();
        handleTrackEnded(m_index);
        m_endLatch = false;
    }
    emit changed();
}

// 播完按模式接力
void MusicPlayer::handleTrackEnded(int endedIndex) {
    if (m_paths.isEmpty() || !m_backend) return;
    switch (m_mode) {
    case ModeSingle:
        // 重新开一遍而不是 seek(0) —— MCI 播完会把音频关掉，
        // 对着关掉的句柄 seek 是没用的。closeSource 复位 openIndex，
        // 这样 openSource 才真的重新 open 而不是退化成 seek。
        closeSource();
        openSource(m_index);
        m_backend->play();
        break;
    default:
        openSource(pickRandom(endedIndex));
        m_backend->play();
        break;
    }
}

int MusicPlayer::pickRandom(int exclude) const {
    const int count = m_paths.size();
    if (count <= 1) return 0;
    int n;
    do { n = QRandomGenerator::global()->bounded(count); } while (n == exclude);
    return n;
}

// 换源即换曲
bool MusicPlayer::openSource(int idx) {
    if (m_paths.isEmpty() || !m_backend) return false;
    const int count = m_paths.size();
    m_index = ((idx % count) + count) % count;
    m_seekedThisTrack = false;
    if (m_openIndex == m_index) {
        m_backend->seek(0);
        return true;
    }
    closeSource();
    if (!m_backend->open(m_paths.at(m_index))) {
        m_failed = true;
        emit changed();
        return false;
    }
    m_openIndex = m_index;
    m_failed = false;
    emit changed();
    return true;
}

void MusicPlayer::closeSource() {
    if (m_openIndex >= 0 && m_backend) {
        m_backend->close();
        m_openIndex = -1;
    }
}

void MusicPlayer::togglePlayPause() {
    ensureInitialized();
    if (m_paths.isEmpty() || !m_backend) return;
    if (m_backend->isPlaying()) {
        m_backend->pause();
    } else {
        // 首次开曲
        if (m_openIndex != m_index) openSource(m_index);
        const qint64 len = m_backend->duration();
        const qint64 pos = m_backend->position();
        if (len > 0 && pos >= len - 80) m_backend->seek(0);
        m_backend->play();
    }
    emit changed();
}

void MusicPlayer::playNext() {
    if (m_paths.isEmpty() || !m_backend) return;
    int next = m_mode == ModeShuffle && m_paths.size() > 1
                   ? pickRandom(m_index)
                   : (m_index + 1) % m_paths.size();
    openSource(next);
    m_backend->play();
    emit changed();
}

void MusicPlayer::cycleMode() {
    m_mode = m_mode == ModeSingle ? ModeShuffle : ModeSingle;
    emit changed();
}

void MusicPlayer::seekTo(qint64 ms) {
    if (!m_backend) return;
    m_seekedThisTrack = true;
    // 防负数
    if (ms < 0) ms = 0;
    m_backend->seek(ms);
    emit changed();
}
