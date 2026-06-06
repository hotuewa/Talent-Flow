using System.Text;

namespace TalentFlow.Application.Common;

/// <summary>Generuje slug: lowercase, znaki nie-alfanumeryczne → pojedynczy myślnik, przycięcie brzegów.</summary>
public static class SlugGenerator
{
    public static string Generate(string value)
    {
        var lower = value.Trim().ToLowerInvariant();
        var sb = new StringBuilder(lower.Length);
        var lastWasHyphen = false;

        foreach (var ch in lower)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
                lastWasHyphen = false;
            }
            else if (!lastWasHyphen && sb.Length > 0)
            {
                sb.Append('-');
                lastWasHyphen = true;
            }
        }

        return sb.ToString().Trim('-');
    }
}
