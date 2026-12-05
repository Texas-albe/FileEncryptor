// 加密库文本编辑：格式高亮、行号、软换行续行标箭头、保存回密文
using System.Text;
using FileEncryptorMobile.Controls;
using FileEncryptorMobile.Services;

namespace FileEncryptorMobile;

public partial class TextEditorPage : ContentPage
{
    // 一页放多少条逻辑行。行多了渲染吃力，少了翻页频繁。
    private const int LinesPerPage = 400;

    private readonly VaultService _vault;
    private readonly string _rel;
    private readonly string _name;
    private ulong _size;

    private readonly TextInputSheet _input = new();

    private TextLang _lang = TextLang.Plain;
    private string _text = "";
    private List<DisplayLine> _logical = new();
    private List<Token> _tokens = new();
    private int _page;              // 当前页（逻辑行起点下标）
    private int _pageCount;
    private bool _dirty;
    private bool _loading;
    private int _renderVer;
    private FileEnc _enc = FileEnc.Utf8;   // 原文件编码，保存时按它写回
    private bool _bom;                     // 原文件有没有 BOM

    private enum FileEnc { Utf8, Utf16Le, Utf16Be }

    public TextEditorPage(VaultService vault, string relPath, string name, ulong size)
    {
        InitializeComponent();
        _vault = vault;
        _rel = relPath;
        _name = name;
        _size = size;
        LblName.Text = name;
        RootGrid.Children.Add(_input);
        VaultService.SessionLocked += OnSessionLocked;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        VaultService.SessionLocked -= OnSessionLocked;
        VaultService.SessionLocked += OnSessionLocked;
        if (_logical.Count == 0) _ = LoadAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        VaultService.SessionLocked -= OnSessionLocked;
        _renderVer++;
    }

    // 载入整个文件。分页只是为了渲染省事，编辑期间整份留在内存里。
    private async Task LoadAsync()
    {
        _loading = true;
        int ver = ++_renderVer;
        BtnSave.IsEnabled = false;
        LblStatus.Text = L10n.T("读取中…");
        try
        {
            byte[] data = await Task.Run(() => _vault.ReadRange(_rel, 0, (int)Math.Min(_size, int.MaxValue)));
            if (ver != _renderVer) return;

            // 二进制就别进编辑器了，交给十六进制预览
            if (LooksBinary(data))
            {
                LblStatus.Text = L10n.T("这是二进制文件，请用十六进制预览。");
                BtnSave.IsEnabled = false;
                return;
            }

            string text;
            if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE)
            {
                _enc = FileEnc.Utf16Le;
                _bom = true;
                text = new UnicodeEncoding(false, false).GetString(data, 2, data.Length - 2);
            }
            else if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF)
            {
                _enc = FileEnc.Utf16Be;
                _bom = true;
                text = new UnicodeEncoding(true, false).GetString(data, 2, data.Length - 2);
            }
            else
            {
                _enc = FileEnc.Utf8;
                _bom = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF;
                int off = _bom ? 3 : 0;
                text = new UTF8Encoding(false, false).GetString(data, off, data.Length - off);
            }


            _lang = Langs.FromName(_name);
            SetText(text);
            _page = 0;
            _pageCount = Math.Max(1, (_logical.Count + LinesPerPage - 1) / LinesPerPage);
            _dirty = false;

