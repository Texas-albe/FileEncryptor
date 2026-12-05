// GUI 参数到 argv 的映射
#pragma once
#include <QString>
#include <QStringList>
#include <QProcess>

// 加密动作枚举
enum class CryptoAction {
    Encrypt,
    Decrypt,
    BatchEncrypt,
    BatchDecrypt,
    KeyGen,
    Derive,
    PubKey,
    WrapKey,
    UnwrapKey
};

// 密钥包装算法（与载荷加密正交：包装的是密钥，不是文件内容）
enum class WrapAlg {
    Kwp,        // RFC 5649 AES-256-KWP，长度不受
    AesKw,      // RFC 3394 原始 AES-KW，供旧工具互操作
    Pubkey      // 收件人公钥封装
};

// 加密模式枚举
enum class CryptoMode {
    XChaCha20,
    Aegis256,
    AesGcm,
    Sm4,
    Asymmetric
};

// GUI 收集的完整参数集
struct ShellOptions {
    CryptoAction action = CryptoAction::Encrypt;
    CryptoMode mode = CryptoMode::XChaCha20;
    CryptoMode fileMode = CryptoMode::XChaCha20;

    // 单模式取首个，批模式全部
    QStringList inputPaths;

    QString outputDir;
    int sourceDisposition = 0;
    bool forceOverwrite = true;
    QString keyfilePath;
    QString recipientPath;
    int recipientCount = 0;
    QString identityPath;

    bool restoreName = false;

    // 加密压缩包：把目录树 / 多个文件打成单个 .ptd（CLI --pack）
    bool pack = false;

    // 分卷：切成 <base>.001.ptd/002/…（--split <size>），默认不勾选
    bool split = false;
    double splitSize = 100;
    // 0=MB 1=GB 2=TB
    int splitUnit = 0;

    bool sourceDeleteOk = false;

    bool writeSha256 = false;

    bool useX448 = false;

    bool compress = false;
    int compressionLevel = 0;

    // 后量子
    bool pqc = true;

    // 尾部水印
    bool watermark = false;
    // 水印签名私钥 PEM；为空时仍写未签名记录，CLI 不阻断加密
    QString watermarkKeyPath;

    // 加密盘
    QString intoVault;

    // 批量过滤
    QStringList excludePatterns;
    bool skipHidden = false;

    // 密钥包装算法
    // 待包装
    QString wrapInput;
    // 产物路径
    QString wrapOutput;
    WrapAlg wrapAlg = WrapAlg::Kwp;
};

class CliArgBuilder {
public:
    // 构建 argv
    static QStringList buildArguments(const ShellOptions& options);

    static QStringList buildArgumentsForPreview(const ShellOptions& options);

    static void setTempFileAcl(const QString& path);

    static QProcessEnvironment buildEnvironment(const ShellOptions& options);

    static QString buildPreview(const QString& programPath, const ShellOptions& options);

    static bool isPrivateKeyMaterial(const QString& key);

    // 任务结束后删掉为 CLI 落的那份临时私钥
    static void cleanupWatermarkTemp();
};
