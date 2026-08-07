---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Ménage, colisée et convoi passent à la fabrique

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Net/
├── NetMessageKind.cs            ✏️ ajoute le genre « EtatNiveau »
└── LevelStateAspect.cs          ✅ les aspects que porte un EtatNiveau, un par chose annoncée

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

### `0)` Le répertoire s'ouvre à l'état des niveaux

> Cette phase et les deux suivantes ont besoin d'annoncer des choses qu'aucun genre existant ne couvre. Ce point-ci fixe la forme une fois pour les trois ; les phases 4 et 5 n'ajouteront que des aspects.

1. Ajouter **un seul** genre `EtatNiveau` à `NetMessageKind`. Ne pas en créer un par niveau : le répertoire est un contrat de fil, il reste court et stable.
2. Créer `LevelStateAspect` : un octet par chose annonçable — numéro de vague, effectif restant, progression de route, PV de charrette, et de quoi étendre sans renuméroter l'existant.
3. Un message `EtatNiveau` porte l'aspect puis sa valeur ; un aspect inconnu est ignoré sans casser la lecture du reste du paquet.
4. **N'annoncer que l'indéductible.** Quand les objets comptés sont eux-mêmes répliqués, les deux machines comptent la même chose localement : aucun message. Réserver `EtatNiveau` à ce qu'un client ne peut pas déduire, typiquement parce que sa liste locale est vide par construction.

### `1)` Le ménage

> Un tas de poussière balayé chez l'un restait debout chez l'autre, et le compte de fin ne tombait jamais au même moment.

1. Les tas naissent de l'hôte par `NetSpawner`, comme les ennemis : le montage pose des **marqueurs d'emplacement** à la place des tas, ce qui préserve la disposition voulue sans inventer un second espace d'identifiants à côté de celui du simulateur.
2. N'accepter le balayage que chez l'hôte ; le tas consommé est repris par `NetSpawner.Despawn`, ce qui le fait disparaître partout sans message dédié.
3. `CleaningLevelController` compte les tas restants **localement sur chaque machine** : ils sont répliqués, donc les deux comptes concordent. Aucun `EtatNiveau` ici. Seule la conclusion du niveau reste prononcée par l'hôte.

### `2)` Le colisée

> Ici l'annonce est inévitable : chez un client, la liste du `WaveSpawner` est vide par construction, `WaveCleared` ne se déclenche donc jamais et le compte de vagues n'avance pas tout seul.

1. L'enchaînement des vagues est décidé chez l'hôte seul.
2. Le numéro de vague et l'effectif restant partent en `EtatNiveau`, aspects dédiés.
3. `ColosseumHud` affiche ce qu'il reçoit plutôt que ce qu'il compte.
4. Les modèles d'ennemis d'arène passent par la fabrique de prefabs.

### `3)` Le convoi

1. La charrette n'avance que chez l'hôte ; sa pose voyage par réplication de transformation.
2. Les joueurs portés par la charrette gardent son élan : vérifier que le support fonctionne encore quand la pose vient du réseau et non de la physique locale.
3. La progression sur la route et les PV de charrette partent en `EtatNiveau` : ils sont calculés chez l'hôte à partir de la présence d'assaillants, qu'un client ne peut pas arbitrer.
4. Les assauts sont déclenchés chez l'hôte ; les brigands passent par la fabrique de prefabs et naissent par `NetSpawner`, donc leur présence n'a rien à annoncer.

### `4)` Vérification

1. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
2. Écrire ce que Jules doit constater sur chacun des trois niveaux, écran contre écran.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                          |
| ---- | ------------------------------------------------------------------------------------------------------------------------------ |
| 0    | Un message d'aspect inconnu est ignoré sans empêcher la lecture des messages suivants du même paquet.                            |
| 1    | Un tas balayé par un joueur disparaît chez l'autre, et le niveau se conclut au même instant sur les deux écrans.                 |
| 2    | Les deux joueurs voient le même numéro de vague et les mêmes ennemis d'arène ; la vague suivante part au même moment pour les deux. |
| 3    | La charrette est au même endroit avec les mêmes points de vie sur les deux écrans, et un joueur monté dessus avance avec elle.    |
| 4    | Les trois niveaux restent jouables en solo et scène ouverte seule ; les trois assemblies compilent.                              |
