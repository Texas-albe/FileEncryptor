#include "MusicPlayerDialog.h"
#include "I18n.h"
#include "MusicPlayer.h"

#include <QCloseEvent>
#include <QHBoxLayout>
#include <QLabel>
#include <QPushButton>
#include <QSlider>
#include <QTimer>
#include <QVBoxLayout>

namespace {
// 三语文案 干脆自己带
struct Text { const char* zh; const char* en; const char* ru; };

const char* pick(const Text& t) {
    const QString lang = I18n::instance().currentLanguage();
    if (lang == QLatin1String("en")) return t.en;
    if (lang == QLatin1String("ru")) return t.ru;
    return t.zh;
}

const Text kTitle = { "音乐播放器", "Music player", "Музыкальный плеер" };
const Text kEmpty = { "还没有放入音乐", "No music added yet", "Музыка ещё не добавлена" };
const Text kFailed = { "音乐资源缺失", "Music assets missing", "Музыкальные файлы отсутствуют" };
const Text kUnsupported = { "当前平台不支持播放", "Playback is not supported here",
                            "Воспроизведение здесь не поддерживается" };
const Text kPlay = { "播放", "Play", "Играть" };
const Text kPause = { "暂停", "Pause", "Пауза" };
const Text kNext = { "下一曲", "Next track", "Следующий трек" };
const Text kSingle = { "单曲循环", "Repeat one", "Повтор трека" };
const Text kShuffle = { "随机播放", "Shuffle", "Перемешать" };

QString modeText(int mode) {
    switch (mode) {
    case MusicPlayer::ModeSingle: return QString::fromUtf8(pick(kSingle));
    default: return QString::fromUtf8(pick(kShuffle));
    }
}

QString fmt(qint64 ms) {
    const int total = int(ms / 1000);
    const int h = total / 3600;
    const int m = (total % 3600) / 60;
    const int s = total % 60;
    if (h > 0) return QStringLiteral("%1:%2:%3").arg(h).arg(m, 2, 10, QLatin1Char('0')).arg(s, 2, 10, QLatin1Char('0'));
    return QStringLiteral("%1:%2").arg(m).arg(s, 2, 10, QLatin1Char('0'));
}
} // namespace

QString MusicPlayerDialog::menuTitle() {
    return QString::fromUtf8(pick(kTitle)) + QStringLiteral("...");
}

MusicPlayerDialog::MusicPlayerDialog(QWidget* parent) : QDialog(parent) {
    setWindowTitle(QString::fromUtf8(pick(kTitle)));
    setMinimumWidth(420);
    setModal(false);

    auto* lay = new QVBoxLayout(this);
    lay->setContentsMargins(14, 12, 14, 12);
    lay->setSpacing(8);

    m_title = new QLabel;
    m_title->setWordWrap(true);
    QFont f = m_title->font();
    f.setBold(true);
    m_title->setFont(f);
    lay->addWidget(m_title);

    m_empty = new QLabel;
    lay->addWidget(m_empty);

    auto* seekRow = new QHBoxLayout;
    m_seek = new QSlider(Qt::Horizontal);
    m_seek->setRange(0, 0);
    m_time = new QLabel(QStringLiteral("0:00 / 0:00"));
    seekRow->addWidget(m_seek, 1);
    seekRow->addWidget(m_time);
    lay->addLayout(seekRow);

    auto* btnRow = new QHBoxLayout;
    m_playBtn = new QPushButton;
    m_nextBtn = new QPushButton(QString::fromUtf8(pick(kNext)));
    m_modeBtn = new QPushButton;
    btnRow->addWidget(m_playBtn);
    btnRow->addWidget(m_nextBtn);
    btnRow->addWidget(m_modeBtn);
    btnRow->addStretch();
    lay->addLayout(btnRow);

    connect(m_playBtn, &QPushButton::clicked, this, [] { MusicPlayer::instance().togglePlayPause(); });
    connect(m_nextBtn, &QPushButton::clicked, this, [] { MusicPlayer::instance().playNext(); });
    connect(m_modeBtn, &QPushButton::clicked, this, [] { MusicPlayer::instance().cycleMode(); });
    // 点击拖动键盘都算 别只认 sliderMoved
    connect(m_seek, &QSlider::sliderPressed, this, [this]{ m_dragging = true; });
    connect(m_seek, &QSlider::valueChanged, this, &MusicPlayerDialog::onSeekMoved);
    connect(m_seek, &QSlider::sliderReleased, this, &MusicPlayerDialog::onSeekReleased);
    connect(&MusicPlayer::instance(), &MusicPlayer::changed, this, &MusicPlayerDialog::refresh);

    m_timer = new QTimer(this);
    m_timer->setInterval(400);
    connect(m_timer, &QTimer::timeout, this, &MusicPlayerDialog::refresh);
    m_timer->start();

    MusicPlayer::instance().ensureInitialized();
    refresh();
}

MusicPlayerDialog::~MusicPlayerDialog() = default;

// 关窗不停播
void MusicPlayerDialog::closeEvent(QCloseEvent* event) {
    // 后台继续播
    event->accept();
}

void MusicPlayerDialog::onSeekMoved(int value) {
    if (m_settingValue) return;
    if (MusicPlayer::instance().hasTracks()) {
        // slider 是秒 fmt 吃毫秒
        m_time->setText(fmt(qint64(value) * 1000) + QStringLiteral(" / ") + fmt(MusicPlayer::instance().duration()));
        MusicPlayer::instance().seekTo(qint64(value) * 1000);
    }
}

void MusicPlayerDialog::onSeekReleased() {
    m_dragging = false;
    if (MusicPlayer::instance().hasTracks()) {
        MusicPlayer::instance().seekTo(m_seek->value() * 1000);
    }
}

// 刷新界面
void MusicPlayerDialog::refresh() {
    auto& mp = MusicPlayer::instance();
    const bool has = mp.hasTracks() && !mp.failed() && !mp.unsupported();
    m_title->setVisible(has);
    m_empty->setVisible(!has);
    // 三种空态别混：没歌、放不了、这平台不支持，说法不一样
    const Text* txt = mp.unsupported() ? &kUnsupported : (mp.failed() ? &kFailed : &kEmpty);
    m_empty->setText(QString::fromUtf8(pick(*txt)));
    m_seek->setVisible(has);
    m_time->setVisible(has);

    if (has) {
        m_title->setText(mp.title());
        m_playBtn->setText(QString::fromUtf8(pick(mp.isPlaying() ? kPause : kPlay)));
        m_modeBtn->setText(modeText(mp.mode()));
        const qint64 dur = mp.duration();
        m_settingValue = true;
        if (dur > 0 && m_seek->maximum() != int(dur / 1000)) m_seek->setMaximum(int(dur / 1000));
        const qint64 pos = mp.position();
        if (!m_dragging && std::abs(m_seek->value() - int(pos / 1000)) > 1) m_seek->setValue(int(pos / 1000));
        m_settingValue = false;
        m_time->setText(fmt(mp.position()) + QStringLiteral(" / ") + fmt(dur));
    }
}
