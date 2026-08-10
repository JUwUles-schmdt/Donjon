# Relevé des huit niveaux, lu sur le disque

<!-- Réponse à la phase 2 du plan. Rien ici n'a été constaté à l'écran : chaque ligne cite un champ
lu par du texte ou par du code, jamais une impression. Le TBD de spec.md — quels niveaux Jules a
effectivement vus vides, et à quelle date du dépôt — n'est pas fermé par ce relevé : je n'ai pas ce
souvenir-là, seulement les trois niveaux qu'il a nommés dans le message qui a ouvert ce chantier
(la cave aux rats, le dédale aux coffres, la haute mer) et l'état du dépôt à la date de ce relevé,
2026-08-10. -->

## Ce qui est établi une fois pour toutes, avant les huit lignes

- Le GUID de `SimulationPump` (`f927c80824e6075438ccc10324ade678`) n'apparaît dans aucun des seize
  prefabs de `Assets/Prefabs/Enemies/` ni dans aucune des huit scènes de `Assets/Scenes/Levels/` —
  vérifié par recherche du GUID sur le texte des seize `.prefab` et des huit `.unity`. Toute
  créature ou tout mobile de scène qui porte `NetworkObject` aujourd'hui est donc **immobile** en
  partie comme en solo, indépendamment de ce que ce relevé constate niveau par niveau : c'est la
  panne déjà rouverte par
  [`../2026_08_10_multijoueur-spawn-mouvement/phase-1.md`](../2026_08_10_multijoueur-spawn-mouvement/phase-1.md),
  pas celle que ce chantier rouvre. Un verdict « peuple » ci-dessous dit qu'un ennemi apparaît, pas
  qu'il bouge.
- `Chest.prefab` et `VaultTreasure.prefab` — que `EnemyPrefabBuilder.BuildAll()` écrit pourtant
  (`EnemyPrefabBuilder.cs:155-156`, noms `ChestName`/`TreasureName`) — **n'existent pas** dans
  `Assets/Prefabs/Enemies/` à ce jour (sur seize fichiers `.prefab`, aucun ne porte ce nom). Le
  montage du dédale n'a donc pas seulement gardé une mauvaise référence : la cible qu'il devrait
  tenir n'a encore jamais été écrite sur le disque. Le prochain passage du menu l'écrira.

## Les huit verdicts

