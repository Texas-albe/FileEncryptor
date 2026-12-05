// 主窗口：五区布局

#pragma once
#include <QMainWindow>
#include <QElapsedTimer>
#include <QTimer>
#include <QShowEvent>
#include <QProcess>
#include <QTextCursor>
#include <QTextBlock>
#include <QHash>
#include <QString>
#include <QStringList>
#include <atomic>
#include <memory>
#include <QFutureWatcher>
#include <QSystemTrayIcon>
#include "ICommandExecutor.h"
#include "CliArgBuilder.h"
#include "ThemeManager.h"
#include "TaskHistory.h"

struct DirStat {
    qint64 bytes=0;
    int    files=0;
};
struct ScanResult {
    qint64 bytes=0;
    int    files=0;
    bool   complete=true;
    QHash<QString,DirStat> entries;
};

// 头文件里用到的类型先声明，完整定义留在各自的 .h
class QListWidget;
class QPlainTextEdit;
class QLineEdit;
class QLabel;
class QComboBox;
class QSpinBox;
class QDoubleSpinBox;
class QRadioButton;
class QCheckBox;
class QPushButton;
class QButtonGroup;
class QActionGroup;
class QGroupBox;
class QToolBar;
class QSplitter;
class QPixmap;
class QBoxLayout;
class ViewSettingsDialog;
class SettingsDialog;
class MusicPlayerDialog;

class MainWindow: public QMainWindow {
    Q_OBJECT
public:
    explicit MainWindow(QWidget* parent=nullptr);
    ~MainWindow() override;
    // 文件关联
    void addFilesFromArgs(const QStringList& paths);

protected:
    void closeEvent(QCloseEvent* e) override;
    void dragEnterEvent(QDragEnterEvent* e) override;
    void dropEvent(QDropEvent* e) override;

private slots:
    void onAddFiles();
    void onAddDir();
    void onClearFiles();
    void onRunClicked();
    void onCancelClicked();
    void onRewrapClicked();
    void onOutputLine(const OutputLine& line);
    void onCommandFinished(const CommandResult& r);
    // CLI 请求 y/n 确认
    void onConfirmPrompt(const QString& text);
    void refreshCommandPreview();
    void updateAsymVisibility();
    // SM4 需 OpenSSL 支持
    void updateSm4Visibility();
    void updatePackVisibility();
    void updateWrapKeyVisibility();
    void onThemeActionTriggered();
    void onViewSettings();
    void onOpenSettings();
    void onPreviewClicked();
    void openPreviewFor(const QString& path);
    void onEditConfig();
    void onThemeDarkChanged(bool dark);
    void resizeEvent(QResizeEvent* e) override;
    void showEvent(QShowEvent* e) override;
    void onRetryCliDetection();
    void onOpenTaskHistory();
    void onOpenAchievements();
    void onOpenMusicPlayer();
    void onAuditVerify();
    void onCheckForUpdate();
    void onVaultInit();
    void onVaultList();
    void onVaultRecoveryCreate();
    void onVaultRecoveryOpen();
    void onVaultRekey();
    void onVaultSnapshot();
    void onVaultCheckSnapshot();
    void onVaultRestoreSnapshot();
    void onVaultShare();
    void onCloudBrowse();
    void onCloudPull();
    // 加密盘控制端：挂载、卸载、格式化、锁定、解锁
    void onVaultMount();
    void onVaultUnmount();
    void onVaultFormat();
    void onVaultLock();
    void onVaultUnlock();
    void startPendingScan();
    void onPendingScanFinished();
    void flushPendingFrame();

private:
    void buildMenu();
    QWidget* buildLeftPanel();
    QWidget* buildCenterPanel();
    QWidget* buildBottomPanel();
    void connectSignals();
    void applyButtonStyles();
    void applyPanelTransparency();
    void reflowOptionRows();
    // 国庆节主题（节日窗口生效）
    void applyFlagRedTheme();
    QString locateConfigFile() const;
    QString locateUpdater() const;
    void handleCheckResult(const QByteArray& out, const QString& updater);
    void doUpdaterUpdate(const QString& updater, const QString& url, const QString& sha, long long size);
    void applyBackground(const QString& path,bool resizeToRatio=false);
    void resizeBgLabel();

