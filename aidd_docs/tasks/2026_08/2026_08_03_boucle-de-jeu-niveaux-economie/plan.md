---
objective: "Une équipe de 1 à 4 joueurs enchaîne des niveaux choisis parmi trois pools de difficulté, gagne de l'argent proportionnel à la difficulté réussie, et le dépense en améliorations d'armure et de types d'armes communes à l'équipe."
status: implemented
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Plan: Noyau de la boucle de jeu — niveaux, économie, armes et améliorations

## Overview

| Field      | Value                                                                                              |
| ---------- | ---------------------------------------------------------------------------------------------------- |
| **Goal**   | Poser la boucle session → hub → niveau → récompense → amélioration, extensible et prête pour le réseau |
| **Source** | [`spec.md`](./spec.md)                                                                                |

## Phases

| #   | Phase                                      | File                         |
| --- | ------------------------------------------ | ---------------------------- |
| 1   | Fondations, assemblies et catalogues       | [`phase-1.md`](./phase-1.md) |
| 2   | Session 1-4 joueurs et autorité hôte       | [`phase-2.md`](./phase-2.md) |
| 3   | Économie partagée et sauvegarde JSON       | [`phase-3.md`](./phase-3.md) |
| 4   | Combat PvE, armes, à terre et relève       | [`phase-4.md`](./phase-4.md) |
| 5   | Contrat de niveau et boucle hub ↔ niveau   | [`phase-5.md`](./phase-5.md) |
| 6   | Interface et générateur de montage         | [`phase-6.md`](./phase-6.md) |
| 7   | Les quatre niveaux thématiques et leurs ennemis | [`phase-7.md`](./phase-7.md) |

## Decisions

| Decision                                                                                          | Why                                                                                                                                                                                          |
| --------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Introduire des assembly definitions (`Donjon.Runtime`, `Donjon.Editor`, `Donjon.Tests.EditMode`)      | Sans `.asmdef`, tout le code vit dans `Assembly-CSharp`, qu'aucune assembly de test ne peut référencer : les tests EditMode seraient structurellement impossibles.                              |
| Toute la logique de jeu en C# pur, les `MonoBehaviour` réduits à des façades                          | Cagnotte, pistes d'amélioration, tirage des offres et enchaînement se testent sans ouvrir l'éditeur, seul moyen d'avoir une vérification automatisée sur ce projet.                             |
| Matérialiser l'autorité hôte dès maintenant : toute mutation d'argent ou de palier passe par la session | C'est ce qui rend le raccordement à Fusion possible sans réécrire l'économie. Ajouté après coup, il faudrait reprendre un par un tous les points de mutation.                                    |
| Une piste d'amélioration par type d'arme, plus une pour l'armure, premier palier gratuit              | Les paliers étant propres à chaque type d'arme, une piste unique par catégorie ne suffit plus ; le modèle par piste accueille les types suivants sans être repris.                              |
| Le chargement de scène passe par une abstraction injectable                                          | La boucle hub ↔ niveau doit se tester sans qu'aucune scène existe, sinon les phases 1 à 5 ne sont vérifiables qu'à l'œil dans l'éditeur.                                                        |
| Un générateur de montage écrit en script d'éditeur construit scènes, hiérarchies UI, assets et liaisons | Un agent ne peut pas cliquer dans l'inspecteur ; sans générateur, 40 % du travail resterait manuel et le montage ne serait ni reproductible ni versionnable.                                     |
| Les ennemis sont propres à chaque niveau, reliés seulement par un contrat « peut subir des dégâts »   | Choix assumé de l'auteur : chaque thème garde ses règles. Le contrat commun évite au moins que l'arme doive connaître chaque type d'ennemi.                                                     |
| Vérification manuelle, sans exécution d'Unity en ligne de commande                                    | Choix de l'auteur. Chaque phase se clôt donc par un passage dans le Test Runner et un contrôle dans l'éditeur, et non par une commande automatisée.                                             |
