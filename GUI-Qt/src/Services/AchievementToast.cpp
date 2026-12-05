#include "AchievementToast.h"
#include "../Core/RuntimeLog.h"
#include "AchievementAssets.h"
#include "AchievementService.h"
#include "I18n.h"

#include <QApplication>
#include <QColor>
#include <QGuiApplication>
#include <QHBoxLayout>
#include <QLabel>
#include <QPainter>
#include <QPainterPath>
#include <QPen>
#include <QPropertyAnimation>
#include <QScreen>
#include <QSequentialAnimationGroup>
#include <QTimer>
#include <QVBoxLayout>

namespace {
const int kGap = 8;
const int kCardH = 76;
const int kMargin = 16;
}  // namespace

AchievementToast::AchievementToast(const AdvDef& def, const QString& lang,
                                   int cardW, int slot, QWidget* parent)
    : QWidget(parent), m_slot(slot), m_cardW(cardW), m_lang(lang) {
    setWindowFlags(Qt::Tool | Qt::FramelessWindowHint |
                   Qt::WindowStaysOnTopHint | Qt::WindowDoesNotAcceptFocus);
    setAttribute(Qt::WA_TranslucentBackground, true);
    setAttribute(Qt::WA_ShowWithoutActivating, true);
    resize(m_cardW, kCardH);
    setFixedSize(m_cardW, kCardH);

    auto* icon = new QLabel(this);
    icon->setFixedSize(44, 44);
    icon->setAlignment(Qt::AlignCenter);
    const QPixmap pix = AchievementAssets::icon(def.display.icon);
    if (pix.isNull()) {
        icon->setText(QStringLiteral("◆"));
        icon->setStyleSheet(QStringLiteral(
            "color:#e0c878;font-size:24px;background:rgba(255,255,255,18);border-radius:8px;"));
    } else {
        icon->setPixmap(pix.scaled(36, 36, Qt::KeepAspectRatio, Qt::FastTransformation));
        icon->setStyleSheet(QStringLiteral(
            "background:rgba(255,255,255,18);border-radius:8px;"));
    }

    m_title = new QLabel(def.display.title.of(lang), this);
    m_title->setWordWrap(true);
    m_title->setStyleSheet(QStringLiteral(
        "color:#ffffff;font-size:14px;font-weight:600;background:transparent;"));

    auto* badge = new QLabel(QStringLiteral("成就已达成!"), this);
    badge->setStyleSheet(QStringLiteral(
        "color:#e0c878;font-size:12px;font-weight:bold;background:transparent;"));

    auto* rightCol = new QVBoxLayout;
    rightCol->setContentsMargins(0, 0, 0, 0);
    rightCol->setSpacing(2);
    rightCol->addWidget(badge);
    rightCol->addWidget(m_title);

    auto* row = new QHBoxLayout(this);
    row->setContentsMargins(16, 14, 14, 14);
    row->setSpacing(10);
    row->addWidget(icon, 0, Qt::AlignVCenter);
    row->addLayout(rightCol, 1);

    m_posAnim = new QPropertyAnimation(this, QByteArrayLiteral("pos"), this);
    move(targetPos());
}

AchievementToast::~AchievementToast() = default;

QPoint AchievementToast::targetPos() const {
    QRect work = QGuiApplication::primaryScreen()
                     ? QGuiApplication::primaryScreen()->availableGeometry()
                     : QRect(0, 0, 1920, 1080);
    const int x = work.right() - m_cardW - kMargin;
    const int y = work.top() + kMargin + m_slot * (kCardH + kGap);
    return QPoint(x, y);
}

void AchievementToast::paintEvent(QPaintEvent*) {
    QPainter p(this);
    p.setRenderHint(QPainter::Antialiasing, true);
    QRect r = rect().adjusted(1, 1, -1, -1);
    QPainterPath path;
    path.addRoundedRect(r, 16, 16);
    p.fillPath(path, QColor(16, 16, 20, 232));
    p.setPen(QPen(QColor(110, 147, 222), 1));
    p.drawPath(path);
}

void AchievementToast::setSlot(int slot) {
    if (m_out || m_slot == slot) return;
    m_slot = slot;
    if (!m_inDone) {
        move(targetPos());
        return;
    }
    m_posAnim->stop();
    m_posAnim->setEasingCurve(QEasingCurve::OutQuad);
    // 直接跳 不走动画
    m_posAnim->setDuration(260);
    m_posAnim->setStartValue(pos());
    m_posAnim->setEndValue(targetPos());
    m_posAnim->start();
}

void AchievementToast::play() {
    AchievementAssets::playUnlock();
    show();
    raise();
    animateIn();
}

void AchievementToast::animateIn() {
    const QPoint target = targetPos();
    const QPoint start(target.x() + m_cardW + 34, target.y() - 12);
    m_posAnim->stop();
    m_posAnim->setEasingCurve(QEasingCurve::Linear);
    m_posAnim->setDuration(650);
    m_posAnim->setStartValue(start);
    m_posAnim->setEndValue(target);
    m_posAnim->setKeyValueAt(0.0, start);
    m_posAnim->setKeyValueAt(0.55, target);
    m_posAnim->setKeyValueAt(0.71, QPoint(target.x() - 14, target.y()));
    m_posAnim->setKeyValueAt(0.82, QPoint(target.x() + 4, target.y()));
    m_posAnim->setKeyValueAt(0.92, target);
    m_posAnim->setKeyValueAt(1.0, target);
    connect(m_posAnim, &QPropertyAnimation::finished, this, [this]() {
        m_inDone = true;
        QTimer::singleShot(2400, this, &AchievementToast::animateOut);
    });
    m_posAnim->start();
}

void AchievementToast::animateOut() {
    if (m_out) return;
    m_out = true;
    const QPoint target = targetPos();
    m_posAnim->stop();
    m_posAnim->setEasingCurve(QEasingCurve::InCubic);
    m_posAnim->setDuration(420);
    m_posAnim->setStartValue(target);
    m_posAnim->setEndValue(QPoint(target.x() + m_cardW + 44, target.y()));
    disconnect(m_posAnim, &QPropertyAnimation::finished, nullptr, nullptr);
    connect(m_posAnim, &QPropertyAnimation::finished, this, [this]() {
        emit expired(this);
    });
    m_posAnim->start();
}

AchievementToastManager& AchievementToastManager::instance() {
    static AchievementToastManager m;
    return m;
}

void AchievementToastManager::show(const AdvDef& def, const QString& lang) {
    if (!def.display.showToast) return;
    RuntimeLog::write(QStringLiteral("toast new"), def.id);
    auto* t = new AchievementToast(def, lang, 312, 0, nullptr);
    m_items.prepend(t);
    connect(t, &AchievementToast::expired, this, &AchievementToastManager::onExpired);
    reflow();
    t->play();
    RuntimeLog::write(QStringLiteral("toast played"), def.id);
}

void AchievementToastManager::reflow() {
    for (int i = 0; i < m_items.size(); ++i) {
        if (m_items[i]) m_items[i]->setSlot(i);
    }
}

void AchievementToastManager::onExpired(AchievementToast* t) {
    m_items.removeAll(t);
    if (t) t->deleteLater();
    reflow();
}

void AchievementToastManager::clear() {
    const auto items = m_items;
    for (const auto& p : items) {
        if (AchievementToast* t = p.data()) t->deleteLater();
    }
    m_items.clear();
}
