# WarLike OSW

WarLike OSW est un espace de travail natif pour Windows. Il réunit les liens vers les services WarLike et les raccourcis d'applications présents dans les menus Démarrer de l'utilisateur et du PC.

C'est une application WPF qui fonctionne sur Windows, pas un système d'exploitation autonome et elle ne remplace pas Explorer ou le système existant. Les services web s'ouvrent dans le navigateur.

## Fonctions

- **Recherche** insensible aux majuscules et aux accents, sur plusieurs mots, avec les meilleurs résultats en premier.
- **Favoris** : affichés en tête de liste avec une étoile.
- **Récents** : les six derniers éléments ouverts, accessibles en un clic.
- **Applications Windows** : raccourcis `.lnk`, `.url` et `.appref-ms` des menus Démarrer, avec leurs icônes, sans doublons ni désinstalleurs. La lecture se fait en arrière-plan.
- **Liens personnels** : ajoute tes propres services (voir plus bas).

| Raccourci | Action |
| --- | --- |
| `Ctrl+F` ou `Ctrl+K` | Aller à la recherche |
| `Entrée` | Ouvrir l'élément sélectionné (ou le premier résultat depuis la recherche) |
| `Flèche bas` | Passer de la recherche à la liste |
| `Ctrl+D` | Ajouter ou retirer des favoris |
| `F5` | Relire les menus Démarrer |
| `Échap` | Effacer la recherche |

Le clic droit sur un élément propose aussi d'ouvrir, de mettre en favori et de copier l'adresse.

## Données et liens personnels

Tout est stocké dans `%AppData%\WarLikeOSW\` :

- `state.json` : favoris et récents, géré par l'application.
- `services.json` : facultatif, à créer toi-même pour ajouter des liens à la liste des services.

```json
[
  { "name": "Mon site", "description": "Portfolio", "url": "https://example.org/" }
]
```

Seules les adresses `http` et `https` sont acceptées. Redémarre l'application après une modification.

## Installer

Télécharge `WarLikeOSW-Setup-…-x64.exe` depuis la [page des versions](https://github.com/Motherlode94/WarLike-OSW/releases) et lance-le. L'installateur contient le runtime .NET, ne demande pas de droits administrateur et ajoute OSW au menu Démarrer. La désinstallation se fait depuis les paramètres de Windows.

Tant que l'installateur n'est pas signé, Windows SmartScreen peut afficher un avertissement au premier lancement.

## Construire

Sur Windows avec .NET 8 SDK :

`dotnet publish WarLikeOSW.csproj -c Release -r win-x64 --self-contained false -o publish`

Exécuter `publish/WarLikeOSW.exe`. Cette version légère nécessite le runtime .NET Desktop 8 x64.

Pour l'installateur (Inno Setup 6.3 ou plus récent) :

```
dotnet publish WarLikeOSW.csproj -c Release -r win-x64 --self-contained true -o publish-installer
ISCC.exe /DAppVersion=0.3.0 installer\WarLikeOSW.iss
```

Le résultat est écrit dans `dist/`.

## Publier une version

1. Mettre à jour `<Version>` dans `WarLikeOSW.csproj`.
2. Pousser un tag du même numéro, par exemple `git tag v0.3.0 && git push origin v0.3.0`.

GitHub Actions construit alors l'installateur, le teste et crée la version GitHub avec l'installateur en pièce jointe. À chaque envoi de code, l'installateur est aussi disponible dans les artefacts du workflow.

## Signature

La signature demande un certificat de signature de code, à acheter auprès d'une autorité de certification : il n'y en a pas dans ce dépôt. Une fois le certificat obtenu au format `.pfx`, ajoute deux secrets dans les réglages GitHub du dépôt :

- `SIGN_PFX_BASE64` : le fichier `.pfx` encodé en base64 ;
- `SIGN_PFX_PASSWORD` : son mot de passe.

Le workflow signe alors l'application et l'installateur (`scripts/sign.ps1`). Sans ces secrets, l'étape est simplement ignorée. Cette étape n'a pas encore pu être essayée avec un vrai certificat.

## Tests

La logique (recherche, catalogue, lecture des menus Démarrer, favoris) se trouve dans `Core/` et ne dépend pas de WPF. Ses tests tournent sur Windows, Linux ou macOS, sans paquet externe :

`dotnet run --project tests/WarLikeOSW.Tests.csproj`

L'interface est testée sur Windows par `tests/smoke.ps1` : le script lance l'application, vérifie la fenêtre, les listes et la recherche, puis enregistre une capture d'écran. La CI l'exécute sur l'application réellement installée par l'installateur.

`powershell -File tests\smoke.ps1 -Exe publish\WarLikeOSW.exe`

## Page de présentation

`index.html` est la page servie sur [warlike-osw.pages.dev](https://warlike-osw.pages.dev/). L'icône se régénère avec `python scripts/make_icon.py`.

## Reste à faire

Obtenir un certificat de signature, et étendre le test de l'interface aux favoris et aux raccourcis clavier.

## Page de présentation et politique de sécurité

La page `index.html` est servie avec la politique de `_headers` : aucun script, rien d'un autre site. La version de l'application est celle de `WarLikeOSW.csproj` (`<Version>`).
