<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Vérifier que le multijoueur et les huit niveaux marchent

## Target

Le dépôt prouve lui-même tout ce qui, du multijoueur et des huit niveaux, est décidable sans lancer
le jeu, et réduit le reste à une liste d'observations nommées que Jules peut cocher en une session.

## Hard constraints

- L'agent ne lance jamais le jeu, ni l'éditeur, ni Unity en ligne de commande. Aucune condition de
  ce chantier ne peut exiger que l'agent constate quelque chose à l'écran.
- Aucun fichier `.meta` n'est créé, modifié ou supprimé à la main.
- Aucune scène, aucun prefab, aucune liaison n'est édité à la main : le montage sort des fabriques,
  et une fabrique modifiée ne touche les assets qu'au passage suivant du menu, déclenché par Jules.
  Toute étape qui dépend d'un tel passage doit être écrite comme telle et attendre.
- Une vérification tenue par le dépôt s'exécute sans partie en cours, sans simulateur réseau et sans
  scène ouverte en jeu.
- Une partie jouée seule continue de se dérouler exactement comme aujourd'hui : ni les
  vérifications ajoutées ni les correctifs ne changent ce qu'un joueur seul voit.
- Ce qui doit voyager entre les machines passe par le canal de données fiables déjà en service ;
  les mécanismes d'état et d'appel distant natifs restent hors d'atteinte depuis notre assembly.
- Les huit niveaux sont traités sans exception : Alien, Chess, Cleaning, Colosseum, Convoy, Pirate,
  RatHunt, Vault.

## Non-goals

- Répliquer les points de vie des joueurs, la mise à terre et la relève : ils restent locaux, et ce
  chantier ne les touche pas.
- Faire voyager le pseudo des joueurs.
- Faire passer l'économie, les achats et la sauvegarde sous l'autorité de l'hôte.
- Étendre la surface réseau du contenu des niveaux. Ce chantier vérifie et répare le montage
  existant ; il ne convertit pas de nouveaux éléments de jeu en état répliqué.
- Corriger un niveau vide dont la cause n'est pas établie. Aucun correctif spéculatif : un symptôme
  sans cause se déclare non résolu plutôt que d'être traité au hasard.
- Changer la récolte individuelle des coffres du dédale, qui est une règle de jeu voulue.
- Réécrire les specs et les phases des chantiers précédents.

## Done-when

- Un niveau ou une créature dont le montage a perdu un élément nécessaire à la simulation en partie
  fait échouer la vérification du dépôt, en nommant le niveau ou la créature et l'élément manquant —
  et cette vérification échoue sur l'état actuel des assets, qu'elle est faite pour attraper.
- Après le passage du menu de montage par Jules, cette même vérification passe pour les huit niveaux
  et pour toutes les créatures du jeu.
- Chacun des huit niveaux porte un verdict écrit — peuple, ne peuple pas, ou indécidable sans écran
  — accompagné de sa cause quand elle est établie et de la mention explicite qu'elle ne l'est pas
  sinon.
- Ce qui reste à constater à deux tient en une liste où chaque ligne nomme le niveau, le geste à
  faire et ce qu'il faut voir ; aucune ligne ne demande un jugement d'ensemble du type « est-ce que
  ça marche ».
- Une partie jouée seule se déroule comme avant, sur les huit niveaux.

## Stakeholders

- Decider: Jules
- Owner: Jules
- Consumer: Jules, seul à pouvoir constater à l'écran ce que le dépôt ne peut pas décider

## Context

- `TBD: quels niveaux Jules a-t-il effectivement vus vides, et à quelle date du dépôt ?` Le symptôme
  « certains niveaux ne peuplent aucun ennemi » a été rapporté sans être relevé niveau par niveau ;
  deux pistes ont été examinées et éliminées sans qu'une cause soit trouvée. C'est la question
  ouverte que ce chantier doit fermer, et elle conditionne le troisième done-when.
- État du socle réseau, décisions de conception et périmètre déjà couvert :
  [`../2026_08_07_multijoueur-complet/`](../2026_08_07_multijoueur-complet/).
- Chantier immédiatement précédent, sa revue et ses deux phases rouvertes :
  [`../2026_08_10_multijoueur-spawn-mouvement/`](../2026_08_10_multijoueur-spawn-mouvement/).
  Sa phase 1 est rouverte sur un montage qui n'a jamais reçu ce que les fabriques posent, et sa
  phase 3 sur la question ouverte ci-dessus.
- Contraintes de projet, version d'Unity et règles de montage : `CLAUDE.md` à la racine.
