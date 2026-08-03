---
status: in-progress
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Session 1-4 joueurs et autorité hôte

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   ├── Core/
│   │   │   └── Session/
│   │   │       ├── SessionPlayer.cs                 ✅ un joueur : identifiant, nom, hôte ou non, type d'arme équipé
│   │   │       └── GameSession.cs                   ✅ la session vivante : 1 à 4 joueurs, un seul hôte, survit aux scènes
│   │   └── Gameplay/
│   │       └── PlayerMovement.cs                    ✏️ tire IsLocalPlayer de la session au lieu du true en dur
│   └── Tests/
│       └── EditMode/
│           └── GameSessionTests.cs                  ✅ prouve la limite de quatre, l'unicité de l'hôte et sa succession
```

## User Journey

```mermaid
flowchart TD
  A[Lancement] --> B[Une session se crée avec le joueur local comme hôte]
  B --> C{Un joueur est ajouté ?}
  C -- oui, moins de 4 --> D[Ajouté comme client, sans autorité]
  C -- oui, déjà 4 --> E[Refusé, composition inchangée]
  C -- non --> F[La session reste jouable en solo]
  D --> G[Chaque joueur équipe le type d'arme de son choix]
  F --> G
  G --> H[La session survit au chargement d'une autre scène]
```

## Tasks to do

### `1)` Modéliser un joueur de session

> Un type de données simple, testable sans Unity.

1. `SessionPlayer` : classe C# pure portant identifiant stable, nom affiché, indicateur d'hôte et type d'arme équipé.
2. Le type d'arme équipé est propre au joueur et modifiable ; il vaut `Epee` par défaut.
3. Aucune référence à `UnityEngine` dans ce type, pour qu'il reste testable et sérialisable tel quel.

### `2)` Tenir la session

> C'est le point d'autorité que Fusion remplacera plus tard sans que l'économie bouge.

1. `GameSession` : `MonoBehaviour` accessible par une instance statique, marqué `DontDestroyOnLoad`.
2. Exposer la liste en lecture seule des joueurs, le joueur local et un indicateur d'autorité hôte.
3. Ajouter un joueur : refusé au-delà de quatre, refusé si l'identifiant existe déjà ; le premier ajouté devient l'hôte.
4. Retirer un joueur : la session reste valide tant qu'il reste au moins un joueur ; retirer l'hôte en promeut exactement un autre.
5. Changer le type d'arme équipé d'un joueur, sans que cela touche à la progression, qui reste commune.
6. Publier un événement à chaque changement de composition ou d'équipement, pour l'interface de la phase 6.
7. Ne rien connaître de l'argent ni des niveaux : la session ne porte que la composition, l'équipement et l'autorité.

### `3)` Brancher le joueur local

> Supprimer le `_isLocalPlayer = true` en dur laissé par la version locale.

1. Dans `PlayerMovement`, remplacer l'affectation en dur par une interrogation de la session, en conservant le comportement actuel quand la session ne compte qu'un joueur.
2. Conserver et mettre à jour le commentaire `TODO(Fusion)` pour pointer `HasInputAuthority` comme remplaçant final.
3. Si aucune session n'existe encore, le joueur reste pilotable, avec un avertissement en console plutôt qu'une exception.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                          |
| ---- | ---------------------------------------------------------------------------------------------------------------- |
| 1    | Le type d'arme équipé d'un joueur peut différer de celui des autres joueurs de la même session.               |
| 2    | Ajouter un cinquième joueur à une session qui en compte quatre est refusé et laisse la composition inchangée. |
| 2    | Le premier joueur ajouté est hôte, et aucune session ne compte jamais deux hôtes.                             |
| 2    | Retirer l'hôte d'une session de plusieurs joueurs en promeut exactement un parmi les restants.                |
| 2    | La session et sa composition survivent au chargement d'une autre scène.                                       |
| 3    | En solo, le joueur se déplace, regarde et saute exactement comme avant la phase.                              |
