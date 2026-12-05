namespace FileEncryptorGUI.Models;

public enum CryptoAction
{
    Encrypt,
    Decrypt,
    BatchEncrypt,
    BatchDecrypt,
    KeyGen,
    Derive,
    PubKey,
    WrapKey,
    UnwrapKey
}

// 密钥包装算法（与载荷加密正交：包装的是密钥，不是文件内容）
public enum WrapAlg
{
    Kwp = 0,
    AesKw = 1,
    Pubkey = 2
}

public enum CryptoMode
{
    XChaCha20,
    Aegis256,
    AesGcm,
    Sm4,
    Asymmetric
}

public enum SourceDisposition
{
    Keep = 0,
    Delete = 1,
    Wipe = 2,
    Recycle = 3
}

// 分卷单位
public enum SplitUnit
{
    MB = 0,
    GB = 1,
    TB = 2
}

public class ShellOptions
{
    public CryptoAction Action { get; set; } = CryptoAction.Encrypt;
    public CryptoMode Mode { get; set; } = CryptoMode.XChaCha20;
    public CryptoMode FileMode { get; set; } = CryptoMode.XChaCha20;
    public List<string> InputPaths { get; set; } = new();
    public string OutputDir { get; set; } = "";
    // 加密盘
    public string IntoVault { get; set; } = "";
    // 批量过滤
    public List<string> ExcludePatterns { get; set; } = new();
    public bool SkipHidden { get; set; } = false;
    public SourceDisposition SourceDisposition { get; set; } = SourceDisposition.Keep;
    // 加密压缩包
    public bool Pack { get; set; } = false;
    // 分卷
    public bool Split { get; set; } = false;
    public double SplitSize { get; set; } = 100;
    public SplitUnit SplitUnit { get; set; } = SplitUnit.MB;
    public bool SourceDeleteOk { get; set; } = false;
    public bool ForceOverwrite { get; set; } = true;
    public string KeyfilePath { get; set; } = "";
    public string RecipientPath { get; set; } = "";
    public int RecipientCount { get; set; } = 0;
    public string IdentityPath { get; set; } = "";
    public bool RestoreName { get; set; } = false;
    public bool WriteSha256 { get; set; } = false;
    public bool Compress { get; set; } = false;
    public int CompressionLevel { get; set; } = 0;
    public bool UseX448 { get; set; } = false;
    public bool ConsoleMode { get; set; } = false;
    // 后量子
    public bool Pqc { get; set; } = true;
    public bool Watermark { get; set; } = false;
    public string WatermarkKeyPath { get; set; } = "";
    public string? WatermarkTempKeyPath { get; set; } = null;
    // 密钥包装
    // 待包装
    public string WrapInput { get; set; } = "";
    // 产物路径
    public string WrapOutput { get; set; } = "";
    public WrapAlg WrapAlg { get; set; } = WrapAlg.Kwp;
}
