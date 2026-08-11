# Recette — la haute mer, et trois pannes de coop

<!-- Une ligne = un geste et ce qu'il faut voir. La section 2 passe avant tout le reste : ce sont
trois pannes qui rendaient le jeu à deux différent de ce qu'il avait l'air d'être, et il vaut mieux
les constater réparées avant de juger quoi que ce soit d'autre. -->

## 1. Le montage, avant tout le reste

- [ ] Rouvrir Unity, puis `Donjon > Monter le projet`. Sans ce passage : pas de bastingage, pas de
      cages, pas de mâts, pas de bandeau de gardien, pas de pourcentage sur la barre du convoi.
- [ ] Lancer les tests EditMode : tout ce qui passait doit passer encore.
- [ ] `CannonSkiff.cs` n'est plus employé nulle part. Il reste sur le disque parce que le dépôt
      m'interdit de toucher aux `.meta` ; supprime-le depuis la fenêtre Project si tu veux.

## 2. Les trois pannes de coop — à faire en premier

| Panne                                    | Geste                                                                                              | Ce qu'il faut voir                                                                                                 |
| ---------------------------------------- | ---------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------- |
| **Les coups d'un client ne portaient pas** | Le joueur **qui n'est pas l'hôte** frappe un rat, une pièce d'échecs, une chaloupe. Regarder la barre de vie. | Elle descend. Avant, elle ne bougeait pas : la créature n'accepte les dégâts que de la machine qui la simule, et rien ne portait le coup du client jusqu'à l'hôte. |
| **Tout le monde portait la même arme**     | Deux joueurs équipent des armes différentes à l'armurerie, puis entrent dans un niveau **sans frapper**. | Chacun voit l'autre avec **son** arme à lui. Avant, l'arme ne voyageait qu'accrochée à un coup.                    |
| **Le dédale de l'alien pouvait différer**  | Entrer à deux dans le niveau Alien, entamer l'alien jusqu'à la fuite, et comparer les deux plans.      | Le même dédale chez les deux, et l'alien au même endroit dedans. C'est cette panne qui te donnait un alien immobile et intouchable dans un labyrinthe qui ne menait nulle part. |

## 3. Haute mer — le navire

| Geste                                            | Ce qu'il faut voir                                                                                          |
| ------------------------------------------------ | ----------------------------------------------------------------------------------------------------------- |
| Regarder le navire au départ.                      | Une proue en coin, deux mâts gréés, un gaillard d'arrière sous la barre, un bastingage sur les flancs.       |
| Reculer jusqu'au bord du pont, sans sauter.        | **Le bastingage arrête.** C'est la seule pièce du gréement qui ait un collisionneur, et la seule qui change quelque chose. |
| Sauter par-dessus le bastingage, volontairement.   | On passe. Tomber reste possible, ce n'est plus un accident.                                                  |
| Se jeter à l'eau depuis le pont.                   | On perd un gros tiers de la barre de vie **et on réapparaît sur le pont**. Avant, c'était la mise à terre immédiate. |
| Se jeter à l'eau avec moins d'un tiers de vie.      | On tombe à terre, comme avant. La mer ne pardonne pas deux fois — c'est voulu.                               |
| **À deux** : le client se jette à l'eau.           | Il réapparaît sur le pont **chez les deux joueurs**, au même endroit. C'est l'hôte qui repêche : un client n'a pas le droit d'écrire la position de son propre avatar. |
| Regarder la boussole en virant.                    | L'aiguille tient le nord et tourne sous le navire. Elle ne montre plus l'arrivée.                            |

## 4. Haute mer — ce qu'on rencontre

| Geste                                                     | Ce qu'il faut voir                                                                                            |
| --------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- |
| Faire la traversée entière.                                 | **Plus une seule chaloupe canonnière.** Aucun boulet ennemi de toute la route. Si tu en croises une, le montage n'est pas repassé. |
| Regarder une chaloupe d'abordage qui approche.               | Une proue, un plat-bord, un mât à voile noire — et **une cage à la poupe, avec quelqu'un dedans**.             |
| Couler une chaloupe, puis s'approcher de la cage à la mer.    | Les barreaux tombent et le prisonnier parle. Tant que le navire n'est pas arrivé : « je ne sais pas encore quoi ». |
| Couler une chaloupe, arriver au bout de la route, revenir voir un prisonnier délivré. | Il nomme le gardien tiré : le kraken, le mégalodon ou le vaisseau fantôme.                        |
| **À deux** : chacun délivre un prisonnier différent.         | Les deux disent **le même** gardien. Ils lisent la même source, rien ne voyage pour cela.                      |

