---
objective: "Tout ce qui se produit dans une partie à plusieurs — ennemis, dégâts, trouvailles, cagnotte, paliers, issue d'un niveau — est décidé une seule fois par l'hôte, et chaque joueur en voit le même résultat."
status: in-progress
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Plan: Un seul monde pour toute l'équipe

## Overview

| Field      | Value                                                                                                       |
| ---------- | ----------------------------------------------------------------------------------------------------------- |
| **Goal**   | Faire passer tout le contenu du jeu — ennemis, hasard, PV, issue, économie, pseudos — sous l'autorité de l'hôte, sans `[Networked]` ni `[Rpc]` |
| **Source** | [`spec.md`](./spec.md), adossée à [`brief.md`](./brief.md)                                                    |

## Phases

| #   | Phase                                              | File                         |
| --- | -------------------------------------------------- | ---------------------------- |
| 1   | Socle : autorité unique, canal d'état, hasard commun | [`phase-1.md`](./phase-1.md) |
| 2   | Ennemis répliqués : la fabrique et un niveau pilote  | [`phase-2.md`](./phase-2.md) |
| 3   | Ménage, colisée et convoi                            | [`phase-3.md`](./phase-3.md) |
| 4   | Échecs, alien et chambre forte                       | [`phase-4.md`](./phase-4.md) |
| 5   | Le navire pirate                                     | [`phase-5.md`](./phase-5.md) |
| 6   | Les joueurs : PV, chute et relève communs            | [`phase-6.md`](./phase-6.md) |
| 7   | L'issue du niveau décidée une seule fois             | [`phase-7.md`](./phase-7.md) |
| 8   | L'économie commune et les pseudos                    | [`phase-8.md`](./phase-8.md) |

## Decisions

<!-- Architecture-magnitude only, one you'd regret reversing. Omit if none qualify. -->

| Decision                                                                                                       | Why                                                                                                                                                                                                                                                                    |
| -------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Un canal de messages fiables, groupés par pas de simulation, tient lieu d'état répliqué et d'appels distants     | Les deux mécanismes natifs sont inaccessibles depuis notre assembly (preuve en spec). Grouper est ce qui distingue une solution tenable d'un envoi par événement : vingt ennemis touchés dans la même image font un paquet, pas vingt.                                    |
| L'hôte est le seul simulateur ; les autres machines ne font qu'afficher                                          | C'est déjà le régime des avatars, et c'est la seule topologie que le mode hôte offre. Laisser un client simuler « son » ennemi rouvrirait la divergence qu'on vient fermer.                                                                                              |
| Les ennemis deviennent des prefabs porteurs d'un objet réseau, générés par script depuis les modèles de scène     | `runner.Spawn` n'accepte que des prefabs enregistrés, alors que tout le jeu recopie aujourd'hui des modèles parqués dans la scène. Générer les prefabs prolonge la règle « montage produit par script » au lieu de la contredire.                                        |
| La pose voyage par réplication de transformation, l'état par le canal                                            | Position et cap changent à chaque image et ont besoin d'interpolation ; les points de vie, la mort et les postures changent rarement et par sauts. Faire voyager les seconds comme les premiers coûterait un flux permanent pour une valeur qui ne bouge pas.             |
| Tout tirage au sort d'une partie descend d'une graine émise par l'hôte                                           | Le dédale, les vagues et les salles d'échecs diffèrent aujourd'hui d'un écran à l'autre. Une graine commune rend identiques tous les tirages faits au même moment, sans avoir à répliquer leur résultat.                                                                  |
| Aucune prédiction côté client dans ce chantier                                                                   | La prédiction demande de rejouer les pas non confirmés — un chantier à faire pour de bon ou pas du tout. L'admettre ici évite une demi-prédiction qui donnerait des sauts d'image.                                                                                        |
| La récolte des coffres reste individuelle, à contre-courant du reste                                             | Décision de jeu de Jules du 2026-08-06. Le dédale se réplique, les coffres non : c'est la seule exception, et elle est écrite dans la spec pour qu'on ne la « corrige » pas par réflexe.                                                                                  |
| Un seul genre `EtatNiveau`, porteur d'un octet d'aspect, plutôt qu'un genre par niveau                            | Le répertoire des genres est un contrat de fil partagé par toutes les machines : il doit rester court et stable, sous peine qu'ajouter un niveau force les deux bouts à changer ensemble. Les aspects, eux, sont internes à un niveau et ne regardent personne d'autre.    |
| Aucun espace d'identifiants parallèle : ce qui doit être désigné par un message naît de l'hôte                    | Adresser un objet posé au montage demanderait un identifiant de scène cohabitant avec ceux du simulateur, donc deux espaces à ne jamais faire se croiser. Les faire naître de l'hôte, comme les ennemis, laisse un seul espace et réemploie la fabrique de la phase 2.     |
| L'état reçu se dépose dans le composant, pas dans l'affichage                                                     | Un affichage qui écouterait lui-même le canal dupliquerait la lecture des messages, et obligerait à faire naître de l'hôte des patrons que le contrôleur référence depuis la scène — une liaison cassée pour rien. Le composant tient l'état, l'affichage le lit : il n'a rien à savoir du réseau. |
| Un compte qui se déduit ne s'annonce pas                                                                          | Quand les objets comptés sont eux-mêmes répliqués, les deux machines comptent la même chose sans échanger un octet. N'annoncer que ce qui est indéductible — un numéro de vague, une progression de route — évite un protocole qui double gratuitement l'état déjà présent. |
