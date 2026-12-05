// 文本高亮：按语言给字符区间上色，给行号列和续行箭头用
using System.Text;
using Microsoft.Maui.Controls;

namespace FileEncryptorMobile.Services;

public enum TokenKind
{
    Plain,
    Keyword,
    Type,
    String,
    Number,
    Comment,
    Punct,
    Property,
    Tag,
    Attribute,
    Bool
}

public readonly struct Token
{
    public readonly int Start;   // 字符下标
    public readonly int Length;
    public readonly TokenKind Kind;

    public Token(int start, int length, TokenKind kind)
    {
        Start = start;
        Length = length;
        Kind = kind;
    }
}

public enum TextLang
{
    Plain,
    Json,
    Xml,
    Yaml,
    Shell,
    Python
}

public static class Langs
{
    // 按扩展名认语言，认不出来就纯文本
    public static TextLang FromName(string name)
    {
        string ext = Path.GetExtension(name).ToLowerInvariant();
        return ext switch
        {
            ".json" => TextLang.Json,
            ".xml" => TextLang.Xml,
            ".yaml" or ".yml" => TextLang.Yaml,
            ".sh" or ".bash" or ".zsh" or ".profile" => TextLang.Shell,
            ".py" => TextLang.Python,
            _ => TextLang.Plain
        };
    }

    public static string DisplayName(TextLang lang) => lang switch
    {
        TextLang.Json => "JSON",
        TextLang.Xml => "XML",
        TextLang.Yaml => "YAML",
        TextLang.Shell => "Shell",
        TextLang.Python => "Python",
        _ => "纯文本"
    };
}

public static class Highlighter
{
    // 返回整段文本的 token 列表（已按 Start 排序、不重叠）
    public static List<Token> Tokenize(string text, TextLang lang)
    {
        var list = new List<Token>();
        switch (lang)
        {
            case TextLang.Json: Json(text, list); break;
            case TextLang.Xml: Xml(text, list); break;
            case TextLang.Yaml: Yaml(text, list); break;
            case TextLang.Shell: Shell(text, list); break;
            case TextLang.Python: Python(text, list); break;
            default: return list;
        }
        list.Sort((a, b) => a.Start.CompareTo(b.Start));
        // 去重叠：后一个起始若落在前一个内部，砍掉前一个的尾巴
        for (int i = 1; i < list.Count; i++)
        {
            Token prev = list[i - 1];
            if (prev.Start + prev.Length > list[i].Start)
            {
                int cut = list[i].Start - prev.Start;
                if (cut <= 0) { list.RemoveAt(i - 1); i--; continue; }
                list[i - 1] = new Token(prev.Start, cut, prev.Kind);
            }
        }
        return list;
    }

    // 把 token 套进 FormattedString 的 Span 列表
    public static void Apply(FormattedString ft, string text, List<Token> tokens,
                             Func<TokenKind, Color> colorOf)
    {
        int pos = 0;
        foreach (Token t in tokens)
        {
            if (t.Start > pos)
                ft.Spans.Add(new Span { Text = text[pos..t.Start] });
            ft.Spans.Add(new Span
            {
                Text = text.Substring(t.Start, Math.Min(t.Length, text.Length - t.Start)),
                TextColor = colorOf(t.Kind)
            });
            pos = t.Start + t.Length;
        }
        if (pos < text.Length)
            ft.Spans.Add(new Span { Text = text[pos..] });
    }

    private static void Add(List<Token> l, int s, int len, TokenKind k)
    {
        if (len > 0) l.Add(new Token(s, len, k));
    }

