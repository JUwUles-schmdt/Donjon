# Recette — habiller le jeu de modèles importés

<!-- Le pont est posé. Rien n'a changé à l'écran tant qu'aucun modèle n'est sur le disque : c'est la
première chose à vérifier, et la seule qui puisse tomber sans qu'on ait rien importé. -->

## 1. Ce qui a été fait, en une phrase

Tout ce que le montage peint porte un **rôle** (« Rat », « CaveWall », « KrakenArm »). Si un modèle
existe pour ce rôle, il remplace la primitive **partout où ce rôle est peint**. Sinon, rien ne
change. Le modèle remplace **la forme, jamais le corps** : le collisionneur, la taille, la portée
des coups et les composants restent ceux de la primitive.

## 2. Vérifier que rien n'a bougé (avant d'importer quoi que ce soit)

- [ ] Lancer les tests EditMode. Treize nouveaux (`ArtCatalogTests`, `TintGroupTests`) ; tout ce qui
      passait doit passer encore.
- [ ] `Donjon > Monter le projet`. Le journal doit finir comme avant, plus une ligne de catalogue
      d'art.
- [ ] Ouvrir `Assets/Settings/ArtCatalog.asset` : une ligne par rôle, une centaine, toutes vides.
      **C'est la liste de tout ce qui est habillable.**
- [ ] Jouer un niveau : identique à hier. Une seule différence voulue — un ennemi en plusieurs
      morceaux **annonce désormais ses coups sur tous ses morceaux** et non sur le premier
      seulement. Regarder le kraken armer un bras, et le vaisseau fantôme.

## 3. Donner un modèle à quelque chose

Deux façons, la première suffit dans la plupart des cas.

### Par le nom du fichier — rien à cliquer

1. Importer un pack (Asset Store, Kenney, peu importe).
2. Créer `Assets/Art/Models/` s'il n'existe pas.
3. Y **copier** le modèle voulu et le renommer du rôle exact : `Rat.fbx`, `CaveWall.fbx`,
   `Chest.prefab`… Les extensions reconnues : `.prefab`, `.fbx`, `.obj`, `.blend`, `.glb`, `.gltf`.
4. `Donjon > Monter le projet`.

Copier plutôt que déplacer : le pack reste entier, et supprimer le fichier de `Art/Models` suffit à
revenir aux primitives.

### Par le catalogue — quand il faut corriger

`Assets/Settings/ArtCatalog.asset`, ligne du rôle :

| Champ           | À quoi il sert                                                                 |
| --------------- | ------------------------------------------------------------------------------ |
| **Model**       | Le modèle, glissé depuis n'importe où. Prime sur la convention de nom.          |
| **Fit To Shape**| Coché : le modèle est mis à la taille de la primitive. Décoché : sa taille d'origine. |
| **Scale**       | Grossissement après ajustement. `1` = la taille de la primitive.                |
| **Euler**       | Correction d'orientation, pour un modèle qui ne regarde pas devant lui.         |
| **Offset**      | Correction de position, pour un pivot mal placé.                                |

**Ce catalogue est le seul asset du montage qui ne se refait pas.** Le montage y ajoute les rôles
nouveaux, retire les rôles disparus qui ne portent rien, et ne touche jamais à un modèle posé. Une
ligne dont le rôle a disparu mais qui porte un modèle est gardée et signalée dans le journal.

## 4. Ce qu'il faut voir, une fois un modèle posé

| Geste                                                        | Ce qu'il faut voir                                                                 |
| ------------------------------------------------------------ | ------------------------------------------------------------------------------------ |
| Poser un modèle sur `Rat`, monter, jouer la cave.              | Des rats à la place des capsules, **à la même taille**, et la chasse se joue pareil. |
| Frapper un rat habillé.                                        | Il encaisse comme avant : le collisionneur est resté celui de la capsule.           |
| Le laisser armer une morsure.                                  | **Il devient orange battant**, modèle compris. Si la couleur ne prend pas, voir §6.  |
| Poser un modèle sur `CaveWall`.                                | Tous les murs de la cave d'un coup. C'est le rôle qui habille, pas l'objet.          |
| Retirer le modèle et remonter.                                 | Le jeu d'avant, exactement.                                                          |
| Poser un modèle couché ou à l'envers.                          | Corriger par **Euler** dans le catalogue, pas en modifiant le fichier importé.       |

