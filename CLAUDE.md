# Donjon — Projet Unity

## Version d'Unity

- **6000.3.21f1** (Unity 6), voir `ProjectSettings/ProjectVersion.txt`.
- Toujours ouvrir/builder le projet avec cette version exacte (ou une version compatible Unity 6) pour éviter les diffs de réimport sur les `.meta` et les assets sérialisés.

## Pipeline de rendu

- **URP (Universal Render Pipeline)** version 17.3.0 (`com.unity.render-pipelines.universal` dans `Packages/manifest.json`).
- Deux configurations de qualité définies dans `Assets/Settings/` :
  - `PC_RPAsset.asset` + `PC_Renderer.asset`
  - `Mobile_RPAsset.asset` + `Mobile_Renderer.asset`
- Réglages globaux URP : `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`.
- Volume de post-traitement par défaut : `Assets/Settings/DefaultVolumeProfile.asset` (+ `SampleSceneProfile.asset` pour la scène d'exemple).
- Autres packages notables : Input System (1.20.0), AI Navigation (2.0.14), Timeline (1.8.12), Visual Scripting (1.9.12).

## Arborescence de `Assets/`

`Assets/` est organisé **par domaine, pas par type** :

```
Assets/
├── InputSystem_Actions.inputactions   # Actions du nouvel Input System
├── Scripts/
│   ├── Donjon.Runtime.asmdef           # Assembly du code de jeu
│   ├── Core/                           # Logique pure, testable sans éditeur
│   │   ├── Combat/                     # IDamageable, HealthPool, DamageInfo
│   │   ├── Economy/                    # Wallet, pistes d'amélioration, armes
│   │   ├── Flow/                       # GameFlowController, LevelController, ISceneLoader
│   │   ├── Levels/                     # Catalogue, offres, difficulté, récompenses
│   │   ├── Save/                       # SaveData, SaveRepository (JSON)
│   │   └── Session/                    # GameSession, SessionPlayer
│   ├── Gameplay/                       # MonoBehaviour : joueur, armes, ennemis par niveau
│   │   └── Levels/{Alien,Chess,Cleaning,Pirate}/
│   ├── UI/                             # Écrans session, hub, shop, armurerie
│   └── Editor/                         # Donjon.Editor.asmdef + générateurs de montage
├── Tests/
│   └── EditMode/                       # Donjon.Tests.EditMode.asmdef, tests NUnit
├── Scenes/
└── Settings/
```

**Séparation structurante** : toute la logique de jeu vit en C# pur dans `Core/`, les `MonoBehaviour` ne sont que des façades. C'est ce qui rend la boucle testable en EditMode sans ouvrir l'éditeur — ne pas y remettre de dépendance à `UnityEngine` au-delà des types de valeur.

**Montage généré, pas cliqué** : scènes, hiérarchies UI, assets de catalogue et liaisons sont construits par les scripts de `Scripts/Editor/` (`SceneBuilder`, `UiBuilder`, `CatalogBuilder`, menu `ProjectSetupMenu`). Le montage doit rester reproductible par script : une liaison faite à la main dans l'inspecteur sera perdue à la prochaine régénération.

**Habillage 3D — opt-in rôle par rôle, jamais par la seule présence d'un fichier** : un rôle garde sa primitive tant que sa ligne dans `Assets/Settings/ArtCatalog.asset` porte le mode `Aucun`. Le nom de fichier sous `Assets/Art/Models/<Rôle>.<ext>` sert à *trouver* le modèle, jamais à décider qu'on le porte. La règle vient d'une casse : la seule convention de nom a fait passer dix-neuf modèles en production au premier montage, et cinq niveaux sont devenus injouables d'un coup. Le mode dit aussi sur quoi le modèle se règle (`ArtFit` : `Hauteur` pour une créature, `Longueur` pour une arme, `Volume` pour un objet logé, `Taille` pour une tuile) — il n'y a pas de bon ajustement unique, et `Volume` appliqué à un mur est précisément ce qui a cassé les niveaux.

**Les textures se plaquent en espace monde, jamais par les UV** : le décor est bâti en primitives étirées, et les UV d'un cube vont de 0 à 1 par face quelle que soit sa taille — une texture posée dessus s'étirerait de quatorze mètres en largeur et de quatre en hauteur sur la même face. `Assets/Art/Shaders/Triplanaire.shader` projette la matière sur les trois axes du monde, si bien qu'un mètre de mur porte toujours un mètre de matière. Il garde `_BaseColor` sous ce nom exact, parce que la palette, `TintGroup` et `EnemyTelegraph` écrivent tous dedans ; la matière ne remplace pas la couleur, elle la multiplie, normalisée autour d'un gris de référence pour ne pas assombrir le jeu. Une texture par **matière** et non par rôle (`MaterialFamilies`) : soixante-douze rôles pour sept matières. Ce qui n'a pas de famille reste en aplat, et c'est voulu — les effets et repères doivent se lire d'un coup, les créatures portent déjà leur modèle texturé, et l'avatar garde sa couleur franche.

**Un shader écrit sans éditeur doit porter son garde-fou** : un shader fautif ne se signale pas, il rend le magenta — et le rendrait sur tout le décor d'un coup. `MaterialBuilder.Triplanar` interroge `ShaderUtil.ShaderHasError` et retombe sur `Universal Render Pipeline/Lit` en le disant. Le pire cas devient « pas de texture » au lieu de « plus de jeu ».

**Les kits modulaires ne s'étirent pas** : les murs, sols et portes des kits Kenney sont des tuiles d'une case, à poser côte à côte. Les mettre à la taille d'une portée de quatorze mètres n'a pas de sens, et ces rôles restent donc en primitives tant qu'aucun pavage n'existe. Les modèles sont sur le disque et crédités ; seules leurs lignes du catalogue sont éteintes.

**Une arme s'habille entière, pas par morceau** : `WeaponSteel`, `WeaponGrip` et les autres nomment une matière que les quatre armes se partagent — un modèle branché là donnerait la même lame à l'épée, à la rapière et à la massue. Le rôle d'une arme est le nom de son `WeaponType` (`Epee`, `Rapiere`, `Massue`, `Balai`), il ne se peint nulle part, et il passe par `ArtDresser.DressAssembly`. `CatalogBuilder.PaintedRoles` et `tools/fetch-assets.ps1` lisent tous deux ce vocabulaire dans `WeaponType.cs`.

**Piège du montage — charger les assets après l'ouverture de la scène** : `EditorSceneManager.OpenScene`/`NewScene` décharge les assets que plus rien ne retient. Un `ScriptableObject` chargé *avant* devient une référence morte, qui se comporte comme `null` : l'affecter à un champ sérialisé y écrit « None » sans erreur, et donne un jeu qui se lance et ne fait rien. Tout asset écrit dans une scène ou un prefab doit donc être rechargé via `CatalogBuilder.Load` **après** l'ouverture, jamais transporté à travers. `EditorSerialization.SetReference` journalise désormais toute valeur vide plutôt que de l'écrire.

## Conventions de nommage C#

- **Classes, structs, enums, interfaces, méthodes, propriétés, événements** : `PascalCase`.
  - Les interfaces sont préfixées par `I` (ex. `IInteractable`).
- **Champs privés** : `_camelCase` (préfixe underscore).
- **Champs statiques privés** : `s_camelCase`.
- **Variables locales et paramètres** : `camelCase`.
- **Constantes (`const`)** : `PascalCase` (pas de `SCREAMING_SNAKE_CASE`).
- **Champs sérialisés privés** (`[SerializeField] private ...`) : `_camelCase`, comme tout champ privé.
- Un seul type public par fichier, nom du fichier = nom du type.
- Namespaces en `PascalCase`, reflétant le dossier (ex. `Donjon.Gameplay`).
- Éviter les abréviations peu claires ; préférer un nom explicite à un commentaire.

## Règle impérative : fichiers `.meta`

**Ne jamais créer, modifier ou supprimer un fichier `.meta` à la main.**

- Les `.meta` sont générés et gérés exclusivement par l'éditeur Unity ; ils stockent le GUID et les paramètres d'import de chaque asset.
- Toute modification manuelle risque de casser des références (GUID dupliqués ou perdus), corrompant scènes, prefabs et matériaux.
- Pour renommer, déplacer ou supprimer un asset : le faire **dans l'éditeur Unity** (ou avec `git mv` suivi d'une réouverture du projet dans Unity pour laisser l'éditeur régénérer/mettre à jour les `.meta` correctement), jamais par édition directe du fichier `.meta`.
- Si un `.meta` doit être touché par un outil automatisé (ex. script d'agent), s'abstenir et laisser Unity régénérer le fichier au prochain import.

## Multijoueur

- Le multijoueur sera implémenté avec **Photon Fusion 2** (pas encore installé dans `Packages/manifest.json` à ce stade).
- Une fois intégré : préférer les mécanismes natifs de Fusion (`NetworkBehaviour`, `[Networked]`, `NetworkRunner`) plutôt que du netcode fait main.
- Le mouvement du joueur (`Assets/Scripts/Gameplay/PlayerMovement.cs`) est pour l'instant local uniquement ; il faudra le faire passer en simulation réseau (tick Fusion) lors de l'intégration.
- L'autorité hôte est déjà matérialisée dans `GameSession` : toute mutation d'argent ou de palier d'amélioration y passe. Ne pas court-circuiter ce point de passage, c'est lui qui rend le raccordement à Fusion possible sans réécrire l'économie.

## Vérification

- Tests EditMode dans `Assets/Tests/EditMode/` (Unity Test Framework 1.6.0), lancés depuis le Test Runner de l'éditeur.

**Le batchmode est autorisé pour les tests, et pour eux seuls** (accord de Jules, 2026-08-14). Il l'était interdit jusque-là, et l'esprit du refus tient toujours : le jeu ne se valide pas en ligne de commande, il se valide en y jouant. Ce qui a changé est qu'un agent doit pouvoir éprouver son propre travail sans réclamer un aller-retour à chaque lot.

Deux conditions, qui viennent de la façon dont ça a été fait la première fois :

1. **Sur une copie du projet, jamais sur celui de Jules.** L'éditeur est ouvert la plupart du temps et tient le verrou (`Temp/UnityLockfile`) ; une seconde instance sur le même dossier échoue, et rien ne garantit qu'elle échouerait proprement. Copier `Assets`, `Packages`, `ProjectSettings` et `Library/PackageCache` suffit — ce dernier évite de re-résoudre les paquets du registre, ce qui demanderait le réseau.
2. **Le Test Runner, et rien d'autre.** `-runTests -batchmode -testPlatform EditMode`. Pas de build, pas de montage, pas de script d'éditeur lancé en ligne de commande.

**Ce que le batchmode ne dit pas.** Les tests EditMode éprouvent un contrat, pas une partie : aucun ne prouve que deux machines jouent bien ensemble, ni que ça se sent bien à la manette. La vérification en coopération reste celle de Jules, à deux instances.

**Ce qui se vérifie sans Unity du tout.** La logique pure de `Core/` s'exécute dans un processus .NET ordinaire — voir [[project-verif-compilation-sans-unity]]. C'est la raison pour laquelle une décision enfermée dans un `MonoBehaviour` mérite d'en descendre : `HullBounds` a été sorti de `ShipController` pour cela, et l'épreuve qui a suivi a démenti le diagnostic qu'on croyait tenir. Un appel au moteur dans `Core/` — `Quaternion.Inverse`, `Debug.Log` — suffit à refermer cette porte.
