---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Ménage, colisée et convoi passent à la fabrique

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Gameplay/Levels/Cleaning/
├── DustPile.cs                  ✏️ un tas balayé l'est pour tous ; l'hôte en décide
└── CleaningLevelController.cs   ✏️ compte les tas restants chez l'hôte

Assets/Scripts/Gameplay/Levels/Colosseum/
└── ColosseumLevelController.cs  ✏️ enchaîne les vagues chez l'hôte, annonce le numéro de vague

Assets/Scripts/Gameplay/Levels/Convoy/
├── ConvoyCart.cs                ✏️ la charrette avance chez l'hôte, sa pose est répliquée
└── ConvoyLevelController.cs     ✏️ progression et assauts décidés chez l'hôte

Assets/Scripts/Editor/
├── EnemyPrefabBuilder.cs        ✏️ ajoute brigands et ennemis d'arène
└── LevelSceneBuilder.cs         ✏️ ces trois niveaux référencent des prefabs

Assets/Scripts/UI/
├── ColosseumHud.cs              ✏️ affiche le numéro de vague reçu
├── ConvoyHud.cs                 ✏️ affiche la progression reçue
└── ConvoyCartHud.cs             ✏️ affiche les PV de charrette reçus
```

## User Journey

```mermaid
flowchart TD
  A[Colisee : vague nettoyee] --> B{Hote ?}
  B -->|non| C[Attend l annonce]
  B -->|oui| D[Lache la vague suivante]
  D --> E[Message numero de vague]
  E --> F[Les deux ecrans affichent la meme vague]
  G[Convoi : la charrette avance] --> H[L hote seul la deplace]
  H --> I[NetworkTransform porte sa pose]
  I --> J[Message progression et PV]
  J --> K[Les deux HUD affichent la meme chose]
```

## Tasks to do

### `1)` Le ménage

> Un tas de poussière balayé chez l'un restait debout chez l'autre, et le compte de fin ne tombait jamais au même moment.

1. Convertir les tas en objets répliqués nés par `NetSpawner`, ou les faire reconnaître par un identifiant stable posé au montage s'ils sont fixes dans la scène.
2. N'accepter le balayage que chez l'hôte ; annoncer le tas consommé par le canal.
3. `CleaningLevelController` ne compte que chez l'hôte, et annonce le compte restant pour l'affichage.

### `2)` Le colisée

1. L'enchaînement des vagues est décidé chez l'hôte seul ; le numéro de vague et l'effectif restant sont annoncés.
2. `ColosseumHud` affiche ce qu'il reçoit plutôt que ce qu'il compte.
3. Les modèles d'ennemis d'arène passent par la fabrique de prefabs.

### `3)` Le convoi

1. La charrette n'avance que chez l'hôte ; sa pose voyage par réplication de transformation.
2. Les joueurs portés par la charrette gardent son élan : vérifier que le support fonctionne encore quand la pose vient du réseau et non de la physique locale.
3. Les assauts, la progression et les PV de charrette sont décidés chez l'hôte et annoncés.
4. Les brigands passent par la fabrique de prefabs.

### `4)` Vérification

1. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
2. Écrire ce que Jules doit constater sur chacun des trois niveaux, écran contre écran.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                          |
| ---- | ------------------------------------------------------------------------------------------------------------------------------ |
| 1    | Un tas balayé par un joueur disparaît chez l'autre, et le niveau se conclut au même instant sur les deux écrans.                 |
| 2    | Les deux joueurs voient le même numéro de vague et les mêmes ennemis d'arène ; la vague suivante part au même moment pour les deux. |
| 3    | La charrette est au même endroit avec les mêmes points de vie sur les deux écrans, et un joueur monté dessus avance avec elle.    |
| 4    | Les trois niveaux restent jouables en solo et scène ouverte seule ; les trois assemblies compilent.                              |
