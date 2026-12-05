#pragma once
#include <QString>

class QWidget;

class I18n {
public:
    static I18n& instance();

    void init();

    // 当前语言：zh | en | ru
    QString currentLanguage() const;

    void changeLanguage(const QString& lang, QWidget* parent);

private:
    I18n() = default;
    QString m_lang = QStringLiteral("zh");
};
