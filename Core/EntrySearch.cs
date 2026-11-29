using System.Globalization;
using System.Text;

namespace WarLikeOSW.Core;

/// <summary>Recherche insensible à la casse et aux accents, avec classement.</summary>
public static class EntrySearch
{
    /// <summary>Minuscules, sans accents, apostrophes typographiques unifiées.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var builder = new StringBuilder(text.Length);
        foreach (char c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(c == '’' ? '\'' : char.ToLowerInvariant(c));
        }
        return builder.ToString().Normalize(NormalizationForm.FormC).Trim();
    }

    /// <summary>
    /// Note un élément pour une recherche. 0 = ne correspond pas.
    /// Chaque mot recherché doit se trouver dans le nom ou la description ;
    /// un début de nom vaut plus qu'un début de mot, qui vaut plus qu'une simple présence.
    /// </summary>
    public static int Score(string? term, string name, string description = "")
    {
        string[] tokens = Normalize(term).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0) return 1;

        string n = Normalize(name);
        string d = Normalize(description);
        int total = 0;
        foreach (string token in tokens)
        {
            int best = 0;
            if (n.StartsWith(token, StringComparison.Ordinal)) best = 100;
            else if (StartsAWord(n, token)) best = 60;
            else if (n.Contains(token, StringComparison.Ordinal)) best = 40;
            else if (d.Contains(token, StringComparison.Ordinal)) best = 10;
            if (best == 0) return 0;
            total += best;
        }
        return total;
    }

    private static bool StartsAWord(string text, string token)
    {
        int index = text.IndexOf(token, StringComparison.Ordinal);
        while (index >= 0)
        {
            if (index == 0 || !char.IsLetterOrDigit(text[index - 1])) return true;
            index = text.IndexOf(token, index + 1, StringComparison.Ordinal);
        }
        return false;
    }

    /// <summary>Filtre et trie : favoris d'abord, puis meilleure correspondance, puis ordre alphabétique.</summary>
    public static List<EntryView> Filter(IEnumerable<Entry> entries, string? term, Func<string, bool> isFavorite)
    {
        return entries
            .Select(entry => (entry, score: Score(term, entry.Name, entry.Description)))
            .Where(x => x.score > 0)
            .Select(x => (view: new EntryView(x.entry, isFavorite(x.entry.Target)), x.score))
            .OrderByDescending(x => x.view.IsFavorite)
            .ThenByDescending(x => x.score)
            .ThenBy(x => Normalize(x.view.Name), StringComparer.Ordinal)
            .Select(x => x.view)
            .ToList();
    }
}
