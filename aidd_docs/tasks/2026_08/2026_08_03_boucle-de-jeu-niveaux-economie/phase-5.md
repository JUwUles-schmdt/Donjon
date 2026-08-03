---
status: in-progress
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Contrat de niveau et boucle hub ↔ niveau

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   └── Core/
│   │       ├── Levels/
│   │       │   ├── LevelOffer.cs                    ✅ les trois propositions courantes, une par pool
│   │       │   ├── LevelOfferGenerator.cs           ✅ tire un niveau au hasard dans chaque pool
│   │       │   ├── LevelOutcome.cs                  ✅ l'issue d'un niveau : réussi ou échoué
│   │       │   └── LevelReward.cs                   ✅ le barème 100 / 200 / 350 selon la difficulté
│   │       └── Flow/
│   │           ├── ISceneLoader.cs                  ✅ abstraction du chargement, pour tester la boucle sans scènes
│   │           ├── SceneLoader.cs                   ✅ l'implémentation réelle, adossée à SceneManager
│   │           ├── LevelController.cs               ✅ le contrat commun que tout niveau implémente
│   │           └── GameFlowController.cs            ✅ enchaîne hub, niveau, issue, récompense, retour au hub
│   └── Tests/
│       └── EditMode/
│           ├── LevelOfferGeneratorTests.cs          ✅ prouve une proposition par pool et le retirage
│           ├── LevelRewardTests.cs                  ✅ prouve le barème et sa stricte croissance
│           └── GameFlowControllerTests.cs           ✅ prouve l'autorité hôte et le versement, avec un chargeur factice
```

## User Journey

```mermaid
flowchart TD
  A[Hub] --> B[Trois niveaux proposés, un par pool]
  B --> C{Qui lance ?}
  C -- hôte --> D[La scène du niveau est chargée pour toute l'équipe]
  C -- client --> E[Demande ignorée]
  D --> F{Issue du niveau}
  F -- objectif atteint --> G[Récompense versée selon la difficulté]
  F -- équipe à terre ou objectif manqué --> H[Aucun versement]
  G --> I[Retour au hub, nouvelles propositions tirées]
  H --> I
  I --> B
```

## Tasks to do

### `1)` Le barème

> Le seul endroit du code qui sait combien vaut une difficulté.

1. `LevelReward` : rend 100 pour Facile, 200 pour Moyen, 350 pour Difficile.
2. Aucune autre classe ne recopie ces montants.

### `2)` Les propositions

> Trois niveaux, un par pool, retirés à chaque retour au hub.

1. `LevelOffer` : porte au plus une `LevelDefinition` par difficulté.
2. `LevelOfferGenerator` : tire une proposition au hasard dans chaque pool du `LevelCatalog`.
3. Un pool vide ne fait pas échouer le tirage : la proposition de ce pool est simplement absente.
4. Accepter une source d'aléa injectable, pour que le tirage soit reproductible en test.

### `3)` Le contrat de niveau

> Ajouter un niveau ne doit toucher à aucune règle de la boucle.

1. `LevelController` : `MonoBehaviour` abstrait posé dans chaque scène de niveau, qui reçoit le démarrage et signale l'issue.
2. Une méthode de démarrage, appelée quand la scène est prête et l'équipe présente.
3. Deux signalements terminaux, réussite et échec, qu'un niveau n'émet qu'une fois : le second est ignoré.
4. S'abonner au signalement « toute l'équipe à terre » de la phase 4 et le traduire en échec, sans que chaque niveau ait à le refaire.
5. Le contrat ne connaît ni argent, ni sauvegarde, ni scène de hub : il ne fait que signaler.

### `4)` Le chargement de scène

> Sans abstraction, la boucle n'est vérifiable qu'à l'œil dans l'éditeur.

1. `ISceneLoader` : expose le chargement d'une scène par son nom et un événement de fin de chargement.
2. `SceneLoader` : l'implémentation réelle adossée à `SceneManager`.
3. `GameFlowController` reçoit son chargeur par injection, pour qu'un test lui en donne un factice.

### `5)` L'enchaînement

> Le chef d'orchestre, et le point où l'autorité hôte s'applique au choix du niveau.

1. `GameFlowController` : `MonoBehaviour` persistant détenant les propositions courantes et l'état de la boucle.
2. Une demande de lancement émise par un non-hôte est ignorée et signalée en console.
3. Sur lancement, charger la scène du niveau choisi ; sur issue, revenir au hub.
4. Sur réussite, verser la récompense de la difficulté du niveau joué, puis déclencher la sauvegarde.
5. Sur échec, ne rien verser et laisser cagnotte et paliers intacts.
6. À chaque arrivée au hub, retirer trois nouvelles propositions et remettre debout les joueurs à terre.
7. Aucune condition de fin : la boucle recommence indéfiniment.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                         |
| ---- | --------------------------------------------------------------------------------------------------------------- |
| 1    | Le montant rendu pour Difficile dépasse celui de Moyen, lui-même supérieur à celui de Facile.                 |
| 2    | Un tirage rend au plus une proposition par difficulté, et jamais deux fois le même niveau dans la même offre. |
| 2    | Deux tirages avec la même graine donnent la même offre, ce qui rend le retirage observable en test.           |
| 2    | Un catalogue dont un pool est vide produit une offre amputée de ce pool, sans erreur.                        |
| 3    | Un niveau qui signale deux fois son issue n'en déclenche qu'une seule.                                       |
| 3    | Toute l'équipe à terre déclenche l'échec du niveau sans que le niveau ait eu à le coder.                      |
| 4    | La boucle complète se joue en test avec un chargeur factice, sans qu'aucune scène existe.                     |
| 5    | Une demande de lancement émise par un joueur non hôte ne charge aucune scène.                                |
| 5    | Réussir un niveau difficile augmente la cagnotte de 350, réussir un facile de 100.                           |
| 5    | Échouer un niveau ramène au hub sans variation de cagnotte et sans perte de palier.                          |
| 5    | Chaque retour au hub présente une offre retirée et une équipe entièrement debout.                            |
