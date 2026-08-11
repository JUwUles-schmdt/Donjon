# Recette — la boucle et l'argent, décidés par l'hôte

<!-- Une ligne = un geste et ce qu'il faut voir. Tout se joue à deux : ce lot ne change rien au solo,
et c'est justement la première chose à vérifier. -->

## 1. Avant tout : le solo n'a pas bougé

- [ ] Lancer les tests EditMode. Deux d'entre eux ont changé de forme (`ProgressionStateTests` juge
      maintenant un code de refus plutôt qu'une phrase) et cinq sont nouveaux ; tout ce qui passait
      doit passer encore.
- [ ] Une partie seule, un niveau du hub, du lancement au retour. Bandeau d'issue, gain versé,
      cagnotte à jour, nouvelle offre au retour. Rien de tout cela ne doit avoir changé — hors
      ligne, cette machine est son propre hôte, et c'est le chemin d'avant qui s'exécute.
- [ ] Un achat au shop en solo, un achat refusé faute d'argent. Le message est le même qu'avant, le
      « il manque N » compris.

Pas besoin de repasser `Donjon > Monter le projet` : aucun asset, aucune scène, aucun prefab n'est
touché par ce lot.

## 2. L'issue du niveau

| Geste                                                                | Ce qu'il faut voir                                                                                                            |
| -------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- |
| À deux, finir un niveau (réussite).                                    | Le bandeau d'issue **chez les deux**, avec le même gain écrit, et le décompte de retour au hub qui part chez les deux.          |
| À deux, échouer un niveau (minuteur à zéro).                           | Même chose, en échec. Avant : le client ne voyait aucun bandeau et se croyait encore en niveau.                                 |
| **Le client** se fait mettre à terre pendant que l'hôte tient debout.   | Le niveau **continue**. Avant, le client concluait à l'échec de l'équipe dès que sa propre barre tombait, et rentrait au hub seul. |
| Regarder la cagnotte des deux joueurs après une réussite.              | **Le même solde**, augmenté du gain une seule fois. Le « +100 » du bandeau est un affichage : ce qui crédite, c'est l'annonce d'économie. |

## 3. Le tableau de quêtes

| Geste                                                    | Ce qu'il faut voir                                                                                       |
| -------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------- |
| À deux au hub, ouvrir le tableau de quêtes des deux côtés. | **Les trois mêmes niveaux**, dans les trois mêmes pools. Avant, chaque machine tirait les siens, et l'hôte lançait un niveau dont le client n'avait jamais vu la carte. |
| Revenir d'un niveau, rouvrir le tableau des deux côtés.    | Trois nouveaux niveaux, les mêmes chez les deux.                                                          |
| Rejoindre une partie déjà posée au hub, puis ouvrir le tableau. | L'offre est là **tout de suite**, sans attendre un niveau. C'est l'hôte qui la redit à l'arrivant.    |
| Regarder le tableau côté client pendant la première seconde après un retour au hub. | Il peut montrer un instant l'offre précédente, le temps que celle de l'hôte arrive. C'est voulu : un client n'invente jamais d'offre. |

## 4. Le shop à deux

| Geste                                                        | Ce qu'il faut voir                                                                                              |
| ------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------ |
| **Le client** achète un palier qu'il peut payer.               | « Demande envoyée à l'hôte… », puis la ligne passe au palier suivant et la cagnotte baisse — **chez les deux**. Avant : « seul l'hôte peut acheter », et rien. |
| **Le client** achète un palier trop cher pour la cagnotte.     | « Il manque N pour ce palier. » Le refus vient de l'hôte ; le chiffre, lui, est calculé chez le client.           |
| **Le client** achète une piste déjà au palier maximal.         | « Palier maximal déjà atteint. »                                                                                 |
| L'hôte achète un palier.                                       | La ligne et la cagnotte suivent **chez le client**, sans qu'il ait rien fait.                                     |
| Rejoindre une partie où l'hôte a déjà 3000 pièces et des paliers. | Le shop du nouveau venu montre **la cagnotte et les paliers de l'hôte**, pas les siens.                       |

## 5. Ce qui n'est pas encore réparé, et ne compte pas comme une panne

- Les points de vie des joueurs ne voyagent toujours pas : chacun voit sa propre barre, et la mise à
  terre se décide chacun de son côté. C'est ce qui rend la ligne « le client à terre » de la
  section 2 vérifiable — l'hôte, lui, ne sait même pas que le client est tombé.
- Le pseudo ne voyage pas : les distants restent « Joueur N ».
- La sauvegarde reste celle de l'hôte, et de lui seul. Un client qui joue chez un ami ne voit pas sa
  propre progression solo modifiée — et ne voit pas non plus la partie de l'ami enregistrée chez lui.

## 6. Ce que je n'ai pas pu vérifier

Rien de cette recette n'a été joué : je ne peux lancer ni Unity, ni les tests EditMode, ni deux
clients. Ce qui a été vérifié se limite à la compilation des trois assemblies. Toutes les lignes
ci-dessus sont des constats à faire, pas des constats faits.

Le point qui mérite ton œil plutôt que ma relecture : **l'aller-retour d'un achat**. Entre le clic du
client et le palier acquis, il y a un tour de réseau complet — demande, arbitrage, état redit. Si le
message d'attente reste affiché alors que la ligne a bougé, ou l'inverse, c'est là qu'il faut
regarder.

## 7. Si une ligne tombe

Écrire le geste et le symptôme (ce qu'on voit, où, chez qui des deux) — pas une impression
d'ensemble.
