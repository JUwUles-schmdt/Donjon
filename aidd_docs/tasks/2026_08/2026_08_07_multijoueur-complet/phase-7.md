---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: L'issue du niveau décidée une seule fois

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Flow/
├── LevelController.cs           ✏️ ReportSuccess/ReportFailure n'aboutissent que chez l'hôte
├── GameFlowController.cs        ✏️ l'issue, la récompense et le retour au hub viennent de l'hôte
├── LevelReadiness.cs            ✏️ la préparation est recensée par l'hôte
└── SceneLoader.cs               ✏️ inchangé sauf garde : un client ne charge jamais de lui-même

Assets/Scripts/Core/Net/
└── NetMessageKind.cs            ✏️ genres « issue de niveau », « niveau lancé », « prêt »

Assets/Scripts/UI/
├── LevelOutcomeHud.cs           ✏️ affiche l'issue reçue
├── LevelSelectionPanel.cs       ✏️ seul l'hôte peut lancer ; le client voit le choix de l'hôte
└── LevelOfferCard.cs            ✏️ l'offre affichée vient de l'hôte
```

## User Journey

```mermaid
flowchart TD
  A[L hote tire trois niveaux depuis la graine] --> B[Message offre a tous]
  B --> C[Les deux ecrans montrent les memes trois cartes]
  D[L hote lance un niveau] --> E[runner.LoadScene : tous suivent]
  E --> F[Chacun annonce qu il est pret]
  F --> G[L hote attend tout le monde puis demarre]
  H[Condition de reussite atteinte] --> I{Hote ?}
  I -->|non| J[Il ne conclut rien]
  I -->|oui| K[L hote prononce l issue et la recompense]
  K --> L[Message a tous : meme issue, meme montant, meme instant]
```

## Tasks to do

### `1)` Un seul juge

> Chaque contrôleur de niveau décide aujourd'hui de sa propre issue, sur chaque machine. Deux joueurs peuvent donc réussir et échouer le même niveau.

1. `LevelController.ReportSuccess` et `ReportFailure` n'ont d'effet que chez l'hôte ; chez un client, ils ne font rien et le disent en journal une seule fois.
2. L'hôte annonce l'issue et le montant versé ; les clients l'appliquent tels quels.
3. `GameFlowController.HandleLevelOutcome` ne calcule la récompense que chez l'hôte.

### `2)` Le départ et l'arrivée

1. L'offre de trois niveaux est tirée par l'hôte depuis la graine de partie et annoncée : les cartes affichées sont les mêmes pour tous.
2. Seul l'hôte peut lancer un niveau ; l'interface d'un client montre le choix sans pouvoir l'imposer.
3. La préparation des joueurs (`LevelReadiness`) est recensée par l'hôte, qui ne démarre qu'une fois tout le monde arrivé.
4. Le retour au hub est mené par l'hôte, comme le chargement de niveau l'est déjà.

### `3)` Le décompte de retour

1. Le compte à rebours de retour au hub part de l'hôte, pour que personne ne rentre en avance ni en retard.

### `4)` Vérification

1. Ajouter un test EditMode : un client qui prononce une issue ne modifie ni la progression ni la cagnotte.
2. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                        |
| ---- | ---------------------------------------------------------------------------------------------------------------------------- |
| 1    | Un niveau se termine au même instant pour les deux joueurs, sur la même issue, et verse son montant une seule fois.           |
| 2    | Les deux joueurs voient les mêmes trois cartes de niveau, et seul l'hôte peut en lancer un.                                    |
| 3    | Les deux joueurs reviennent au hub ensemble, au terme du même décompte.                                                       |
| 4    | En solo, la boucle hub → niveau → récompense → hub se déroule comme avant ; les assemblies compilent et les tests passent.      |
