# Recette — la cave, ses toiles et ses rats

<!-- Une ligne = un geste et ce qu'il faut voir. Jamais « vérifier que ça marche ». Le montage vient
avant tout le reste : les toiles, les agencements de salle et les trois espèces de rats sont
produits par la fabrique, et tant qu'elle n'est pas repassée, la cave est celle d'avant. -->

## Ce qui a changé, en une phrase

La cave fait maintenant cinq à neuf salles au lieu d'une ou deux, chacune tirée parmi quatre
agencements ; le Ménage y ajoute des toiles au plafond et dure cinq à dix minutes ; la cave aux rats
compte trois espèces de plus, dont un alpha rare qui fait mordre les rats ordinaires tant qu'il vit.

## 1. Le montage, avant tout le reste

- [ ] Rouvrir Unity, puis `Donjon > Monter le projet`. Sans ce passage : pas de toiles, pas de rats
      autres que le commun, une seule sorte de salle, et l'avatar sans son porte-venin.
- [ ] Lancer les tests EditMode. Les deux fichiers neufs — `RatPackTests` et `PlayerPoisonTests` —
      doivent passer au vert, ainsi que tout ce qui passait déjà.
- [ ] Constater dans la console que `MontageValidator` ne se plaint pas d'un champ de modèle vide :
      la cave aux rats en a trois de plus (`_ragingRatPrefab`, `_toxicRatPrefab`, `_alphaRatPrefab`)
      et le Ménage un (`_webPrefab`), tous remplis par le montage.

## 2. La cave — le décor partagé par les deux niveaux

| Geste                                                        | Ce qu'il faut voir                                                                                                            |
| ------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------- |
| Ouvrir le Ménage, puis en sortir et y revenir plusieurs fois.  | La cave n'a **jamais moins de cinq salles**. C'est un plancher, pas une chance : une visite à une seule salle est une régression. |
| Parcourir une cave entière et regarder les salles.             | Elles ne se ressemblent pas : quatre gros piliers, ou deux rangées de colonnes, ou des caisses basses avec deux étagères, ou un bassin de pierre au milieu. |
| Entrer dans chaque salle.                                      | **Aucune n'est noire.** Quatre torches par salle, quel que soit son agencement.                                                  |
| Traverser une salle à citerne.                                 | Le bassin ne se traverse pas : on en fait le tour. Il ne doit pas non plus être franchissable d'un saut.                          |

## 3. Le Ménage

| Geste                                                            | Ce qu'il faut voir                                                                                                       |
| ---------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------- |
| Entrer dans le niveau et lever les yeux.                           | Des toiles blanches sous le plafond, trois par salle, posées de biais et à des angles différents.                          |
| Se placer sous une toile et donner des coups de balai **sans viser en l'air**. | Elle rétrécit vers son centre en restant collée au plafond, puis disparaît. Cinq coups environ. Si elle est hors de portée, c'est une panne : le niveau deviendrait infinissable. |
| Marcher sous une toile.                                            | On passe dessous sans la toucher. Aucune ne doit bloquer le passage ni faire trébucher.                                    |
| Nettoyer toutes les taches au sol d'une salle **sans** ses toiles. | Le niveau **ne se termine pas**. Toiles et taches comptent dans le même total.                                             |
| Jouer le niveau en entier, seul, en cherchant vraiment.            | Entre cinq et dix minutes selon ce que le tirage a creusé, et de la marge au minuteur en finissant. |
| Regarder le minuteur au départ de deux visites différentes.        | Il n'est pas le même : il se calcule depuis le nombre de salles (une minute et demie, plus un peu plus d'une minute par salle). |

## 4. La cave aux rats — les trois espèces

