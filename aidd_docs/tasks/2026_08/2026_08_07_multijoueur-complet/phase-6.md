---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Les joueurs — PV, chute et relève communs

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Gameplay/Player/
├── PlayerHealth.cs              ✏️ PV, chute et relève décidés chez l'hôte ; liste tenue par la session
├── ReviveInteraction.cs         ✏️ la relève est demandée à l'hôte, jamais appliquée seule
├── PlayerPowerUps.cs            ✏️ les effets qui touchent aux PV passent par l'hôte
└── PlayerWeapon.cs              ✏️ le vol de vie est prononcé chez l'hôte

Assets/Scripts/Core/Net/
└── NetMessageKind.cs            ✏️ genres « PV de joueur », « à terre », « relevé »

Assets/Scripts/Core/Session/
└── GameSession.cs               ✅ tient la liste des joueurs vivants à la place de la liste statique

Assets/Scripts/UI/
├── PlayerVitalsHud.cs           ✏️ affiche les PV reçus
└── LocalAvatar.cs               ✏️ retrouve l'avatar local sans passer par la liste statique
```

## User Journey

```mermaid
flowchart TD
  A[Un ennemi frappe un joueur] --> B[Chez l hote seul]
  B --> C[PlayerHealth retranche]
  C --> D[Message PV a tout le monde]
  D --> E[Les deux barres de vie descendent pareil]
  C --> F{PV a zero ?}
  F -->|oui| G[Message a terre]
  G --> H[Le joueur est vu a terre par tous]
  I[Un coequipier vient le relever] --> J[Demande envoyee a l hote]
  J --> K[L hote accepte et annonce]
  K --> L[Il se releve sur tous les ecrans]
  M{Tous a terre ?} -->|oui, decide par l hote| N[Echec du niveau pour l equipe]
```

## Tasks to do

### `1)` Les points de vie viennent de l'hôte

> Aujourd'hui chaque machine décide des PV de son avatar, si bien qu'un joueur peut être mort chez lui et debout chez les autres.

1. `PlayerHealth.TakeDamage` et `Heal` ne modifient les PV que chez l'hôte.
2. L'hôte annonce les PV par le canal ; un client applique ce qu'il reçoit sans jamais décider.
3. Conserver la réduction de dégâts de la parade : elle est un état du joueur, donc lue chez l'hôte au moment où il retranche.
4. Le vol de vie de l'arme et les soins des trouvailles passent par le même chemin.

### `2)` La chute et la relève

1. La mise à terre est prononcée chez l'hôte et annoncée ; l'immobilisation, la perte de contrôle et l'affichage suivent partout.
2. `ReviveInteraction` envoie une demande à l'hôte ; c'est lui qui vérifie la proximité et la durée, et qui annonce la relève.
3. Une relève acceptée remet le joueur debout sur tous les écrans, avec les mêmes PV.

### `3)` La liste des joueurs vivants

> `PlayerHealth` tient aujourd'hui une liste statique, alimentée par les avatars présents sur cette machine. Elle décide de l'échec de l'équipe, et se trompe dès qu'un avatar distant existe.

1. Déplacer la connaissance de « qui est en jeu et qui est à terre » dans `GameSession`, qui connaît déjà la composition de la session.
2. L'échec pour équipe entièrement à terre est prononcé chez l'hôte seul, et annoncé.
3. Retirer la liste statique et l'annonce statique ; reprendre tous leurs appelants, y compris hors du dossier joueur.

### `4)` Vérification

1. Ajouter un test EditMode sur la règle « tous à terre » calculée depuis la composition de la session.
2. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                    |
| ---- | ------------------------------------------------------------------------------------------------------------------------ |
| 1    | Les deux joueurs voient la même barre de vie pour chacun d'eux, qui descend du même montant au même moment.               |
| 2    | Un joueur mis à terre est vu à terre par son coéquipier, qui peut venir le relever ; il se relève sur les deux écrans.     |
| 3    | Le niveau n'échoue que lorsque tous les joueurs sont à terre, et il échoue au même instant pour toute l'équipe.            |
| 4    | En solo, tomber et échouer se comporte exactement comme avant ; les assemblies compilent et le test EditMode passe.        |
