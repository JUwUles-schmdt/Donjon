---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Les fichiers — modèles et sons CC0

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── tools/
│   ├── fetch-assets.ps1        ✅ télécharge, extrait, sélectionne, renomme au rôle
│   └── assets-manifest.json    ✅ la seule source de vérité : source → fichier → rôle → licence
├── ASSETS-CREDITS.md           ✅ origine, auteur et licence de chaque fichier, lisible hors ligne
├── .gitignore                  ✏️ ignorer le cache d'archives, jamais commité
└── Assets/
    ├── Scripts/Editor/
    │   └── ImportedMaterialConverter.cs ✅ rebat les matériaux importés en URP, au montage
    ├── Resources/
    │   └── AssetCredits.txt    ✅ les crédits embarqués, lus par le jeu (exigence CC-BY)
    ├── Art/Models/             ✅ <Rôle>.{fbx,glb} — un fichier par rôle habillé
    │   ├── LICENSES/           ✅ les licences des sources employées, telles quelles
    │   └── Textures/           ✅ les atlas dont les modèles dépendent
    └── Audio/Sfx/              ✅ <Rôle>.ogg — un fichier par rôle sonore, variantes numérotées
        └── LICENSES/           ✅ idem, côté son
```

## User Journey

```mermaid
flowchart TD
  A[Le manifeste dit : ce fichier de ce pack devient ce role] --> B[Le script releve l'URL sur la page du pack]
  B --> C[Telechargement dans un cache hors depot]
  C --> D[Extraction, puis copie du seul fichier retenu]
  D --> E[Renomme au role exact : Rat.fbx, CaveWall.fbx]
  E --> F[Jules ouvre Unity : import, .meta produits par l'editeur]
  F --> G[Donjon > Monter le projet : le role est habille partout]
```

## Tasks to do

### `0)` Le convertisseur de matériaux

> Sans lui, la moitié du jeu sort en rose et la teinte d'annonce meurt. À faire avant de poser un seul modèle.

1. `ImportedMaterialConverter` (Editor) : pour un modèle instancié par `ArtDresser`, rebat chaque matériau du rendu intégré en `Universal Render Pipeline/Lit`, en reprenant sa texture d'albédo et sa couleur.
2. Écrire les matériaux convertis **comme assets**, une fois, sous un dossier dédié, et les réemployer : un matériau créé en mémoire à chaque montage ne survivrait pas à l'ouverture de la scène suivante — c'est le piège que `CLAUDE.md` documente.
3. Se brancher dans `ArtDresser.Dress`, juste après `Strip`, pour que **tout** modèle posé y passe, y compris ceux qu'on ajoutera plus tard.
4. Un matériau déjà en URP est laissé tel quel. Un modèle sans texture garde sa couleur. Ne jamais échouer bruyamment : un matériau non convertible vaut mieux qu'un montage interrompu.
5. Vérifier que `_BaseColor` est bien écrit sur le résultat — c'est ce que `TintGroup` et `EnemyTelegraph` lisent, et c'est le critère « la teinte d'annonce prend sur un modèle posé ».

### `1)` Le manifeste

> Ce qui se relit et se corrige, séparé de ce qui s'exécute.

1. `tools/assets-manifest.json` : une entrée par fichier retenu, portant la source, l'URL de la page, l'auteur, **la licence relevée sur cette page** (jamais présumée d'après le site), le chemin dans l'archive s'il y en a une, et le rôle de destination. C'est **la seule liste** ; le script n'en connaît aucune autre.
2. **Deux sources, deux usages.** Kenney (CC0, archives zip) pour le décor, les objets et les armes, où la cohérence prime. poly.pizza (`https://static.poly.pizza/<uuid>.glb`, relevé dans le HTML de la page du modèle) pour les créatures, où le ton compte — c'est là que se trouvent Quaternius et de quoi faire un donjon menaçant.
3. Couvrir dans **l'ordre de priorité arbitré par Jules** — créatures, décor, armes en main d'abord ; les objets manipulés ensuite, et ils peuvent rester vides si l'enveloppe se remplit :
   - **Créatures (priorité 1)** — `Rat`, `RatEnrage`, `RatToxique`, `RatAlpha`, `Brigand`, `Pirate`, `Captive`, `Minotaur`, `VaultBeast`, `Alien`, `Kraken`, `Megalodon`, `GhostShip`.
   - **Décor (priorité 1)** — `CaveWall`, `CaveFloor`, `ChessWall`, `ChessDoor`, `AlienWall`, `AlienDoor`, `ArenaWall`, `ArenaGate`, `ArenaStands`, et la marine `ShipHull`, `ShipMast`, `ShipSail`, `ShipRail`, `ShipHelm`, `Skiff`, `BoardingSkiff`, `PirateSail`, `GhostMast`, `GhostSail`.
   - **Armes en main (priorité 1)** — `WeaponSteel`, `WeaponGuard`, `WeaponGrip`, `MaceHead`, `BroomHandle`, `BroomBristles`. Attention : une arme est bâtie de plusieurs morceaux peints séparément (voir `WeaponModelBuilder`) — vérifier ce que chaque rôle recouvre avant de l'habiller, un modèle d'épée entière posé sur la seule lame donnerait trois épées emboîtées.
   - **Objets manipulés (priorité 2)** — `Chest`, `TreasureLid`, `ArmoryRack`, `AlienArmoryRack`, `Cannon`, `CageBar`, `ShopCounter`, `QuestBoard`, `Cart`, `DustPile`, `CaveCrate`, `CaveCistern`, `Cobweb`.
   - **Sons** — tous les rôles de `SoundRoles`, depuis `impact-sounds`, `rpg-audio`, `ui-audio`, `interface-sounds`.
