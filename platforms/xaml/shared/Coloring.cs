#nullable enable

namespace Vaporsoft;

/// <summary>
/// Colours code by its shape: comments, strings, numbers, the words of a language, types and functions. It does not know the
/// grammar of a language, so it is quick and never wrong by more than a colour.
/// </summary>
static class Coloring
{
    sealed record Tongue(string[] Line, (string From, string To)[] Block, string Quotes, HashSet<string> Words, bool Types = true, bool Marks = false, bool Case = true);

    static HashSet<string> Set(string words) => [.. words.Split(' ')];
    static readonly (string, string)[] Slashes = [("/*", "*/")];

    static readonly Tongue
        CSharp = new(["//"], Slashes, "\"'", Set("abstract as async await base bool break byte case catch char class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach get global goto if implicit in init int interface internal is lock long namespace new not null object operator out override params partial private protected public readonly record ref required return sbyte sealed set short sizeof static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using var virtual void volatile when where while with yield")),
        Script = new(["//"], Slashes, "\"'`", Set("abstract any as async await boolean break case catch class const continue debugger declare default delete do else enum export extends false finally for from function get if implements import in instanceof interface keyof let namespace new null number of package private protected public readonly return satisfies set static string super switch this throw true try type typeof undefined unknown var void while with yield")),
        Python = new(["#"], [("\"\"\"", "\"\"\""), ("'''", "'''")], "\"'", Set("False None True and as assert async await break class continue def del elif else except finally for from global if import in is lambda match nonlocal not or pass raise return self try while with yield")),
        Shell = new(["#"], [], "\"'", Set("case cd do done echo elif else esac exit export fi for function if in local read return set shift source then until while npm npx dotnet git"), Types: false),
        Sql = new(["--"], Slashes, "'\"", Set("add all alter and as asc between by case check column constraint count create cross default delete desc distinct drop else end exists foreign from full group having if in index inner insert into is join key left like limit not null offset on or order outer primary references returning right select set sum table then union unique update using values view when where with"), Types: false, Case: false),
        Json = new([], [], "\"", Set("true false null"), Types: false),
        Css = new([], Slashes, "\"'", Set("important media supports container layer import keyframes from to"), Types: false),
        Xml = new([], [("<!--", "-->")], "\"'", [], Types: false, Marks: true),
        Rust = new(["//"], Slashes, "\"", Set("as async await bool break char const continue crate dyn else enum extern f32 f64 false fn for i32 i64 if impl in let loop match mod move mut pub ref return self Self static str struct super trait true type u8 u32 u64 unsafe use usize where while")),
        Go = new(["//"], Slashes, "\"'`", Set("bool break byte case chan const continue default defer else error fallthrough false float64 for func go goto if import int int64 interface map nil package range return select string struct switch true type var")),
        Plain = new([], [], "", [], Types: false);

    static Tongue Of(string? language) => (language ?? "").Trim().ToLowerInvariant() switch
    {
        "c#" or "cs" or "csharp" or "java" or "kotlin" or "swift" or "c" or "c++" or "cpp" => CSharp,
        "js" or "jsx" or "ts" or "tsx" or "javascript" or "typescript" => Script,
        "py" or "python" => Python, "sh" or "bash" or "shell" or "powershell" or "ps1" or "yaml" or "yml" or "toml" => Shell, "sql" => Sql, "json" => Json, "css" or "scss" => Css,
        "xml" or "html" or "xaml" or "axaml" or "svg" => Xml, "rust" or "rs" => Rust, "go" => Go, _ => Plain,
    };

    /// <summary>The lines of a text, each in pieces with the name of a colour. null is plain ink.</summary>
    public static List<(string Text, string? Ink)>[] Of(string[] lines, string? language)
    {
        var tongue = Of(language);
        var all = new List<(string, string?)>[lines.Length];
        // The end of a comment or a text that began on an earlier line.
        (string End, string Ink)? open = null;
        for (var i = 0; i < lines.Length; i++) all[i] = Line(lines[i], tongue, ref open);
        return all;
    }

