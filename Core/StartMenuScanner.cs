using System.IO;
namespace WarLikeOSW.Core;

/// <summary>Recense les raccourcis d'applications des menus Démarrer.</summary>
public static class StartMenuScanner
{
    public static readonly string[] Extensions = { ".lnk", ".url", ".appref-ms" };

    // Raccourcis qui ne sont pas des applications à lancer.
    private static readonly string[] Noise =
    {
        "uninstall", "desinstall", "readme", "lisez-moi", "lisezmoi",
        "license", "licence", "changelog", "release notes"
    };

    public static bool IsShortcut(string? path) =>
        !string.IsNullOrWhiteSpace(path) &&
        Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public static bool IsNoise(string name)
    {
        string normalized = EntrySearch.Normalize(name);
        return Noise.Any(word => normalized.Contains(word, StringComparison.Ordinal));
    }

    /// <summary>
    /// Parcourt les dossiers donnés. Un sous-dossier illisible est ignoré sans
    /// interrompre le reste ; en cas de doublon de nom, le premier dossier l'emporte.
    /// </summary>
    public static List<Entry> Scan(IEnumerable<string> roots)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.System
        };
        var byName = new Dictionary<string, Entry>(StringComparer.Ordinal);

        foreach (string root in roots.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(root)) continue;
            try
            {
                foreach (string path in Directory.EnumerateFiles(root, "*", options))
                {
                    if (!IsShortcut(path)) continue;
                    string name = Path.GetFileNameWithoutExtension(path);
                    if (name.Length == 0 || IsNoise(name)) continue;
                    byName.TryAdd(EntrySearch.Normalize(name), new Entry(name, Describe(root, path), path));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        return byName.Values
            .OrderBy(e => EntrySearch.Normalize(e.Name), StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Le sous-dossier du menu Démarrer sert de description (« Accessoires », « Jeux »…).</summary>
    private static string Describe(string root, string path)
    {
        string? folder = Path.GetDirectoryName(Path.GetRelativePath(root, path));
        if (string.IsNullOrEmpty(folder)) return "Application Windows";
        string[] parts = folder.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        // « Programs » est le dossier technique commun à presque tous les raccourcis.
        string[] useful = parts.Where(p => !p.Equals("Programs", StringComparison.OrdinalIgnoreCase)).ToArray();
        return useful.Length == 0 ? "Application Windows" : string.Join(" › ", useful);
    }
}
