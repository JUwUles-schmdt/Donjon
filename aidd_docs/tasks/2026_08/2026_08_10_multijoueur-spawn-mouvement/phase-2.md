---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Toutes les conduites passent au pas de simulation

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Gameplay/Levels/
├── Chess/ChessPiece.cs           ✏️ marche, charge, téléportation et dédoublement au pas de simulation
├── Cleaning/DustPile.cs          ✏️ elle ne marche pas, mais son décompte suit le même pas
├── Alien/AdaptiveAlien.cs        ✏️ idem
├── Alien/AlienBossPattern.cs     ✏️ idem
├── Vault/MazeStalker.cs          ✏️ sa ronde se décide au pas, sans quoi elle diverge au premier carrefour
└── Pirate/
    ├── PirateBoarder.cs          ✏️ idem
    ├── KrakenTentacle.cs         ✏️ idem
    ├── MegalodonBoss.cs          ✏️ idem
    ├── GhostShipBoss.cs          ✏️ idem
    ├── CannonSkiff.cs            ✏️ idem
    ├── BoardingSkiff.cs          ✏️ idem
    ├── CannonBall.cs             ✏️ le boulet porte une pose répliquée, il vole donc au pas
    └── ShipController.cs         ✏️ le navire est le plus gros mobile du jeu, et le plus visible

Assets/Scripts/Editor/
└── LevelSceneBuilder.cs          ✏️ la pompe est posée sur le navire et sur les mobiles de scène
```

## User Journey

```mermaid
flowchart TD
  A[Un joueur prend la barre] --> B[L hote applique la manoeuvre au pas]
  B --> C[La pose du navire est captee par le NetworkTransform]
  C --> D[Le navire avance sur les deux ecrans]
  E[Une vague parait] --> F[Chaque conduite est jouee au meme pas chez l hote]
  F --> G[Les deux joueurs voient la meme vague au meme endroit]
```

## Tasks to do

### `1)` Les conduites de créature

> Le même geste que le rat de la phase 1, répété. Ce qui compte n'est pas la conversion, c'est de ne rien changer d'autre en passant.

1. Chaque conduite listée passe son corps d'`Update` dans `Simulate(float delta)` et perd son `Update`.
2. Tout `Time.deltaTime` du corps devient le `delta` reçu. En rater un donne une conduite qui tourne à la mauvaise cadence, ce qui ne se voit pas tout de suite et se paie en équilibrage.
3. Les gardes d'autorité existantes ne bougent pas. Une conduite qui ne décide pas aujourd'hui ne doit pas se mettre à décider.
4. Les minuteries de conduite — délai entre deux coups, annonce d'un coup, secondes de charge — comptent désormais en temps de simulation. C'est ce qui les rend identiques sur les deux machines ; le vérifier plutôt que le supposer.

### `2)` Le navire

> C'est la pièce la plus visible et la plus délicate : un support mobile qui porte des joueurs déjà répliqués.

1. `ShipController` applique sa manœuvre au pas de simulation, sous la garde `HasAuthority` qu'il porte déjà.
2. `ObserveWay` reste dans `Update` : c'est une lecture de ce qui arrive, à la cadence de l'affichage, et elle n'a rien à décider.
3. Vérifier que `ShipDeck` communique toujours son élan aux joueurs quand la pose du navire vient du réseau : sans lui, tout saut à bord est mortel.

### `3)` Le montage

1. La pompe est posée par le montage sur le navire et sur tout mobile de scène porteur d'une pose répliquée.
2. Régénérer les scènes par le menu, et constater qu'aucune référence n'est retombée à « None » — le piège documenté du dépôt.

### `4)` Vérification

1. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
2. Lister à Jules, niveau par niveau, ce qu'il doit voir bouger.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                                       |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Dans chaque niveau joué seul, les ennemis se déplacent et frappent exactement comme avant : mêmes vitesses, mêmes délais, même difficulté ressentie.      |
| 2    | À deux, le navire avance et vire, il est au même endroit avec le même cap sur les deux écrans, et un joueur debout sur le pont avance avec lui sans glisser. |
| 3    | Les scènes régénérées ne contiennent aucune référence vide, et le montage est reproductible d'un coup de menu.                                            |
| 4    | Les assemblies compilent, et à deux joueurs **tous** les ennemis de tous les niveaux se déplacent, au même endroit sur les deux écrans.                    |
