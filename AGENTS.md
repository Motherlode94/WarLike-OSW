# Règles du dépôt — WarLike OSW

## Ce dépôt

Un espace de travail natif pour Windows (application WPF, C#) : il réunit les liens vers les services WarLike et les raccourcis d'applications des menus Démarrer. Ce n'est pas un système d'exploitation et il ne remplace pas Explorer. Le dépôt contient aussi sa page de présentation (`index.html`), seule chose publiée sur le web.

## Avant de proposer un changement

```sh
dotnet run --project tests/WarLikeOSW.Tests.csproj -c Release
dotnet publish WarLikeOSW.csproj -c Release -r win-x64 --self-contained false -o publish
```

## Interdit ici

- Présenter OSW comme un système d'exploitation, ou un service web comme une application installée (WL-HONEST-001).
- Lancer, installer ou télécharger quoi que ce soit sans geste explicite de l'utilisateur ; exécuter un raccourci dont la cible n'a pas été montrée.
- Demander des droits d'administrateur, modifier le registre ou le shell de Windows, ou se rendre difficile à désinstaller.
- Mettre un certificat, une clé de signature ou un mot de passe dans le dépôt : la signature passe par les secrets de la CI (`scripts/sign.ps1`).
- Publier sur le web autre chose que la page de présentation : `.assetsignore` exclut tout sauf `index.html`, `osw.png` et `_headers`.
- Ajouter un script à la page de présentation : sa politique est `default-src 'none'`.
- Effacer l'état enregistré de l'utilisateur (épingles, préférences) lors d'une mise à jour (WL-DATA-001).

## Autorisations

- Travail sur branche dédiée ; cinq pull requests ouvertes au plus (WL-PR-005).
- Ouvrir une PR, fusionner, modifier `main`, déployer ou toucher à Cloudflare : autorisation explicite du propriétaire (WL-PR-006).

## Règles communes

Ce dépôt suit la bible de production WarLike (dépôt `WarLike-Bible-`). Quand les capacités changent, le README et `<Version>` de `WarLikeOSW.csproj` changent dans la même PR (WL-WORK-004).
