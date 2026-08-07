---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Ennemis répliqués — la fabrique et un niveau pilote

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Net/
├── NetSpawner.cs                ✅ l'hôte fait naître et reprend ; les clients suivent
└── NetMessageKind.cs            ✏️ genres « état d'ennemi » et « ennemi vaincu »

Assets/Scripts/Gameplay/Combat/
├── NetworkedEnemy.cs            ✅ marque un ennemi répliqué ; porte son identité réseau
├── EnemyHealth.cs               ✏️ dégâts appliqués par l'hôte seul, PV annoncés aux autres
├── EnemyStance.cs               ✏️ posture décidée par l'hôte, annoncée
├── EnemyTelegraph.cs            ✏️ l'annonce d'attaque suit la posture reçue
├── WaveSpawner.cs               ✏️ passe par NetSpawner et par la suite de hasard du niveau
└── TeamScaling.cs               ✏️ lit l'effectif de la session, pas les avatars locaux

Assets/Scripts/Gameplay/Levels/Hunt/
├── Rat.cs                       ✏️ ne se déplace et ne mord que chez l'hôte
└── RatHuntLevelController.cs    ✏️ compte les rats de l'hôte

Assets/Scripts/Editor/
├── EnemyPrefabBuilder.cs        ✅ transforme les modèles de scène en prefabs réseau
├── LevelSceneBuilder.cs         ✏️ le niveau pilote référence des prefabs, plus des modèles
└── ProjectSetupMenu.cs          ✏️ génère les prefabs d'ennemis avant les scènes

Assets/Prefabs/Enemies/          ✅ les prefabs générés (écrits par script, jamais à la main)
```

## User Journey

```mermaid
flowchart TD
  A[Le niveau demande une vague] --> B{NetworkAuthority.IsHost ?}
  B -->|non| C[Rien : il attend]
  B -->|oui| D[NetSpawner choisit le modele via la suite du niveau]
  D --> E[runner.Spawn du prefab d ennemi]
  E --> F[NetworkTransform porte pose et cap]
  F --> G[Le rat apparait au meme endroit chez tous]
  H[Un joueur frappe] --> I[Les degats partent chez l hote]
  I --> J[EnemyHealth de l hote retranche]
  J --> K[Message PV + vaincu sur le canal]
  K --> L[Barres de vie identiques, disparition simultanee]
```

## Tasks to do

### `1)` La fabrique de prefabs d'ennemis

> `runner.Spawn` n'accepte qu'un prefab enregistré, alors que le jeu recopie des modèles parqués à `y = -50` dans la scène. C'est le verrou de toute la suite.

1. Créer `EnemyPrefabBuilder` dans `Editor/`, qui reprend chaque constructeur de modèle existant et en écrit un prefab sous `Assets/Prefabs/Enemies/`.
2. Poser sur chaque prefab un objet réseau et la réplication de transformation, comme le fait déjà `PrefabBuilder` pour l'avatar.
3. Charger tout asset **après** l'ouverture de la scène de travail, jamais avant : un asset chargé trop tôt devient une référence morte qui s'écrit « None » sans erreur.
4. Ne jamais écrire de fichier de métadonnées : laisser l'éditeur les produire.
5. Brancher la génération dans `ProjectSetupMenu`, avant la construction des scènes qui les référencent.

### `2)` Le service de naissance

> Un seul endroit sait que l'hôte crée et que les autres suivent.

1. `NetSpawner` : `Spawn(prefab, position, rotation)` sans effet ailleurs que chez l'hôte, et `Despawn(objet)` de même.
2. Hors ligne, retomber sur une instanciation ordinaire : le solo et une scène ouverte seule doivent continuer de peupler leurs niveaux.
3. Tenir la liste de ce qui a été créé pour le niveau en cours, et tout reprendre au changement de scène.

### `3)` L'ennemi ne vit qu'une fois

> Une intelligence qui tourne partout produit deux trajectoires différentes.

1. `NetworkedEnemy` : porte l'identité réseau de l'ennemi et répond « me simule-t-on ici ? » via `NetworkAuthority`.
2. Encadrer le déplacement et l'attaque de `Rat` par cette question ; chez un client, le rat ne bouge que par la pose reçue.
3. `EnemyHealth` : n'accepte les dégâts que chez l'hôte ; y retranche les PV ; annonce PV et mise à mort par le canal.
4. Chez un client, `EnemyHealth` n'applique que ce qu'il reçoit ; sa barre de vie suit sans jamais décider.
5. `EnemyStance` et `EnemyTelegraph` : posture et annonce d'attaque décidées chez l'hôte, jouées partout — c'est ce qui permet d'esquiver ce qu'on voit venir.

### `4)` La vague vient d'un seul endroit

1. `WaveSpawner` passe par `NetSpawner` et tire son modèle dans la suite de hasard du niveau, non dans `UnityEngine.Random`.
2. `TeamScaling` lit l'effectif de la session plutôt que le nombre d'avatars présents sur cette machine.
3. `RatHuntLevelController` compte les rats vivants de l'hôte, et ne conclut rien chez un client.

### `5)` Vérification

1. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
2. Écrire dans le compte rendu ce que Jules doit constater, écran contre écran, sur la chasse aux rats.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                          |
| ---- | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Relancer le montage complet du projet reproduit les prefabs d'ennemis et les scènes qui les référencent, sans qu'aucune liaison soit à refaire à la main. |
| 2    | En solo et dans une scène ouverte seule, les ennemis apparaissent comme avant ce chantier.                                                       |
| 3    | Deux joueurs voient le même rat au même endroit ; frappé par l'un, il perd les mêmes points de vie sur les deux écrans et disparaît chez les deux à sa mort. |
| 4    | Une vague lâchée en partie contient les mêmes ennemis dans le même ordre sur les deux machines.                                                   |
| 5    | Les trois assemblies compilent sans erreur.                                                                                                     |
