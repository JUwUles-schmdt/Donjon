# Recette — la conduite des ennemis

<!-- Une ligne = un geste et ce qu'il faut voir. Jamais « vérifier que ça marche ». Le montage vient
avant tout le reste : les nouveaux composants sont posés par la fabrique, et tant qu'elle n'est pas
repassée, aucune créature du disque ne les porte — on observerait alors le jeu d'avant en croyant
observer celui d'après. -->

## Ce qui a changé, en une phrase

Les créatures n'abordent plus en ligne droite (elles longent les murs, s'écartent les unes des
autres et arrivent de biais), et quatre d'entre elles rompent le combat quand elles sont à bout,
puis reviennent. Au passage, un défaut de fil est refermé : la couleur d'annonce était fausse chez
tous les joueurs sauf l'hôte.

## 1. Le montage, avant tout le reste

- [ ] Rouvrir Unity, puis `Donjon > Monter le projet`. Sans ce passage, `PirateBoarder`,
      `ArenaBrawler`, `Brigand` et le pion d'échecs ne portent pas `EnemyMorale` : ils se battront
      jusqu'à tomber, comme avant, et la section 3 ne pourra rien montrer.
- [ ] Lancer les tests EditMode (Test Runner). Cinq fichiers neufs — `MoraleTests`,
      `SteeringTests`, `EnemyNavigatorTests`, `EnemyMoraleTests`, `EnemyAspectTests` — doivent
      passer au vert, ainsi que tout ce qui passait déjà.

## 2. À un joueur — la marche

| Niveau                | Geste                                                             | Ce qu'il faut voir                                                                                                             |
| --------------------- | ----------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| Colosseum             | Laisser venir une vague entière sans reculer.                       | Les spadassins arrivent **en arc**, par plusieurs côtés, et ne se recouvrent pas. Avant, ils arrivaient empilés dans un seul corps. |
| Colosseum ou Convoy   | Se placer derrière un obstacle (caisse, charrette) et attendre.      | Les ennemis **longent** l'obstacle pour en faire le tour. Aucun ne doit trembler sur place en poussant contre lui.                |
| RatHunt (cave)        | Coincer un rat contre la paroi de la cave et l'approcher.            | Il file **le long** du mur. Avant, il changeait de cap au hasard à chaque image et faisait du surplace.                          |
| Chess                 | Ouvrir la première salle et laisser les pions se dédoubler.          | Les pions ne se superposent pas et n'arrivent pas tous par la même ligne.                                                        |
| Vault (dédale)        | Croiser un géant dans un couloir.                                    | **Rien n'a changé** : sa ronde de case en case est inchangée, c'est voulu. Une régression ici est une vraie régression.          |

## 3. À un joueur — la rupture du combat

| Niveau     | Geste                                                                              | Ce qu'il faut voir                                                                                                                        |
| ---------- | ---------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------- |
| Colosseum  | Entamer un spadassin jusqu'à moins d'un tiers de vie, sans l'achever.                | Il **passe au bleu froid** (fixe, pas battant), se retourne et détale plus vite qu'il ne marchait, sans rendre de coup.                     |
| Colosseum  | Le laisser partir sans le suivre.                                                    | Il revient au bout de quelques secondes et se remet à frapper. Il ne repart pas aussitôt : il doit tenir un moment avant de pouvoir rompre à nouveau. |
| Colosseum  | L'entamer de nouveau, deux fois de suite, et continuer.                              | **La troisième fois, il ne part plus** et se bat jusqu'au bout. Un combat ne doit pas se gagner en attendant qu'il s'épuise à courir.       |
| Pirate     | Entamer un abordeur sur le pont sans l'achever.                                      | Il décroche de quelques pas puis **fait face** — le pont est étroit, sa longe est courte. Il ne doit à aucun moment passer par-dessus bord ni flotter au-dessus de la mer. |
| Convoy     | Entamer un brigand pendant qu'il tape sur la charrette.                              | Il lâche la charrette et décroche vers l'arrière, puis revient.                                                                            |
| Chess      | Entamer le pion de la première salle.                                                | Il se dérobe **sans quitter sa salle** : arrivé au bord de son secteur, il fait face. L'ATH au-dessus de lui doit lire « ELLE ROMPT ».      |
| Chess      | Entamer le fou, la tour, le cavalier, la dame, le roi.                               | **Aucun ne rompt.** Seul le pion en a le droit.                                                                                            |
| Pirate     | Affronter les spectres du vaisseau fantôme.                                          | **Aucun ne rompt** : ils tombent au premier coup.                                                                                          |

## 4. À deux joueurs — ce que ce chantier engage vraiment

> C'est ici que se joue le seul risque de ce lot. Toute la conduite est décidée chez l'hôte ; ce qui
> voyage est la pose de la créature et sa posture, rien de plus. Les trois lignes ci-dessous
> cherchent les trois façons dont cela peut être faux.

| Question                                   | Geste                                                                                                         | Ce qu'il faut voir                                                                                                                                    |
| ------------------------------------------ | ------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Une fuite est-elle la même chez les deux ? | Le **client** entame un spadassin jusqu'à le faire rompre, et les deux joueurs regardent le même homme.         | Il part **dans la même direction, au même moment, chez les deux**, et il est bleu chez les deux. Deux trajectoires différentes = la décision est prise deux fois. |
| La couleur d'annonce (le défaut refermé)   | Le joueur **qui n'est pas l'hôte** se place au contact d'un abordeur ou d'une pièce d'échecs et regarde la bête. | Elle **bat en orange** avant chaque coup, comme chez l'hôte. Avant ce lot, elle restait de sa couleur d'origine chez le client : les coups y tombaient sans prévenir. |
| Les positions ne dérivent pas              | Laisser une vague entière s'approcher à deux, sans frapper, pendant une vingtaine de secondes.                   | Les créatures sont **au même endroit sur les deux écrans**, d'un bout à l'autre. Un écart qui grandit veut dire qu'une machine décide en plus de l'hôte.  |

## 5. Ce qui n'est pas couvert, et qu'il ne faut pas rapporter comme une panne

- **Le géant du dédale, l'alien, le kraken, le mégalodon** n'ont pas changé de conduite : ils
  n'entraient pas dans ce lot.
- **Les rats ne rompent pas** : fuir est déjà toute leur nature, un moral par-dessus n'aurait rien
  ajouté.
- Les non-goals du socle réseau restent ceux d'avant (points de vie des joueurs non répliqués,
  pseudo « Joueur N »).

## 6. Si une ligne tombe

Une ligne cochée à moitié n'est pas cochée. Écrire à la place le niveau, la créature et le symptôme
(ce qu'on voit, où, chez qui des deux) — pas une impression d'ensemble.
