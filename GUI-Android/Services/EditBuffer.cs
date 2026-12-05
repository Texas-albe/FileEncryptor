// 编辑器视图模型：行号列 + 高亮文本 + 分页
namespace FileEncryptorMobile.Services;

/// 一行在屏幕上的样子。一条逻辑行可能被软换行拆成多条显示行，
/// 拆出来的续行不重复编号，用 ↳ 标出。
public readonly struct DisplayLine
{
    public readonly int Number;      // 逻辑行号（1 起）；续行为 0
    public readonly bool Continuation;
    public readonly string Text;      // 显示文本（不含换行）
    public readonly int Start;        // 在整段文本里的字符起点
    public readonly int Length;

    public DisplayLine(int number, bool continuation, string text, int start, int length)
    {
        Number = number;
        Continuation = continuation;
        Text = text;
        Start = start;
        Length = length;
    }
}

public sealed class EditBuffer
{
    public string Text { get; private set; }
    public TextLang Lang { get; }
    public List<Token> Tokens { get; private set; }
    public List<DisplayLine> Lines { get; private set; }

    public EditBuffer(string text, TextLang lang)
    {
        Text = text;
        Lang = lang;
        Tokens = Highlighter.Tokenize(text, lang);
        Lines = BuildLines(text);
    }

    // 按 \n 切逻辑行。逻辑行号连续递增，跟显示行不是一回事。
    private static List<DisplayLine> BuildLines(string text)
    {
        var list = new List<DisplayLine>();
        int pos = 0;
        int no = 0;
        int n = text.Length;
        while (pos <= n)
        {
            int nl = text.IndexOf('\n', pos);
            int end = nl < 0 ? n : nl;
            no++;
            // 行尾的 \r 去掉（显示用），但长度仍按原样算
            int trim = end;
            if (trim > pos && text[trim - 1] == '\r') trim--;
            list.Add(new DisplayLine(no, false, text[pos..trim], pos, end - pos));
            if (nl < 0) break;
            pos = nl + 1;
        }
        return list;
    }

    /// 把逻辑行按可视宽度折成显示行。maxCols 是一行能放多少字符。
    /// 折行点优先落在空白处，跟大多数编辑器一致。
    public static List<DisplayLine> Wrap(List<DisplayLine> logical, int maxCols)
    {
        var outp = new List<DisplayLine>();
        if (maxCols <= 0) maxCols = 1;
        foreach (DisplayLine ln in logical)
        {
            if (ln.Length <= maxCols || ln.Length == 0)
            {
                outp.Add(ln);
                continue;
            }
            int baseIdx = ln.Start;
            int start = baseIdx;
            int remaining = ln.Length;
            bool first = true;
            while (remaining > 0)
            {
                int take = Math.Min(maxCols, remaining);
                // 不是最后一段就在空白处断开，避免把单词劈两半
                if (take < remaining)
                {
                    int br = -1;
                    for (int i = take; i > maxCols / 3; i--)
                    {
                        char c = ln.Text[baseIdx - ln.Start + i - 1];
                        if (c == ' ' || c == '\t') { br = i; break; }
                    }
                    if (br > 0) take = br;
                }
                string seg = ln.Text.Substring(start - baseIdx, take);
                outp.Add(new DisplayLine(first ? ln.Number : 0, !first, seg, start, take));
                first = false;
                start += take;
                remaining -= take;
                // 跳过被折行点吃掉的那个空白
                if (remaining > 0)
                {
                    char c = ln.Text[start - baseIdx];
                    if (c == ' ' || c == '\t') { start++; remaining--; }
                }
            }
        }
        return outp;
    }
}
