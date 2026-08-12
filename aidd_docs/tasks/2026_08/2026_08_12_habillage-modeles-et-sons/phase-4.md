---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Garde-fous, crédits et recette

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   ├── UI/CreditsPanel.cs         ✅ affiche AssetCredits.txt — l'obligation CC-BY
│   │   └── Editor/
│   │       ├── UiBuilder.cs           ✏️ monte l'écran de crédits et son accès depuis le menu
│   │       └── MontageValidator.cs    ✏️ plaint le son muet, le rôle mal nommé, l'oreille en double
│   └── Tests/EditMode/
│       └── MontageValidatorTests.cs   ✏️ les plaintes nouvelles sont vides sur un montage sain
└── aidd_docs/tasks/2026_08/2026_08_12_habillage-modeles-et-sons/
    └── recette.md                     ✅ ce que Jules a à faire, et ce qu'il doit voir
```

## User Journey

```mermaid
flowchart TD
  A[Jules ouvre Unity] --> B[Import : les .meta naissent]
  B --> C[Donjon > Monter le projet]
  C --> D{Le validateur se plaint-il ?}
  D -- oui --> E[La plainte nomme le role et le defaut]
  D -- non --> F[Jouer un niveau : modeles poses, sons audibles]
  F --> G[Corriger a l'oeil echelle et orientation, dans ArtCatalog]
```

## Tasks to do

### `1)` Étendre le validateur

> Les défauts que ce chantier rend possibles, attrapés par script plutôt qu'à l'œil.

1. Un fichier de `Assets/Art/Models/` ou `Assets/Audio/Sfx/` dont le nom ne correspond à **aucun** rôle connu : c'est le défaut le plus probable et le plus silencieux, une casse ou un pluriel de travers, et rien ne se voit à l'écran.
2. Une scène sans `SoundDirector`, ou dont la liaison au `SoundCatalog` est vide — le piège du chargement avant ouverture, qui écrit « None » sans erreur.
3. Plus d'un `AudioListener` dans une scène montée.
4. Une entrée de catalogue portant un rôle inconnu (orpheline), signalée sans être une erreur : elle peut être un modèle posé d'avance.
5. Suivre la forme des plaintes existantes : une phrase française qui nomme l'objet et le défaut, jamais une trace technique.

### `2)` Les tests du validateur

1. Compléter `MontageValidatorTests` pour que les plaintes nouvelles soient vides sur un montage sain, et non vides sur chacun des défauts ci-dessus.
2. Tous les tests EditMode restent verts.

### `2.5)` L'écran de crédits

> La CC-BY n'est pas une formalité de dépôt : elle engage le jeu distribué.

1. `CreditsPanel` : lit `Assets/Resources/AssetCredits.txt` par `Resources.Load<TextAsset>` et l'affiche, défilable. Aucune liste en dur dans le code — le fichier est produit par le script de récupération, et une seconde copie divergerait dès la première correction.
2. `UiBuilder` : monter le panneau et son accès, sur le modèle des panneaux existants (`PausePanel`, `RosterPanel`) et non selon une forme nouvelle. L'atteindre depuis le menu principal, qui est le seul écran qu'un joueur voit à coup sûr.
3. Le fichier absent ne doit pas casser l'écran : afficher une ligne le disant vaut mieux qu'un panneau vide ou qu'une exception.
4. Rester sobre : c'est une liste, pas un générique de fin. Aucune animation, aucun défilement automatique.

### `3)` La recette

> Écrite pour Jules, qui seul peut ouvrir l'éditeur.

1. `recette.md` dans le dossier de la fonctionnalité, dans la forme de [`../2026_08_11_habillage-par-modeles/recette.md`](../2026_08_11_habillage-par-modeles/recette.md) : en français, par gestes à faire et choses à voir, en tableaux plutôt qu'en prose.
2. Couvrir, dans l'ordre : ouvrir Unity et laisser l'import se faire ; lancer les tests EditMode ; `Donjon > Monter le projet` et lire le journal ; jouer un niveau, écouter, regarder.
3. Un tableau **geste → ce qu'il faut voir/entendre**, un par critère de la spec : le coup porté, le coup encaissé, la mort, le coffre, les pas, l'achat, la fin de niveau, et le multijoueur à deux machines pour le « une seule fois chacun ».
4. Dire comment corriger un modèle mal posé : `ArtCatalog`, champs `Scale`, `Euler`, `Offset`, `FitToShape` — **jamais** en déplaçant l'objet de jeu ou sa boîte de collision.
5. Nommer sans détour **ce qui n'a pas pu être vérifié** : rien de ce chantier n'a été joué, ni les tests lancés, ni un modèle vu à l'écran. Lister les rôles laissés volontairement vides et pourquoi.
6. Rappeler ce qui reste hors périmètre : aucune animation (un modèle posé est une statue), aucune musique, les murs creusés par `AlienMaze` gardent leurs cubes.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                             |
| ---- | ----------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Un fichier mal nommé dans `Art/Models` ou `Audio/Sfx` produit une plainte qui nomme le fichier et le rôle attendu.               |
| 2    | Les plaintes sont vides sur un montage sain ; chaque défaut nouveau a son test.                                                  |
| 2.5  | Depuis le menu principal, un joueur atteint la liste des auteurs et des licences ; elle nomme chaque fichier CC-BY employé et dit la même chose que `ASSETS-CREDITS.md`. |
| 3    | La recette se suit sans connaître le code, et chaque critère d'acceptation de la spec y a sa ligne de vérification.              |
| 3.5  | La recette dit noir sur blanc ce qui n'a pas été vérifié, et quels rôles restent volontairement en primitives.                   |
