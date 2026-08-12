---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Le pont sonore, du montage au jeu

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
└── Assets/
    ├── Scripts/
    │   ├── Gameplay/Audio/
    │   │   ├── SoundDirector.cs      ✅ joue un rôle à un endroit, sur un vivier d'AudioSource
    │   │   └── SoundListenerRig.cs   ✅ l'oreille : un seul AudioListener, sur l'avatar local
    │   ├── Editor/
    │   │   ├── SoundDresser.cs       ✅ résout rôle → clips, par catalogue puis par convention
    │   │   ├── CatalogBuilder.cs     ✏️ BuildSoundCatalog, sur le modèle de BuildArtCatalog
    │   │   ├── SceneBuilder.cs       ✏️ pose le directeur dans chaque scène et lui lie le catalogue
    │   │   └── ProjectSetupMenu.cs   ✏️ le montage bâtit le catalogue de sons ; entrée de rafraîchissement
    │   ├── Gameplay/Combat/
    │   │   ├── EnemyHealth.cs        ✏️ coup encaissé et mort d'une créature
    │   │   └── EnemyTelegraph.cs     ✏️ l'annonce d'un coup s'entend autant qu'elle se voit
    │   ├── Gameplay/Player/
    │   │   ├── PlayerHealth.cs       ✏️ coup encaissé par le joueur
    │   │   ├── PlayerWeapon.cs       ✏️ geste d'arme, et l'impact quand il touche
    │   │   └── PlayerMovement.cs     ✏️ les pas, à la cadence, au sol seulement
    │   ├── Gameplay/Levels/Vault/Chest.cs   ✏️ l'ouverture du coffre
    │   └── UI/ShopPanel.cs           ✏️ l'achat en boutique
    └── Tests/EditMode/
        └── SoundDirectorContractTests.cs ✅ le contrat du directeur, sans scène
