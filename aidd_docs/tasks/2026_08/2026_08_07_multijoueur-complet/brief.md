# Brief consolidé — rendre Donjon réellement jouable à plusieurs

Source unique pour la rédaction de la spec. Rassemble : la demande de Jules, l'état vérifié du
dépôt au 2026-08-07, et les contraintes techniques établies et prouvées pendant la session.

## Demande

« Fix tous les potentiels bugs multijoueur », périmètre arbitré avec Jules le 2026-08-07 :
**tout le multijoueur** — socle, ennemis, niveaux, économie, points de vie, pseudos. Jules a
été averti que cela recouvre la feuille de route restante en entier et non une chasse aux
bugs ; il a confirmé ce périmètre.

Le vrai défaut à corriger, en une phrase : **deux joueurs voient aujourd'hui deux parties
différentes dès qu'un ennemi apparaît.** Chaque machine instancie et simule ses propres
ennemis, son propre dédale, ses propres vagues, et décide seule de l'issue du niveau.

## Contrainte technique dominante — à lire avant toute proposition

**`[Networked]` et `[Rpc]` sont inutilisables depuis l'assembly `Donjon.Runtime`.** Établi le
2026-08-07 en lisant `Fusion.Runtime.dll` avec Mono.Cecil :

- Le tisseur (`Assets/Photon/Fusion/CodeGen/Fusion.CodeGen.cs`) génère, pour chaque propriété
  `[Networked]`, un `ldfld` sur `NetworkBehaviour.Ptr` (lignes 715 et 2497) ; pour chaque
  `[Rpc]`, des accès à `NetworkBehaviour.InvokeRpc` et `NetworkBehaviour.ObjectIndex`
  (lignes 1123, 1380).
- Ces trois champs sont **`internal`**, et l'`InternalsVisibleTo` de `Fusion.Runtime.dll` ne
  liste que `Fusion.Unity.Tests`, `Fusion.Unity.Editor`, `Unity.Fusion.CodeGen`,
  `Fusion.Plugin`, `Fusion.Plugin.Json`, `Fusion.Runtime.Tests`. Ni `Assembly-CSharp`, ni
  `Fusion.Unity`, ni la nôtre. Le tisseur n'émet aucun `IgnoresAccessChecksTo`.
- Corroboration : `Fusion.Unity`, livrée en source, n'emploie elle-même **aucun** `[Networked]`
  ni `[Rpc]`. `NetworkTransform` marche parce qu'il vit dans la DLL précompilée, où `Ptr` est
  accessible.
- `Donjon.Runtime` est bien listée dans `AssembliesToWeave` : le tissage a lieu, c'est l'accès
  qui est refusé.

**Toute solution qui repose sur `[Networked]` ou `[Rpc]` est donc hors sujet et sera rejetée.**

### Les seuls canaux disponibles

1. `NetworkTransform` — y compris posé sur un Transform **enfant** du `NetworkObject`, où il
   réplique alors la pose locale. Porte aujourd'hui position et cap des avatars.
2. `INetworkInput` (`PlayerNetworkInput`) — ne va **que** du joueur vers l'hôte, jamais vers
   les autres clients.
3. `NetworkRunner.SendReliableDataToServer` / `SendReliableDataToPlayer` + le rappel
   `INetworkRunnerCallbacks.OnReliableDataReceived`, marqués par une `ReliableKey`. C'est de
   l'API publique ordinaire, sans tissage. Déjà employé par `Core/Net/AvatarGestureRelay.cs`.
4. `runner.Spawn` / `runner.Despawn` — hôte seul.
5. `runner.LoadScene` — hôte seul, les clients suivent.

## État vérifié du dépôt

### Ce qui est fait

1. **Jonction** : `NetworkLauncher` (Host Mode, code de salon), `SessionScreen` héberger/rejoindre,
   `GameSession.HasHostAuthority` adossé au runner.
2. **Avatars répliqués** : `PlayerMovement : NetworkBehaviour` simulé par l'hôte seul dans
   `FixedUpdateNetwork` (corps cinématique, glissement le long des murs par balayage de capsule),
   `PlayerSpawner.runner.Spawn` avec autorité d'entrée par joueur, `LocalInputSource` /
   `PlayerNetworkInput`, `SceneAvatar` qui efface l'exemplaire de scène, `PlayerNameplate`.
