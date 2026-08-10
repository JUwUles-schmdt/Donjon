---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Les postes du navire, et la revue de non-régression

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Gameplay/Levels/Pirate/
├── ShipHelm.cs                   ✏️ l'hôte attribue la barre à partir des intentions reçues
├── ShipCannon.cs                 ✏️ l'hôte attribue le poste, et le tir naît de lui
└── ShipDeck.cs                   ✏️ le pont porte les joueurs quand la pose vient du réseau

Assets/Scripts/Core/Net/
└── LevelStateAspect.cs           ✏️ l'aspect « poste tenu, et par qui » si la phase 5 ne l'a pas déjà posé

aidd_docs/tasks/2026_08/2026_08_07_multijoueur-complet/
└── phase-5.md                    ✏️ close en `done` une fois le navire vu naviguant à deux
```

## User Journey

```mermaid
flowchart TD
  A[Un joueur presse la touche d interaction] --> B[Son intention part chez l hote]
  B --> C[L hote lui attribue le poste]
  C --> D[L attribution est annoncee par le canal]
  D --> E[Le coequipier le voit tenir la barre]
  E --> F[Un seul joueur a la fois tient un poste]
```

## Tasks to do

### `0)` Le chemin des intentions, avant tout le reste

> Si les intentions ne voyagent pas, aucun poste ne s'attribue et le navire ne bougera pas même une fois la phase 2 faite. C'est la première chose à lever, et elle est bon marché.

1. Vérifier qu'une intention émise chez un client arrive bien chez l'hôte — le relais des gestes d'arme, écrit le 2026-08-07, n'a **jamais été essayé en jeu** et la spec parente le signale comme dette.
2. Regarder `Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion` : `InputDataWordCount` y vaut `0`. Établir si c'est une valeur recalculée à l'import ou un compte réellement nul — dans le second cas, aucune intention ne traverse et c'est la cause de la barre morte.
3. Écrire la réponse. Si les intentions passent, le dire aussi : cela ferme une dette ouverte depuis trois jours.

### `1)` Les postes

1. `ShipHelm` et `ShipCannon` : l'attribution est décidée chez l'hôte à partir des intentions reçues, et annoncée par le canal.
2. Le verrou de contrôle du joueur est posé sur **toutes** les machines à l'annonce, pas seulement chez l'hôte.
3. Un poste se libère quand son tenant s'en va ou tombe, même si sa machine ne répond plus.

### `2)` La revue de non-régression

> « Vérifie que tout le reste peut marcher » : c'est la moitié de la demande, et la seule partie qu'aucune des trois phases précédentes ne couvre.

1. Reprendre les conditions de recette de la spec parente déjà censées tenues par les phases 1 à 4, et les constater une par une à deux joueurs.
2. Tout écart constaté est soit corrigé ici, soit écrit noir sur blanc avec ce qui manque pour le fermer — jamais passé sous silence.
3. Vérifier en particulier ce que ce correctif a le plus de chances d'avoir bousculé : le décompte de ce qu'il reste à abattre, l'issue des niveaux, et les vagues.
4. Confirmer qu'une partie jouée seule, et une scène de niveau ouverte seule dans l'éditeur, se déroulent exactement comme avant.

### `3)` Clore la phase 5 du chantier parent

1. Une fois le navire vu naviguant à deux, passer `phase-5.md` du chantier parent en `done`.
2. Ne pas toucher aux phases 6 à 8 : elles ne sont pas de ce chantier.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                              |
| ---- | -------------------------------------------------------------------------------------------------------------------------------------------------- |
| 0    | La question « les intentions d'un client arrivent-elles chez l'hôte ? » a une réponse écrite, constatée en jeu et non déduite.                       |
| 1    | Un joueur qui prend la barre est vu la tenant par son coéquipier, et un seul joueur à la fois peut tenir un poste donné.                             |
| 1    | Un boulet tiré part du même canon, suit la même trajectoire et frappe au même endroit sur les deux écrans.                                          |
| 2    | Chaque condition de recette de la spec parente est constatée tenue, ou l'écart est écrit avec ce qui manque pour le fermer.                          |
| 2    | Une partie jouée seule, et une scène ouverte seule dans l'éditeur, se déroulent exactement comme avant ce correctif.                                |
| 3    | `phase-5.md` du chantier parent lit `status: done`, et les phases 6 à 8 sont inchangées.                                                            |
