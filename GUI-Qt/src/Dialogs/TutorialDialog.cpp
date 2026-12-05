#include "TutorialDialog.h"
#include "I18n.h"

#include <QHBoxLayout>
#include <QLabel>
#include <QPushButton>
#include <QVBoxLayout>

namespace {
constexpr int kPageCount = 5;

// 三语文案 干脆自己带 不用 lupdate
struct PageText { const char* zh; const char* en; const char* ru; };

const char* pick(const PageText& t) {
    const QString lang = I18n::instance().currentLanguage();
    if (lang == QLatin1String("en")) return t.en;
    if (lang == QLatin1String("ru")) return t.ru;
    return t.zh;
}

const PageText kTitles[] = {
    { "欢迎", "Welcome", "Добро пожаловать" },
    { "第一步：加文件", "Step 1: add files", "Шаг 1: добавьте файлы" },
    { "口令与密钥", "Passwords and keys", "Пароли и ключи" },
    { "加密库", "Encrypted vault", "Зашифрованное хранилище" },
    { "安全习惯", "Safe habits", "Безопасные привычки" },
};

const PageText kBodies[] = {
    { "加解密都在本机完成，密钥不会离开设备。\n口令一旦遗失无法找回，请提前保存。\n本教程可从「工具 → 新手教程」再次打开。",
      "All encryption runs on this device; keys never leave it.\nA lost password cannot be recovered, so keep it somewhere safe.\nReopen this guide any time from Tools > Quick start.",
      "Всё шифрование выполняется на устройстве, ключи никуда не передаются.\nУтраченный пароль восстановить нельзя, сохраните его заранее.\nЭто руководство можно открыть в любой момент: Сервис > Руководство." },
    { "将要处理的文件或目录加入列表。\n选择「加密」或「解密」，再点击「运行」。\n批量处理与预览在同一行。",
      "Add the files or folders you want to process.\nChoose Encrypt or Decrypt, then click Run.\nBatch processing and preview are on the same row.",
      "Добавьте нужные файлы или папки в список.\nВыберите «Шифрование» или «Расшифрование», затем нажмите «Запустить».\nПакетная обработка и предпросмотр находятся в той же строке." },
    { "密钥可以由口令派生，也可以使用现成的密钥文件。\n勾选 PQC 即启用后量子混合封装。\n恢复因子请离线保存，遗失后文件将无法解密。",
      "Keys can be derived from your password, or loaded from a key file.\nEnable PQC for post-quantum hybrid wrapping.\nStore the recovery factor offline; without it the files cannot be decrypted.",
      "Ключ можно получить из пароля или взять из готового файла ключа.\nВключите PQC — это постквантовая гибридная обёртка.\nФактор восстановления храните офлайн: без него файлы не расшифровать." },
    { "加密库可以挂载为虚拟磁盘。\n在「工具 → 加密盘」中初始化、挂载并解锁。\n删除的文件会先进回收站，不会直接抹掉。",
      "A vault can be mounted as a virtual drive.\nInitialize, mount and unlock it from Tools > Vault.\nDeleted files go to the recycle bin instead of being erased outright.",
      "Хранилище можно подключить как виртуальный диск.\nИнициализируйте, подключите и разблокируйте его в разделе Сервис > Хранилище.\nУдалённые файлы попадают в корзину, а не стираются сразу." },
    { "离开前锁定加密库，空闲时也会自动锁定。\n「校验审计...」可以查看日志是否被改动。\n成就记录可在设置中随时查看。",
      "Lock the vault before you leave; idle vaults lock themselves.\nVerify audit log... shows whether the log has been altered.\nAchievements can be reviewed any time in Settings.",
      "Перед уходом заблокируйте хранилище, при простое оно блокируется само.\n«Проверить журнал аудита...» показывает, меняли ли журнал.\nДостижения можно посмотреть в настройках." },
};

const PageText kTitle = { "新手教程", "Quick start", "Краткое руководство" };
const PageText kPrev = { "上一步", "Back", "Назад" };
const PageText kNext = { "下一步", "Next", "Далее" };
const PageText kSkip = { "跳过", "Skip", "Пропустить" };
const PageText kStart = { "开始使用", "Get started", "Начать" };
const PageText kCounter = { "第 %1 / %2 页", "Page %1 of %2", "Страница %1 из %2" };
}

QString TutorialDialog::menuTitle()
{
    return QString::fromUtf8(pick(kTitle)) + QStringLiteral("...");
}

TutorialDialog::TutorialDialog(QWidget* parent) : QDialog(parent)
{
    setWindowTitle(QString::fromUtf8(pick(kTitle)));
    setModal(true);
    resize(480, 320);

    m_heading = new QLabel(this);
    m_heading->setStyleSheet(QStringLiteral("font-size:18px;font-weight:600;"));
    m_heading->setWordWrap(true);

    m_body = new QLabel(this);
    m_body->setWordWrap(true);
    m_body->setStyleSheet(QStringLiteral("font-size:13px;line-height:150%;"));

    m_counter = new QLabel(this);
    m_counter->setStyleSheet(QStringLiteral("color:#888;"));

    m_prev = new QPushButton(QString::fromUtf8(pick(kPrev)), this);
    m_next = new QPushButton(QString::fromUtf8(pick(kNext)), this);
    m_skip = new QPushButton(QString::fromUtf8(pick(kSkip)), this);
    connect(m_prev, &QPushButton::clicked, this, &TutorialDialog::prevPage);
    connect(m_next, &QPushButton::clicked, this, &TutorialDialog::nextPage);
    connect(m_skip, &QPushButton::clicked, this, &QDialog::reject);

    auto* row = new QHBoxLayout;
    row->addWidget(m_skip);
    row->addStretch();
    row->addWidget(m_prev);
    row->addWidget(m_next);

    auto* lay = new QVBoxLayout(this);
    lay->addWidget(m_heading);
    lay->addWidget(m_body, 1);
    lay->addWidget(m_counter);
    lay->addLayout(row);

    render();
}

void TutorialDialog::render()
{
    m_heading->setText(QString::fromUtf8(pick(kTitles[m_page])));
    m_body->setText(QString::fromUtf8(pick(kBodies[m_page])));
    m_counter->setText(QString::fromUtf8(pick(kCounter))
        .arg(m_page + 1).arg(kPageCount));
    m_prev->setEnabled(m_page > 0);
    m_skip->setVisible(m_page < kPageCount - 1);
    m_next->setText(QString::fromUtf8(pick(
        m_page == kPageCount - 1 ? kStart : kNext)));
}

void TutorialDialog::nextPage()
{
    if (m_page >= kPageCount - 1) { accept(); return; }
    m_page++;
    render();
}

void TutorialDialog::prevPage()
{
    if (m_page == 0) return;
    m_page--;
    render();
}
