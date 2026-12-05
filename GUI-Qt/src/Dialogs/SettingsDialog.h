// 设置页 分组排布 跟移动端一个样
#pragma once
#include <QDialog>

class QButtonGroup;
class QComboBox;
class QLabel;

class SettingsDialog : public QDialog {
    Q_OBJECT
public:
    explicit SettingsDialog(const QString& bgPath, QWidget* parent = nullptr);

signals:
    void openViewSettings();
    void openAchievements();
    void openTutorial();
    void openCredits();
    void openReadme();
    void openUpdate();
    void openAudit();
    void retryCli();
    void editConfig();
    void openMusic();

private slots:
    void onThemeClicked(int id);
    void onLanguageChanged(int index);

private:
    // 小标题 下面挂一组卡片
    QLabel* section(const QString& text);
    QWidget* card();

    QButtonGroup* m_themeGroup = nullptr;
    QComboBox* m_langCombo = nullptr;
    QString m_bgPath;
};
