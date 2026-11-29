using WarLikeOSW.Core;

int passed = 0, failed = 0;
void Check(string name, bool ok)
{
    if (ok) passed++;
    else { failed++; Console.WriteLine("ÉCHEC : " + name); }
}

// --- Recherche ---
Check("normalise accents et casse", EntrySearch.Normalize("  Modélisation ") == "modelisation");
Check("normalise apostrophe typographique", EntrySearch.Normalize("l’écosystème") == "l'ecosystème".Replace("è", "e"));
Check("recherche vide accepte tout", EntrySearch.Score("", "WarLike Hub") > 0);
Check("recherche sans accent trouve l'accent", EntrySearch.Score("modelisation", "Outil", "Modélisation") > 0);
Check("recherche avec accent trouve sans accent", EntrySearch.Score("éngine", "WarLike Engine") > 0);
Check("tous les mots sont exigés", EntrySearch.Score("warlike zzz", "WarLike Hub") == 0);
Check("mots dans le désordre", EntrySearch.Score("hub warlike", "WarLike Hub") > 0);
Check("début de nom > début de mot", EntrySearch.Score("stu", "Studio One") > EntrySearch.Score("stu", "WarLike Studio"));
Check("début de mot > milieu de mot", EntrySearch.Score("eng", "WarLike Engine") > EntrySearch.Score("eng", "Challenge"));
Check("nom > description", EntrySearch.Score("jeux", "Jeux") > EntrySearch.Score("jeux", "Engine", "Création de jeux"));

var sample = new List<Entry>
{
    new("Zeta", "", "z"), new("Alpha", "", "a"), new("Beta", "contient alpha", "b")
};
var filtered = EntrySearch.Filter(sample, "alpha", t => false);
Check("filtre : meilleure correspondance d'abord", filtered.Count == 2 && filtered[0].Name == "Alpha" && filtered[1].Name == "Beta");
var withFavorite = EntrySearch.Filter(sample, "", t => t == "z");
Check("filtre : favoris en tête", withFavorite[0].Name == "Zeta" && withFavorite[0].Star == "★" && withFavorite[1].Name == "Alpha");

Check("initiale : mot distinctif", new EntryView(new Entry("WarLike Hub", "", "x"), false).Initial == "H");
Check("initiale : nom seul", new EntryView(new Entry("warlike", "", "x"), false).Initial == "W");
Check("initiale : accent et ponctuation", new EntryView(new Entry("  (échecs)", "", "x"), false).Initial == "É");
Check("initiale : aucun caractère utile", new EntryView(new Entry("--", "", "x"), false).Initial == "•");

// --- Catalogue ---
Check("catalogue : toutes les adresses sont valides", ServiceCatalog.Default.All(e => ServiceCatalog.IsWebUrl(e.Target)));
Check("catalogue : pas d'adresse en double", ServiceCatalog.Default.Select(e => e.Target).Distinct().Count() == ServiceCatalog.Default.Count);
Check("url : https accepté", ServiceCatalog.IsWebUrl("https://warlike-hub.pages.dev/"));
Check("url : fichier refusé", !ServiceCatalog.IsWebUrl("file:///C:/Windows/System32/cmd.exe"));
Check("url : chemin local refusé", !ServiceCatalog.IsWebUrl(@"C:\Windows\System32\cmd.exe"));
Check("url : javascript refusé", !ServiceCatalog.IsWebUrl("javascript:alert(1)"));
Check("url : vide refusé", !ServiceCatalog.IsWebUrl("") && !ServiceCatalog.IsWebUrl(null));

var custom = ServiceCatalog.ParseCustom("""
    [
      { "name": "Mon site", "url": "https://example.org/" },
      { "Name": "Sans adresse valide", "Url": "cmd.exe" },
      { "name": "", "url": "https://example.com/" },
      null,
      { "name": "Doublon du Hub", "description": "x", "url": "https://warlike-hub.pages.dev" },
    ]
    """);
Check("liens perso : entrées invalides ignorées", custom.Count == 2 && custom[0].Description == "Lien personnel");
Check("liens perso : json abîmé = liste vide", ServiceCatalog.ParseCustom("{ pas du json").Count == 0);
Check("liens perso : mauvais type = liste vide", ServiceCatalog.ParseCustom("{\"name\":\"x\"}").Count == 0);
var merged = ServiceCatalog.Merge(custom);
Check("fusion : doublon d'adresse retiré", merged.Count == ServiceCatalog.Default.Count + 1 && merged[^1].Name == "Mon site");

