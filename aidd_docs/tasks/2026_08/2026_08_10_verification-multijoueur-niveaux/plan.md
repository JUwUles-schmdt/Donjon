---
objective: "Le dépôt refuse lui-même un montage incomplet en le nommant, les huit niveaux portent chacun un verdict écrit, et ce qui reste à voir à l'écran tient en une liste que Jules coche en une session."
status: blocked
---

<!--
Statut (2026-08-10) : `blocked`, sur ce que seul Jules peut faire — pas sur du travail restant côté
agent.

Livré : `MontageValidator.cs` (constat mécanique du montage, quatre pannes ciblées),
`MontageValidatorTests.cs` (rouge aujourd'hui par construction, documenté comme tel), l'entrée de
menu `Donjon > Vérifier le montage`, `releve.md` (verdict des huit niveaux, cause écrite comme
établie ou non pour les trois nommés par Jules), `recette.md` (la liste à cocher à deux), et les
pointeurs posés dans les deux phases rouvertes du chantier précédent. Les trois assemblies
touchées compilent (`zz_Donjon.Runtime`, `zz_Donjon.Editor`, `zz_Donjon.Tests.EditMode`) ; aucun
`.meta`, scène ou prefab n'a été touché.

Ce qui reste, et que l'agent ne peut pas faire à la place de Jules — Unity est interdit en ligne de
commande, et rien de ce qui suit ne se simule :
1. Ouvrir Unity, lancer le test EditMode et constater qu'il est bien rouge aujourd'hui.
2. `Donjon > Monter le projet`, puis constater que le même test passe au vert.
3. Les gestes de `recette.md`, à un puis à deux joueurs.

Le premier done-when de la spec (une vérification qui échoue nommément, puis passe après montage)
n'est vrai que si l'étape 1 et 2 ci-dessus sont vues à l'écran. Le troisième (un verdict par niveau)
et le quatrième (une liste à cocher) sont livrés. Le cinquième (le solo inchangé sur les huit
niveaux) attend la même recette. Repasse `implemented` une fois ces observations écrites par Jules.
-->


<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Plan: Vérifier le multijoueur et les huit niveaux

## Overview

| Field      | Value                                                                                                                        |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------ |
| **Goal**   | Rendre mécanique tout ce qui est décidable sans lancer le jeu, et réduire le reste à une recette nommée                        |
| **Source** | [`spec.md`](./spec.md), et les deux phases rouvertes de [`../2026_08_10_multijoueur-spawn-mouvement/`](../2026_08_10_multijoueur-spawn-mouvement/) |

## Phases

| #   | Phase                                             | File                         |
| --- | ------------------------------------------------- | ---------------------------- |
| 1   | Le vérificateur de montage                        | [`phase-1.md`](./phase-1.md) |
| 2   | Le relevé des huit niveaux, lu sur le disque      | [`phase-2.md`](./phase-2.md) |
| 3   | La recette à deux, et ce qui attend le montage    | [`phase-3.md`](./phase-3.md) |

## Decisions

<!-- Architecture-magnitude only, one you'd regret reversing. Omit if none qualify. -->

| Decision                                                                                                       | Why                                                                                                                                                                                                                                                                                                                                                                     |
| ------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| La vérification du montage **rend une liste de plaintes nommées**, elle ne journalise pas elle-même            | C'est l'idiome que le dépôt s'est déjà donné avec `UpgradeCatalog.Validate` : la routine constate et rend, l'appelant décide quoi en faire. Un test peut alors l'exercer sans lire les journaux, et le menu peut l'afficher — deux consommateurs, une seule vérité. Des `Debug.LogError` dispersés dans la vérification auraient interdit le premier.                     |
| Le test du montage est **rouge sur l'état actuel du dépôt**, et c'est le livrable                              | Un vérificateur écrit après coup qui passerait du premier coup ne prouverait rien : il aurait été taillé pour l'état qu'il observe. Celui-ci doit tomber sur les trous déjà constatés — pompe absente de tous les assets, coffre et trésor du dédale restés objets de scène — et ne passer qu'après le passage du menu par Jules. Sa couleur est la mesure du montage.  |
| L'agent **n'écrit aucun asset**, et le plan attend explicitement Jules là où il le faut                        | Scènes, prefabs et `.meta` sortent des fabriques et de l'éditeur, jamais d'une écriture à la main — c'est la règle impérative du dépôt, et c'est aussi ce qui a produit la panne qu'on répare. Une phase qui dépend d'un passage du menu le dit et s'arrête là plutôt que de simuler l'avancement.                                                                       |
| La cause d'un niveau vide se cherche sur **le champ sérialisé**, pas sur le code de peuplement                 | Le dépôt documente déjà le piège qui donne « un jeu qui se lance et ne fait rien » : un asset chargé avant l'ouverture de la scène s'écrit « None » dans un champ sérialisé sans la moindre erreur. Les trois niveaux nommés par Jules — la cave aux rats, le dédale aux coffres, la haute mer — sont précisément ceux dont la population naît d'un tel champ.          |