    bool checkCliExists(bool showDialog=true);
    void showCliNotFoundError(const QString& context=QString());
    void rescanCli();
    void probeZstdSupport();
    void onProbeFinished(int exitCode, QProcess::ExitStatus status);
    // 加密盘动作。needPw 为真时弹密码框走 --key-stdin
    void runVaultAction(const QString& title,const QStringList& head,
                        const QStringList& tail,bool needPw,bool requireVault=true,
                        const QString& presetDir=QString(),
                        const QString& achEvent=QString());
    // 通用 CLI 子进程执行（vault/云等免选目录动作共用）
    void launchCli(const QString& title,const QStringList& args,
                   const QByteArray& stdinData=QByteArray(),
                   const QString& achEvent=QString());
    QString pickVaultDir(const QString& title,bool requireVault);
    // 上次挂载点 / 库目录，记在配置里下次直接填
    QString lastMountPoint() const;
    QString lastVaultDir() const;
    void rememberVault(const QString& dir,const QString& point);
    QString lastCloudUri() const;
    void rememberCloudUri(const QString& uri);
    // 定位 FE-Mounter
    bool locateMounter();
    // detached 启动 FE-Mounter：pass 非空时落临时密码文件走 --pass-file，启动后延时删除
    void launchMounterDetached(const QStringList& args,const QByteArray& pass);
    bool promptMountPoint(QString& point,bool& rw);

    ShellOptions collectOptions() const;
    WrapAlg currentWrapAlg() const;
    void appendOutput(const QString& text,bool isError);
    void setStatus(const QString& msg);
    void addInputPaths(const QStringList& paths);
    QString resolveRecipients(const QString& raw) const;

    // 任务记录
    void beginTaskRecord(const ShellOptions& o, const QString& rawRecipient = QString());
    void finishTaskRecord(const CommandResult& r);
    void applyTaskRecord(const TaskRecord& rec);
    void cleanupTempFiles();
    void recomputePending();
    void resetPendingCache();
    void updateProgressLabel();
    void renderFrameLine(const OutputLine& line);
    static QString actionKey(CryptoAction a);
    static QString modeKey(CryptoMode m);

    // 菜单栏
    QMenuBar* m_menuBar=nullptr;

    // 「视图」菜单里
    QActionGroup* m_themeGroup=nullptr;
    QAction* m_actThemeLight=nullptr;
    QAction* m_actThemeDark=nullptr;
    QAction* m_actThemeSystem=nullptr;

    QWidget* m_leftPanel=nullptr;
    QWidget* m_centerPanel=nullptr;
    QWidget* m_bottomPanel=nullptr;
    QSplitter* m_outerSplitter=nullptr;

    QLabel* m_bgLabel=nullptr;
    QPixmap  m_bgSource;
    QString  m_bgPath;

    QListWidget* m_fileList=nullptr;
    QPushButton* m_btnAddFiles=nullptr;
    QPushButton* m_btnAddDir=nullptr;
    QPushButton* m_btnClearFiles=nullptr;

    QButtonGroup* m_actionGroup=nullptr;
    QRadioButton* m_rbEncrypt=nullptr;
    QRadioButton* m_rbDecrypt=nullptr;
    QRadioButton* m_rbBatchEncrypt=nullptr;
    QRadioButton* m_rbBatchDecrypt=nullptr;
    QRadioButton* m_rbKeyGen=nullptr;
    QRadioButton* m_rbDerive=nullptr;
    QRadioButton* m_rbPubKey=nullptr;
    QRadioButton* m_rbWrapKey=nullptr;
    QRadioButton* m_rbUnwrapKey=nullptr;
    QWidget* m_modeRow=nullptr;   // 模式 + 文件算法同
    QComboBox* m_modeCombo=nullptr;
    QLabel* m_modeTitle=nullptr;
    QComboBox* m_fileCipherCombo=nullptr;
    QLabel* m_fileCipherLabel=nullptr;
    QComboBox* m_sourceCombo=nullptr;
    QCheckBox* m_chkForce=nullptr;
    QCheckBox* m_chkPack=nullptr;
    QCheckBox* m_chkSha256=nullptr;
    QCheckBox* m_chkSplit=nullptr;
    QWidget* m_splitRow=nullptr;
    QDoubleSpinBox* m_splitSize=nullptr;
    QComboBox* m_splitUnit=nullptr;
    QCheckBox* m_chkCompress=nullptr;
    QWidget* m_compressRow=nullptr;
    QCheckBox* m_chkX448=nullptr;
    QSpinBox* m_compressLevel=nullptr;
    QString   m_compressTipTemplate;
    QLabel*   m_compressLabel=nullptr;
    QLabel*   m_compressTitle=nullptr;
    QCheckBox* m_chkPqc=nullptr;
    QCheckBox* m_chkWatermark=nullptr;
    // 「入加密盘」勾选与库目录
    QCheckBox* m_chkIntoVault=nullptr;
    QLineEdit* m_vaultDirEdit=nullptr;
    // 批量过滤
    QCheckBox* m_chkSkipHidden=nullptr;
    QLineEdit* m_excludeEdit=nullptr;
    QWidget* m_excludeRow=nullptr;
    QPushButton* m_btnVaultBrowse=nullptr;
    QWidget*   m_wmKeyRow=nullptr;
    QLineEdit* m_wmKeyEdit=nullptr;
    QPushButton* m_btnWmKeyBrowse=nullptr;
    bool      m_zstdAvailable=false;
    bool      m_aegisAvailable=true;
    bool      m_aesGcmAvailable=true;
    bool      m_sm4Available=true;
    // 默认关着，等探测结果回来再开
    bool      m_pqcAvailable=false;
    // 压缩打包同理，探测完才有
    bool      m_packAvailable=false;
    // 加密盘支持与否由探测结果决定
    bool      m_vaultAvailable=false;
    // 可写挂载能力：vault_rw=1 才允许「可写挂载」
    bool      m_vaultRwAvailable=false;
    QString   m_mounterPath;
    // 密钥包装层要 OpenSSL：--features 里 keywrap 字段缺失即视为不支持
    bool      m_keywrapAvailable=false;
    QLabel* m_outDirLabel=nullptr;
    QLineEdit* m_outDirEdit=nullptr;
    QPushButton* m_btnOutDirBrowse=nullptr;
    QLineEdit* m_keyfileEdit=nullptr;
    QPushButton* m_btnKeyfileBrowse=nullptr;