## 5. Haute mer — les gardiens

| Gardien           | Geste                                              | Ce qu'il faut voir                                                                                     |
| ----------------- | -------------------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| Kraken            | L'affronter et regarder les bras entre deux coups.   | Ils **ondulent**, lentement et pas tous ensemble. Avant : six cylindres droits et parfaitement immobiles. |
| Kraken            | Regarder un bras qui arme.                           | Il monte **et s'enroule vers l'arrière**, puis se déroule d'un coup en s'abattant.                       |
| Vaisseau fantôme  | Le laisser se ranger à couple.                        | Une coque à proue, château arrière, trois mâts et des **voiles en lambeaux** — on voit le ciel au travers. |
| Vaisseau fantôme  | Le laisser déverser.                                  | Les spectres arrivent **un par un, très souvent**, et non trois d'un coup toutes les quatre secondes.    |
| N'importe lequel  | Regarder le haut de l'écran pendant le combat.        | Le nom du gardien, et **le compte des abordeurs sur le pont** quand il y en a. Rien quand le pont est net. |
| **À deux**        | Comparer le compte d'abordeurs sur les deux écrans.   | **Le même chiffre.** Il est pris sur les créatures présentes, pas sur ce que le vaisseau a déversé — celui-ci ne le sait que chez l'hôte. |

## 6. Les autres niveaux touchés

| Niveau     | Geste                                                        | Ce qu'il faut voir                                                                             |
| ---------- | ------------------------------------------------------------ | ------------------------------------------------------------------------------------------------ |
| Convoi     | Regarder la barre de route en haut de l'écran.                 | Un **pourcentage** à droite de la jauge, qui monte avec la charrette. À deux : le même des deux côtés. |
| Dédale     | Ouvrir un coffre.                                              | Le couvercle se lève et la trouvaille se montre — **sans être donnée**. Un second `E` la prend.  |
| Dédale     | Ouvrir un coffre et s'en aller sans prendre, puis revenir.      | L'invite « prendre » revient. Hésiter ne fait pas perdre la trouvaille.                          |
| Dédale     | Employer la panacée.                                           | Un quart de la barre, et **quatorze secondes** avant de pouvoir la reprendre. Avant : la moitié toutes les trois secondes. |
| Dédale     | Frapper le minotaure longtemps avec **une seule** arme.          | Les coups portent toujours autant. Il ne s'endurcit plus.                                       |
| Alien      | Entamer l'alien jusqu'à sa fuite, puis entrer dans le dédale.    | Une **lueur verte** se devine par-dessus les murs : c'est la sortie. L'alien y reste immobile et intouchable, ce qui est sa conduite normale pendant cette phase. |
| Tous       | Jouer une vague à deux, puis la même seul.                      | Les créatures tiennent **plus longtemps à deux**. La mise à l'échelle ne vaut plus pour les seuls boss. |

## 7. Ce que je n'ai pas pu vérifier

Rien de cette recette n'a été joué : je ne peux pas lancer Unity, ni les tests EditMode, ni deux
clients. Ce qui a été vérifié se limite à la compilation des trois assemblies. Toutes les lignes
ci-dessus sont des constats à faire, pas des constats faits.

Deux points en particulier méritent ton œil plutôt que ma relecture :

- **Le repêchage à la mer** : la hauteur à laquelle on repose le joueur est un chiffre choisi sur
  plan (`PirateDeckHeight + 1.5`). Trop bas, il apparaît dans la coque ; trop haut, il retombe à
  côté. C'est le genre de réglage qui ne se voit qu'en tombant.
- **Le bastingage** : sa hauteur doit arrêter un joueur qui recule sans gêner un joueur qui se bat.
  Si l'on s'y coince en combattant, c'est qu'il est trop haut ou trop près du bord.

## 8. Si une ligne tombe

Écrire le niveau, le geste et le symptôme (ce qu'on voit, où, chez qui des deux) — pas une
impression d'ensemble.
