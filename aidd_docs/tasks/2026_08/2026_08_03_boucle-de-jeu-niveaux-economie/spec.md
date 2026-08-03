# Donjon — Boucle de jeu : niveaux, économie et améliorations

## Target

Permettre à une équipe de 1 à 4 joueurs d'enchaîner des niveaux choisis parmi trois pools de difficulté, de gagner de l'argent proportionnel à la difficulté réussie, et de le dépenser en améliorations d'armes et d'armures entre deux niveaux.

## Hard constraints

- La session accueille de 1 à 4 joueurs ; le jeu reste intégralement jouable en solo, sans mode ni règle distincts.
- Il existe exactement trois pools de difficulté : facile, moyen, difficile.
- À chaque passage au hub, l'équipe se voit proposer exactement trois niveaux, un tiré au hasard dans chaque pool.
- L'hôte de la session est le seul à décider quel niveau est lancé ; les autres joueurs le suivent sans pouvoir bloquer ni annuler.
- L'équipe partage une cagnotte unique : un seul solde, visible à l'identique par tous, débité par tout achat quel qu'en soit l'acheteur.
- Les améliorations achetées sont communes à toute l'équipe : un palier payé par un joueur est acquis immédiatement pour tous les joueurs de la même sauvegarde, sans achat ni paiement supplémentaire de leur part.
- Le montant versé à la réussite d'un niveau dépend uniquement de la difficulté du pool dont il provient : 100 pour un niveau facile, 200 pour un niveau moyen, 350 pour un niveau difficile.
- Un échec ne verse aucun argent et ne retire ni la cagnotte accumulée ni les améliorations déjà achetées.
- Un achat est impossible si la cagnotte est insuffisante ; aucun solde négatif ne peut exister.
- L'argent et le choix du niveau font autorité côté hôte de la session : un client ne peut pas modifier le solde de l'équipe, s'attribuer une amélioration non payée, ni imposer un niveau.
- Tous les niveaux, quel que soit leur thème, respectent un même contrat commun : démarrage avec l'équipe complète, condition de réussite, condition d'échec, retour au hub, montant versé. Ajouter un niveau à un pool ne doit rien changer à la boucle.
- Les quatre thèmes déjà arrêtés se répartissent ainsi : ménage (facile), pirate (moyen), échecs (difficile), alien (difficile).
- Les améliorations forment des pistes de trois paliers, achetés dans l'ordre, sans possibilité de sauter un palier ni de dépasser le troisième. Le premier palier de chaque piste est gratuit et acquis dès le départ : seuls les deuxième et troisième s'achètent.
- L'armure forme une piste unique qui augmente les points de vie maximum, aux prix 200 puis 1500.
- Chaque type d'arme forme sa propre piste, qui augmente les dégâts qu'il inflige, aux prix 150 puis 400. Améliorer un type n'améliore aucun autre.
- Trois types d'armes existent : épée, rapière et massue. Tous sont disponibles dès le départ à leur premier palier, et se distinguent par leurs dégâts, leur cadence et leur portée.
- Chaque joueur équipe le type d'arme de son choix, indépendamment des autres ; les paliers, eux, restent communs à l'équipe : un palier payé pour un type profite à tout joueur portant ce type.
- Les affrontements opposent les joueurs à des ennemis contrôlés par le jeu. Aucun joueur ne peut blesser un autre joueur.
- Un joueur dont les points de vie tombent à zéro est mis à terre, immobilisé, et peut être relevé par un coéquipier ; le niveau n'échoue que lorsque toute l'équipe est à terre en même temps.
- Le jeu s'ouvre sur un écran de session, d'où l'on lance la partie et d'où l'on peut ajouter jusqu'à trois joueurs supplémentaires à la session avant d'entrer dans le hub.
- La cagnotte et les paliers d'amélioration atteints sont conservés sur le disque et rechargés au lancement suivant du jeu : fermer le jeu ne fait perdre aucune progression.
- Une run n'a pas de condition de fin : l'équipe enchaîne les niveaux aussi longtemps qu'elle le souhaite et la session s'arrête uniquement quand les joueurs la quittent.
- Une partie se déroule toujours sur une seule sauvegarde, celle de l'hôte : les joueurs qui la rejoignent partagent sa cagnotte et ses paliers d'amélioration pour toute la durée de la session, et leur propre progression sauvegardée n'est ni lue ni modifiée.

## Non-goals

