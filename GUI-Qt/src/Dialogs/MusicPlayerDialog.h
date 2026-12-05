// 音乐播放器面板
#pragma once
#include <QDialog>

class QLabel;
class QSlider;
class QPushButton;
class QTimer;

class MusicPlayerDialog : public QDialog {
    Q_OBJECT
public:
    explicit MusicPlayerDialog(QWidget* parent = nullptr);
    ~MusicPlayerDialog() override;

    // 菜单文案
    static QString menuTitle();

protected:
    void closeEvent(QCloseEvent* event) override;

private slots:
    void refresh();
    void onSeekMoved(int value);
    void onSeekReleased();

private:
    // 三语文案
    static QString pickText(int which);

    QLabel* m_title = nullptr;
    QLabel* m_empty = nullptr;
    QSlider* m_seek = nullptr;
    QLabel* m_time = nullptr;
    QPushButton* m_playBtn = nullptr;
    QPushButton* m_nextBtn = nullptr;
    QPushButton* m_modeBtn = nullptr;
    QTimer* m_timer = nullptr;
    bool m_dragging = false;
    bool m_settingValue = false;
};
