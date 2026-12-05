#include "AchievementDialog.h"
#include "AchievementAssets.h"
#include "AchievementService.h"
#include "I18n.h"

#include <QBrush>
#include <QGraphicsItem>
#include <QGraphicsScene>
#include <QGraphicsView>
#include <QHBoxLayout>
#include <QLabel>
#include <QMessageBox>
#include <QPainter>
#include <QPen>
#include <QProgressBar>
#include <QPushButton>
#include <QSpacerItem>
#include <QVBoxLayout>

#include <algorithm>
#include <cmath>
#include <functional>

namespace {
constexpr double kNode = 48.0;
constexpr double kColGap = 30.0;
constexpr double kRowGap = 10.0;

QColor frameColor(const QString& f) {
    if (f == QStringLiteral("goal")) return QColor(224, 200, 120);
    if (f == QStringLiteral("challenge")) return QColor(208, 128, 224);
    return QColor(200, 200, 200);
}

QColor idleColor(const QString& f) {
    if (f == QStringLiteral("challenge")) return QColor(90, 60, 96);
    if (f == QStringLiteral("goal")) return QColor(96, 86, 58);
    return QColor(58, 58, 68);
}

// 图标符号
QString iconGlyph(const QString& name) {
    if (name == QStringLiteral("lock")) return QStringLiteral("▣");
    if (name == QStringLiteral("unlock")) return QStringLiteral("▢");
    if (name == QStringLiteral("drive")) return QStringLiteral("▤");
    if (name == QStringLiteral("vault")) return QStringLiteral("◈");
    return QStringLiteral("◆");
}

// MC 节点 item 方框+图标 点击弹详情
class AdvNodeItem final : public QGraphicsItem {
public:
    AdvNodeItem(const AchievementService::Entry& e, const QString& lang, QWidget* owner)
        : owner_(owner), entry_(e) {
        setPos(posX_, posY_);
        setToolTip(QStringLiteral("%1\n%2").arg(e.def.display.title.of(lang),
                                                e.def.display.desc.of(lang)));
    }
    // 布局器调用
    void setGridPos(double x, double y) {
        posX_ = x;
        posY_ = y;
        setPos(x, y);
    }
    double posX_ = 0;
    double posY_ = 0;

    QRectF boundingRect() const override {
        return QRectF(0, 0, kNode, kNode);
    }
    void paint(QPainter* p, const QStyleOptionGraphicsItem*, QWidget*) override {
        const bool done = entry_.state.done;
        const auto& disp = entry_.def.display;
        p->setRenderHint(QPainter::Antialiasing, true);
        // MC 立体方框 底色+边框
        QColor bg = done ? QColor(42, 224, 200, 120) : QColor(18, 20, 24, 200);
        QColor border = done ? frameColor(disp.frame) : idleColor(disp.frame);
        p->setBrush(bg);
        p->setPen(QPen(border, 2));
        p->drawRoundedRect(QRectF(1, 1, kNode - 2, kNode - 2), 4, 4);
        // 图标 未完成压暗
        const QPixmap real = AchievementAssets::icon(disp.icon);
        QRectF inner(6, 6, kNode - 12, kNode - 12);
        if (real.isNull()) {
            p->setPen(done ? QColor(255, 255, 255) : QColor(140, 140, 140));
            QFont f = p->font();
            f.setPointSize(16);
            p->setFont(f);
            p->drawText(boundingRect(), Qt::AlignCenter, iconGlyph(disp.icon));
            return;
        }
        // 图标是 32x32 的预放大件，直接按原尺寸摆进去，别再缩。
        // 缩了像素颗粒就乱了，MC 方块得一块一块的。
        const int ix = qRound(inner.x() + (inner.width() - real.width()) / 2);
        const int iy = qRound(inner.y() + (inner.height() - real.height()) / 2);
        if (done) {
            p->drawPixmap(ix, iy, real);
        } else {
            p->setOpacity(0.35);
            p->drawPixmap(ix, iy, real);
            p->setOpacity(1.0);
        }
    }
    void mousePressEvent(QGraphicsSceneMouseEvent*) override {
        const QString lang = I18n::instance().currentLanguage();
        const bool done = entry_.state.done;
        QMessageBox::information(owner_,
                                 entry_.def.display.title.of(lang),
                                 entry_.def.display.desc.of(lang) +
                                     QStringLiteral("\n\n") +
                                     (done ? QObject::tr("已完成") : QObject::tr("未完成")));
    }

private:
    QWidget* owner_ = nullptr;
    AchievementService::Entry entry_;
};
}  // namespace

