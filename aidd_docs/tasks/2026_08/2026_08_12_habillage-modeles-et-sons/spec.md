<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Donjon — Habillage : des modèles et des sons à la place des formes muettes

## Target

Le jeu se présente avec de vrais modèles 3D et se fait entendre à chaque geste marquant, sans qu'une seule règle, taille, collision ou récompense ne change.

## Hard constraints

- **Licence CC0 ou CC-BY, et rien d'autre.** Tout fichier ajouté au dépôt — modèle, texture, son — est en CC0 (domaine public) ou en CC-BY (attribution obligatoire). Aucun asset dont la licence est incertaine, mixte, non vérifiable, ou qui interdit l'usage commercial ou la modification, n'entre dans le dépôt. La licence de chaque source retenue est conservée dans le dépôt, avec la provenance (source, auteur, pack, date de récupération), de sorte que l'origine de n'importe quel fichier soit retrouvable sans réseau.
  - **L'attribution suit le jeu, pas seulement le dépôt.** Arbitré par Jules le 2026-08-12 : la CC-BY est acceptée, ce qui l'engage à créditer les auteurs partout où le jeu est distribué. Les crédits doivent donc être accessibles depuis le jeu lui-même, et non vivre uniquement dans un fichier du dépôt que le joueur ne verra jamais.
- **Poids ciblé du dépôt : de l'ordre de 20 à 40 Mo de binaires ajoutés au total.** On retient peu de sources, choisies pour couvrir le plus de besoins possible. Seuls les fichiers effectivement employés entrent dans le dépôt ; aucun pack n'y est déposé entier, ni ses variantes, ses aperçus, ses formats redondants ou ses archives.
- **La forme, jamais le corps.** Un modèle ne fait que remplacer l'apparence de l'objet qu'il habille. Collisionneur, dimensions, position, orientation de jeu, composants et références du montage restent strictement ceux d'aujourd'hui. Aucun réglage d'équilibrage — dégâts, portées, vitesses, points de vie, montants — n'est touché. Un modèle mal orienté ou mal dimensionné se corrige par son réglage d'habillage, jamais en déplaçant l'objet de jeu ou en changeant sa boîte de collision.
- **Un asset n'est jamais désigné à la main dans une scène ou un prefab.** Modèles comme sons sont retrouvés par le **rôle** de l'objet — la même notion de rôle que celle déjà employée pour la peinture des matériaux (voir Context). Un rôle sans asset disponible reste tel qu'aujourd'hui, silencieusement, sans erreur ni objet manquant.
- **Le montage reste produit par script et rejouable.** Relancer le montage complet reconstruit scènes, catalogues et liaisons à l'identique, habillage compris, sans qu'aucune liaison faite à la main dans l'inspecteur ne soit nécessaire. Deux exécutions successives donnent le même résultat.
- **La règle sonore est décidable sans ouvrir l'éditeur.** Le choix du son associé à un rôle, sa variation et ses paliers de volume relèvent d'une logique vérifiable par les tests en mode édition, au même titre que le reste de la logique de jeu.
- **Un événement commun ne s'entend qu'une fois, et chez tout le monde.** En partie à plusieurs, un son déclenché par un fait de jeu décidé par l'hôte est entendu par chaque joueur présent, une seule fois, à l'endroit du fait. Aucun son n'est réservé à l'hôte, aucun n'est joué en double sur une même machine.
- **Aucun fichier `.meta` n'est créé, modifié ou supprimé à la main.** Les fichiers binaires sont déposés dans le projet ; c'est l'éditeur ouvert par Jules qui les importe et produit leurs `.meta` au prochain démarrage.
- **Aucun lancement du moteur en ligne de commande.** La vérification en jeu passe exclusivement par l'éditeur ouvert par Jules : la livraison consiste en fichiers et en code, l'import et le montage sont déclenchés par lui.
- **Le jeu reste jouable en solo comme aujourd'hui**, y compris en ouvrant directement une scène de niveau dans l'éditeur.

## Non-goals

- **Les animations.** Un modèle posé est une statue : aucune marche, aucune attaque, aucune boucle d'inactivité, aucun squelette n'est câblé. Les créatures continuent de se déplacer et de frapper exactement comme aujourd'hui, modèle immobile.
- **La musique** : thèmes, ambiances de fond, boucles de niveau. Seuls les effets sonores ponctuels sont visés.
- **Les murs creusés en cours de partie par le dédale du coffre-fort** : ils gardent leurs cubes. Habiller un décor produit à l'exécution est un chantier distinct.
- **L'Unity Asset Store** : hors d'atteinte pour ce chantier, il n'est pas une source retenue.
- **Un écran de réglage du volume** : les paliers de volume existent, mais aucune interface ne les expose au joueur.
- **Les effets visuels** : particules, traînées, éclairs, éclairages retravaillés, post-traitement.
- **La refonte du pont d'habillage existant** : la peinture des matériaux, la teinte et le catalogue d'art conservent leur fonctionnement ; on les alimente, on ne les réécrit pas.
- **Le rééquilibrage et l'optimisation** : nombre d'ennemis, difficulté, récompenses, niveaux de détail, budgets de rendu restent tels quels.
- **Les voix, les répliques, les sons d'interface au-delà des gestes de jeu déjà existants.**

