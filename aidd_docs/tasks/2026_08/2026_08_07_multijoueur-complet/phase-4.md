---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Échecs, alien et chambre forte

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Net/
└── LevelStateAspect.cs          ✏️ aspects « salle ouverte », « résistance de l'alien », « phase du patron »

Assets/Scripts/Gameplay/Levels/Chess/
├── ChessPiece.cs                ✏️ déplacements, pouvoirs et dédoublement chez l'hôte
├── ChessAbility.cs              ✏️ le pouvoir se joue partout, se décide chez l'hôte
├── ChessRoom.cs                 ✏️ la composition d'une salle vient de la suite du niveau
└── ChessLevelController.cs      ✏️ l'ouverture des salles est annoncée

Assets/Scripts/Gameplay/Levels/Alien/
├── AdaptiveAlien.cs             ✏️ l'adaptation est décidée chez l'hôte et annoncée
├── AlienBossPattern.cs          ✏️ la phase courante vient de l'hôte
├── AlienMaze.cs                 ✏️ le tracé descend de la graine de partie
└── AlienLevelController.cs      ✏️ la progression est décidée chez l'hôte

Assets/Scripts/Gameplay/Levels/Vault/
├── MazeStalker.cs               ✏️ le rôdeur ne chasse que chez l'hôte
├── Chest.cs                     ✏️ inchangé dans sa règle : récolte individuelle, mais pose commune
└── VaultLevelController.cs      ✏️ dédale, coffres et trésor posés depuis la graine

Assets/Scripts/UI/
├── ChessPieceHud.cs             ✏️ affiche l'état reçu
└── AlienVitalsHud.cs            ✏️ affiche l'état reçu

Assets/Scripts/Editor/
├── EnemyPrefabBuilder.cs        ✏️ pièces d'échecs, aliens, rôdeur
└── LevelSceneBuilder.cs         ✏️ ces trois niveaux référencent des prefabs

Assets/Tests/EditMode/
└── AlienMazeSeedTests.cs        ✅ même graine, même tracé
```

## User Journey

```mermaid
flowchart TD
  A[Entree dans la chambre forte] --> B[La graine du niveau donne le trace]
  B --> C[Le meme dedale est bati sur chaque machine]
  C --> D[L hote pose coffres et tresor par NetSpawner]
  D --> E[Chacun voit les memes coffres au meme endroit]
  E --> F{Un joueur ouvre un coffre}
  F --> G[Il disparait pour lui seul : recolte individuelle]
  H[Le rodeur chasse] --> I[Chez l hote seul]
  I --> J[Sa pose voyage : meme menace pour tous]
```

## Tasks to do

### `1)` Le dédale identique

> Le tracé diffère aujourd'hui sur chaque écran, ce qui rend le niveau injouable à plusieurs.

1. `AlienMaze.Generate` reçoit sa graine de la suite du niveau plutôt que de l'horloge.
2. `VaultLevelController` bâtit le dédale depuis cette graine sur **chaque** machine : le tracé est reproduit, non transmis.
3. Coffres et trésor sont posés par l'hôte via `NetSpawner`, pour que leurs emplacements soient les mêmes sans dépendre d'un second tirage.
4. Ajouter un test EditMode : deux tracés bâtis avec la même graine sont identiques, deux graines différentes donnent deux tracés.

### `2)` La récolte reste individuelle

> C'est l'exception voulue par Jules. Elle doit survivre à cette phase, et être commentée pour qu'on ne la corrige pas plus tard par réflexe.

1. Ne pas répliquer l'ouverture d'un coffre : `Chest.Consume` garde son comportement local.
2. Écrire en tête de `Chest` pourquoi ce composant est délibérément à contre-courant du reste du chantier.

### `0)` Les aspects de ces trois niveaux

> Le genre `EtatNiveau` existe depuis la phase 3 ; il ne s'agit ici que d'y ajouter des aspects, jamais un genre.

1. Ajouter à `LevelStateAspect` : l'ouverture d'une salle d'échecs, la résistance courante de l'alien, la phase du patron.
2. Ne rien ajouter pour ce qui se déduit : les pièces, les aliens et le rôdeur étant répliqués, leur nombre et leur position se lisent localement.

### `3)` Les échecs

1. Déplacements, pouvoirs et dédoublement des pièces décidés chez l'hôte ; les pièces créées passent par `NetSpawner`.
2. La composition d'une salle vient de la suite du niveau, pour que les deux joueurs affrontent les mêmes pièces.
3. L'ouverture d'une salle est annoncée par le canal ; aucun client ne l'ouvre de lui-même.

### `4)` L'alien

1. L'adaptation de l'alien — ce à quoi il devient résistant — est décidée chez l'hôte et annoncée : sans cela, deux joueurs frapperaient une créature aux résistances différentes.
2. La phase du patron et ses motifs d'attaque viennent de l'hôte.
3. Le rôdeur du dédale ne chasse que chez l'hôte ; sa pose voyage.

### `5)` Vérification

1. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
2. Écrire ce que Jules doit constater sur les trois niveaux.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                  |
| ---- | -------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Deux joueurs entrés dans la chambre forte parcourent le même dédale, avec les coffres et le trésor aux mêmes endroits.                   |
| 2    | Un coffre ouvert par un joueur disparaît pour lui seul et reste ouvrable par son coéquipier.                                             |
| 3    | Les deux joueurs affrontent les mêmes pièces d'échecs, qui se déplacent de la même façon, et les salles s'ouvrent au même moment.        |
| 4    | L'alien présente les mêmes résistances et la même phase de patron sur les deux écrans ; le rôdeur est au même endroit chez les deux.     |
| 5    | Les trois niveaux restent jouables en solo et scène ouverte seule ; les assemblies compilent et le test de graine passe.                 |