    static List<(string, string?)> Line(string line, Tongue tongue, ref (string End, string Ink)? open)
    {
        var pieces = new List<(string Text, string? Ink)>();
        void Add(string text, string? ink)
        {
            if (text.Length == 0) return;
            if (pieces.Count > 0 && pieces[^1].Ink == ink) pieces[^1] = (pieces[^1].Text + text, ink);
            else pieces.Add((text, ink));
        }
        var at = 0;
        var tag = false;
        while (at < line.Length)
        {
            if (open is { } inside)
            {
                var end = line.IndexOf(inside.End, at, StringComparison.Ordinal);
                var to = end < 0 ? line.Length : end + inside.End.Length;
                Add(line[at..to], inside.Ink);
                at = to;
                if (end < 0) break;
                open = null;
                continue;
            }
            if (tongue.Line.Any(l => Starts(l, line, at))) { Add(line[at..], "CodeComment"); break; }
            if (tongue.Block.FirstOrDefault(b => Starts(b.From, line, at)) is { From: { } from, To: { } until })
            {
                Add(from, open is null && from[0] is '"' or '\'' ? "CodeString" : "CodeComment");
                open = (until, from[0] is '"' or '\'' ? "CodeString" : "CodeComment");
                at += from.Length;
                continue;
            }
            var letter = line[at];
            if (tongue.Quotes.Contains(letter) && (!tongue.Marks || tag))
            {
                var end = at + 1;
                while (end < line.Length && line[end] != letter) end += line[end] == '\\' && !tongue.Marks ? 2 : 1;
                end = Math.Min(line.Length, end + 1);
                // The name of a value in JSON.
                var name = tongue == Json && line.AsSpan(end).TrimStart().StartsWith(":", StringComparison.Ordinal);
                if (letter == '`' && line[end - 1] != '`') open = ("`", "CodeString");
                Add(line[at..end], name ? "CodeType" : "CodeString");
                at = end;
                continue;
            }
            if (tongue.Marks)
            {
                if (letter == '<')
                {
                    var end = at + 1;
                    while (end < line.Length && (Name(line[end]) || line[end] is '/' or '!' or '?')) end++;
                    Add(line[at..end], "CodeKeyword");
                    (at, tag) = (end, true);
                    continue;
                }
                if (letter == '>' || letter == '/' && Starts("/>", line, at)) { var end = letter == '>' ? 1 : 2; Add(line.Substring(at, end), "CodeKeyword"); (at, tag) = (at + end, false); continue; }
                if (Name(letter)) { var end = at; while (end < line.Length && Name(line[end])) end++; Add(line[at..end], tag || end < line.Length && line[end] == '=' ? "CodeType" : null); at = end; continue; }
                Add(letter.ToString(), null);
                at++;
                continue;
            }
            if (char.IsAsciiDigit(letter))
            {
                var end = at + 1;
                while (end < line.Length && (char.IsAsciiLetterOrDigit(line[end]) || line[end] is '_' || line[end] == '.' && end + 1 < line.Length && char.IsAsciiDigit(line[end + 1]))) end++;
                Add(line[at..end], tongue == Plain ? null : "CodeNumber");
                at = end;
                continue;
            }
            if (char.IsLetter(letter) || letter is '_' or '@' or '$')
            {
                var end = at + 1;
                while (end < line.Length && (char.IsLetterOrDigit(line[end]) || line[end] is '_' or '$')) end++;
                var word = line[at..end];
                var called = end < line.Length && line[end] == '(';
                Add(word, tongue == Plain ? null : tongue.Words.Contains(tongue.Case ? word : word.ToLowerInvariant()) ? "CodeKeyword" : called ? "CodeFunc" : tongue.Types && char.IsUpper(letter) ? "CodeType" : null);
                at = end;
                continue;
            }
            Add(letter.ToString(), null);
            at++;
        }
        return pieces;
    }

    static bool Name(char letter) => char.IsLetterOrDigit(letter) || letter is '_' or '-' or ':' or '.';
    static bool Starts(string what, string line, int at) => string.CompareOrdinal(line, at, what, 0, what.Length) == 0;
}