| Niveau         | D'où vient la population                                                                                         | Ce que le montage porte aujourd'hui                                                                                                                                                          | Verdict                       |
| -------------- | ------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------ |
| Alien          | Objet de scène déjà présent (`AdaptiveAlien _alien`, `AlienLevelController.cs:46`), réveillé et repositionné — aucun champ de modèle. | Rien à référencer : la créature vit déjà dans `Alien.unity`. Le dédale lui-même est généré par code (`AlienMaze.Generate`), sans lien avec `NetSpawner`.                                    | **Indécidable sans écran** (montage sans défaut mesurable) |
| Chess          | Six pièces déjà posées dans la scène, scellées/réveillées par salle (`ChessRoom.Seal`/`Awaken`).                   | Peuplement principal hors champ de modèle. Le dédoublement (`ChessPiece._clonePrefab`) charge les six prefabs `Chess*.prefab`, qui existent tous et sont chargés par GUID (pas d'objet de scène connu). | **Indécidable sans écran** (montage sans défaut mesurable) |
| Cleaning       | `CleaningLevelController.SpawnPiles()` → `NetSpawner.Spawn(_pilePrefab, …)` par emplacement.                       | `_pilePrefab` est chargé par `EnemyPrefabBuilder.Load(DustPileName)` (`LevelSceneBuilder.cs:198`) ; `DustPile.prefab` existe. Aucune plainte connue sur ce champ.                            | **Indécidable sans écran** (montage sans défaut mesurable) |
| Colosseum      | `WaveSpawner.SpawnWave()` (`_templates`), déclenché par `ColosseumLevelController.Update()`. Le gardien final est un objet de scène réveillé. | `_templates` est rempli par trois prefabs chargés par GUID (`ArenaPiece`, `ArenaBrawler`, `ArenaRat` — `LevelSceneBuilder.cs:1056-1059`). Aucune plainte connue.                              | **Indécidable sans écran** (montage sans défaut mesurable) |
| Convoy         | `WaveSpawner.SpawnWave()` (`_templates`), déclenché par `ConvoyLevelController.LaunchWave()` selon la distance parcourue. | `_templates` porte un seul prefab, `Brigand.prefab`, chargé par GUID (`LevelSceneBuilder.cs:1211`). Aucune plainte connue.                                                                    | **Indécidable sans écran** (montage sans défaut mesurable) |
| Pirate         | Quatre couples champ/`NetSpawner.Spawn` : `BoardingSkiff._boarderTemplate`, `GhostShipBoss._boarderTemplate`, `CannonSkiff._ballTemplate`, `ShipCannon._ballTemplate`. | `_boarderTemplate` pointe un objet de scène à deux emplacements sur cinq (lignes 7447 et 15011 de `Pirate.unity`), un prefab aux trois autres. Voir le paragraphe dédié ci-dessous.           | **Indécidable sans écran** (montage avec défaut mesurable, qui ne vide pas le niveau à lui seul — voir plus bas) |
| RatHunt        | `RatHuntLevelController.SpawnRats()` → `NetSpawner.Spawn(_ratPrefab, …)` par terrier (sept terriers).              | `_ratPrefab` pointe `Rat.prefab`, un vrai prefab déclaré auprès de Fusion ; les sept terriers sont présents. Voir le paragraphe dédié ci-dessous.                                             | **Indécidable sans écran** (montage sans défaut mesurable) |
| Vault          | Trois couples champ/`NetSpawner.Spawn` : `_chestTemplate` (`ScatterChests`), `_beastTemplate` (`ScatterBeasts`), `_treasureTemplate` (`PlaceTreasure`). Le minotaure est un objet de scène réveillé. | `_chestTemplate` et `_treasureTemplate` pointent des objets de scène (`{fileID: n}` sans `guid`, lignes 4670 et 4675 de `Vault.unity`) ; `_beastTemplate` pointe un prefab (`VaultBeast.prefab`, ligne 4672). Voir le paragraphe dédié ci-dessous. | **Indécidable sans écran** (montage avec défaut mesurable, qui ne vide pas le niveau à lui seul — voir plus bas) |

## Les trois niveaux nommés par Jules : ce que le disque dit, et ce qu'il ne peut pas dire

### La cave aux rats (RatHunt)

Ce que le disque dit : `_ratPrefab` (`RatHuntLevelController.cs:32`) pointe `Rat.prefab`
(`guid` présent, pas un objet de scène), ce prefab porte l'étiquette `FusionPrefab`, et les sept
terriers de `RatHunt.unity` sont bien là — trois faits déjà établis au plan et repris tels quels.
`NetSpawner.Spawn` ne trouve donc, sur ce chemin, aucun des deux défauts que ce chantier sait
détecter : ni référence vide, ni objet de scène substitué à un prefab.

Ce que le disque ne peut pas dire : pourquoi Jules a vu ce niveau vide. Deux explications restent
ouvertes et aucune n'est confirmée à l'écran — un rat qui naît mais ne bouge pas (`SimulationPump`
absente, voir plus haut) peut se lire comme « rien n'est arrivé » si le joueur ne le remarque pas
immobile dans son terrier ; ou une cause hors de ce que ce vérificateur mesure (une vague qui ne se
déclenche pas, un état du dépôt différent au moment où Jules a joué). **La cause n'est pas
établie.** Ce qui la tranchera : la ligne dédiée de `recette.md`, une fois le montage repassé.

### Le dédale aux coffres (Vault)

Ce que le disque dit : `_chestTemplate` (`{fileID: 28760728}`) et `_treasureTemplate`
(`{fileID: 1251259407}`) pointent chacun un objet de la scène `Vault.unity`, sans `guid` — confirmé
en relisant `Vault.unity` autour des lignes 4670 et 4675. Ces deux objets de scène (`ChestTemplate`,
`VaultTreasureTemplate`) ne portent **aucun** `NetworkObject` — seulement `Transform` et
`SphereCollider`/`MonoBehaviour` pour le premier, `Transform`/`MeshFilter`/`BoxCollider`/
`MeshRenderer` pour le second. Or `NetSpawner.Spawn` ne se plaint bruyamment que si le modèle porte
une identité réseau **et** reste un objet de scène (`NetSpawner.cs:90-99`) ; sans identité réseau,
il recopie localement sur chaque machine, comme avant ce chantier (`NetSpawner.cs:76-82`). Sur ce
seul chemin, le dédale devrait donc encore faire apparaître des coffres et un trésor aujourd'hui —
recopiés localement plutôt que nés une fois chez l'hôte, ce qui est un défaut d'autorité (deux
mondes possibles, pas un niveau vide) et pas une preuve d'absence à l'écran. Le géant, lui
(`_beastTemplate`), pointe bel et bien `VaultBeast.prefab`.

Ce que le disque ne peut pas dire : si ces coffres recopiés localement finissent par diverger
visiblement entre les deux joueurs, ou coïncident parce que `SessionRandom.Level` tire la même
suite des deux côtés — ni, plus généralement, pourquoi Jules a vu ce niveau vide alors que rien
ici n'explique une absence totale. **La cause du symptôme rapporté n'est pas établie**, même si le
défaut de montage (objets de scène au lieu de prefabs, prefabs `Chest`/`VaultTreasure` encore
jamais écrits) est lui bien réel et à corriger. Ce qui la tranchera : la ligne dédiée de
`recette.md`.

### La haute mer (Pirate)

Ce que le disque dit : sur les emplacements où `_boarderTemplate` est renseigné, deux pointent un
objet de scène sans `guid` (lignes 7447 et 15011 de `Pirate.unity`), les autres un prefab. Les deux
objets de scène substitués (`fileID: 1812291428` et `fileID: 800853837`) ne portent, l'un comme
l'autre, que `Transform`, `MeshRenderer`/`MeshFilter`, un collider et un `EnemyTelegraph` — ni
script `PirateBoarder`, ni `NetworkObject`. Comme pour le dédale, l'absence de `NetworkObject` fait
prendre à `NetSpawner.Spawn` la voie silencieuse et locale plutôt que le refus bruyant : ces deux
emplacements feraient donc naître, sur chaque machine, une capsule décorative sans conduite de
combat plutôt que rien du tout — un symptôme qui peut se lire comme « le niveau ne peuple pas
vraiment », sans l'être au sens strict d'une naissance refusée.

Ce que le disque ne peut pas dire : combien des cinq emplacements sont effectivement sollicités en
jeu (certains abordages peuvent ne jamais se déclencher selon le déroulé de la traversée), ni si
c'est ce défaut-là — plutôt que la pompe absente partout, ou la traversée elle-même — que Jules a
vu. **La cause du symptôme rapporté n'est pas établie.** Ce qui la tranchera : la ligne dédiée de
`recette.md`, et la question de la traversée de la haute mer déjà suspendue au chantier précédent.

## Ce que ce relevé refuse de conclure

Un montage sain ne prouve pas un peuplement — Cleaning, Colosseum, Convoy, Chess et Alien portent,
comme RatHunt, un verdict « indécidable sans écran » : leur montage ne montre aucun défaut
mesurable, ce qui dit seulement que rien ici ne les empêche de peupler, pas qu'ils ont été vus à
l'écran. Le discriminant n'est pas qui a nommé quel niveau — Jules n'a rapporté que RatHunt, Vault
et Pirate vides — mais ce que le disque peut trancher : sur aucun des huit niveaux, un montage sans
défaut mesurable ne permet à lui seul de conclure « peuple ». Réciproquement, un défaut de montage
réel (dédale, haute mer) n'a pas été présenté comme la cause du niveau vide que Jules a rapporté
tant que cette cause n'est pas vue à l'écran : c'est un défaut à corriger dans tous les cas, mais
pas une explication vérifiée. Le verdict « peuple » attend une confirmation à l'écran, sur les huit
niveaux ; c'est ce que porte `recette.md`.
