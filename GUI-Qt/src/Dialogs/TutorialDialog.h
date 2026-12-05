// 新手向导
#pragma once
#include <QDialog>

class QLabel;
class QPushButton;

class TutorialDialog : public QDialog {
    Q_OBJECT
public:
    explicit TutorialDialog(QWidget* parent = nullptr);
    static QString menuTitle();

private slots:
    void nextPage();
    void prevPage();

private:
    void render();

    int m_page = 0;
    QLabel* m_heading = nullptr;
    QLabel* m_body = nullptr;
    QLabel* m_counter = nullptr;
    QPushButton* m_prev = nullptr;
    QPushButton* m_next = nullptr;
    QPushButton* m_skip = nullptr;
};
