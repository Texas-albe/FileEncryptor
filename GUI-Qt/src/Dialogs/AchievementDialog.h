#pragma once
#include <QDialog>

class QLabel;
class QProgressBar;
class QGraphicsView;

class AchievementDialog : public QDialog {
    Q_OBJECT
public:
    explicit AchievementDialog(QWidget* parent = nullptr);

private:
    void refresh();

    QLabel* m_count = nullptr;
    QProgressBar* m_bar = nullptr;
    QGraphicsView* m_view = nullptr;
};