```

## User Journey

```mermaid
flowchart TD
  A[L'hote decide : l'ennemi tombe] --> B[EnnemiVaincu part sur le fil, comme aujourd'hui]
  B --> C[Chaque machine applique le fait localement]
  C --> D[Le declencheur local demande le role au SoundDirector]
  D --> E{Le catalogue a-t-il des clips ?}
  E -- non --> F[Silence]
  E -- oui --> G[Un AudioSource libre du vivier, place au point du fait]
  G --> H[Chaque joueur l'entend une fois, attenue par la distance]
```

## Tasks to do

### `1)` Le directeur de sons

> Le seul endroit du jeu qui joue quelque chose.

1. `SoundDirector` : `MonoBehaviour` posé une fois par scène par le montage, portant une référence sérialisée au `SoundCatalog` et un `SoundMix`.
2. Un **vivier d'`AudioSource`** créé à l'éveil, de taille fixe, réemployé en rond. Ne jamais instancier un `GameObject` par son : une salle de rats en produirait des dizaines par seconde.
3. `Play(string role, Vector3 position)` : résout l'entrée, tire une variante, place une source libre au point, règle `spatialBlend = 1`, la portée et le volume donnés par `SoundMix`, puis joue. Rôle inconnu ou sans clip → ne rien faire, **sans journaliser** : le silence est l'état ordinaire, et une plainte par pas noierait la console.
4. `Play(string role)` sans position pour ce qui n'a pas de lieu (achat, fin de niveau) : `spatialBlend = 0`.
5. Accès statique par instance de scène, sur le modèle de ce que le dépôt fait déjà pour ses singletons de scène. Une absence de directeur ne doit jamais faire tomber un déclencheur : chaque appel doit survivre à un directeur nul.

### `2)` L'oreille

> Un seul `AudioListener` par scène, sinon Unity se plaint et le son devient faux.

1. `SoundListenerRig` : garantit que l'`AudioListener` est sur l'avatar **local** et sur lui seul, et qu'aucun autre n'existe dans la scène.
2. En multijoueur, les avatars distants n'en portent pas. Se raccorder à ce qui distingue déjà le joueur local (voir `SceneAvatar`, `LocalAvatar`, `PlayerSpawner`) plutôt que d'inventer un second critère.

### `3)` Le catalogue au montage

> Comme l'art : généré, rejouable, jamais écrasé.

1. `CatalogBuilder.BuildSoundCatalog` : charge ou crée `Assets/Settings/SoundCatalog.asset`, appelle `Refresh(SoundRoles.All)`, journalise les orphelins. **Calquer `BuildArtCatalog`**, y compris sa façon de sauver.
2. `SoundDresser` (Editor) : résout les clips d'un rôle, catalogue d'abord, puis convention de nom `Assets/Audio/Sfx/<Rôle>.<ext>` et ses variantes numérotées `<Rôle>1`, `<Rôle>2`… Extensions : `.ogg`, `.wav`, `.mp3`, `.aiff`. Par chemin direct, jamais par recherche dans la base — même raison que pour `ArtDresser.FindByConvention`.
3. `ProjectSetupMenu` : bâtir le catalogue de sons dans `SetupProject`, et ajouter `Donjon > Rafraîchir le catalogue de sons`, jumelle de celle de l'art. Compléter la ligne de bilan.
4. `SceneBuilder` : poser le directeur dans chaque scène et **lier le catalogue après l'ouverture de la scène**, par `CatalogBuilder.Load`. C'est le piège que `CLAUDE.md` documente et que le dépôt a déjà payé : un catalogue chargé avant l'ouverture s'écrit « None » sans erreur, et donne un jeu muet qu'aucun message n'explique.

### `4)` Les déclencheurs

> Se brancher sur le fait, là où il est déjà appliqué localement.

1. Repérer, dans chaque fichier de la projection, l'endroit exact où le fait est **appliqué sur chaque machine** — et non celui où l'hôte le décide. Pour les créatures, c'est le chemin qu'empruntent `EtatEnnemi` et `EnnemiVaincu` en arrivant.
2. Ajouter un appel au directeur, et rien d'autre : aucune variable de jeu lue autrement, aucun ordre d'exécution changé, aucun retour de méthode modifié. Un déclencheur qui change le déroulé du combat casse le critère « la partie se déroule exactement comme avant ».
3. Les pas (`PlayerMovement`) : à la cadence, au sol seulement, et **pour le seul avatar local** si les pas distants doivent rester discrets — trancher en relisant comment le dépôt distingue déjà local et distant, et le dire en commentaire.
4. Ne créer **aucun** genre de `NetMessageKind`. Si un fait paraît en réclamer un, s'arrêter et signaler : c'est le signe qu'on s'est branché du mauvais côté du fil.

### `5)` Tests et compilation

1. `SoundDirectorContractTests` : ce qui se teste sans scène — la résolution d'un rôle inconnu ne lève rien, un rôle sans clip reste silencieux, la retombée sur le rôle générique fonctionne, le vivier tourne sans déborder.
2. Tous les tests EditMode existants restent verts.
3. Compiler les trois assemblies par les copies `zz_*.csproj` avec `dotnet`. Aucun `.meta` touché.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                                        |
| ---- | -------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Un rôle sans clip ne produit ni son ni message ; cent sons demandés d'affilée ne créent aucun objet nouveau ; un directeur absent ne fait tomber aucun appelant. |
| 2    | Une scène jouée ne porte qu'un seul `AudioListener`, et il est sur l'avatar du joueur qui regarde.                                                          |
| 3    | Relancer le montage deux fois de suite donne le même catalogue de sons, le même directeur, et une liaison de catalogue non vide dans chaque scène.          |
| 4    | Chaque fait de la spec déclenche son rôle une fois ; aucun genre de message réseau n'a été ajouté ; aucune valeur d'équilibrage n'a bougé dans le diff.     |
| 5    | Les tests nouveaux et anciens passent, les trois assemblies compilent.                                                                                      |
