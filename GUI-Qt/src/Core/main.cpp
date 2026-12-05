// Qt GUI 外壳入口

#include "MainWindow.h"
#include "ThemeManager.h"
#include "FontBootstrap.h"
#include "RuntimeLog.h"
#include "FileEncryptorLocator.h"
#include "I18n.h"
#include <QApplication>
#include <QStringList>
#include <QStyleFactory>
#include <QIcon>
#include "CliNotFoundDialog.h"
#include "TutorialDialog.h"
#include "OsHarden.h"
#include <QTimer>
#include <QMessageBox>
#include <QSettings>
#include <QLocalServer>
#include <QLocalSocket>

#include <QtPlugin>
#ifdef QT_STATIC
#ifdef Q_OS_WIN
Q_IMPORT_PLUGIN(QWindowsIntegrationPlugin)
#endif
#ifdef Q_OS_LINUX
Q_IMPORT_PLUGIN(QXcbIntegrationPlugin)
#endif
#ifdef Q_OS_MACOS
Q_IMPORT_PLUGIN(QCocoaIntegrationPlugin)
#endif
Q_IMPORT_PLUGIN(QJpegPlugin)
Q_IMPORT_PLUGIN(QGifPlugin)
Q_IMPORT_PLUGIN(QICOPlugin)
#endif

int main(int argc, char* argv[]) {
    RuntimeLog::write(QStringLiteral("boot ctor"));
    // 进程加固（顺序要紧：加载策略须早于任何非系统 DLL 加载）
    OsHarden::hardenImageLoadPolicy();   // 禁远程/低 IL 镜像
    OsHarden::hardenProcessDacl();       // 收紧进程对象 DACL
    OsHarden::disableCrashDump();        // 排除出 WER

    QApplication app(argc, argv);
    app.setApplicationName(QStringLiteral("FileEncryptorGUI"));
    RuntimeLog::write(QStringLiteral("boot app"));
    app.setApplicationVersion(FileEncryptorLocator::guiVersion());
    app.setOrganizationName("FileEncryptor");

    // 跨平台观感一致
    QApplication::setStyle(QStyleFactory::create("Fusion"));

    const QString siKey=QStringLiteral("FileEncryptorGUI_Instance");
    QLocalSocket siSock;
    siSock.connectToServer(siKey);
    if(siSock.waitForConnected(300)) {
        RuntimeLog::write(QStringLiteral("boot second instance"));
        siSock.write("activate\n");
        siSock.flush();
        siSock.waitForBytesWritten(300);
        siSock.disconnectFromServer();
        return 0;
    }
    // 清 unix socket 残留
    QLocalServer::removeServer(siKey);
    QLocalServer siServer;
    if(!siServer.listen(siKey)) {
        // listen 失败不拦启动 listen 失败不拦启动
        qWarning("single-instance listen failed: %s", siServer.errorString().toUtf8().constData());
    }

    // 字体引导
    FontBootstrap::initialize();
    RuntimeLog::write(QStringLiteral("boot fonts"));

    // 应用图标
    app.setWindowIcon(QIcon(QStringLiteral(":/icons/app.ico")));

    // 应用主题偏好
    ThemeManager::initialize(&app);

    I18n::instance().init();
    RuntimeLog::write(QStringLiteral("boot lang"));

    MainWindow w;
    w.show();
    RuntimeLog::write(QStringLiteral("boot window up"));
    QObject::connect(&siServer,&QLocalServer::newConnection,[&]() {
        while(siServer.hasPendingConnections()) {
            if(auto* c=siServer.nextPendingConnection()) {
                c->readAll();
                c->deleteLater();
            }
            w.setWindowState((w.windowState()&~Qt::WindowMinimized)|Qt::WindowActive);
            w.raise();
            w.activateWindow();
        }
    });
    // 文件关联
    const QStringList cli=QApplication::arguments();
    if(cli.size()>1) w.addFilesFromArgs(cli.mid(1));

    QSettings guide(QStringLiteral("FileEncryptor"), QStringLiteral("FileEncryptorGUI"));
    if(cli.size()<=1 && !guide.value(QStringLiteral("tutorial/done_v1"),false).toBool()) {
        guide.setValue(QStringLiteral("tutorial/done_v1"),true);
        TutorialDialog dlg(&w);
        dlg.exec();
    }

    // 调试检测：只告警不拦截，附加调试属正常开发行为
    if (OsHarden::isDebuggerAttached()) {
        QTimer::singleShot(800, []() {
            QMessageBox::warning(
                nullptr,
                QApplication::translate("OsHarden", "检测到调试器"),
                QApplication::translate("OsHarden",
                    "检测到有调试器附加到本程序。若非你本人操作，请立即退出并检查系统安全；程序功能不受影响。"));
        });
    }

    return app.exec();
}