    // ---- JSON ----
    private static void Json(string t, List<Token> l)
    {
        int i = 0;
        while (i < t.Length)
        {
            char c = t[i];
            if (c == '"')
            {
                int start = i;
                i++;
                bool esc = false;
                while (i < t.Length)
                {
                    if (esc) { esc = false; i++; continue; }
                    if (t[i] == '\\') { esc = true; i++; continue; }
                    if (t[i] == '"') { i++; break; }
                    i++;
                }
                // 冒号前当属性名
                int j = i;
                while (j < t.Length && char.IsWhiteSpace(t[j])) j++;
                bool isProp = j < t.Length && t[j] == ':';
                Add(l, start, i - start, isProp ? TokenKind.Property : TokenKind.String);
            }
            else if (char.IsDigit(c) || (c == '-' && i + 1 < t.Length && char.IsDigit(t[i + 1])))
            {
                int start = i;
                if (c == '-') i++;
                while (i < t.Length && (char.IsDigit(t[i]) || t[i] == '.' || t[i] == 'e' || t[i] == 'E' || t[i] == '+' || t[i] == '-')) i++;
                Add(l, start, i - start, TokenKind.Number);
            }
            else if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                while (i < t.Length && (char.IsLetterOrDigit(t[i]) || t[i] == '_')) i++;
                string w = t[start..i];
                TokenKind k = (w is "true" or "false" or "null") ? TokenKind.Bool : TokenKind.Plain;
                Add(l, start, i - start, k);
            }
            else if (c == '{' || c == '}' || c == '[' || c == ']' || c == ',' || c == ':')
            {
                Add(l, i, 1, TokenKind.Punct);
                i++;
            }
            else i++;
        }
    }

    // ---- XML ----
    private static void Xml(string t, List<Token> l)
    {
        int i = 0;
        while (i < t.Length)
        {
            if (t[i] == '<' && i + 1 < t.Length && t[i + 1] == '!')
            {
                int start = i;
                int end = t.IndexOf(">", i);
                i = end < 0 ? t.Length : end + 1;
                Add(l, start, i - start, TokenKind.Comment);
                continue;
            }
            if (t[i] == '<' && i + 1 < t.Length && t[i + 1] == '?')
            {
                int start = i;
                int end = t.IndexOf("?>", i);
                i = end < 0 ? t.Length : end + 2;
                Add(l, start, i - start, TokenKind.Comment);
                continue;
            }
            if (t[i] == '<')
            {
                int start = i;
                i++;
                bool close = i < t.Length && t[i] == '/';
                int nameStart = i;
                while (i < t.Length && t[i] != '>' && t[i] != '/' && !char.IsWhiteSpace(t[i])) i++;
                Add(l, nameStart, i - nameStart, TokenKind.Tag);
                // 属性
                while (i < t.Length && t[i] != '>')
                {
                    if (t[i] == '"' || t[i] == '\'')
                    {
                        char q = t[i];
                        int s = i;
                        i++;
                        while (i < t.Length && t[i] != q) i++;
                        if (i < t.Length) i++;
                        Add(l, s, i - s, TokenKind.String);
                    }
                    else i++;
                }
                if (i < t.Length) { Add(l, i, 1, TokenKind.Punct); i++; }
                continue;
            }
            i++;
        }
    }

    // ---- YAML ----
    private static void Yaml(string t, List<Token> l)
    {
        int i = 0;
        while (i < t.Length)
        {
            char c = t[i];
            if (c == '#')
            {
                int start = i;
                while (i < t.Length && t[i] != '\n') i++;
                Add(l, start, i - start, TokenKind.Comment);
            }
            else if (c == '"' || c == '\'')
            {
                int start = i;
                char q = c;
                i++;
                while (i < t.Length && t[i] != q)
                {
                    if (q == '\'' && t[i] == '\'') i++;
                    i++;
                }
                if (i < t.Length) i++;
                Add(l, start, i - start, TokenKind.String);
            }
            else if (char.IsDigit(c) || (c == '-' && i + 1 < t.Length && char.IsDigit(t[i + 1])))
            {
                int start = i;
                if (c == '-') i++;
                while (i < t.Length && (char.IsDigit(t[i]) || t[i] == '.')) i++;
                Add(l, start, i - start, TokenKind.Number);
            }
            else if (c == '-' && i + 1 < t.Length && t[i + 1] == ' ')
            {
                int start = i;
                i++;
                while (i < t.Length && t[i] != '\n') i++;
                Add(l, start, i - start, TokenKind.Punct);
            }
            else if (c == ':')
            {
                Add(l, i, 1, TokenKind.Punct);
                i++;
            }
            else if (c == ' ')
            {
                // 键：冒号前那段非空文本
                int lineStart = i;
                while (lineStart > 0 && t[lineStart - 1] != '\n') lineStart--;
                int s = lineStart;
                while (s < i && (t[s] == ' ')) s++;
                if (s < i)
                {
                    bool isKey = s > 0 && (t[s - 1] == '\n' || t[s - 1] == ' ');
                    // 顶层键（行首无缩进）当属性名
                    if (s == 0 || t[s - 1] == '\n') Add(l, s, i - s, TokenKind.Property);
                }
                i++;
            }
            else i++;
        }
    }

    // ---- Shell ----
    private static readonly HashSet<string> ShellKeywords = new(StringComparer.Ordinal)
    {
        "if","then","else","elif","fi","for","while","until","do","done","case","esac",
        "function","return","break","continue","local","export","readonly","declare",
        "source","alias","set","unset","shift","exit","trap","eval","exec","in"
    };

    private static readonly HashSet<string> ShellBuiltins = new(StringComparer.Ordinal)
    {
        "echo","printf","cd","ls","cat","grep","sed","awk","tr","cut","sort","uniq",
        "head","tail","wc","mkdir","rm","cp","mv","touch","chmod","chown","ln",
        "find","xargs","curl","wget","tar","gzip","gunzip","zip","unzip","ssh",
        "scp","rsync","test","true","false","sudo","apt","yum","docker","git","make"
    };

    private static void Shell(string t, List<Token> l)
    {
        int i = 0;
        while (i < t.Length)
        {
            char c = t[i];
            if (c == '#')
            {
                int start = i;
                while (i < t.Length && t[i] != '\n') i++;
                Add(l, start, i - start, TokenKind.Comment);
            }
            else if (c == '\'' || c == '"')
            {
                char q = c;
                int start = i;
                i++;
                while (i < t.Length && t[i] != q)
                {
                    if (q == '"' && t[i] == '\\') i++;
                    i++;
                }
                if (i < t.Length) i++;
                Add(l, start, i - start, TokenKind.String);
            }
            else if (c == '$')
            {
                int start = i;
                i++;
                if (i < t.Length && t[i] == '{')
                {
                    while (i < tLength(t) && t[i] != '}') i++;
                    if (i < t.Length) i++;
                }
                else while (i < t.Length && (char.IsLetterOrDigit(t[i]) || t[i] == '_')) i++;
                Add(l, start, i - start, TokenKind.Property);
            }
            else if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                while (i < t.Length && (char.IsLetterOrDigit(t[i]) || t[i] == '_' || t[i] == '-')) i++;
                string w = t[start..i];
                TokenKind k = ShellKeywords.Contains(w) ? TokenKind.Keyword
                    : ShellBuiltins.Contains(w) ? TokenKind.Type : TokenKind.Plain;
                Add(l, start, i - start, k);
            }
            else if (char.IsDigit(c))
            {
                int start = i;
                while (i < t.Length && char.IsDigit(t[i])) i++;
                Add(l, start, i - start, TokenKind.Number);
            }
            else i++;
        }
    }

    private static int tLength(string t) => t.Length;

    // ---- Python ----
    private static readonly HashSet<string> PyKeywords = new(StringComparer.Ordinal)
    {
        "and","as","assert","async","await","break","class","continue","def","del",
        "elif","else","except","finally","for","from","global","if","import","in",
        "is","lambda","nonlocal","not","or","pass","raise","return","try","while",
        "with","yield","match","case"
    };

    private static readonly HashSet<string> PyBuiltins = new(StringComparer.Ordinal)
    {
        "print","len","range","int","str","float","bool","list","dict","set","tuple",
        "open","type","isinstance","enumerate","zip","map","filter","sorted","sum",
        "min","max","abs","round","super","self","Exception","ValueError","TypeError"
    };

    private static void Python(string t, List<Token> l)
    {
        int i = 0;
        while (i < t.Length)
        {
            char c = t[i];
            if (c == '#')
            {
                int start = i;
                while (i < t.Length && t[i] != '\n') i++;
                Add(l, start, i - start, TokenKind.Comment);
            }
            else if (c == '"' || c == '\'')
            {
                // 三引号
                bool triple = i + 2 < t.Length && t[i + 1] == c && t[i + 2] == c;
                char q = c;
                int start = i;
                if (triple)
                {
                    i += 3;
                    while (i + 2 < t.Length && !(t[i] == q && t[i + 1] == q && t[i + 2] == q)) i++;
                    i = i + 2 < t.Length ? i + 3 : t.Length;
                }
                else
                {
                    i++;
                    while (i < t.Length && t[i] != q)
                    {
                        if (t[i] == '\\') i++;
                        i++;
                    }
                    if (i < t.Length) i++;
                }
                Add(l, start, i - start, TokenKind.String);
            }
            else if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                while (i < t.Length && (char.IsLetterOrDigit(t[i]) || t[i] == '_')) i++;
                string w = t[start..i];
                TokenKind k = PyKeywords.Contains(w) ? TokenKind.Keyword
                    : PyBuiltins.Contains(w) ? TokenKind.Type : TokenKind.Plain;
                Add(l, start, i - start, k);
            }
            else if (char.IsDigit(c))
            {
                int start = i;
                while (i < t.Length && (char.IsLetterOrDigit(t[i]) || t[i] == '.')) i++;
                Add(l, start, i - start, TokenKind.Number);
            }
            else i++;
        }
    }
}
