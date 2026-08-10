<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Donjon — Le monde commun se remet en mouvement

## Target

En partie à plusieurs, chaque niveau peuple ses ennemis et tout ce qui doit bouger bouge — ennemis et navire pirate — exactement comme un joueur seul le voit aujourd'hui.

## Hard constraints

- **Le solo ne change pas d'un iota.** Une partie jouée seule, et une scène de niveau ouverte seule dans l'éditeur, se comportent après le correctif exactement comme avant : c'est le régime témoin, et il est aujourd'hui intact.
- **Aucune règle de jeu ne bouge** : nombre d'ennemis, cadence des vagues, difficulté, conditions de réussite et d'échec, montants versés restent ceux d'aujourd'hui.
- **L'autorité de l'hôte reste entière.** Aucun correctif ne peut rendre un client décideur de ce qui est commun — existence, position ou points de vie d'un ennemi, issue d'un niveau, argent, paliers. Rendre le mouvement à un ennemi en le laissant simuler chez chacun est une réponse irrecevable : c'est le défaut que ce chantier a fermé.
- **Les contraintes de solution de la spec parente s'appliquent sans changement**, en particulier l'inaccessibilité des mécanismes d'état répliqué et d'appel distant du SDK réseau, démontrée le 2026-08-07 : voir [`../2026_08_07_multijoueur-complet/spec.md`](../2026_08_07_multijoueur-complet/spec.md). Le correctif se fait dans l'espace de solution déjà arrêté, il ne le rouvre pas.
- **Le montage reste produit par script et reproductible** : aucune liaison, aucune déclaration établie à la main dans l'éditeur ne doit être nécessaire pour que le résultat fonctionne. Ce qui doit exister pour que le monde se peuple doit être produit par le montage, et le rester à la prochaine régénération.
- **Le travail en cours sur le niveau pirate est conservé et mené au vert**, pas jeté : décision de Jules du 2026-08-10.
- **La validation en jeu se fait dans l'éditeur ouvert par Jules.** Aucun lancement du moteur en ligne de commande n'est autorisé, ce qui interdit toute preuve automatisée du comportement en jeu : la recette ci-dessous se constate à l'écran, à deux.

## Non-goals

- **Rouvrir la conception du chantier réseau.** On répare ce qui ne marche pas, on ne reconçoit ni l'autorité, ni le canal, ni la façon dont les poses voyagent.
- **Les phases pas encore ouvertes** du chantier parent — points de vie et relève des joueurs, issue du niveau décidée une seule fois, économie commune et pseudos — ne sont pas livrées ici.
- **La fluidité et le coût réseau** : on vise « ça bouge et c'est au même endroit », pas une interpolation soignée ni une économie de bande passante.
- **Les non-goals de la spec parente restent en vigueur** sans être répétés ici : reprise d'hébergement, prédiction côté client, reconnexion, résistance à un hôte malveillant, rééquilibrage à quatre. Voir [`../2026_08_07_multijoueur-complet/spec.md`](../2026_08_07_multijoueur-complet/spec.md).
- **Aucun contenu nouveau** : pas de niveau, pas d'ennemi, pas de comportement de plus.

## Done-when

- Dans **chaque niveau** d'une partie à deux, des ennemis apparaissent chez les deux joueurs : aucun niveau ne reste vide sur un écran ni sur les deux.
- Les ennemis **se déplacent** — ils patrouillent, poursuivent et frappent — et les deux joueurs les voient au même endroit faisant la même chose.
- Le **navire pirate navigue**, il est au même endroit avec le même cap sur les deux écrans, et un joueur debout sur le pont avance avec lui sans glisser ni tomber.
- Un joueur qui **prend la barre ou sert un canon** est vu le tenant par son coéquipier, et un seul joueur à la fois tient un poste donné.
- **Aucune condition de recette déjà tenue** par le chantier parent n'a régressé : ce qui marchait à deux avant ce correctif marche encore après.
- Une partie jouée **seule** se déroule exactement comme avant, y compris en ouvrant directement une scène de niveau dans l'éditeur.

## Stakeholders

- Decider : Jules — arbitre le périmètre et les règles de jeu ; a constaté les trois symptômes en partie à deux le 2026-08-10 et confirmé qu'ils n'apparaissent qu'en multijoueur.
- Owner : Jules, auteur du projet.
- Consumer : une équipe de 1 à 4 joueurs.

## Context

- Ce correctif porte sur le chantier [`../2026_08_07_multijoueur-complet/`](../2026_08_07_multijoueur-complet/) : phases 1 à 4 livrées, phase 5 (le navire pirate) écrite mais ni close ni validée en jeu.
- **Les trois symptômes n'apparaissent qu'en multijoueur** ; le solo est intact. C'est le fait le plus discriminant du dossier : le défaut est dans ce que la partie à plusieurs fait de plus, pas dans le chemin commun.
- La spec parente notait déjà que le relais des gestes d'arme, écrit le 2026-08-07, n'avait **jamais été essayé en jeu**. Le « vérifie que tout le reste peut marcher » de la demande couvre cette dette-là.
- TBD : quels niveaux précisément ne peuplent aucun ennemi, et lesquels en peuplent ? Jules a rapporté « certains niveaux » sans les nommer. La recette ci-dessus vise tous les niveaux, donc la réponse ne bloque pas le chantier, mais elle oriente la recherche de la cause.
  **Toujours TBD après la phase 3 (revue du 2026-08-10)** : aucun relevé à deux joueurs n'a été
  fait. Deux causes plausibles ont été éliminées par lecture de code — `_rowTemplate` (gabarit d'UI
  sans rapport) et le repli silencieux de `NetSpawner` sur un objet de scène (aucun modèle du
  commit de base ne combinait objet de scène et `NetworkObject`, ce chemin ne pouvait donc rien
  produire de vide) — sans que la cause réelle soit identifiée. Voir `phase-3.md`, tâche `0)`.
