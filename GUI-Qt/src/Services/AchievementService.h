#pragma once
#include <QString>
#include <QStringList>
#include <QVector>
#include <QMap>
#include <QMutex>
#include <functional>

// 文本组件 三语
struct AdvText {
    QString text;
    QString textEn;
    QString textRu;

    QString of(const QString& lang) const;
};

// 准则定义
struct CriterionDef {
    QString trigger;
    bool hasMin=false;
    qint64 min=0;
    // 计数上限
    bool hasMax=false;
    qint64 max=0;
};

// 显示信息
struct AdvDisplay {
    QString icon;
    AdvText title;
    AdvText desc;
    // task goal challenge
    QString frame=QStringLiteral("task");
    // 仅根进度有效
    QString background;
    bool showToast=true;
    bool hidden=false;
};

// 进度定义
struct AdvDef {
    QString id;
    bool hasParent=false;
    QString parent;
    bool hasDisplay=false;
    AdvDisplay display;
    QMap<QString, CriterionDef> criteria;
    // 子列表间 AND 内部 OR
    QList<QStringList> requirements;
    bool hasReqs=false;
    int experience=0;
};

struct AdvState {
    QMap<QString, QString> criteria;
    QMap<QString, qint64> progress;
    bool done=false;
};

class AchievementService {
public:
    struct Entry {
        AdvDef def;
        AdvState state;
        bool visible=false;
    };

    static AchievementService& instance();

    // 解锁回调 toast
    std::function<void(const AdvDef&)> onUnlocked;

    bool load();
    QVector<AdvDef> observe(const QString& ev, qint64 n=1);
    // 列表面板用 仅可见项
    QVector<Entry> entries() const;
    // 完成度概览
    QPair<int,int> progress() const;
    void reset();

private:
    AchievementService()=default;
    AdvState& stateOf(const QString& id);
    static bool isDone(const AdvDef& d, const AdvState& st);
    bool visible(const AdvDef& d, QMap<QString,bool>& cache) const;
    void pruneTree();
    static QString now();
    void save() const;

    QVector<AdvDef> defs_;
    // id -> 定义
    QMap<QString, AdvDef> index_;
    // id -> 状态
    QMap<QString, AdvState> state_;
    mutable QMutex mutex_;
};