    QGroupBox* m_asymWidget=nullptr;
    // 非对称组
    QString m_asymTitle;
    QGroupBox* m_keygenWidget=nullptr;
    QLabel* m_keygenIntro=nullptr;

    QGroupBox* m_wrapWidget=nullptr;
    QWidget* m_wrapFileRow=nullptr;
    QLabel* m_wrapFileLabel=nullptr;
    QList<QBoxLayout*> m_optionRows;
    QLineEdit* m_wrapFileEdit=nullptr;
    QPushButton* m_btnWrapFileBrowse=nullptr;
    QWidget* m_wrapOutRow=nullptr;
    QLabel* m_wrapOutTitle=nullptr;
    QLineEdit* m_wrapOutEdit=nullptr;
    QPushButton* m_btnWrapOutBrowse=nullptr;
    QWidget* m_wrapAlgRow=nullptr;
    QComboBox* m_wrapAlgCombo=nullptr;
    QLabel* m_wrapAlgTitle=nullptr;
    QLabel* m_wrapIntro=nullptr;
    QWidget* m_recipientRow=nullptr;
    QWidget* m_identityRow=nullptr;
    QLineEdit* m_recipientEdit=nullptr;
    QPushButton* m_btnRecipientBrowse=nullptr;
    QLineEdit* m_identityEdit=nullptr;
    QPushButton* m_btnIdentityBrowse=nullptr;

    QPushButton* m_btnRun=nullptr;
    QPushButton* m_btnCancel=nullptr;
    QPushButton* m_btnRewrap=nullptr;
    QMenu* m_vaultMenu=nullptr;         // 加密盘库管理菜
    QString m_rewrapTempKey;
    QLabel* m_statusLabel=nullptr;

    bool m_lastProgressLine = false;
    int m_runFileStarts = 0;
    mutable QString m_recipientTempFile;

    QTextBlock m_frameBlock;
    int m_frameLen=0;

    TaskRecord m_currentTask;
    QString m_achEvent; // 先存着 别他妈提前触发
    QString m_statsFile;
    QString m_confirmFile;
    QElapsedTimer m_runTimer;
    int m_runFileTotal=0;
    QPushButton* m_btnTaskHistory=nullptr;
    QPushButton* m_btnPreview=nullptr;
    class PreviewDialog* m_previewDlg=nullptr;
    class MusicPlayerDialog* m_musicDlg=nullptr;
    qint64 m_pendingBytes=0;
    int m_pendingFiles=0;

    QTimer* m_pendingTimer=nullptr;
    QFutureWatcher<ScanResult>* m_scanWatcher=nullptr;
    std::shared_ptr<std::atomic<bool>> m_scanCancel;
    QHash<QString,DirStat> m_dirCache;
    bool m_scanRestartPending=false;

    int m_doneFiles=0;
    int m_skipFiles=0;
    int m_failFiles=0;
    int m_totalFiles=0;
    QString m_currentFile;
    QLabel* m_progressLabel=nullptr;

    QTimer* m_frameTimer=nullptr;
    bool m_framePending=false;
    OutputLine m_pendingFrame;

    QPlainTextEdit* m_outputView=nullptr;

    // 国庆祝福语
    QLabel* m_birthdayLabel=nullptr;
    void applyBirthdayStyle();

    ICommandExecutor* m_executor=nullptr;
    QSystemTrayIcon* m_trayIcon=nullptr;
    QString m_fileEncryptorPath;

    QProcess* m_probeProcess=nullptr;
    QTimer*   m_probeTimer=nullptr;
};