- Le contenu jouable complet des quatre niveaux thématiques : ménage, pirate, échecs et alien restent des niveaux minimalistes servant uniquement à prouver le contrat commun (on y entre, on peut y réussir, on peut y échouer, on en revient payé ou non).
- Le raccordement effectif du multijoueur en ligne : la session reste locale à ce stade, la notion d'hôte et l'autorité sur l'argent existent dans les règles mais ne traversent pas encore le réseau.
- Le matchmaking public, les lobbies en ligne, les invitations et la reconnexion en cours de partie.
- La synchronisation de la progression sauvegardée entre les machines de plusieurs joueurs, et tout stockage distant de cette progression.
- Le vote des joueurs sur le niveau, et toute possibilité de retirer une nouvelle proposition de niveau.
- La revente ou le remboursement d'une amélioration achetée.
- L'équilibrage fin de l'économie et de la courbe de puissance.
- Le combat entre joueurs, sous quelque forme que ce soit.
- Les types d'armes au-delà des trois retenus : les suivants viendront plus tard, le modèle de données devant seulement pouvoir les accueillir sans être repris.
- Le lobby en ligne : l'écran de session ne compose que des sessions locales, il ne cherche ni ne rejoint aucune partie distante.
- Le contenu artistique définitif : modèles, animations, sons et interface sont provisoires.

## Done-when

- Un joueur seul lance une session et la partie se déroule de bout en bout ; jusqu'à trois joueurs supplémentaires peuvent la rejoindre et la même partie se déroule à quatre.
- Depuis le hub, l'équipe voit trois niveaux proposés, un par pool, identifiés par leur difficulté ; ces propositions sont retirées au sort à chaque retour au hub.
- L'hôte lance un des trois niveaux proposés et tous les joueurs présents s'y retrouvent ensemble.
- Réussir un niveau ramène l'équipe au hub et augmente la cagnotte commune ; le gain observé pour un niveau difficile est supérieur à celui d'un niveau moyen, lui-même supérieur à celui d'un niveau facile.
- Échouer un niveau ramène l'équipe au hub avec une cagnotte inchangée et les améliorations déjà achetées toujours actives.
- Au hub, un joueur ouvre le shop, achète une amélioration d'arme ou d'armure, et le solde affiché diminue du même montant pour tous les joueurs.
- Une tentative d'achat au-delà du solde disponible est refusée et laisse la cagnotte intacte.
- L'effet d'une amélioration achetée est observable en jeu par tous les joueurs de la session dès le niveau suivant, et pas seulement par celui qui l'a payée : plus de points de vie maximum pour l'armure, plus de dégâts pour les porteurs du type d'arme amélioré.
- Améliorer un type d'arme laisse les dégâts des deux autres types inchangés.
- Deux joueurs portant des types d'armes différents infligent des dégâts différents, chacun bénéficiant des paliers payés pour le type qu'il porte.
- Un joueur qui rejoint une partie voit la cagnotte et les paliers de l'hôte, et retrouve sa propre progression inchangée lorsqu'il relance sa partie à lui.
- Le troisième palier atteint dans une piste, plus aucune amélioration de cette piste n'est proposée à l'achat.
- Un joueur tombé à zéro point de vie est immobilisé, et un coéquipier peut le remettre debout ; l'équipe entière à terre au même moment ramène au hub sans gain.
- Une attaque d'un joueur ne retire aucun point de vie à un autre joueur.
- Le jeu s'ouvre sur l'écran de session, où la session se porte de un à quatre joueurs avant que la partie ne commence.
- Quitter le jeu puis le relancer restitue la cagnotte et les paliers d'amélioration tels qu'ils étaient à la fermeture.
- L'équipe peut enchaîner les niveaux sans limite : aucun écran de fin, de bilan ou de victoire n'interrompt la boucle.
- Un niveau supplémentaire ajouté dans un pool apparaît dans les propositions sans qu'aucune règle de la boucle (hub, sélection, économie, shop) n'ait été retouchée.

## Stakeholders

- Decider : Jules, auteur du projet, tranche tout arbitrage de game design et de périmètre.
- Owner : Jules, seul mainteneur du projet à ce stade.
- Consumer : groupes de 1 à 4 joueurs jouant ensemble sur une même session.

## Context

- Décisions prises en amont de ce spec, en réponse aux zones laissées ouvertes par la demande initiale : cagnotte partagée plutôt qu'individuelle, hôte seul décideur du niveau plutôt que vote, échec sans aucun gain plutôt que gain partiel ou perte de progression, barème 100/200/350 volontairement resserré pour que le farm en facile reste viable, améliorations réduites à une caractéristique par catégorie sur trois paliers, progression sauvegardée localement, et boucle sans fin.
- Le périmètre de cette itération est le noyau de la boucle. Les quatre niveaux thématiques sont volontairement traités comme du contenu ultérieur, chacun devant se brancher sur le contrat de niveau commun défini ici.
- Le projet a déjà arrêté sa solution de multijoueur ainsi que ses conventions de code et d'organisation ; voir `CLAUDE.md` à la racine du dépôt. L'autorité côté hôte exigée plus haut vise à rendre ce raccordement possible sans réécrire l'économie.
- Un début d'interaction avec un point de vente existe déjà dans le dépôt et préfigure le shop du hub.
- Le support de la sauvegarde (format et emplacement du fichier) est un choix d'implémentation qui relève du plan ; le spec ne contraint que ce qui doit survivre à une fermeture du jeu et à qui appartient la sauvegarde qui fait foi en partie à plusieurs.
