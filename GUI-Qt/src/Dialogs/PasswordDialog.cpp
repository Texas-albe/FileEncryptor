#include "PasswordDialog.h"
#include "PasswordStrength.h"
#include "MsgBox.h"

#include <QVBoxLayout>
#include <QHBoxLayout>
#include <QLabel>
#include <QLineEdit>
#include <QPushButton>
#include <QAction>
#include <QFont>
#include <QPainter>
#include <QPixmap>
#include <QPainterPath>
#include <QPalette>
#include <QColor>

#include "secure_zero.h"

// 用 QLineEdit 尾部动作实现眼睛

static QIcon makeEyeIcon(bool visible, const QColor& color) {
    const int S = 22;
    QPixmap pm(S, S);
    pm.fill(Qt::transparent);
    QPainter p(&pm);
    p.setRenderHint(QPainter::Antialiasing, true);
    p.setPen(QPen(color, 1.6));
    p.setBrush(Qt::NoBrush);

    QPainterPath eye;
    eye.moveTo(4, S / 2.0);
    eye.quadTo(S / 2.0, S / 2.0 - 8, S - 4, S / 2.0);
    eye.quadTo(S / 2.0, S / 2.0 + 8, 4, S / 2.0);
    p.drawPath(eye);

    p.setBrush(color);
    p.drawEllipse(QPointF(S / 2.0, S / 2.0), 2.6, 2.6);

    if (!visible) {
        p.drawLine(QLineF(5, 5, S - 5, S - 5));
    }
    return QIcon(pm);
}

PasswordDialog::PasswordDialog(QWidget* parent) : QDialog(parent) {
    setWindowTitle(tr("输入密码"));
    setMinimumWidth(380);

    auto* lay = new QVBoxLayout(this);
    lay->setContentsMargins(14, 12, 14, 12);
    lay->setSpacing(8);

    auto* purpose = new QLabel(tr("请输入密码："));
    m_purposeLabel = purpose;
    lay->addWidget(purpose);

    m_pw = new QLineEdit;
    m_pw->setEchoMode(QLineEdit::Password);
    m_pw->setPlaceholderText(tr("密码（经 stdin 注入子进程，不留盘）"));
    setupEye(m_pw);
    lay->addWidget(m_pw);

    m_policy = new QLabel;
    m_policy->setStyleSheet(QStringLiteral("color:#D32F2F;"));
    m_policy->setWordWrap(true);
    m_policy->setVisible(false);
    lay->addWidget(m_policy);

    // 强度提示（实时）
    auto* strengthRow = new QHBoxLayout;
    auto* lblStrength = new QLabel(tr("强度："));
    m_strength = new QLabel(tr("未输入"));
    m_strength->setAlignment(Qt::AlignCenter);
    QFont f = m_strength->font();
    f.setBold(true);
    f.setPointSize(f.pointSize() + 2);
    m_strength->setFont(f);
    strengthRow->addWidget(lblStrength);
    strengthRow->addWidget(m_strength);
    strengthRow->addStretch();
    lay->addLayout(strengthRow);

    // 二次确认（默认隐藏）
    m_confirm = new QLineEdit;
    m_confirm->setEchoMode(QLineEdit::Password);
    m_confirm->setPlaceholderText(tr("再次输入以确认"));
    setupEye(m_confirm);
    m_confirm->setVisible(false);
    lay->addWidget(m_confirm);

    auto* btnRow = new QHBoxLayout;
    m_ok = new QPushButton(tr("确定"));
    auto* cancel = new QPushButton(tr("取消"));
    m_ok->setProperty("uiRole", "primary");
    cancel->setProperty("uiRole", "secondary");
    btnRow->addStretch();
    btnRow->addWidget(m_ok);
    btnRow->addWidget(cancel);
    lay->addLayout(btnRow);

    connect(m_ok, &QPushButton::clicked, this, &PasswordDialog::onAccept);
    connect(cancel, &QPushButton::clicked, this, &PasswordDialog::reject);
    connect(m_pw, &QLineEdit::textChanged, this, &PasswordDialog::onTextChanged);

    onTextChanged();
}

void PasswordDialog::setupEye(QLineEdit* le) {
    const QColor c = le->palette().color(QPalette::WindowText);
    QAction* act = le->addAction(makeEyeIcon(false, c), QLineEdit::TrailingPosition);
    act->setToolTip(tr("点击显示/隐藏密码"));
    connect(act, &QAction::triggered, le, [le, act](bool) {
        const bool showing = (le->echoMode() == QLineEdit::Normal);
        le->setEchoMode(showing ? QLineEdit::Password : QLineEdit::Normal);
        act->setIcon(makeEyeIcon(!showing, le->palette().color(QPalette::WindowText)));
    });
}

PasswordDialog::~PasswordDialog() {
    // volatile 写零防优化
    secure_zero(m_secret.data(), m_secret.size());
    m_secret.clear();
}

void PasswordDialog::setPurpose(const QString& purpose) {
    m_purposeLabel->setText(purpose);
}

void PasswordDialog::setRequireConfirm(bool on) {
    m_requireConfirm = on;
    m_confirm->setVisible(on);
}

void PasswordDialog::setPolicyCheck(bool on) {
    m_policyCheck = on;
}

void PasswordDialog::updatePolicyHint() {
    const QString pw = m_pw->text();
    if (pw.isEmpty() || !m_policyCheck) {
        m_policy->setVisible(false);
        m_ok->setEnabled(true);
        return;
    }
    QString reason;
    if (!PasswordStrength::meetsPolicy(pw, reason)) {
        m_policy->setText(reason);
        m_policy->setVisible(true);
        m_ok->setEnabled(false);
        return;
    }
    m_policy->setVisible(false);
    m_ok->setEnabled(true);
}

void PasswordDialog::onTextChanged() {
    const StrengthResult r = PasswordStrength::evaluate(m_pw->text());
    m_strength->setText(r.label);
    m_strength->setStyleSheet(QStringLiteral("color:%1;").arg(r.colorHex));
    m_strength->setToolTip(r.detail);
    updatePolicyHint();
}

bool PasswordDialog::validate(QString& reason) {
    const QString pw = m_pw->text();
    if (pw.isEmpty()) {
        reason = tr("密码不能为空。");
        return false;
    }
    if (m_policyCheck && !PasswordStrength::meetsPolicy(pw, reason)) {
        return false;
    }
    if (m_requireConfirm && m_confirm->text() != pw) {
        reason = tr("两次输入的密码不一致。");
        return false;
    }
    return true;
}

void PasswordDialog::onAccept() {
    QString reason;
    if (!validate(reason)) {
        m_policy->setText(reason);
        m_policy->setVisible(true);
        return;
    }
    // 取出密码并清零缓冲
    QByteArray b = m_pw->text().toUtf8();
    m_secret.assign(b.begin(), b.end());
    secure_zero(b.data(), size_t(b.size()));
    m_pw->clear();
    m_confirm->clear();
    accept();
}

std::vector<unsigned char> PasswordDialog::takePassword() {
    std::vector<unsigned char> out;
    out.swap(m_secret);
    return out;
}