            LblMeta.Text = L10n.F("{0} · {1} · {2} 行",
                VaultItem.FormatSize(_size), Langs.DisplayName(_lang), _logical.Count);
            Render();
        }
        catch (Exception ex)
        {
            if (ver != _renderVer) return;
            LblStatus.Text = L10n.T("读取失败：") + ex.Message;
        }
        finally
        {
            _loading = false;
            if (ver == _renderVer) BtnSave.IsEnabled = _text.Length > 0;
        }
    }

    // 当前页的逻辑行
    private List<DisplayLine> PageLines()
    {
        int start = _page * LinesPerPage;
        int end = Math.Min(_logical.Count, start + LinesPerPage);
        var list = new List<DisplayLine>();
        for (int i = start; i < end; i++) list.Add(_logical[i]);
        return list;
    }

    // 一屏能放多少字符。用来算软换行。
    private int CharsPerLine()
    {
        double w = ScrollView.Width;
        if (w <= 0) w = 360;
        // 行号列 40 + 间距 8 + 页面内边距 16，剩下的是文本区
        double avail = w - 40 - 8 - 16;
        double fontSize = 12;
        // 等宽字符宽度约 0.6 倍字号
        int cols = (int)(avail / (fontSize * 0.6));
        return Math.Clamp(cols, 20, 500);
    }

    private void Render()
    {
        int ver = ++_renderVer;
        GutterBox.Clear();
        TextBox.Clear();

        var page = PageLines();
        var display = EditBuffer.Wrap(page, CharsPerLine());

        foreach (DisplayLine d in display)
        {
            GutterBox.Add(GutterLabel(d));
            TextBox.Add(TextLabel(d));
        }
        if (display.Count == 0)
        {
            GutterBox.Add(new Label { Text = " " });
            TextBox.Add(new Label { Text = L10n.T("（空文件）") });
        }

        LblPage.Text = L10n.F("第 {0} / {1} 页", _page + 1, _pageCount);
        BtnPrev.IsEnabled = _page > 0;
        BtnNext.IsEnabled = _page + 1 < _pageCount;
        LblStatus.Text = _dirty ? L10n.T("有未保存的修改") : "";
    }

    // 行号列：逻辑行首显示行号，续行显示 ↳
    private View GutterLabel(DisplayLine d)
    {
        var lbl = new Label
        {
            FontFamily = "monospace",
            FontSize = 12,
            HorizontalTextAlignment = TextAlignment.End,
            VerticalTextAlignment = TextAlignment.Start,
            Text = d.Continuation ? "↳" : d.Number.ToString()
        };
        if (d.Continuation)
            lbl.TextColor = ResolveColor("TextMutedLight", "TextMutedDark");
        else
            lbl.TextColor = ResolveColor("TextSecondaryLight", "TextSecondaryDark");
        return lbl;
    }

    // 正文行：高亮着色。点击进入编辑。
    private View TextLabel(DisplayLine d)
    {
        var lbl = new Label
        {
            FontFamily = "monospace",
            FontSize = 12,
            LineBreakMode = LineBreakMode.NoWrap,
            FormattedText = HighlightText(d)
        };
        lbl.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await EditLineAsync(d))
        });
        return lbl;
    }

    // 把一条显示行的着色拼出来。token 按整篇文本的绝对下标存，这里平移到这一行。
    private FormattedString HighlightText(DisplayLine d)
    {
        var ft = new FormattedString();
        int end = d.Start + d.Length;
        int pos = d.Start;
        foreach (Token t in _tokens)
        {
            if (t.Start + t.Length <= pos) continue;
            if (t.Start >= end) break;
            int from = Math.Max(t.Start, pos);
            int to = Math.Min(t.Start + t.Length, end);
            if (to <= from) continue;
            // token 之间的空隙用默认色
            if (from > pos)
                ft.Spans.Add(new Span
                {
                    Text = d.Text.Substring(pos - d.Start, from - pos),
                    TextColor = ResolveColor("TextPrimaryLight", "TextPrimaryDark")
                });
            ft.Spans.Add(new Span
            {
                Text = d.Text.Substring(from - d.Start, to - from),
                TextColor = TokenColor(t.Kind)
            });
            pos = to;
        }
        if (pos < end)
            ft.Spans.Add(new Span
            {
                Text = d.Text.Substring(pos - d.Start, end - pos),
                TextColor = ResolveColor("TextPrimaryLight", "TextPrimaryDark")
            });
        return ft;
    }

    private Color TokenColor(TokenKind k) => k switch
    {
        TokenKind.Keyword => Color.FromArgb("#0A66C2"),
        TokenKind.Type => Color.FromArgb("#7A3E9D"),
        TokenKind.String => Color.FromArgb("#0A7D3B"),
        TokenKind.Number => Color.FromArgb("#B35309"),
        TokenKind.Comment => Color.FromArgb("#6A737D"),
        TokenKind.Punct => Color.FromArgb("#57606A"),
        TokenKind.Property => Color.FromArgb("#0550AE"),
        TokenKind.Tag => Color.FromArgb("#116329"),
        TokenKind.Attribute => Color.FromArgb("#953800"),
        TokenKind.Bool => Color.FromArgb("#0550AE"),
        _ => ResolveColor("TextPrimaryLight", "TextPrimaryDark")
    };

    private Color ResolveColor(string lightKey, string darkKey)
    {
        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        string key = dark ? darkKey : lightKey;
        if (Application.Current?.Resources.TryGetValue(key, out var v) == true && v is Color c)
            return c;
        return dark ? Colors.White : Colors.Black;
    }

    // 点一行 → 弹编辑框改这一行的内容
    private async Task EditLineAsync(DisplayLine d)
    {
        if (_loading) return;
        // 续行不让改，续行本身不是完整的一行
        if (d.Continuation)
        {
            await ToastMsg(L10n.T("这是上一行折出来的，改上面那行。"));
            return;
        }
        int idx = _logical.FindIndex(x => x.Number == d.Number);
        if (idx < 0) return;

        string cur = _logical[idx].Text;
        string? res = await _input.ShowAsync(_name, cur, L10n.T("编辑这一行"));
        if (res is null) return;

        // 编辑器里敲了换行就拆成多条逻辑行插回去
        var parts = res.Replace("\r\n", "\n").Split('\n');
        var lines = _logical.Select(x => x.Text).ToList();
        lines.RemoveAt(idx);
        lines.InsertRange(idx, parts);

        SetText(string.Join("\n", lines));
        _dirty = true;
        // 行数变了，页数跟着变；当前行所在的页要还在
        _pageCount = Math.Max(1, (_logical.Count + LinesPerPage - 1) / LinesPerPage);
        int wantPage = idx / LinesPerPage;
        if (wantPage < _pageCount) _page = wantPage;
        if (_page >= _pageCount) _page = _pageCount - 1;
        Render();
    }

    // 按原文件的编码写回。编码变了内容也就变了，不能一律用 UTF-8
    private byte[] EncodeForSave(string text)
    {
        switch (_enc)
        {
            case FileEnc.Utf16Le:
            {
                var body = new UnicodeEncoding(false, false).GetBytes(text);
                if (!_bom) return body;
                var withBom = new byte[body.Length + 2];
                withBom[0] = 0xFF; withBom[1] = 0xFE;
                Array.Copy(body, 0, withBom, 2, body.Length);
                return withBom;
            }
            case FileEnc.Utf16Be:
            {
                var body = new UnicodeEncoding(true, false).GetBytes(text);
                if (!_bom) return body;
                var withBom = new byte[body.Length + 2];
                withBom[0] = 0xFE; withBom[1] = 0xFF;
                Array.Copy(body, 0, withBom, 2, body.Length);
                return withBom;
            }
            default:
            {
                var body = new UTF8Encoding(false).GetBytes(text);
                if (!_bom) return body;
                var withBom = new byte[body.Length + 3];
                withBom[0] = 0xEF; withBom[1] = 0xBB; withBom[2] = 0xBF;
                Array.Copy(body, 0, withBom, 3, body.Length);
                return withBom;
            }
        }
    }

    // 看着像二进制就别进编辑器。判据跟预览页一致。
    private static bool LooksBinary(byte[] data)
    {
        int probe = Math.Min(data.Length, 4096);
        if (probe == 0) return false;
        int bad = 0;
        for (int i = 0; i < probe; i++)
        {
            byte b = data[i];
            if (b == 0) return true;
            if (b < 8 || (b > 13 && b < 32) || b == 127) bad++;
        }
        return bad > probe / 10;
    }

    // 换掉整篇文本。行号、偏移、高亮全部重算一遍，别留旧的。
    private void SetText(string text)
    {
        _text = text;
        var buf = new EditBuffer(text, _lang);
        _logical = buf.Lines;
        _tokens = buf.Tokens;
    }

    // 保存：整篇写回加密文件
    private async void OnSave(object? sender, EventArgs e)
    {
        if (!_dirty || _loading) return;
        BtnSave.IsEnabled = false;
        LblStatus.Text = L10n.T("保存中…");
        try
        {
            byte[] data = EncodeForSave(_text);
            await Task.Run(() =>
            {
                _vault.WriteFile(_rel, data);
                // 改短了要截断，否则尾部还留着旧内容
                if ((ulong)data.Length < _size)
                    _vault.TruncateFile(_rel, (ulong)data.Length);
            });
            _size = (ulong)data.Length;
            _dirty = false;
            LblMeta.Text = L10n.F("{0} · {1} · {2} 行",
                VaultItem.FormatSize(_size), Langs.DisplayName(_lang), _logical.Count);
            await ToastMsg(L10n.T("已保存回加密库"));
            Render();
        }
        catch (Exception ex)
        {
            LblStatus.Text = L10n.T("保存失败：") + ex.Message;
        }
        finally
        {
            BtnSave.IsEnabled = !_loading;
        }
    }

    private void OnReload(object? sender, EventArgs e)
    {
        if (_dirty)
        {
            _ = ConfirmDiscardAsync();
            return;
        }
        _logical.Clear();
        _ = LoadAsync();
    }

    private async Task ConfirmDiscardAsync()
    {
        bool ok = await ConfirmAsync(L10n.T("有未保存的修改，重新载入会丢掉。确定？"));
        if (!ok) return;
        _logical.Clear();
        _dirty = false;
        await LoadAsync();
    }

    private void OnPrev(object? sender, EventArgs e)
    {
        if (_page <= 0) return;
        _page--;
        Render();
    }

    private void OnNext(object? sender, EventArgs e)
    {
        if (_page + 1 >= _pageCount) return;
        _page++;
        Render();
    }

    // 离开页面：有未保存的改动先问
    public async Task LeaveAsync()
    {
        if (_dirty)
        {
            bool ok = await ConfirmAsync(L10n.T("有未保存的修改，离开会丢掉。确定？"));
            if (!ok) return;
        }
        try { await Navigation.PopAsync(); } catch { }
    }

    private async Task ToastMsg(string msg)
    {
        try { await DisplayAlert(L10n.T("提示"), msg, L10n.T("好")); }
        catch { }
    }

    private async Task<bool> ConfirmAsync(string msg)
    {
        try
        {
            return await DisplayAlert(L10n.T("确认"), msg, L10n.T("确定"), L10n.T("取消"));
        }
        catch { return false; }
    }

    private void OnSessionLocked()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            _renderVer++;
            try { await Navigation.PopAsync(); } catch { }
        });
    }
}
