---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Le navire pirate

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Net/
└── LevelStateAspect.cs          ✏️ aspects « poste tenu », « PV de coque », « étape », « phase de patron »

Assets/Scripts/Gameplay/Levels/Pirate/
├── ShipController.cs            ✏️ le navire n'est manœuvré que chez l'hôte ; sa pose est répliquée
├── ShipDeck.cs                  ✏️ le pont porte les joueurs quand sa pose vient du réseau
├── ShipHelm.cs                  ✏️ l'hôte attribue la barre ; le cap vient des intentions du pilote
├── ShipCannon.cs                ✏️ l'hôte attribue le poste et tire ; le boulet naît par NetSpawner
├── ShipHull.cs                  ✏️ les PV de coque sont décidés chez l'hôte et annoncés
├── ShipHullTint.cs              ✏️ la teinte suit les PV reçus
├── ShipCompass.cs               ✏️ le cap affiché vient de la pose répliquée
├── CannonBall.cs                ✏️ objet réseau ; l'impact est décidé chez l'hôte
├── CannonSkiff.cs               ✏️ chaloupes et tirs chez l'hôte
├── BoardingSkiff.cs             ✏️ l'abordage est déclenché chez l'hôte
├── PirateBoarder.cs             ✏️ l'assaillant ne monte à bord que chez l'hôte
├── PirateBoss.cs                ✏️ phases décidées chez l'hôte
├── GhostShipBoss.cs             ✏️ idem, spectres par NetSpawner
├── KrakenBoss.cs                ✏️ idem
├── KrakenTentacle.cs            ✏️ idem
├── MegalodonBoss.cs             ✏️ idem
├── LethalWater.cs               ✏️ la noyade est prononcée chez l'hôte
├── SeaFog.cs                    ✏️ la brume suit la graine du niveau
└── PirateLevelController.cs     ✏️ étapes et issue décidées chez l'hôte

Assets/Scripts/Editor/
├── EnemyPrefabBuilder.cs        ✏️ boulets, assaillants, spectres, patrons
└── LevelSceneBuilder.cs         ✏️ le niveau pirate référence des prefabs
```

## User Journey

```mermaid
flowchart TD
  A[Un joueur prend la barre] --> B[Sa touche part chez l hote par les intentions]
  B --> C[L hote lui attribue le poste et annonce]
  C --> D[Le cap du navire suit ses intentions]
  D --> E[La pose du navire est repliquee]
  E --> F[Le pont porte les joueurs sur les deux machines]
  G[Un joueur sert un canon] --> H[L hote tire et fait naitre le boulet]
  H --> I[Le boulet vole pareil sur les deux ecrans]
  I --> J[L hote prononce l impact et les degats]
```

## Tasks to do

### `0 bis)` Dette rapportée : le patron du colisée ne s'éveille pas chez le client

> Défaut introduit par la phase 3, repéré pendant la phase 4. `ColosseumLevelController.Update` sort d'emblée chez un non-hôte, si bien que `BeginBossFight` n'y est jamais atteint et que le patron d'arène reste éteint sur son écran. À corriger ici, la phase 3 étant close.

1. Ajouter un aspect `PatronEveille` à `LevelStateAspect` : l'hôte l'annonce, les autres machines éveillent leur patron.
2. Ne pas convertir les patrons en prefabs nés de l'hôte : ils sont référencés depuis la scène par le contrôleur, et les déraciner casserait cette liaison pour un gain nul.
3. Réappliquer l'annonce après le démarrage du contrôleur si elle est arrivée avant, comme la phase 4 l'a fait pour les salles et les phases.

### `0)` Les aspects du navire

> Comme en phase 4 : des aspects s'ajoutent, jamais un genre.

1. Ajouter à `LevelStateAspect` : le poste tenu et par qui, les PV de coque, l'étape du niveau, la phase du patron courant.
2. L'attribution d'un poste porte l'identifiant du joueur qui le tient, ou aucun quand il se libère : c'est le seul moyen pour une machine tierce de savoir qui est à la barre.

### `1)` Le navire, plateforme commune

> C'est la pièce la plus délicate du jeu : un support mobile qui porte des joueurs déjà répliqués. Une pose qui arrive par à-coups jette les joueurs à la mer.

1. Le navire n'est manœuvré que chez l'hôte ; sa pose voyage par réplication de transformation.
2. `ShipDeck` doit continuer de communiquer son élan aux joueurs quand la pose vient du réseau et non de la physique locale — c'est ce qui rend le saut praticable à bord.
3. Vérifier que l'élan conservé en quittant le pont fonctionne toujours : sans lui, tout saut à bord est mortel.

### `2)` Les postes

> Les postes sont des objets du monde, et c'est l'hôte qui décide qui les tient. Le chemin existe déjà : la touche d'interaction voyage dans les intentions.

1. `ShipHelm` et `ShipCannon` : l'attribution du poste est décidée chez l'hôte à partir des intentions reçues, et annoncée par le canal.
2. Le verrou de contrôle du joueur (`SetControlLocked`) est posé sur toutes les machines à l'annonce, pas seulement chez l'hôte.
3. Un poste se libère quand son tenant s'en va ou tombe, même si sa machine ne répond plus.

### `3)` Ce qui vole et ce qui monte à bord

1. Boulets, chaloupes, assaillants et spectres naissent par `NetSpawner` et passent par la fabrique de prefabs.
2. L'impact d'un boulet et les dégâts à la coque sont prononcés chez l'hôte, jamais chez un client.
3. `LethalWater` : la noyade est prononcée chez l'hôte, pour qu'un joueur ne se noie pas sur un seul écran.

### `4)` Les quatre patrons

1. Phases, motifs et invocations décidés chez l'hôte et annoncés ; joués partout.
2. La brume suit la suite de hasard du niveau, pour que les deux joueurs voient la même mer.

### `5)` Vérification

1. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
2. Écrire ce que Jules doit constater : la marche du navire, un joueur à la barre, un joueur au canon, un abordage, un patron.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                    |
| ---- | ---------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Le navire est au même endroit avec le même cap sur les deux écrans, et un joueur debout sur le pont avance avec lui sans glisser ni tomber. |
| 2    | Un joueur qui prend la barre est vu la tenant par son coéquipier, et un seul joueur à la fois peut la tenir.                               |
| 3    | Un boulet tiré part du même canon, suit la même trajectoire et frappe au même endroit sur les deux écrans.                                 |
| 4    | Les deux joueurs affrontent le même patron dans la même phase, avec les mêmes points de vie.                                              |
| 5    | Le niveau pirate reste jouable en solo et scène ouverte seule ; les assemblies compilent.                                                  |