| Geste                                                    | Ce qu'il faut voir                                                                                                          |
| -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| Entrer dans le niveau et regarder ce qui court.            | Des rats **gris** qui détalent, teintés de bleu froid tant qu'ils fuient — sans que leur gris disparaisse pour autant.        |
| Chercher un rat **rouge**.                                 | Il vient sur vous de lui-même, sans qu'aucun alpha ne soit en jeu, et il ne décroche jamais. Il bat en orange avant de mordre. |
| Se laisser mordre par un rat **vert acide**.               | La barre de vie continue de descendre après la morsure, par crans réguliers, pendant environ six secondes.                    |
| Se faire mordre deux fois de suite par des verts.          | Ça descend **plus vite**, pas plus longtemps : le venin s'arrête au plus tard six secondes après la dernière morsure.        |
| Se faire relever par un coéquipier après un empoisonnement. | Le venin est dissipé : on ne retombe pas dans la foulée.                                                                     |

## 5. La cave aux rats — l'alpha

> C'est la seule bête du niveau qui change ce que font les autres. Deux visites sur trois n'en ont
> pas : ne pas en croiser un n'est **pas** une panne, en croiser trois en est une.

| Geste                                                          | Ce qu'il faut voir                                                                                                    |
| -------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------ |
| Rejouer le niveau jusqu'à tomber sur un gros rat **presque noir**. | Il est visiblement plus gros que les autres, et il n'y en a **qu'un** dans toute la cave.                              |
| S'approcher de lui avec des rats gris autour.                    | Les gris **cessent de fuir** et viennent mordre. Leur teinte bleue s'en va, ils battent en orange avant chaque morsure. |
| S'éloigner de lui de plus d'une demi-salle avec des gris autour. | Les gris redeviennent des fuyards.                                                                                     |
| **L'abattre** au milieu de sa meute.                             | Tous les gris redeviennent fuyards **aussitôt**. C'est la vérification qui compte le plus de cette recette.            |
| L'abattre, puis chercher les rouges et les verts.                | Ils continuent de mordre. Sa mort ne désarme que les gris.                                                             |

## 6. À deux joueurs

| Question                                | Geste                                                                        | Ce qu'il faut voir                                                                                             |
| --------------------------------------- | ------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------ |
| La cave est-elle la même chez les deux ? | Entrer à deux dans le Ménage et comparer le nombre de salles et leurs agencements. | **Identiques.** Le décor est écrit dans la scène au montage, il ne se tire pas en jeu — un écart ici serait grave. |
| Les espèces sont-elles les mêmes ?       | Entrer à deux dans la cave aux rats et comparer les couleurs, bête par bête.       | Chaque rat est de la même couleur chez les deux. L'espèce est écrite dans le prefab, elle ne se décide pas deux fois. |
| L'alpha est-il le même ?                 | Chercher l'alpha à deux.                                                          | S'il y en a un, les deux joueurs le voient, au même endroit — et il n'y en a pas un chez l'un et zéro chez l'autre. |
| La meute réagit-elle pareil ?            | Le **client** abat l'alpha pendant que l'hôte regarde les gris.                    | Les gris redeviennent fuyards **sur les deux écrans**, au même moment.                                          |
| Les toiles                               | Nettoyer une toile à deux, chacun frappant.                                       | Elle rétrécit une seule fois — pas deux fois plus vite chez l'un que chez l'autre — et disparaît chez les deux.  |

## 7. Ce qui n'est pas couvert, et qu'il ne faut pas rapporter comme une panne

- **Le venin d'un rat ne traverse pas encore le réseau**, pas plus que les autres dégâts d'ennemi :
  les points de vie d'un joueur restent locaux, c'est un non-goal déjà écrit du socle réseau. Le
  venin hérite de cette limite, il ne l'aggrave pas.
- **Le rat de l'arène (Colosseum) reste inoffensif** : il est de l'espèce commune, et il n'y a pas
  d'alpha dans une arène.
- Le compte de rats de la cave a doublé (deux terriers par salle) : le minuteur suit, c'est voulu.

## 8. Si une ligne tombe

Une ligne cochée à moitié n'est pas cochée. Écrire à la place le niveau, la salle, la bête et le
symptôme observé (ce qu'on voit, où, chez qui des deux) — pas une impression d'ensemble.
