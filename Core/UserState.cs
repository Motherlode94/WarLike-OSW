using System.IO;
using System.Text.Json;

namespace WarLikeOSW.Core;

/// <summary>Favoris et éléments récemment ouverts, conservés dans un fichier JSON.</summary>
public sealed class UserState
{
    public const int MaxRecents = 6;

    private sealed class StateFile
    {
        public List<string>? Favorites { get; set; }
        public List<string>? Recents { get; set; }
    }

    private readonly string? path;
    private readonly HashSet<string> favorites = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> recents = new();

    private UserState(string? path) => this.path = path;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WarLikeOSW", "state.json");

    public IReadOnlyList<string> Recents => recents;
    public IReadOnlyCollection<string> Favorites => favorites;

    /// <summary>Charge l'état. Un fichier absent ou abîmé donne un état vide, jamais une erreur.</summary>
    public static UserState Load(string? path)
    {
        var state = new UserState(path);
        if (string.IsNullOrWhiteSpace(path)) return state;
        try
        {
            if (!File.Exists(path)) return state;
            var file = JsonSerializer.Deserialize<StateFile>(File.ReadAllText(path));
            foreach (string item in Clean(file?.Favorites)) state.favorites.Add(item);
            foreach (string item in Clean(file?.Recents))
            {
                if (state.recents.Count >= MaxRecents) break;
                if (!state.recents.Contains(item, StringComparer.OrdinalIgnoreCase)) state.recents.Add(item);
            }
        }
        catch (JsonException) { }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return state;
    }

    private static IEnumerable<string> Clean(List<string>? items) =>
        (items ?? new List<string>()).Where(item => !string.IsNullOrWhiteSpace(item));

    public bool IsFavorite(string target) => favorites.Contains(target);

    /// <summary>Ajoute ou retire un favori. Renvoie vrai si l'élément est favori après l'appel.</summary>
    public bool ToggleFavorite(string target)
    {
        if (favorites.Remove(target)) return false;
        favorites.Add(target);
        return true;
    }

    /// <summary>Place l'élément en tête des récents.</summary>
    public void MarkOpened(string target)
    {
        recents.RemoveAll(item => item.Equals(target, StringComparison.OrdinalIgnoreCase));
        recents.Insert(0, target);
        if (recents.Count > MaxRecents) recents.RemoveRange(MaxRecents, recents.Count - MaxRecents);
    }

    /// <summary>Enregistre via un fichier temporaire pour ne jamais laisser un fichier à moitié écrit.</summary>
    public bool Save()
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try
        {
            string? folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            var file = new StateFile
            {
                Favorites = favorites.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                Recents = recents.ToList()
            };
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}
