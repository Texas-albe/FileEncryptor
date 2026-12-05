#pragma once
#include <QWidget>
#include <QPointer>
#include <QVector>

class QPaintEvent;
class QLabel;
class QPropertyAnimation;
struct AdvDef;

// 单条通知卡 自绘圆角半透明
class AchievementToast : public QWidget {
    Q_OBJECT
public:
    // def 定义 lang 语言码 cardW 卡宽 slot 槽位号
    AchievementToast(const AdvDef& def, const QString& lang, int cardW, int slot,
                     QWidget* parent = nullptr);
    ~AchievementToast() override;

    void setSlot(int slot);
    void play();

signals:
    // 退场完毕 请求回收
    void expired(AchievementToast* self);

protected:
    void paintEvent(QPaintEvent* e) override;

private:
    QPoint targetPos() const;
    void animateIn();
    void animateOut();

    QLabel* m_title = nullptr;
    QPropertyAnimation* m_posAnim = nullptr;
    int m_slot = 0;
    int m_cardW = 312;
    QString m_lang;
    bool m_inDone = false;
    bool m_out = false;
};

class AchievementToastManager : public QObject {
    Q_OBJECT
public:
    static AchievementToastManager& instance();

    void show(const AdvDef& def, const QString& lang);
    // 退出清场
    void clear();

private:
    AchievementToastManager() = default;
    void reflow();
    void onExpired(AchievementToast* t);

    QVector<QPointer<AchievementToast>> m_items;
};