AchievementDialog::AchievementDialog(QWidget* parent) : QDialog(parent) {
    setWindowTitle(tr("成就"));
    resize(560, 520);
    setMinimumSize(420, 360);

    m_count = new QLabel(this);
    m_count->setAlignment(Qt::AlignCenter);
    m_count->setStyleSheet(QStringLiteral("color:#e0c878;font-size:11px;"));

    m_bar = new QProgressBar(this);
    m_bar->setTextVisible(false);
    m_bar->setFixedHeight(6);
    m_bar->setStyleSheet(QStringLiteral(
        "QProgressBar{background:#262626;border:none;border-radius:3px;}"
        "QProgressBar::chunk{background:#7efc20;border-radius:3px;}"));

    m_view = new QGraphicsView(this);
    m_view->setRenderHint(QPainter::Antialiasing, true);
    m_view->setBackgroundBrush(QBrush(QColor(20, 20, 24)));
    m_view->setHorizontalScrollBarPolicy(Qt::ScrollBarAsNeeded);
    m_view->setVerticalScrollBarPolicy(Qt::ScrollBarAsNeeded);
    m_view->setDragMode(QGraphicsView::ScrollHandDrag);
    m_view->setFrameShape(QFrame::NoFrame);

    auto* resetBtn = new QPushButton(tr("重置成就"), this);
    connect(resetBtn, &QPushButton::clicked, this, [this]() {
        const auto ret = QMessageBox::question(
            this, tr("重置成就"), tr("清空全部成就进度？此操作不可恢复。"),
            QMessageBox::Yes | QMessageBox::No, QMessageBox::No);
        if (ret != QMessageBox::Yes) return;
        AchievementService::instance().reset();
        refresh();
    });

    auto* closeBtn = new QPushButton(tr("关闭"), this);
    connect(closeBtn, &QPushButton::clicked, this, &QDialog::accept);

    auto* foot = new QHBoxLayout;
    foot->addWidget(resetBtn);
    auto* stretch = new QSpacerItem(0, 0, QSizePolicy::Expanding, QSizePolicy::Minimum);
    foot->addSpacerItem(stretch);
    foot->addWidget(closeBtn);

    auto* root = new QVBoxLayout(this);
    root->addWidget(m_count);
    root->addWidget(m_bar);
    root->addSpacing(6);
    root->addWidget(m_view, 1);
    root->addLayout(foot);

    refresh();
}

void AchievementDialog::refresh() {
    const QString lang = I18n::instance().currentLanguage();
    const auto pair = AchievementService::instance().progress();
    m_count->setText(tr("已解锁 %1 / %2").arg(pair.first).arg(pair.second));
    m_bar->setMaximum(pair.second);
    m_bar->setValue(pair.first);

    auto* scene = new QGraphicsScene(this);
    m_view->setScene(scene);

    const auto entries = AchievementService::instance().entries();
    if (entries.empty()) {
        scene->addText(tr("还没有可显示的成就"), QFont());
        return;
    }

    QHash<QString, const AchievementService::Entry*> nodeMap;
    QMultiHash<QString, const AchievementService::Entry*> byParent;
    QString rootId;
    for (const auto& e : entries) {
        if (!e.visible) continue;
        nodeMap.insert(e.def.id, &e);
        if (e.def.parent.isEmpty()) rootId = e.def.id;
        else byParent.insert(e.def.parent, &e);
    }
    if (rootId.isEmpty() && !nodeMap.isEmpty()) rootId = entries.first().def.id;

    QHash<QString, double> ys;
    double rows = 0;
    // 子树行宽
    std::function<double(const QString&)> rowSpan = [&](const QString& id) -> double {
        if (!byParent.contains(id)) return 1.0;
        double n = 0;
        const auto kids = byParent.values(id);
        for (const auto* c : kids) n += rowSpan(c->def.id);
        return n;
    };
    std::function<void(const QString&, double)> place = [&](const QString& id, double row) {
        const auto kids = byParent.values(id);
        double y;
        if (kids.isEmpty()) {
            y = row;
            rows = (std::max)(rows, row + 1.0);
        } else {
            double first = -1, last = 0;
            for (const auto* c : kids) {
                place(c->def.id, row);
                if (first < 0) first = ys.value(c->def.id);
                last = ys.value(c->def.id);
                row += rowSpan(c->def.id);
            }
            y = (first + last) / 2;
        }
        ys[id] = y;
    };
    place(rootId, 0);

    // 深度定列
    QHash<QString, int> depth;
    std::function<int(const QString&)> depthOf = [&](const QString& id) -> int {
        if (depth.contains(id)) return depth[id];
        const QString p = nodeMap.value(id)->def.parent;
        const int d = (p == rootId) ? 1 : (!p.isEmpty() && nodeMap.contains(p) ? depthOf(p) + 1 : 0);
        depth[id] = d;
        return d;
    };

    const double cw = kNode + kColGap, rh = kNode + kRowGap;
    int maxDepth = 0;
    for (auto it = ys.constBegin(); it != ys.constEnd(); ++it)
        maxDepth = (std::max)(maxDepth, depthOf(it.key()));
    const double canvasW = (maxDepth + 1) * cw;
    const double canvasH = std::max(rows * rh + kRowGap, kNode + 8);
    scene->setSceneRect(0, 0, canvasW, canvasH);

    // 连线 L 形三段 完成绿
    const QPen donePen(QColor(122, 156, 80), 2);
    const QPen idlePen(QColor(58, 58, 68), 2);
    for (const auto& e : entries) {
        if (!e.visible) continue;
        const QString p = e.def.parent;
        if (p.isEmpty() || !ys.contains(p)) continue;
        const bool lit = nodeMap.value(p)->state.done && e.state.done;
        const double px = depthOf(p) * cw + kNode, py = ys.value(p) * rh + kNode / 2;
        const double cx = depthOf(e.def.id) * cw, cy = ys.value(e.def.id) * rh + kNode / 2;
        const double midX = px + (cx - px) / 2;
        scene->addLine(px, py, midX, py, lit ? donePen : idlePen);
        if (std::abs(cy - py) > 0.5)
            scene->addLine(midX, py, midX, cy, lit ? donePen : idlePen);
        scene->addLine(midX, cy, cx, cy, lit ? donePen : idlePen);
    }

    // 节点
    for (const auto& e : entries) {
        if (!e.visible) continue;
        const double x = depthOf(e.def.id) * cw;
        const double y = ys.value(e.def.id) * rh;
        auto* item = new AdvNodeItem(e, lang, this);
        item->setGridPos(x, y);
        scene->addItem(item);
    }
}
