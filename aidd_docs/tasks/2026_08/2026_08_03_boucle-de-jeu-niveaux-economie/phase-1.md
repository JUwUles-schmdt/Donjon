---
status: in-progress
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Fondations, assemblies et catalogues

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   ├── Donjon.Runtime.asmdef                    ✅ sort le code de Assembly-CSharp pour le rendre référençable par les tests
│   │   ├── Core/
│   │   │   ├── Levels/
│   │   │   │   ├── Difficulty.cs                    ✅ les trois pools : Facile, Moyen, Difficile
│   │   │   │   ├── LevelDefinition.cs               ✅ un niveau : identifiant, nom affiché, difficulté, scène à charger
│   │   │   │   └── LevelCatalog.cs                  ✅ l'ensemble des niveaux, interrogeable par difficulté
│   │   │   └── Economy/
│   │   │       ├── WeaponType.cs                    ✅ les trois types : Epee, Rapiere, Massue
│   │   │       ├── WeaponDefinition.cs              ✅ un type d'arme : dégâts de base, cadence, portée
│   │   │       ├── UpgradeKey.cs                    ✅ désigne une piste : l'armure ou un type d'arme
│   │   │       ├── UpgradeTier.cs                   ✅ un palier : son prix et la valeur qu'il apporte
│   │   │       ├── UpgradeTrack.cs                  ✅ une piste de trois paliers, le premier gratuit
│   │   │       └── UpgradeCatalog.cs                ✅ la piste d'armure et une piste par type d'arme
│   │   ├── Gameplay/
│   │   │   └── PlayerMovement.cs                    ✏️ déplacé depuis Assets/Scripts/, namespace aligné sur le dossier
│   │   └── UI/
│   │       └── ShopInteractable.cs                  ✏️ déplacé depuis Assets/Scripts/, namespace aligné sur le dossier
│   └── Tests/
│       └── EditMode/
│           ├── Donjon.Tests.EditMode.asmdef         ✅ assembly de test référençant Donjon.Runtime
│           ├── LevelCatalogTests.cs                 ✅ prouve le filtrage par difficulté
│           └── UpgradeCatalogTests.cs               ✅ prouve la forme des pistes et la gratuité du premier palier
```

## User Journey

```mermaid
flowchart TD
  A[Le code vit dans Assembly-CSharp, intestable] --> B[Il passe sous Donjon.Runtime]
  B --> C[Une assembly de test peut le référencer]
  C --> D[Niveaux, types d'armes et pistes sont décrits en données]
  D --> E[Les six phases suivantes s'appuient sur des types stables]
```

## Tasks to do

### `1)` Ranger l'existant par domaine

> Aligner l'arborescence sur CLAUDE.md avant d'ajouter quoi que ce soit.

1. Créer `Assets/Scripts/Core/Levels`, `Core/Economy`, `Gameplay`, `UI`, et `Assets/Tests/EditMode`.
2. Déplacer `PlayerMovement.cs` vers `Gameplay/` et `ShopInteractable.cs` vers `UI/` avec `git mv`, en déplaçant chaque `.meta` avec son fichier, sans jamais l'ouvrir ni l'éditer.
3. Passer leur namespace de `Donjon` à `Donjon.Gameplay` et `Donjon.UI`, et ajouter dans `ShopInteractable` le `using Donjon.Gameplay;` désormais nécessaire.
4. Ne renommer ni les fichiers ni les classes : les références des scènes tiennent au GUID du `.meta`, pas au chemin.

### `2)` Poser les assemblies

> Sans elles, aucun test automatisé n'est possible sur ce projet.

1. `Assets/Scripts/Donjon.Runtime.asmdef`, nom `Donjon.Runtime`, référençant `Unity.InputSystem`, sans contrainte de plateforme.
2. `Assets/Tests/EditMode/Donjon.Tests.EditMode.asmdef`, nom `Donjon.Tests.EditMode`, référençant `Donjon.Runtime`, `UnityEngine.TestRunner` et `nunit.framework.dll`, limité à l'éditeur, avec `"defineConstraints": ["UNITY_INCLUDE_TESTS"]`.
3. Ne créer aucun `.meta` pour ces fichiers : Unity les génère au prochain import.

### `3)` Décrire les niveaux en données

> Un niveau doit s'ajouter sans toucher au code de la boucle.

1. `Difficulty` : enum `Facile`, `Moyen`, `Difficile`.
2. `LevelDefinition` : `ScriptableObject` exposant identifiant stable, nom affiché, difficulté et nom de scène, en propriétés de lecture adossées à des `[SerializeField] private _camelCase`.
3. `LevelCatalog` : `ScriptableObject` portant la liste des niveaux et rendant ceux d'une difficulté donnée.
4. `[CreateAssetMenu]` sur les deux, pour que le générateur de la phase 6 puisse créer les assets.

### `4)` Décrire les armes et les pistes d'amélioration

> Trois types d'armes, chacun sa piste, plus une piste d'armure.

1. `WeaponType` : enum `Epee`, `Rapiere`, `Massue`.
2. `WeaponDefinition` : `ScriptableObject` portant le type, les dégâts de base, la cadence et la portée, de façon que les trois types se jouent différemment.
3. `UpgradeTier` : type sérialisable portant le prix du palier et la valeur qu'il apporte.
4. `UpgradeTrack` : type sérialisable portant exactement trois paliers, le premier au prix zéro, les suivants strictement croissants.
5. `UpgradeCatalog` : `ScriptableObject` portant la piste d'armure aux prix 0, 200, 1500, et une piste par type d'arme aux prix 0, 150, 400 ; il rend la piste d'une clé donnée et refuse une piste mal formée.
6. Une clé de piste identifie soit l'armure, soit un type d'arme, pour qu'ajouter un quatrième type n'oblige à changer aucune signature.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                      |
| ---- | -------------------------------------------------------------------------------------------------------------------------- |
| 1    | `SampleScene` s'ouvre avec ses composants `PlayerMovement` et `ShopInteractable` toujours résolus, sans « missing script ». |
| 1    | Aucun `.meta` n'apparaît créé ou modifié dans `git status` autrement que déplacé avec son fichier source.                  |
| 2    | La fenêtre Test Runner liste une assembly `Donjon.Tests.EditMode` et exécute ses tests sans erreur de compilation.         |
| 3    | Interroger le catalogue de niveaux sur une difficulté rend exactement les niveaux de cette difficulté, vide si le pool l'est. |
| 4    | Le catalogue rend quatre pistes : armure, épée, rapière, massue.                                                          |
| 4    | Le premier palier de chaque piste est au prix zéro, et les deux suivants sont strictement croissants.                      |
| 4    | Une piste qui ne compte pas trois paliers, ou dont les prix décroissent, est signalée comme invalide.                     |
