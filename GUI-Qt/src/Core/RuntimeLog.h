#pragma once
#include <QString>

// 标签数字 密码滚蛋
class RuntimeLog {
public:
    static void write(const QString& tag, const QString& detail = QString());
};
