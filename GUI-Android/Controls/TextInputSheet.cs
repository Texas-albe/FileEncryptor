// 行内多行输入弹层：改一行文本用
using FileEncryptorMobile.Services;

namespace FileEncryptorMobile.Controls;

/// 多行文本输入弹层。跟 MenuSheet 一个路子，但内容是输入框不是选项列表。
public sealed class TextInputSheet : Grid
{
    // 编辑器随内容长高
    private const EditorAutoSizeOption AutoSizeTextChanges = EditorAutoSizeOption.TextChanges;

    private readonly Border _card;
    private readonly Editor _editor;
    private readonly Label _hint;
    private TaskCompletionSource<string?>? _tcs;
    private string _initial = "";

    public bool IsOpen => _tcs is not null;

    public TextInputSheet()
    {
        IsVisible = false;
        var scrim = new Grid { BackgroundColor = Color.FromArgb("#99000000") };
        var back = new TapGestureRecognizer();
        back.Tapped += (_, _) => Cancel();
        scrim.GestureRecognizers.Add(back);
        Children.Add(scrim);

        _hint = new Label { FontSize = 13, Margin = new Thickness(20, 14, 20, 6) };
        _editor = new Editor
        {
            FontFamily = "monospace",
            FontSize = 14,
            AutoSize = AutoSizeTextChanges,
            MaxLength = 64 * 1024,
            Margin = new Thickness(20, 0, 20, 0),
            IsSpellCheckEnabled = false,
            IsTextPredictionEnabled = false,
        };
        _editor.HeightRequest = 180;

        var btnOk = new Button { Text = L10n.T("确定"), Style = (Style)Application.Current!.Resources["SmallPrimaryButton"] };
        btnOk.Clicked += (_, _) => Close(_editor.Text);
        var btnCancel = new Button { Text = L10n.T("取消"), Style = (Style)Application.Current!.Resources["SmallSecondaryButton"] };
        btnCancel.Clicked += (_, _) => Cancel();

        var btns = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
            Margin = new Thickness(20, 12, 20, 16),
            Children =
            {
                new Button { Text = L10n.T("取消"), Style = (Style)Application.Current!.Resources["SmallSecondaryButton"] },
                btnOk,
            }
        };
        ((Button)((Grid)btns).Children[0]).Clicked += (_, _) => Cancel();
        Grid.SetColumn(btnOk, 1);

        _card = new Border
        {
            Padding = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            Margin = new Thickness(8, 8, 8, 12),
            VerticalOptions = LayoutOptions.End,
            HorizontalOptions = LayoutOptions.Fill,
            Content = new VerticalStackLayout
            {
                Spacing = 0,
                Children = { _hint, _editor, btns }
            }
        };
        Children.Add(_card);
    }

    public Task<string?> ShowAsync(string title, string initial, string hint)
    {
        Cancel();
        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        _card.BackgroundColor = dark ? Color.FromArgb("#222529") : Colors.White;
        _card.Stroke = dark ? Color.FromArgb("#2C333C") : Color.FromArgb("#E8EBF0");
        _hint.Text = hint;
        _hint.TextColor = dark ? Color.FromArgb("#A6AEBA") : Color.FromArgb("#5B6472");
        _editor.TextColor = dark ? Color.FromArgb("#F1F3F6") : Color.FromArgb("#1B1F24");
        _editor.BackgroundColor = Colors.Transparent;
        _initial = initial;
        _editor.Text = initial;

        _tcs = new TaskCompletionSource<string?>();
        UiFx.Reveal(this);
        return _tcs.Task;
    }

    public void Cancel() => Close(null);

    private void Close(string? value)
    {
        var tcs = _tcs;
        if (tcs is null) return;
        _tcs = null;
        UiFx.Hide(this);
        tcs.TrySetResult(value);
    }
}
