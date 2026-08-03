---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Les quatre niveaux thématiques et leurs ennemis

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   └── Gameplay/
│   │       └── Levels/
│   │           ├── Cleaning/
│   │           │   ├── CleaningLevelController.cs   ✅ nettoyer un nombre de zones avant la fin du minuteur
│   │           │   └── DustPile.cs                  ✅ une zone à nettoyer : subit des dégâts, disparaît, décompte
│   │           ├── Pirate/
│   │           │   ├── PirateLevelController.cs     ✅ rallier la zone d'arrivée avant que la coque cède
│   │           │   └── CannonSkiff.cs               ✅ l'ennemi du niveau : tire sur le bateau à intervalle
│   │           ├── Chess/
│   │           │   ├── ChessLevelController.cs      ✅ enchaîner des salles de plus en plus dures
│   │           │   └── ChessPiece.cs                ✅ pion, fou puis cavalier : PV et dégâts croissants par salle
│   │           └── Alien/
│   │               ├── AlienLevelController.cs      ✅ abattre une cible qui s'adapte
│   │               └── AdaptiveAlien.cs             ✅ gagne en résistance au type d'arme qui l'a frappé
│   └── Scenes/
│       └── Levels/
│           ├── Cleaning.unity                       ✏️ générée vide en phase 6, peuplée ici
│           ├── Pirate.unity                         ✏️ générée vide en phase 6, peuplée ici
│           ├── Chess.unity                          ✏️ générée vide en phase 6, peuplée ici
│           └── Alien.unity                          ✏️ générée vide en phase 6, peuplée ici
```

## User Journey

```mermaid
flowchart TD
  A[Le niveau démarre] --> B[Ses ennemis et son objectif propres sont posés]
  B --> C{Objectif atteint ?}
  C -- oui --> D[Le niveau signale sa réussite]
  C -- non, minuteur ou condition propre --> E[Le niveau signale son échec]
  C -- non, toute l'équipe à terre --> E
  D --> F[La boucle verse la récompense de la difficulté]
  E --> G[La boucle ne verse rien]
  F --> H[Retour au hub]
  G --> H
```

## Tasks to do

### `1)` Ménage, pool facile

> Le plus simple des quatre : il sert de patron aux trois autres.

1. `DustPile` : implémente le contrat de dégâts de la phase 4, disparaît quand ses points de vie tombent à zéro, et prévient le contrôleur.
2. `CleaningLevelController` : hérite du `LevelController`, compte les zones restantes.
3. Réussite quand le compte atteint zéro ; échec si un minuteur configurable expire avant.
4. Aucun ennemi qui riposte : c'est le niveau qui prouve qu'un thème peut n'avoir aucun danger actif.

### `2)` Pirate, pool moyen

> Prouve qu'un niveau peut imposer sa propre condition d'échec, distincte de la mort des joueurs.

1. `CannonSkiff` : ennemi propre au niveau, tire à intervalle sur le bateau et retire des points de structure.
2. `PirateLevelController` : réussite quand le bateau atteint la zone d'arrivée, échec quand la structure tombe à zéro.
3. Le bateau reste une plateforme mobile simple : la navigation fine relève du contenu, pas du noyau.

### `3)` Échecs, pool difficile

> Prouve qu'un niveau peut enchaîner des étapes internes sans que la boucle en sache rien.

1. `ChessPiece` : ennemi propre au niveau, implémente le contrat de dégâts, riposte, et se décline en pion, fou puis cavalier par points de vie et dégâts croissants.
2. `ChessLevelController` : une suite configurable de salles, chacune peuplée d'une pièce plus forte que la précédente.
3. Vider une salle ouvre la suivante ; la dernière salle vidée vaut réussite.
4. Toute l'équipe à terre vaut échec, sans que le contrôleur ait à le coder : il hérite du comportement de la phase 5.

### `4)` Alien, pool difficile

> Prouve qu'un niveau peut porter son propre état évolutif.

1. `AdaptiveAlien` : ennemi propre au niveau, qui retient le type d'arme qui l'a frappé et réduit les dégâts qu'il subira ensuite de ce type.
2. Alterner les types d'armes reste donc plus efficace que marteler avec un seul, ce qui donne son sens à l'équipe multi-armes.
3. `AlienLevelController` : réussite quand la cible tombe, échec quand l'équipe est à terre.
4. L'adaptation reste un jeu de compteurs de résistance par type, sans système de comportement.

### `5)` Étapes manuelles dans l'éditeur Unity

> Peupler les scènes générées vides, ce que le générateur ne fait pas à ta place.

1. Ouvrir chaque scène de niveau et y poser son contrôleur, son sol, son point d'apparition et ses ennemis.
2. Créer les quatre assets `LevelDefinition` et les affecter au bon pool du `LevelCatalog` : ménage en facile, pirate en moyen, échecs et alien en difficile.
3. Renseigner dans chaque `LevelDefinition` le nom de la scène correspondante.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                     |
| ---- | --------------------------------------------------------------------------------------------------------------------------- |
| 1    | Nettoyer toutes les zones ramène au hub avec 100 de plus dans la cagnotte.                                               |
| 1    | Laisser le minuteur expirer ramène au hub sans aucun gain.                                                               |
| 2    | Atteindre la zone d'arrivée ramène au hub avec 200 de plus dans la cagnotte.                                             |
| 2    | Laisser la structure du bateau tomber à zéro ramène au hub sans gain, même si aucun joueur n'est à terre.                 |
| 3    | Franchir toutes les salles ramène au hub avec 350 de plus ; toute l'équipe à terre ramène au hub sans gain.               |
| 3    | Chaque salle demande visiblement plus de coups que la précédente.                                                        |
| 4    | Abattre l'alien ramène au hub avec 350 de plus.                                                                          |
| 4    | Frapper l'alien avec un seul type d'arme devient de moins en moins efficace, alterner les types reste efficace.           |
| 5    | Les quatre niveaux apparaissent dans les propositions du hub, chacun dans le pool attendu.                                |
| 5    | Ajouter un cinquième `LevelDefinition` à un pool le fait apparaître dans les tirages sans qu'aucun script de la boucle n'ait changé. |