## 5. La liste de courses

Je ne peux pas atteindre l'Asset Store — il faut ton compte et le Package Manager. Ce que je peux
faire, c'est dire quoi chercher, et par où commencer.

**Par où commencer, sans compte ni fenêtre à ouvrir** : les packs de **Kenney** (kenney.nl) sont en
CC0 — aucune licence à respecter, aucune attribution, et le format `.fbx`/`.glb` se glisse
directement dans `Art/Models`. Ils sont en outre stylisés et de tailles régulières, ce qui va bien à
un jeu bâti en primitives : un pack réaliste à côté d'un couloir en cubes se voit plus qu'il
n'aide. Dans le même esprit : **Quaternius**, **Poly Pizza**.

| Famille              | Rôles concernés (les principaux)                                   | Quoi chercher                                        |
| -------------------- | -------------------------------------------------------------------- | ------------------------------------------------------ |
| Créatures            | `Rat`, `RatEnrage`, `RatToxique`, `RatAlpha`, `VaultBeast`, `Alien`   | « low poly animals », « dungeon monsters », « creature pack » |
| Humanoïdes           | `Brigand`, `PirateBoarder`, `ArenaBrawler`, `GhostSpectre`, `Player`  | « low poly characters », « pirate characters »        |
| Armes                | `Epee`, `Rapiere`, `Massue`, `Balai`                                  | « weapon pack low poly »                              |
| Décor de donjon      | `CaveWall`, `CaveFloor`, `ChessWall`, `ChessDoor`, `Boundary`         | « dungeon modular », « stylized walls »               |
| Marine               | `ShipHull`, `Mast`, `Sail`, `BoardingSkiff`, `Cannon`, `Kraken*`      | « pirate ship low poly », « sea monster »             |
| Mobilier et objets   | `Chest`, `Treasure`, `Cart`, `ArmoryRack`, `DustPile`                 | « props pack », « treasure chest »                    |
| Échecs               | `ChessPiece1` à `ChessPiece6`                                         | « chess set low poly » — six pièces d'un coup         |

La liste exacte et complète des rôles est dans le catalogue, jamais dans ce document : elle est
relevée sur les matériaux à chaque montage, et un document la recopierait pour rien.

**Un conseil de poids** : un rôle peint des centaines de fois — les murs, le sol — pose une copie du
modèle à chaque endroit. Un mur à trois cents triangles va bien ; un mur à trente mille fera ramer
un dédale de deux cent vingt-cinq cases.

## 6. Ce que ce pont ne fait pas

- **Il n'anime rien.** Un modèle posé est une statue : le rat glisse au lieu de courir. Un modèle
  rigué a besoin d'un `Animator` et de clips, que rien ne câble encore. C'est le chantier d'après,
  et il vaut d'être fait après avoir vu à quoi ressemble le jeu habillé.
- **La teinte d'annonce suppose un shader d'URP.** Elle écrit `_BaseColor` ; un modèle livré avec un
  shader maison ou un matériau du rendu intégré ne prendra pas la couleur — les coups s'annonceront
  alors par le seul mouvement. Remède : `Edit > Rendering > Materials > Convert Selected` sur les
  matériaux du pack.
- **Ce qui est bâti à l'exécution garde ses cubes** : les murs du dédale de l'alien, creusés en jeu.
  Les habiller demande de passer par la même porte côté exécution, ce qui n'est pas fait.
- **Aucun son.** Le projet n'a toujours pas un seul fichier audio.

## 7. Ce que je n'ai pas pu vérifier

Rien de cette recette n'a été joué : je ne peux lancer ni Unity, ni les tests EditMode. Ce qui a été
vérifié se limite à la compilation des trois assemblies et aux treize tests écrits — qui, eux, n'ont
pas été exécutés. Et je n'ai posé aucun modèle : l'ajustement d'un modèle réel dans le volume d'une
primitive est précisément ce qui se juge à l'œil, sur le premier essai.

Le premier essai à faire, et le plus parlant : **un seul rôle, `Chest`**. Il est petit, isolé, posé
à un seul endroit du dédale, et l'on voit immédiatement si l'échelle, l'orientation et le
recentrage tombent juste.

## 8. Si une ligne tombe

Écrire le rôle, le modèle et le symptôme — le modèle dans le sol, à l'envers, minuscule, invisible,
ou la teinte d'annonce qui ne prend pas.
