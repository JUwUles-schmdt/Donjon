<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Donjon — Multijoueur : un seul monde pour toute l'équipe

## Target

Tout ce qui se produit dans une partie à plusieurs — ennemis, dégâts, trouvailles, cagnotte, paliers, issue d'un niveau — est décidé une seule fois pour toute l'équipe, et chaque joueur en voit le même résultat.

## Hard constraints

- La session accueille de 1 à 4 joueurs. Le jeu reste **intégralement jouable en solo**, sans mode, règle, écran ni équilibrage distincts, et une scène ouverte seule dans l'éditeur reste jouable telle quelle.
- **L'hôte décide seul de tout ce qui est commun** : existence, position et points de vie des ennemis, tirages aléatoires, trouvailles posées, cagnotte, paliers d'amélioration, issue et récompense d'un niveau. Un client ne peut ni s'attribuer de l'argent ou un palier, ni déclarer une victoire, ni modifier l'état d'un autre joueur.
- **Les mécanismes d'état répliqué et d'appel distant du SDK réseau sont inaccessibles depuis l'assembly du jeu** (démonstration en Context). La solution ne peut reposer que sur : la réplication de transformations d'objets, les intentions transmises du joueur vers l'hôte, un canal de messages fiables de bout en bout, la création et la destruction d'objets par l'hôte, et le chargement de scène mené par l'hôte. Toute conception qui suppose de l'état répliqué déclaratif ou des appels de méthode distants est irrecevable.
- **La récolte des coffres du dédale reste individuelle** : chacun ouvre les siens, et un coffre vidé ne disparaît que pour celui qui l'a ouvert. C'est une règle de jeu voulue, pas un défaut à corriger. Le tracé du dédale, lui, est identique sur toutes les machines.
- La partie se joue sur la progression et la sauvegarde de **l'hôte** ; c'est elle qui est lue au démarrage et écrite à la fin. **La sauvegarde d'un joueur qui rejoint n'est jamais écrite** : jouer chez quelqu'un d'autre ne touche pas à sa propre progression solo, qu'il retrouve intacte.
- Aucune règle de niveau existante ne change : conditions de réussite, conditions d'échec et montants versés restent ceux d'aujourd'hui.
- Le montage — scènes, prefabs, liaisons — reste **produit par script et reproductible** : aucune liaison établie à la main ne doit être nécessaire pour que le résultat fonctionne.
- La validation en jeu se fait dans l'éditeur ouvert par Jules. Aucun lancement du moteur en ligne de commande n'est autorisé, ce qui interdit toute preuve automatisée du comportement en jeu.

## Non-goals

- **La reprise d'hébergement** : quand l'hôte quitte, la partie se termine pour tout le monde. Aucune migration d'hôte.
- **La prédiction côté client** : les gestes d'un joueur peuvent coûter un aller-retour avant d'être confirmés à l'écran. Rendre ses propres actions instantanées est un chantier distinct.
- **La résistance à un hôte malveillant** : l'autorité de l'hôte est la limite de la protection. Seuls les clients sont bridés.
- **La reconnexion** d'un joueur déconnecté en cours de partie, et la reprise d'une partie sauvegardée à plusieurs.
- **Le rééquilibrage pour quatre joueurs** : nombre d'ennemis, difficulté et récompenses restent réglés comme aujourd'hui, même si l'équipe est plus nombreuse.
- **La récolte partagée des coffres du dédale** : elle reste individuelle, voir les contraintes dures.
- Le chat, la voix, les émotes, le matchmaking public, les salons persistants, et le jeu au-delà de 4 joueurs.
- Le remplacement du choix technique de fond (hébergement par un joueur, jonction par code de salon), déjà arrêté.

## Done-when

- Deux joueurs d'une même partie, dans un même niveau, voient **les mêmes ennemis au même endroit avec les mêmes points de vie** ; un ennemi tué par l'un disparaît chez l'autre, et un ennemi qui frappe l'un est vu le frappant par l'autre.
- Le dédale du coffre-fort présente **le même tracé pour tous**, tandis que chacun y ouvre ses propres coffres et qu'un coffre vidé ne disparaît que pour celui qui l'a ouvert.
- Un niveau **se termine au même instant pour toute l'équipe**, sur la même issue, et verse son montant une seule fois.
- La cagnotte et les paliers d'amélioration affichent **la même valeur chez tous les joueurs**, et un achat fait par l'un est vu par les autres sans qu'ils aient à rien faire.
- Un joueur mis à terre l'est **sur tous les écrans** ; un coéquipier peut le relever et il se relève partout ; l'équipe échoue quand tous sont à terre.
- Chaque joueur voit **le nom réel de ses coéquipiers**, et non un numéro d'ordre.
- Un client qui tente de se donner de l'argent, un palier ou une victoire **n'y parvient pas** : l'état commun observé par les autres joueurs reste inchangé.
- Une partie jouée seul se déroule **exactement comme avant** ce chantier, y compris en ouvrant directement une scène de niveau dans l'éditeur.

## Stakeholders

- Decider : Jules — arbitre le périmètre et les règles de jeu ; a confirmé le 2026-08-07 que le chantier couvre tout le multijoueur.
- Owner : Jules, auteur du projet.
- Consumer : une équipe de 1 à 4 joueurs ; l'hôte et les clients ont des rôles techniques distincts mais la même expérience de jeu.

## Context

- Brief consolidé et sources : [`brief.md`](./brief.md). Boucle de jeu et économie déjà spécifiées : [`../2026_08_03_boucle-de-jeu-niveaux-economie/spec.md`](../2026_08_03_boucle-de-jeu-niveaux-economie/spec.md).
- **Preuve de la contrainte sur le SDK**, établie le 2026-08-07 : le tisseur de code génère, pour l'état répliqué déclaratif et les appels distants, des accès à trois champs `internal` de `Fusion.Runtime.dll` (`NetworkBehaviour.Ptr`, `InvokeRpc`, `ObjectIndex`) ; l'`InternalsVisibleTo` de cette DLL ne couvre aucune assembly du jeu, et le tisseur n'émet pas d'`IgnoresAccessChecksTo`. L'accès échoue donc à l'exécution. Corroboration : la partie Unity du SDK, livrée en source, n'emploie elle-même aucun des deux. Détail et numéros de ligne dans le brief.
- **Déjà acquis** et à ne pas refaire : jonction par code de salon, avatars répliqués simulés par l'hôte, chargement de scène mené par l'hôte, et relais des gestes d'arme par le canal fiable (écrit le 2026-08-07, **jamais essayé en jeu** — à confirmer avant de s'appuyer dessus).
- **Décisions de jeu de Jules** : la récolte des coffres du dédale est individuelle (2026-08-06) ; la sauvegarde d'un joueur qui rejoint reste intacte (2026-08-07).