// --- Menu Démarrer ---
string temp = Path.Combine(Path.GetTempPath(), "osw-tests-" + Guid.NewGuid().ToString("N"));
string userMenu = Path.Combine(temp, "user");
string commonMenu = Path.Combine(temp, "common");
Directory.CreateDirectory(Path.Combine(userMenu, "Programs", "Jeux"));
Directory.CreateDirectory(Path.Combine(commonMenu, "Programs"));
void Touch(params string[] parts) => File.WriteAllText(Path.Combine(parts), "");
Touch(userMenu, "Programs", "Jeux", "Échecs.lnk");
Touch(userMenu, "Programs", "Bloc-notes.LNK");
Touch(userMenu, "Programs", "Site.url");
Touch(userMenu, "Programs", "Désinstaller Truc.lnk");
Touch(userMenu, "Programs", "Uninstall Truc.lnk");
Touch(userMenu, "Programs", "desktop.ini");
Touch(commonMenu, "Programs", "bloc-notes.lnk");
Touch(commonMenu, "Programs", "Calculatrice.lnk");

var apps = StartMenuScanner.Scan(new[] { userMenu, commonMenu, userMenu, Path.Combine(temp, "absent"), "" });
Check("scan : 4 applications, sans désinstalleurs ni fichiers étrangers",
    apps.Select(a => a.Name).SequenceEqual(new[] { "Bloc-notes", "Calculatrice", "Échecs", "Site" }));
Check("scan : le menu de l'utilisateur l'emporte sur le doublon", apps[0].Target.StartsWith(userMenu, StringComparison.Ordinal));
Check("scan : le sous-dossier sert de description", apps.Single(a => a.Name == "Échecs").Description == "Jeux");
Check("scan : description par défaut", apps.Single(a => a.Name == "Calculatrice").Description == "Application Windows");
Check("raccourci : extensions reconnues", StartMenuScanner.IsShortcut("a.lnk") && StartMenuScanner.IsShortcut("a.URL") && StartMenuScanner.IsShortcut("a.appref-ms"));
Check("raccourci : exe refusé", !StartMenuScanner.IsShortcut("a.exe") && !StartMenuScanner.IsShortcut(null));

// --- Favoris et récents ---
string statePath = Path.Combine(temp, "etat", "state.json");
var state = UserState.Load(statePath);
Check("état : vide au départ", state.Favorites.Count == 0 && state.Recents.Count == 0);
Check("état : ajout d'un favori", state.ToggleFavorite("https://a/") && state.IsFavorite("HTTPS://A/"));
state.ToggleFavorite("b");
Check("état : retrait d'un favori", !state.ToggleFavorite("b") && !state.IsFavorite("b"));
for (int i = 1; i <= UserState.MaxRecents + 3; i++) state.MarkOpened("app" + i);
state.MarkOpened("app" + (UserState.MaxRecents + 1));
Check("état : récents bornés, sans doublon, dernier en tête",
    state.Recents.Count == UserState.MaxRecents && state.Recents[0] == "app" + (UserState.MaxRecents + 1) && state.Recents.Distinct().Count() == state.Recents.Count);
Check("état : enregistrement", state.Save() && File.Exists(statePath) && !File.Exists(statePath + ".tmp"));
var reloaded = UserState.Load(statePath);
Check("état : relecture identique", reloaded.IsFavorite("https://a/") && reloaded.Favorites.Count == 1 && reloaded.Recents.SequenceEqual(state.Recents));
File.WriteAllText(statePath, "{ fichier abîmé");
Check("état : fichier abîmé = état vide", UserState.Load(statePath).Favorites.Count == 0);
File.WriteAllText(statePath, "{\"Favorites\":[null,\"\",\"x\"],\"Recents\":null}");
Check("état : valeurs nulles tolérées", UserState.Load(statePath).Favorites.SequenceEqual(new[] { "x" }));
Check("état : sans chemin, pas d'enregistrement", !UserState.Load(null).Save());

try { Directory.Delete(temp, recursive: true); } catch (IOException) { }

Console.WriteLine($"{passed} réussis, {failed} échoués");
return failed == 0 ? 0 : 1;
