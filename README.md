# WarLike OSW

WarLike OSW est un espace de travail natif pour Windows. Il réunit les liens vers les services WarLike et les raccourcis d'applications présents dans les menus Démarrer de l'utilisateur et du PC.

C'est une application WPF qui fonctionne sur Windows, pas un système d'exploitation autonome et elle ne remplace pas Explorer ou le système existant. Les services web s'ouvrent dans le navigateur.

## Fonctions

- **Recherche** insensible aux majuscules et aux accents, sur plusieurs mots, avec les meilleurs résultats en premier.
- **Favoris** : affichés en tête de liste avec une étoile.
- **Récents** : les six derniers éléments ouverts, accessibles en un clic.
- **Applications Windows** : raccourcis `.lnk`, `.url` et `.appref-ms` des menus Démarrer, sans doublons ni désinstalleurs. La lecture se fait en arrière-plan.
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

## Construire

Sur Windows avec .NET 8 SDK :

`dotnet publish WarLikeOSW.csproj -c Release -r win-x64 --self-contained false -o publish`

Exécuter `publish/WarLikeOSW.exe`. La version ci-dessus nécessite le runtime .NET Desktop 8 x64. GitHub Actions lance les tests puis produit un dossier téléchargeable pour les essais.

## Tests

La logique (recherche, catalogue, lecture des menus Démarrer, favoris) se trouve dans `Core/` et ne dépend pas de WPF. Ses tests tournent sur Windows, Linux ou macOS, sans paquet externe :

`dotnet run --project tests/WarLikeOSW.Tests.csproj`

## Reste à faire

L'installateur, la signature, les icônes des applications et les tests de l'interface sur un PC réel.
