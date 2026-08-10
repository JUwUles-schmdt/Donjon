---
status: done
---

<!--
Constat d'exécution (2026-08-10) : `recette.md` tient sur une page, sa première ligne est le
passage du menu de montage, et chaque ligne suivante nomme un niveau ou une question, un geste et
ce qu'il faut voir. Les deux phases rouvertes du chantier précédent
(`../2026_08_10_multijoueur-spawn-mouvement/phase-1.md` et `phase-3.md`) pointent maintenant ce qui
les refermera, et ni l'une ni l'autre n'a été basculée en `done` : l'observation qu'elles demandent
n'a pas eu lieu, et cette phase-ci ne peut pas la simuler.
-->


<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: La recette à deux, et ce qui attend le montage

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
aidd_docs/tasks/2026_08/2026_08_10_verification-multijoueur-niveaux/
└── recette.md                    ✅ la liste que Jules coche, une ligne = un geste et ce qu'il faut voir

aidd_docs/tasks/2026_08/2026_08_10_multijoueur-spawn-mouvement/
├── phase-1.md                    ✏️ pointe la recette qui refermera la phase rouverte sur le montage
└── phase-3.md                    ✏️ pointe le relevé qui répond à sa tâche 0)
```

## User Journey

```mermaid
flowchart TD
  A[Jules ouvre Unity] --> B[Monter le projet]
  B --> C[Le test de montage passe au vert]
  C --> D[Une partie seule, les huit niveaux]
  D --> E[Une partie a deux, les trois niveaux nommes]
  E --> F{Chaque ligne cochee ?}
  F -- oui --> G[Les phases rouvertes se referment]
  F -- non --> H[La ligne qui tombe nomme son niveau et son symptome]
```

## Tasks to do

### `0)` L'ordre des gestes

> Une recette dans le désordre fait constater des symptômes qui n'ont plus lieu d'être. Le montage vient avant tout le reste.

1. Première ligne, sans exception : repasser le menu de montage. Tant qu'il ne l'est pas, les créatures sont inertes partout et tout ce qu'on observerait porterait sur un état déjà connu comme faux.
2. Deuxième ligne : le test de montage doit être passé au vert. C'est lui qui atteste que le passage a produit ce qu'on attendait, et il coûte moins qu'une partie.
3. Ensuite seulement, ce qui se voit à l'écran.

### `1)` La liste

1. Une ligne = un niveau, un geste, et ce qu'il faut voir. Jamais « vérifier que le niveau marche ».
2. Les trois niveaux nommés par Jules passent en premier, et leur ligne dit ce qu'on cherche : une population qui apparaît, chez les deux joueurs, au même endroit.
3. Les cinq autres niveaux ont une ligne plus courte : une partie seule suffit à les tenir, puisque rien du relevé ne les met en doute.
4. Rappeler ce qui **ne doit pas** être compté comme une panne à ce stade : les points de vie qui ne voyagent pas, la mise à terre décidée chacun de son côté, le pseudo qui reste « Joueur N ». Ce sont des non-goals écrits, pas des régressions.
5. Deux questions suspendues depuis le chantier précédent tiennent chacune une ligne : le relais des intentions d'un client vers l'hôte, et la traversée de la haute mer.

### `2)` Refermer ce qui peut l'être

1. La phase rouverte sur le montage pointe la recette qui la refermera, et dit qu'elle attend un passage du menu.
2. La phase rouverte sur les niveaux vides pointe le relevé de la phase 2 comme réponse à sa tâche `0)`, pour la part que le disque tranche.
3. Ne basculer aucune phase en `done` sans l'observation qu'elle demande. Une case cochée d'avance est ce qui a fait passer la panne précédente.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                     |
| ---- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | La recette tient sur une page et sa première ligne est le passage du menu de montage.                                                    |
| 1    | Chaque ligne nomme le niveau, le geste et ce qu'il faut voir ; aucune ne demande un jugement d'ensemble.                                  |
| 1    | Les non-goals sont listés comme tels, de sorte qu'un joueur qui les rencontre ne les rapporte pas comme des pannes.                       |
| 2    | Les deux phases rouvertes du chantier précédent pointent ce qui les refermera, et aucune ne lit `done` sans son observation.              |