## Done-when

- Dans chaque niveau, **le joueur et les créatures qu'il croise** — rats et leurs variantes, minotaure, brigands, pirates, aliens, kraken, mégalodon, bête du coffre-fort — se présentent avec un modèle, et non plus avec une capsule ou un cube nu.
- **Les objets que le joueur manipule ou contourne** — coffres et couvercle, râteliers d'armes, canons, cages, comptoir de boutique, tableau des quêtes, chariot, balai, tas de poussière — se présentent avec un modèle, ou restent inchangés quand aucun modèle libre ne convient.
- Une partie jouée avec les modèles **se déroule exactement comme avant** : mêmes collisions, mêmes portées, mêmes durées, mêmes montants, mêmes conditions de réussite et d'échec. Un objet habillé s'attrape, se pousse, se frappe et se traverse comme la forme qu'il remplace.
- **Le jeu s'entend** : un coup porté, un coup encaissé, la mort d'une créature, l'ouverture d'un coffre, un geste d'arme, les pas du joueur, un achat en boutique et la fin d'un niveau produisent chacun un son reconnaissable et distinct.
- Un son se joue **à l'endroit où l'événement a lieu** : il s'atténue avec la distance et vient de la bonne direction.
- Deux joueurs d'une même partie, dans un même niveau, **entendent le même événement une seule fois chacun**, y compris celui qui n'est pas l'hôte, et un événement provoqué par un coéquipier lointain s'entend faible ou pas du tout, jamais plein pot.
- Les volumes se règlent **par familles de sons** (au moins : gestes du joueur, créatures, décor et interface), un réglage commun agissant sur toute une famille sans toucher aux autres.
- L'origine et la licence de **chaque fichier ajouté** sont retrouvables dans le dépôt, sans accès au réseau.
- **Les crédits sont lisibles depuis le jeu** : un joueur qui lance le jeu peut atteindre la liste des auteurs et des licences des assets employés, sans ouvrir le dépôt. C'est ce que la CC-BY exige.
- **Les matériaux des modèles importés s'affichent correctement en URP** : aucun objet habillé ne sort en rose de matériau manquant, et la teinte d'annonce des coups continue de prendre sur un modèle posé.
- Le poids ajouté au dépôt par ce chantier **reste dans l'enveloppe annoncée** et ne contient aucun fichier inutilisé.
- **Relancer le montage complet** reconstruit le projet habillé à l'identique, sans intervention manuelle, et un rôle sans asset ne produit ni erreur ni trou visible.
- **Les tests en mode édition existants passent toujours**, et la règle qui associe un son à un rôle est elle-même couverte par des tests.
- Aucun `.meta` n'apparaît dans le dépôt sans avoir été produit par l'éditeur.

## Stakeholders

- Decider : Jules — a tranché le 2026-08-12 le poids ciblé du dépôt (~20-40 Mo, fichiers renommés au rôle uniquement) et la portée sonore (un pont sonore complet par rôle, et non quelques sons posés à la main).
- Owner : Jules, auteur du projet.
- Consumer : les joueurs d'une partie de 1 à 4 personnes ; et le montage du projet, qui doit continuer à tout reconstruire par script.

## Context

- Le pont d'habillage visuel **existe déjà et n'attend que des fichiers** : la peinture d'un objet passe par un point d'entrée unique, le **rôle est le nom du matériau**, et 68 rôles sont aujourd'hui définis (`Assets/Art/Materials/`). Un modèle peut être désigné soit par le catalogue d'art (qui porte échelle, orientation, décalage et ajustement à la forme), soit par la convention de nom `Assets/Art/Models/<Rôle>.<extension>`. Ce chantier alimente ce pont ; il ne le remplace pas. Détail et pièges dans [`../2026_08_11_habillage-par-modeles/recette.md`](../2026_08_11_habillage-par-modeles/recette.md).
- **État de départ vérifié le 2026-08-12** : `Assets/Art/Models/` n'existe pas — le jeu est intégralement en primitives — et le projet ne contient **aucun son ni aucune brique audio**. La couche sonore est donc à bâtir entièrement, et il est attendu qu'elle soit calquée sur le pont d'art existant plutôt qu'inventée à part.
- **Sources vérifiées joignables et CC0** : kenney.nl (modèles et effets sonores, archives téléchargeables directement), quaternius.com, poly.pizza. freesound.org est joignable mais mêle les licences : seul son contenu CC0 est recevable. L'Unity Asset Store, lui, exige le compte de Jules et son gestionnaire de paquets : il est hors d'atteinte, d'où son classement en non-goal.
- **Règles de projet applicables**, à lire avant tout : [`../../../../CLAUDE.md`](../../../../CLAUDE.md) — montage généré et non cliqué, logique pure séparée des façades, interdiction absolue de toucher un `.meta` à la main, interdiction de lancer le moteur en ligne de commande, conventions de nommage C#.
- **Autorité de l'hôte** : la boucle et l'économie sont déjà décidées par l'hôte seul, voir [`../2026_08_07_multijoueur-complet/spec.md`](../2026_08_07_multijoueur-complet/spec.md). Les sons liés à un fait de jeu commun doivent suivre cette décision, sans ouvrir de second canal d'autorité.
