<p align="center"><img src="src/logo.png" width="96" alt=""></p>

# Multi-Roblox

Un launcher Windows pour jouer avec plusieurs comptes Roblox en même temps.

**[Télécharger Multi-Roblox.exe](../../releases/latest/download/Multi-Roblox.exe)** : un seul fichier, rien à installer.

*English: a Windows launcher to run several Roblox accounts side by side. Single .exe, no install. Available in English, French, Spanish, Portuguese and German: pick your language on first launch.*

## Ce que ça fait

- **Plusieurs comptes** : connecte-les une fois, puis lance-en un, une sélection ou tous.
- **Fenêtres en mosaïque** : les Roblox se rangent côte à côte, sans se superposer.
- **Accueil ou jeu** : ouvre l'accueil Roblox, un jeu récent, un favori, ou colle un lien ou un ID.
- **Réglages** : FPS max, qualité, sensibilité, volume et textures, avec un mode éco pour économiser la RAM. Ils servent seulement aux Roblox lancés depuis l'appli : ton Roblox normal garde les siens.
- **Roblox déjà ouvert** : l'appli peut ajouter un compte à côté sans fermer le premier.
- **Mot de passe** : il chiffre tes comptes sur ton PC, et l'appli se verrouille toute seule.
- **Mises à jour** : si tu dis oui au premier lancement, l'appli te prévient quand une nouvelle version sort et l'installe en un clic.
- **5 langues** : français, anglais, espagnol, portugais et allemand. Tu choisis au premier lancement, et tu peux changer en haut de l'appli.

## Utilisation

1. Télécharge `Multi-Roblox.exe` et ouvre-le. Il n'est pas signé, donc Windows peut afficher un avertissement : *Informations complémentaires*, puis *Exécuter quand même*.
2. Choisis ta langue.
3. Clique sur **+ Ajouter un compte** et connecte-toi sur la page roblox.com.
4. Clique sur **Lancer**.

Il faut Windows 10 ou 11 (64 bits) et Roblox installé. La page de connexion utilise WebView2, déjà présent sur Windows 11 et sur la plupart des Windows 10 ([sinon, il est ici](https://developer.microsoft.com/microsoft-edge/webview2/)).

## Tes comptes

- Tu te connectes sur la vraie page roblox.com. L'appli n'enregistre pas ton mot de passe.
- Elle garde ta session Roblox dans `%LOCALAPPDATA%\MultiRoblox\accounts.dat`, sur ton PC, chiffrée par Windows.
- Avec un mot de passe (bouton **Sécurité**), ce fichier est aussi chiffré en AES-256, avec une clé tirée du mot de passe (PBKDF2). L'appli n'enregistre pas ce mot de passe. Si tu l'oublies, il faut reconnecter tes comptes.
- Elle se verrouille alors après 10 minutes sans l'utiliser.
- Elle contacte les serveurs de Roblox, et GitHub seulement si tu acceptes d'être prévenu des mises à jour ou si tu en cherches une. GitHub voit alors ton adresse IP, comme quand tu visites un site. Tu peux changer d'avis sous le nom de l'appli, dans **Mises à jour**.
- Il n'y a pas de statistiques ni de serveur à nous.
- **Limites** : un virus déjà actif peut lire ce que tu tapes, ou lire les sessions pendant que l'appli est déverrouillée. Roblox et ton navigateur gardent aussi leur propre session, que l'appli ne protège pas. Si tu penses être piraté, change ton mot de passe Roblox et déconnecte toutes les sessions depuis un autre appareil.
- Ne partage jamais ta session Roblox : elle donne accès à ton compte.

Les détails sont dans la [politique de confidentialité](PRIVACY.md).

## Désinstaller

Ferme Roblox et l'appli, attends quelques secondes, puis supprime `Multi-Roblox.exe` et le dossier `%LOCALAPPDATA%\MultiRoblox`.

## Comment ça marche

Roblox utilise un mutex, `ROBLOX_singletonMutex`, pour n'autoriser qu'une fenêtre : son propriétaire se ferme quand un autre Roblox démarre. Multi-Roblox prend ce mutex à sa place, donc aucun Roblox ne se ferme. Un petit processus le garde tant qu'un Roblox est ouvert, même si tu fermes l'appli.

Si un Roblox était ouvert avant l'appli, elle ferme son handle `ROBLOX_singletonEvent`, comme on le ferait à la main dans Process Explorer.

Si tu choisis des réglages, l'appli les écrit dans les fichiers de Roblox juste avant un lancement, puis remet les tiens une fois Roblox démarré, et encore après sa fermeture. Sans réglage choisi, elle désactive seulement le plein écran, le temps du lancement. Le mode éco utilise uniquement des options de la [liste autorisée par Roblox](https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569).

## Compiler

Aucun outil à installer : le compilateur est fourni avec Windows.

```powershell
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

Pour publier une version, pousse un tag comme `v1.9` : GitHub compile le .exe et crée la release.

Pour ajouter une langue, complète les textes dans [src/Lang.cs](src/Lang.cs).

## Code signing policy

Les versions ne sont pas encore signées. Une demande est en préparation auprès de SignPath Foundation : voir la [code signing policy](CODE_SIGNING.md), qui explique aussi comment vérifier ton fichier.

## Avertissement

Projet non officiel, sans lien avec Roblox Corporation. Une mise à jour de Roblox peut casser l'appli. Respecte les conditions d'utilisation de Roblox et les règles des jeux sur les comptes multiples.

## Licence

[MIT](LICENSE). Les bibliothèques WebView2 incluses appartiennent à Microsoft : voir [THIRD-PARTY.md](THIRD-PARTY.md).