3. **Un rôle sans correspondance crédible reste vide.** Ne jamais habiller un rôle d'un modèle qui n'y ressemble pas : la spec autorise explicitement qu'un objet « reste inchangé quand aucun modèle libre ne convient », et une caisse posée sur un kraken est pire que le cube. `ChessPiece1..6` n'ont aucune source connue (voir Resources du plan) : les laisser vides et le dire.
4. Faire de même pour `Player`, `Ground`, `Sea`, `Boundary`, `FinishZone`, `Shockwave`, `Sweep`, `CompassDial`, `CompassNeedle`, `WeaponGrip`, `WeaponGuard`, `WeaponSteel`, `MaceHead`, `MinotaurHorn` : n'habiller que ce qui gagne à l'être. Un sol et une limite de terrain n'ont rien à gagner à devenir un maillage, et beaucoup à perdre en tuiles répétées.

### `2)` Le script de récupération

> Commité et rejouable ; les archives, elles, ne sont pas commitées.

1. `tools/fetch-assets.ps1` (PowerShell — c'est le shell du poste). Lit le manifeste et sert les deux sources :
   - **Kenney** : relève l'URL de l'archive sur la page (`https://kenney\.nl/media/pages/assets/<pack>/[^']*\.zip`), télécharge dans un cache **hors du dépôt**, extrait, copie les seuls fichiers retenus.
   - **poly.pizza** : relève `https://static\.poly\.pizza/[0-9a-f-]+\.glb` dans le HTML de la page du modèle, et télécharge le fichier directement. Ne **pas** passer par `api.poly.pizza`, qui exige une clé.
2. **Relever l'URL, jamais la figer** : le condensat Kenney change à chaque republication, une URL en dur cassera.
3. Rejouable : relancé, il ne retélécharge pas ce qu'il a déjà et écrase les copies sans se plaindre. Il ne doit jamais écrire ni supprimer un `.meta`, ni supprimer un fichier qu'il n'a pas posé.
4. **Vérifier la licence à la source, fichier par fichier**, et la comparer à celle que le manifeste annonce. Un écart, une licence absente, ou une licence hors CC0/CC-BY (usage non commercial, pas de modification) : **s'arrêter et signaler** au lieu de copier. Les licences de poly.pizza sont mixtes et ne se présument pas.
5. Journaliser le bilan : rôles pourvus, rôles laissés vides, poids total copié, et la répartition CC0 / CC-BY.

### `3)` La récupération elle-même

1. Lancer le script. Vérifier que le poids ajouté à `Assets/` tient dans l'enveloppe **20-40 Mo** ; s'il déborde, retirer des rôles du manifeste et relancer — jamais compresser à la main un fichier importé.
2. Contrôler que chaque fichier copié porte exactement le nom d'un rôle existant : une faute de casse rend le fichier invisible au pont, silencieusement. Les rôles d'art se relèvent sur `Assets/Art/Materials/*.mat`, les rôles sonores sur `SoundRoles.All`.
3. Vendoriser les `License.txt` des packs employés sous `LICENSES/`, tels quels, sans les réécrire.

### `4)` Les crédits

1. `ASSETS-CREDITS.md` à la racine : par fichier, l'origine (source, auteur, URL), la licence, la date de récupération, et le rôle qu'il habille. Doit se lire **sans réseau** — c'est un critère d'acceptation.
2. `Assets/Resources/AssetCredits.txt` : les mêmes crédits, embarqués dans le jeu, **produits par le script à partir du manifeste** et jamais recopiés à la main — deux listes tenues séparément divergent dès la première correction.
3. La CC-BY exige nommément l'auteur, la licence et un lien. Un fichier CC0 n'y oblige pas, mais l'y faire figurer ne coûte rien et évite d'avoir à trier.
4. Nommer aussi ce qui a été laissé vide et pourquoi : c'est ce qui évitera de rechercher deux fois une source qui n'existe pas.

### `5)` Ce qu'il ne faut pas faire

1. **Ne créer, modifier ou supprimer aucun `.meta`.** Les fichiers déposés n'en auront pas : c'est Unity, ouvert par Jules, qui les produira. Un `.meta` écrit à la main casse les GUID et le dépôt l'a déjà payé.
2. **Ne pas écrire `ArtCatalog.asset` ni `SoundCatalog.asset` à la main** : ils référencent par GUID des fichiers dont les `.meta` n'existent pas encore. Les corrections d'échelle et d'orientation se feront à l'œil, par Jules, après le premier montage.
3. **Ne pas lancer Unity.** La phase livre des fichiers ; l'import est le geste de Jules.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                              |
| ---- | -------------------------------------------------------------------------------------------------------------------------------------------------- |
| 0    | Un modèle importé posé sur un rôle s'affiche avec sa texture et non en rose ; la teinte d'annonce d'un coup prend sur lui comme sur une primitive. |
| 1    | Chaque entrée du manifeste nomme un rôle qui existe réellement ; aucun rôle n'est habillé d'un modèle qui ne lui ressemble pas ; les priorités 1 sont servies avant les priorités 2. |
| 2    | Relancé deux fois, le script laisse le dépôt dans le même état et ne retélécharge rien ; une licence hors CC0/CC-BY l'arrête au lieu d'être copiée. |
| 3    | Le poids ajouté à `Assets/` tient dans l'enveloppe annoncée, et chaque fichier copié porte le nom exact d'un rôle, casse comprise.                |
| 4    | L'origine, l'auteur et la licence de n'importe quel fichier ajouté se retrouvent dans le dépôt sans accès au réseau, et les crédits embarqués disent la même chose que ceux de la racine. |
| 5    | `git status` ne montre aucun `.meta` créé ou modifié par l'agent, et aucune archive.                                                              |