3. **Scènes** : `SceneLoader` passe par `runner.LoadScene` — seul l'hôte charge, les clients suivent.
4. **Gestes** (2026-08-07) : `AvatarGestureRelay` fait voyager coups, tours et souffle par le canal
   fiable ; `WeaponAnimator` et `PlayerPowerUps` les rejouent. **Non essayé en jeu par Jules.**

### Ce qui ne l'est pas — le travail

Aucun composant de `Assets/Scripts/Gameplay/` n'est un `NetworkBehaviour` en dehors de
`PlayerMovement`.

1. **Contenu des niveaux chez l'hôte** : tous les contrôleurs de niveau tournent partout et
   décident chacun de leur issue ; `WaveSpawner` ; les ennemis de tous les niveaux ;
   `AlienMaze.Generate(seed)` — la graine doit venir de l'hôte, le dédale du coffre-fort étant
   aujourd'hui différent sur chaque écran.
2. **Économie** : achats client vers l'hôte, `ProgressionState`, `Wallet`, `SaveRepository` chez
   l'hôte seul. **Pas par RPC ni `[Networked]`** — voir la contrainte ci-dessus.
3. **`PlayerHealth`** : `s_activePlayers`, `AllPlayersDowned` et la relève sont locaux.
4. **Pseudos** : ne voyagent pas (`GameSession.RefreshNetworkRoster`, `TODO(Fusion)`) ; les
   distants restent « Joueur N ».

### Exception voulue, décidée par Jules le 2026-08-06 — ne pas la « corriger »

Dans le dédale aux coffres, **la récolte est individuelle**. Chacun ouvre ses propres coffres, et
un coffre vidé ne disparaît que pour celui qui l'a ouvert (`Chest.Consume`, garde `IsLocal`). Ces
coffres n'ont donc pas à être répliqués — **le dédale, lui, si**.

## Contraintes de projet à respecter (CLAUDE.md et mémoire)

- **Interdiction absolue de lancer `Unity.exe -batchmode`** (refus explicite de Jules). La
  validation en jeu passe par l'éditeur qu'il ouvre lui-même. Ce qu'un agent peut vérifier seul :
  la compilation, en buildant des copies `zz_*.csproj` des `.csproj` générés avec `dotnet build`
  (les `.csproj` listent chaque fichier explicitement : y insérer les `<Compile Include>` des
  fichiers neufs, avec des `/`). Ne jamais builder ni modifier les `.csproj` d'origine.
- **Ne jamais créer, modifier ou supprimer un fichier `.meta` à la main.** Laisser Unity les
  générer.
- **Montage généré, pas cliqué** : scènes, hiérarchies UI, prefabs et liaisons sont construits par
  les scripts de `Assets/Scripts/Editor/`. Une liaison faite à la main est perdue à la prochaine
  régénération. Tout changement de prefab ou de scène passe donc par ces générateurs.
- **Piège du montage** : charger les assets **après** l'ouverture de la scène
  (`EditorSceneManager.OpenScene` décharge ce que plus rien ne retient ; un `ScriptableObject`
  chargé avant devient une référence morte qui s'écrit « None » sans erreur).
- **Séparation structurante** : toute la logique vit en C# pur dans `Core/`, les `MonoBehaviour`
  de `Gameplay/` ne sont que des façades. C'est ce qui rend la boucle testable en EditMode. Ne pas
  y remettre de dépendance à `UnityEngine` au-delà des types de valeur.
- **`GameSession` est l'unique point de mutation de l'état commun** (argent, paliers). Ne pas le
  court-circuiter : c'est lui qui rend le raccordement à Fusion possible.
- Conventions C# : champs privés `_camelCase`, statiques privés `s_camelCase`, const `PascalCase`,
  un seul type public par fichier, namespaces reflétant les dossiers. Documentation et
  commentaires en français, dans la voix du dépôt : dire pourquoi, pas quoi.
- Tests EditMode dans `Assets/Tests/EditMode/`, lancés depuis le Test Runner par Jules.

## Ce qui compte pour juger le résultat

Le critère de fond, à décliner en critères d'acceptation vérifiables : **deux joueurs d'une même
partie doivent voir le même monde** — les mêmes ennemis aux mêmes endroits avec les mêmes points
de vie, le même dédale, la même cagnotte, les mêmes paliers, la même issue de niveau au même
moment — et un client ne doit pouvoir s'attribuer ni argent, ni palier, ni victoire.
