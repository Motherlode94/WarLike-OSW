using System.IO;
using System.Text.Json;

namespace WarLikeOSW.Core;

/// <summary>Les services WarLike, plus les liens ajoutés par l'utilisateur.</summary>
public static class ServiceCatalog
{
    public const int MaxCustom = 100;

    public static readonly IReadOnlyList<Entry> Default = new List<Entry>
    {
        new("WarLike Heart", "Assistant et intelligence", "https://warlike-heart.pages.dev/"),
        new("WarLike Academy", "Formation", "https://warlike-academy.pages.dev/"),
        new("WarLike Business", "Gestion professionnelle", "https://warlike-business.pages.dev/"),
        new("WarLike Records", "Label musical", "https://warlike-records.pages.dev/"),
        new("WarLike Ebook", "Bibliothèque numérique", "https://warlike-ebook.pages.dev/"),
        new("WarLike Rig Studio", "Rigging et animation", "https://warlike-rig-studio.pages.dev/"),
        new("WarLike Hub", "Portail de l’écosystème", "https://warlike-hub.pages.dev/"),
        new("WarLike Engine", "Création de jeux", "https://warlike-engine.pages.dev/"),
        new("WarLike Studio", "Production musicale", "https://warlike-studio.pages.dev/"),
        new("WarLike Library", "Ressources et assets", "https://warlike-library.pages.dev/"),
        new("WarLike Asset Stores", "Assets et extensions", "https://warlike-asset-stores.pages.dev/"),
        new("WarLike Modeliser", "Modélisation", "https://warlike-modeliser.pages.dev/"),
        new("WarLike Node", "Compositing visuel", "https://warlike-node.pages.dev/"),
        new("WarLike Monteur", "Montage vidéo", "https://warlike-monteur.pages.dev/"),
        new("WarLike MISC", "Apprentissage musical", "https://warlike-misc.pages.dev/"),
        new("WarLike Radio", "Radios et émissions", "https://warlike-radio.pages.dev/"),
        new("WarLike Chat", "Salons et messages", "https://warlike-chat.pages.dev/"),
        new("WarLike Mail", "Messagerie", "https://warlike-mail.vikktor7.chatgpt.site/"),
        new("WarLike Server", "Infrastructure", "https://warlike-server.vikktor7.chatgpt.site/serveur"),
        new("WarLike PDF", "Outils PDF", "https://warlike-pdf.pages.dev/"),
        new("WarLike Crypte", "Coffre personnel", "https://warlike-crypte.pages.dev/"),
        new("WarLike Gaming", "Jeux et prototypes", "https://game-hub-v2.pages.dev/"),
        new("WarLike Browser", "Navigateur pour ordinateur", "https://warlike-browser.pages.dev/"),
        new("Extensions WarLike", "Catalogue d’extensions", "https://warlike-asset-stores.pages.dev/extensions.html"),
        new("WarLike OSA", "Projet Android · GitHub", "https://github.com/Motherlode94/WarLike-OSA"),
        new("WarLike OSW", "Projet Windows · GitHub", "https://github.com/Motherlode94/WarLike-OSW"),
        new("WarLike Android Hub", "Application Android", "https://warlike-android-hub.pages.dev/")
    };

    public static string CustomPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WarLikeOSW", "services.json");

    /// <summary>Seules les adresses http et https complètes sont ouvrables comme service.</summary>
    public static bool IsWebUrl(string? target) =>
        Uri.TryCreate(target, UriKind.Absolute, out Uri? uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
        !string.IsNullOrEmpty(uri.Host);

    private sealed class CustomService
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Url { get; set; }
    }

    /// <summary>
    /// Lit les liens personnels : un tableau JSON d'objets { "name", "description", "url" }.
    /// Les entrées sans nom ou dont l'adresse n'est pas http(s) sont ignorées.
    /// </summary>
    public static List<Entry> ParseCustom(string? json)
    {
        var result = new List<Entry>();
        if (string.IsNullOrWhiteSpace(json)) return result;
        try
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            };
            var items = JsonSerializer.Deserialize<List<CustomService?>>(json, options);
            foreach (var item in items ?? new List<CustomService?>())
            {
                if (result.Count >= MaxCustom) break;
                string name = (item?.Name ?? "").Trim();
                string url = (item?.Url ?? "").Trim();
                if (name.Length == 0 || !IsWebUrl(url)) continue;
                string description = (item?.Description ?? "").Trim();
                result.Add(new Entry(name, description.Length == 0 ? "Lien personnel" : description, url));
            }
        }
        catch (JsonException) { }
        return result;
    }

    public static List<Entry> LoadCustom(string? path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path)) return ParseCustom(File.ReadAllText(path));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return new List<Entry>();
    }

    /// <summary>Services par défaut suivis des liens personnels, sans adresse en double.</summary>
    public static List<Entry> Merge(IEnumerable<Entry> custom)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return Default.Concat(custom).Where(entry => seen.Add(entry.Target.TrimEnd('/'))).ToList();
    }
}
