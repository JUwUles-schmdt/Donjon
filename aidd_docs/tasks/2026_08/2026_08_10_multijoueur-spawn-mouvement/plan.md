---
objective: "En partie à plusieurs, chaque niveau peuple ses ennemis et tout ce qui doit bouger bouge — ennemis et navire pirate — exactement comme un joueur seul le voit aujourd'hui."
status: implemented
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Plan: Rendre le mouvement au pas de simulation

## Overview

| Field      | Value                                                                                                                    |
| ---------- | ------------------------------------------------------------------------------------------------------------------------ |
| **Goal**   | Faire bouger au tick réseau tout ce qui porte une pose répliquée, et faire naître d'un prefab tout ce que l'hôte doit créer |
| **Source** | [`spec.md`](./spec.md), correctif du chantier [`../2026_08_07_multijoueur-complet/`](../2026_08_07_multijoueur-complet/)    |

## Phases

| #   | Phase                                                  | File                         |
| --- | ------------------------------------------------------ | ---------------------------- |
| 1   | La pompe de simulation, et le rat pour la prouver       | [`phase-1.md`](./phase-1.md) |
| 2   | Toutes les conduites passent au pas de simulation       | [`phase-2.md`](./phase-2.md) |
| 3   | Les modèles restés dans la scène                        | [`phase-3.md`](./phase-3.md) |
| 4   | Les postes du navire, et la revue de non-régression     | [`phase-4.md`](./phase-4.md) |

## Decisions

<!-- Architecture-magnitude only, one you'd regret reversing. Omit if none qualify. -->

| Decision                                                                                                        | Why                                                                                                                                                                                                                                                                                                                                              |
| ----------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Ce qui porte une pose répliquée se déplace **sur le pas de simulation**, jamais dans `Update`                      | C'est la cause des deux tiers de la panne. Un `NetworkTransform` est propriétaire de la pose : il la réécrit à chaque image depuis l'état du tick, et un déplacement écrit dans `Update` est effacé avant d'être vu. Hors ligne il n'y a pas de tick, donc `Update` reste le moteur du solo — ce qui explique que le solo n'ait jamais rien montré. |
| Une **pompe unique** (`SimulationPump`) porte la conversion, les conduites restent des `MonoBehaviour`             | La règle du dépôt est que la logique vit en façade et que les `MonoBehaviour` restent minces. Convertir quinze conduites en `NetworkBehaviour` aurait signé quinze passages au tisseur et quinze occasions de retomber sur l'interdit `[Networked]`. Une pompe, une interface, et les conduites ne savent toujours rien du réseau.                     |
| Un modèle que l'hôte doit faire naître est **un prefab, sans exception**                                          | Le repli silencieux de `NetSpawner` sur une instanciation locale est ce qui a laissé partir la panne : un modèle resté dans la scène ne produisait ni erreur ni ennemi, seulement un niveau vide chez tout le monde. Un modèle non conforme doit désormais se plaindre à voix haute plutôt que d'échouer poliment.                                   |
| L'avatar reste le **modèle de référence** de la conversion, et son régime n'est pas touché                          | `PlayerMovement` fait déjà exactement ce qu'il faut — lecture des périphériques dans `Update`, application dans `FixedUpdateNetwork`, repli complet hors ligne — et il marche. Copier ce qui marche coûte moins qu'inventer, et laisse un seul régime à comprendre pour qui lira le code ensuite. Le fichier a bien reçu du neuf en phase 4, mais rien qui touche ce régime : `AttackHeld`, `LookDirection` et `NetworkPlayerId` sont ce que les postes du navire ont besoin de lire sur un joueur, et la remise à zéro de l'élan du pont vit dans le chemin réseau déjà existant. |
