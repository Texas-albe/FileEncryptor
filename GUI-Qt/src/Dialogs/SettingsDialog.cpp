#include "SettingsDialog.h"
#include "I18n.h"
#include "ThemeManager.h"

#include <QButtonGroup>
#include <QComboBox>
#include <QFormLayout>
#include <QFrame>
#include <QHBoxLayout>
#include <QLabel>
#include <QPushButton>
#include <QRadioButton>
#include <QVBoxLayout>

namespace {
// 小卡片 边框加圆角 跟列表分开
const char* kCardStyle =
    "QFrame#feCard{background:rgba(127,127,127,28);border:1px solid rgba(127,127,127,70);"
    "border-radius:10px;padding:10px;}";
const char* kSectionStyle = "font-size:15px;font-weight:600;padding-top:5px;";
const char* kCaptionStyle = "color:#888;font-size:12px;";
}

SettingsDialog::SettingsDialog(const QString& bgPath, QWidget* parent)
    : QDialog(parent), m_bgPath(bgPath) {
    setWindowTitle(tr("设置"));
    setMinimumWidth(460);
    setStyleSheet(QString::fromUtf8(kCardStyle));

    auto* root = new QVBoxLayout(this);
    root->setContentsMargins(16, 8, 16, 8);
    root->setSpacing(5);

    // 外观
    root->addWidget(section(tr("外观")));
    auto* look = card();
    auto* lookLay = qobject_cast<QVBoxLayout*>(look->layout());
    lookLay->addWidget(new QLabel(tr("主题")));
    m_themeGroup = new QButtonGroup(this);
    const struct { ThemeManager::Theme theme; const char* label; } themes[] = {
        { ThemeManager::Theme::Light, QT_TR_NOOP("浅色") },
        { ThemeManager::Theme::Dark, QT_TR_NOOP("深色") },
        { ThemeManager::Theme::System, QT_TR_NOOP("跟随系统") },
    };
    auto* themeRow = new QHBoxLayout;
    for (const auto& t : themes) {
        auto* rb = new QRadioButton(tr(t.label));
        rb->setProperty("tid", int(t.theme));
        m_themeGroup->addButton(rb, int(t.theme));
        themeRow->addWidget(rb);
    }
    ThemeManager::Theme cur = ThemeManager::chosenTheme();
    if (auto* b = m_themeGroup->button(int(cur))) b->setChecked(true);
    lookLay->addLayout(themeRow);
    // Qt6 的 buttonClicked 只给按钮指针 自己取 id
    connect(m_themeGroup, &QButtonGroup::buttonClicked, this,
            [this](QAbstractButton* btn) { if (btn) onThemeClicked(m_themeGroup->id(btn)); });

    auto* langRow = new QFormLayout;
    m_langCombo = new QComboBox;
    m_langCombo->addItem(QStringLiteral("简体中文"), QStringLiteral("zh"));
    m_langCombo->addItem(QStringLiteral("English"), QStringLiteral("en"));
    m_langCombo->addItem(QStringLiteral("Русский"), QStringLiteral("ru"));
    const QString lang = I18n::instance().currentLanguage();
    int li = m_langCombo->findData(lang);
    if (li >= 0) m_langCombo->setCurrentIndex(li);
    langRow->addRow(new QLabel(tr("语言")), m_langCombo);
    lookLay->addLayout(langRow);
    auto* langTip = new QLabel(tr("切换后立即生效并重新锁定加密库。默认跟随系统。"));
    langTip->setStyleSheet(QString::fromUtf8(kCaptionStyle));
    lookLay->addWidget(langTip);
    connect(m_langCombo, QOverload<int>::of(&QComboBox::currentIndexChanged),
            this, &SettingsDialog::onLanguageChanged);

    auto* bgBtn = new QPushButton(tr("视图设置..."));
    lookLay->addWidget(bgBtn);
    connect(bgBtn, &QPushButton::clicked, this, &SettingsDialog::openViewSettings);
    root->addWidget(look);

    // 成就
    root->addWidget(section(tr("成就")));
    auto* ach = card();
    auto* achLay = qobject_cast<QVBoxLayout*>(ach->layout());
    auto* achTip = new QLabel(tr("完成日常操作解锁成就，进度保存在本机。"));
    achTip->setStyleSheet(QString::fromUtf8(kCaptionStyle));
    achLay->addWidget(achTip);
    auto* achBtn = new QPushButton(tr("成就面板..."));
    achLay->addWidget(achBtn);
    connect(achBtn, &QPushButton::clicked, this, &SettingsDialog::openAchievements);
    root->addWidget(ach);

    // 关于
    root->addWidget(section(tr("关于")));
    auto* about = card();
    auto* aboutLay = qobject_cast<QVBoxLayout*>(about->layout());
    auto* aboutTip = new QLabel(tr("本地文件加密工具：数据与密钥都在本机，不会上传。"));
    aboutTip->setWordWrap(true);
    aboutTip->setStyleSheet(QString::fromUtf8(kCaptionStyle));
    aboutLay->addWidget(aboutTip);
    auto* aboutGrid = new QHBoxLayout;
    auto* updBtn = new QPushButton(tr("检查更新..."));
    auto* credBtn = new QPushButton(tr("鸣谢..."));
    auto* tutBtn = new QPushButton(tr("新手教程..."));
    auto* readBtn = new QPushButton(tr("README 摘要..."));
    aboutGrid->addWidget(updBtn);
    aboutGrid->addWidget(credBtn);
    aboutGrid->addWidget(tutBtn);
    aboutGrid->addWidget(readBtn);
    aboutLay->addLayout(aboutGrid);
    connect(updBtn, &QPushButton::clicked, this, &SettingsDialog::openUpdate);
    connect(credBtn, &QPushButton::clicked, this, &SettingsDialog::openCredits);
    connect(tutBtn, &QPushButton::clicked, this, &SettingsDialog::openTutorial);
    connect(readBtn, &QPushButton::clicked, this, &SettingsDialog::openReadme);
    root->addWidget(about);

    // 诊断
    root->addWidget(section(tr("诊断")));
    auto* diag = card();
    auto* diagLay = qobject_cast<QVBoxLayout*>(diag->layout());
    auto* diagTip = new QLabel(tr("审计日志用哈希链和外部锚点防篡改。"));
    diagTip->setStyleSheet(QString::fromUtf8(kCaptionStyle));
    diagLay->addWidget(diagTip);
    auto* diagRow = new QHBoxLayout;
    auto* auditBtn = new QPushButton(tr("校验审计日志..."));
    auto* cliBtn = new QPushButton(tr("重新检测 CLI 程序"));
    auto* cfgBtn = new QPushButton(tr("编辑 CLI 配置"));
    diagRow->addWidget(auditBtn);
    diagRow->addWidget(cliBtn);
    diagRow->addWidget(cfgBtn);
    diagLay->addLayout(diagRow);
    connect(auditBtn, &QPushButton::clicked, this, &SettingsDialog::openAudit);
    connect(cliBtn, &QPushButton::clicked, this, &SettingsDialog::retryCli);
    connect(cfgBtn, &QPushButton::clicked, this, &SettingsDialog::editConfig);
    root->addWidget(diag);

    // 作者的小巧思
    root->addWidget(section(tr("作者的小巧思")));
    auto* music = card();
    auto* musicLay = qobject_cast<QVBoxLayout*>(music->layout());
    auto* musicBtn = new QPushButton(tr("音乐播放器..."));
    musicLay->addWidget(musicBtn);
    connect(musicBtn, &QPushButton::clicked, this, &SettingsDialog::openMusic);
    root->addWidget(music);

    auto* closeBtn = new QPushButton(tr("关闭"));
    closeBtn->setProperty("uiRole", "secondary");
    connect(closeBtn, &QPushButton::clicked, this, &QDialog::accept);
    auto* btnRow = new QHBoxLayout;
    btnRow->addStretch();
    btnRow->addWidget(closeBtn);
    root->addLayout(btnRow);
}

QLabel* SettingsDialog::section(const QString& text) {
    auto* lb = new QLabel(text);
    lb->setStyleSheet(QString::fromUtf8(kSectionStyle));
    return lb;
}

QWidget* SettingsDialog::card() {
    auto* f = new QFrame;
    f->setObjectName(QStringLiteral("feCard"));
    f->setLayout(new QVBoxLayout);
    f->layout()->setSpacing(5);
    return f;
}

void SettingsDialog::onThemeClicked(int id) {
    ThemeManager::setTheme(static_cast<ThemeManager::Theme>(id));
}

void SettingsDialog::onLanguageChanged(int index) {
    const QString lang = m_langCombo->itemData(index).toString();
    if (lang.isEmpty() || lang == I18n::instance().currentLanguage()) return;
    I18n::instance().changeLanguage(lang, this);
}
