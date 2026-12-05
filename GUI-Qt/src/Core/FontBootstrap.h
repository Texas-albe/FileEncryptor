#pragma once
#include <QFont>
#include <QString>

class FontBootstrap {
public:
    static void initialize();

    // 含 CJK
    static QFont monoFont();

    static QString uiFamily();

    static bool cjkAvailable();

private:
    static QString s_family;
    static bool s_initialized;
    static bool s_cjk;
};
