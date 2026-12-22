using System.Globalization;
using System.Text;

namespace VietFlow;

/// <summary>
/// Experimental VietFlow transliterator. Input is kept as ASCII keystrokes so
/// Backspace can rebuild the current composition deterministically.
/// </summary>
public sealed class VietFlowEngine
{
    private readonly StringBuilder _raw = new();
    public ToneMark Tone { get; private set; } = ToneMark.None;
    public string Raw => _raw.ToString();
    public string Output => Render(_raw.ToString(), Tone);
    public bool HasComposition => _raw.Length > 0;

    public void AddLetter(char c)
    {
        _raw.Append(char.ToLowerInvariant(c));
    }

    public bool TryApplyTone(ToneMark tone)
    {
        if (_raw.Length == 0 || !HasVowel(RenderLetters(_raw.ToString())))
            return false;

        // A tone key updates the existing tone rather than stacking marks.
        Tone = tone;
        return true;
    }

    public void AddLiteral(char c) => _raw.Append(c);

    public void Backspace()
    {
        if (Tone != ToneMark.None)
        {
            Tone = ToneMark.None;
            return;
        }
        if (_raw.Length > 0) _raw.Length--;
    }

    public void Reset()
    {
        _raw.Clear();
        Tone = ToneMark.None;
    }

    public static string Render(string raw, ToneMark tone)
    {
        string text = RenderLetters(raw);
        if (tone == ToneMark.None) return text;
        int target = FindToneTarget(text);
        if (target < 0) return text;
        return ApplyTone(text, target, tone).Normalize(NormalizationForm.FormC);
    }

    private static string RenderLetters(string raw)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < raw.Length; i++)
        {
            char c = char.ToLowerInvariant(raw[i]);
            if (i + 1 < raw.Length)
            {
                char n = char.ToLowerInvariant(raw[i + 1]);
                string? replacement = (c, n) switch
                {
                    ('a','a') => "â",
                    ('a','w') => "ă",
                    ('e','e') => "ê",
                    ('o','o') => "ô",
                    ('o','w') => "ơ",
                    ('u','w') => "ư",
                    ('d','d') => "đ",
                    _ => null
                };
                if (replacement is not null)
                {
                    sb.Append(replacement);
                    i++;
                    continue;
                }
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static bool HasVowel(string s) => s.Any(IsVowel);

    private static bool IsVowel(char c) => "aăâeêioôơuưy".Contains(char.ToLowerInvariant(c));

    // Vietnamese tone placement heuristic: for a single vowel, use it;
    // for a two-vowel nucleus, prefer the second vowel; for three, use the middle.
    // This is intentionally isolated so orthographic rules can be refined by tests.
    private static int FindToneTarget(string text)
    {
        var vowels = new List<int>();
        for (int i = 0; i < text.Length; i++)
            if (IsVowel(text[i])) vowels.Add(i);

        if (vowels.Count == 0) return -1;
        if (vowels.Count == 1) return vowels[0];
        if (vowels.Count == 2) return vowels[1];
        return vowels[1];
    }

    private static string ApplyTone(string text, int index, ToneMark tone)
    {
        char c = text[index];
        bool upper = char.IsUpper(c);
        char lower = char.ToLowerInvariant(c);

        string chars = "aăâeêioôơuưy";
        // Explicit mapping avoids locale-dependent behavior.
        string[] rows =
        {
            "áắấéếíóốớúứý",
            "àằầèềìòồờùừỳ",
            "ảẳẩẻểỉỏổởủửỷ",
            "ãẵẫẽễĩõỗỡũữỹ",
            "ạặậẹệịọộợụựỵ"
        };
        int col = "aăâeêioôơuưy".IndexOf(lower);
        if (col < 0) return text;
        int row = tone switch
        {
            ToneMark.Acute => 0,
            ToneMark.Grave => 1,
            ToneMark.HookAbove => 2,
            ToneMark.Tilde => 3,
            ToneMark.DotBelow => 4,
            _ => -1
        };
        if (row < 0) return text;
        char result = rows[row][col];
        if (upper) result = char.ToUpperInvariant(result);
        var charsOut = text.ToCharArray();
        charsOut[index] = result;
        return new string(charsOut);
    }
}
