---
status: in-progress
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Combat PvE, armes, à terre et relève

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   ├── Core/
│   │   │   └── Combat/
│   │   │       ├── IDamageable.cs                   ✅ le seul contrat que l'arme connaît : ceci peut subir des dégâts
│   │   │       ├── DamageInfo.cs                    ✅ un coup porté : montant et auteur
│   │   │       └── HealthPool.cs                    ✅ points de vie en C# pur : subir, soigner, tomber à zéro
│   │   └── Gameplay/
│   │       ├── PlayerMovement.cs                    ✏️ immobilise le joueur à terre : ni déplacement, ni caméra, ni saut
│   │       ├── PlayerHealth.cs                      ✅ PV du joueur, mise à terre et relève, PV max issus de l'armure
│   │       ├── PlayerWeapon.cs                      ✅ frappe à la cadence et à la portée du type équipé
│   │       └── ReviveInteraction.cs                 ✅ relever un coéquipier à terre en restant à son contact
│   └── Tests/
│       └── EditMode/
│           ├── HealthPoolTests.cs                   ✅ prouve le plancher à zéro et l'absence de surguérison
│           └── PlayerHealthTests.cs                 ✅ prouve la mise à terre, la relève et l'échec quand toute l'équipe tombe
```

## User Journey

```mermaid
flowchart TD
  A[Le joueur porte le type d'arme qu'il a équipé] --> B[Il frappe à sa cadence et sa portée]
  B --> C{La cible peut-elle subir des dégâts ?}
  C -- oui, ennemi --> D[Elle perd les dégâts du type, paliers compris]
  C -- non, autre joueur --> E[Aucun dégât, la frappe est ignorée]
  F[Un ennemi frappe un joueur] --> G[Ses PV baissent, plafonnés par l'armure]
  G --> H{PV à zéro ?}
  H -- oui --> I[Le joueur est à terre, immobilisé]
  I --> J{Un coéquipier debout le relève ?}
  J -- oui --> K[Il repart avec une part de ses PV]
  J -- non, toute l'équipe à terre --> L[Le niveau échoue]
```

## Tasks to do

### `1)` Le contrat de dégâts

> Ce que l'arme doit connaître, et rien de plus : les ennemis restent propres à chaque niveau.

1. `IDamageable` : expose la réception d'un coup et l'état vivant ou non.
2. `DamageInfo` : porte le montant et l'auteur du coup, pour qu'une cible puisse ignorer un auteur donné.
3. Aucun type d'ennemi n'apparaît ici : c'est ce contrat qui permet aux quatre niveaux d'avoir leurs propres ennemis sans que l'arme les connaisse.

### `2)` Les points de vie

> Une mécanique testable sans scène ni collision.

1. `HealthPool` : classe C# pure portant points de vie courants et maximum.
2. Subir des dégâts ne descend jamais sous zéro ; soigner ne dépasse jamais le maximum.
3. Changer le maximum conserve la proportion de vie courante, pour qu'un achat d'armure ne soigne pas gratuitement.
4. Publier un événement à chaque variation et un autre au passage à zéro.

### `3)` Le joueur au combat

> Le seul endroit où les paliers deviennent visibles en jeu.

1. `PlayerHealth` : `MonoBehaviour` adossé à un `HealthPool`, dont le maximum vient des points de vie rendus par la progression pour la piste d'armure.
2. À zéro, le joueur passe à terre : immobilisé, il ne peut ni frapper ni se déplacer, mais reste visible et ciblable.
3. Un joueur à terre ne peut pas subir de nouveaux dégâts, pour éviter une spirale insortable.
4. Signaler à la boucle quand tous les joueurs de la session sont à terre au même moment, ce que la phase 5 traduira en échec du niveau.

### `4)` Frapper

> Trois types d'armes qui se jouent différemment.

1. `PlayerWeapon` : `MonoBehaviour` lisant le type d'arme équipé du joueur dans la session.
2. Dégâts, cadence et portée viennent du `WeaponDefinition` du type, majorés du palier courant de la piste de ce type.
3. La frappe est déclenchée par l'action `Attack` déjà présente dans `InputSystem_Actions`, et respecte la cadence.
4. La frappe atteint les cibles à portée qui implémentent le contrat de dégâts, et ignore explicitement les autres joueurs.
5. Un joueur à terre ne peut pas frapper.

### `5)` Relever

> Ce qui donne son sens à la coopération, et sa condition d'échec au niveau.

1. `ReviveInteraction` : un joueur debout qui reste à portée d'un coéquipier à terre le relève après un délai configurable.
2. S'éloigner avant la fin du délai annule la relève, sans progression conservée.
3. Le joueur relevé repart avec une fraction configurable de ses points de vie maximum.
4. En solo, tomber met immédiatement l'équipe entière à terre, puisqu'aucun coéquipier ne peut relever.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                   |
| ---- | ------------------------------------------------------------------------------------------------------------------------- |
| 2    | Des dégâts supérieurs aux points de vie restants laissent le total à zéro, jamais en dessous.                          |
| 2    | Un soin au-delà du maximum laisse les points de vie au maximum.                                                        |
| 2    | Augmenter le maximum ne remonte pas la vie courante au plein, elle garde sa proportion.                                |
| 3    | Après achat d'un palier d'armure, les points de vie maximum observés du joueur augmentent.                             |
| 3    | Un joueur à zéro est à terre : il ne se déplace plus, ne frappe plus, et n'encaisse plus de dégâts.                     |
| 3    | Le passage de tous les joueurs à terre est signalé une seule fois, même si plusieurs tombent dans la même image.        |
| 4    | Deux joueurs équipés de types différents retirent des montants de vie différents à la même cible.                      |
| 4    | Après achat d'un palier d'épée, un porteur d'épée inflige davantage, un porteur de massue inflige autant qu'avant.      |
| 4    | Frapper dans la direction d'un coéquipier ne lui retire aucun point de vie.                                            |
| 4    | Deux frappes séparées par moins que la cadence de l'arme n'infligent qu'un seul coup.                                  |
| 5    | Rester au contact d'un coéquipier à terre le remet debout ; s'éloigner avant la fin annule la relève.                  |
| 5    | En solo, tomber déclenche immédiatement la condition d'échec du niveau.                                                |
