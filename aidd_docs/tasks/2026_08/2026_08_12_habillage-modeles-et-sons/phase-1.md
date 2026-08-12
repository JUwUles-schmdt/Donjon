---
status: done
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Le son en logique pure

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
└── Assets/
    ├── Scripts/Core/Audio/
    │   ├── SoundRoles.cs        ✅ le vocabulaire des faits qui s'entendent, en constantes
    │   ├── SoundFamily.cs       ✅ les familles de volume : gestes, créatures, décor
    │   ├── SoundEntry.cs        ✅ ce qu'un rôle sonore porte : clips, famille, volume, portée
    │   ├── SoundCatalog.cs      ✅ le catalogue, calqué sur ArtCatalog : Refresh/TryGet/Validate
    │   └── SoundMix.cs          ✅ le volume résultant d'une famille, en C# pur
    └── Tests/EditMode/
        ├── SoundCatalogTests.cs ✅ la règle rôle → son, exigée par la spec
        └── SoundMixTests.cs     ✅ les familles ne débordent pas l'une sur l'autre
```

## User Journey

```mermaid
flowchart TD
  A[Un fait de jeu a lieu] --> B{Le catalogue connaît-il ce rôle ?}
  B -- non --> C[Silence, aucune erreur]
  B -- oui --> D[Une variante est tirée parmi les clips du rôle]
  D --> E[SoundMix multiplie le volume du rôle par celui de sa famille]
  E --> F[Volume final et portée, prêts à être joués]
```

## Tasks to do

### `1)` Le vocabulaire des rôles sonores

> Nommer les faits qui s'entendent, une bonne fois, en constantes que les tests peuvent tenir.

1. `SoundRoles` : classe statique de `const string`, un par fait. Couvrir au minimum ce que la spec exige : coup porté, coup encaissé, mort d'une créature, ouverture de coffre, geste d'arme, pas du joueur, achat en boutique, fin de niveau (réussite et échec séparées).
2. Distinguer par créature ce qui gagne à l'être (`RatMort`, `PirateMort`…) **uniquement** si la retombée sur un rôle générique est prévue : un rôle absent doit se rabattre sur son générique avant de se taire.
3. Exposer la liste complète en `IReadOnlyList<string>` — c'est elle que la fabrique donnera à `Refresh`, et elle seule.
4. Commenter en français, dans le registre du dépôt : dire *pourquoi* le vocabulaire est déclaré ici et non relevé sur les matériaux.

### `2)` Les familles et leur mélange

> Trois molettes, pas une par son.

1. `SoundFamily` : énumération. Au moins `Geste`, `Creature`, `Decor`. Valeurs explicites, jamais renumérotées (même discipline que `NetMessageKind`).
2. `SoundMix` : C# pur, sans `UnityEngine` au-delà des types de valeur. Porte un volume maître et un volume par famille, tous bornés à `[0,1]`.
3. `Volume(SoundFamily famille, float volumeDuRole)` rend le produit borné. Régler une famille ne doit rien changer aux autres — c'est un critère d'acceptation de la spec.

### `3)` L'entrée et le catalogue

> Le même contrat que `ArtCatalog`, parce que le montage sait déjà le tenir.

1. `SoundEntry`, `[Serializable]` : le rôle, une **liste** de `AudioClip` (les variantes), la famille, le volume, la portée d'atténuation, et un `Adopt(other)` qui reprend tout sauf le rôle.
2. Plusieurs clips par rôle : un son de pas répété à l'identique s'entend comme un défaut. Le tirage de la variante est une méthode pure, prenant l'aléa en paramètre, jamais `Random` en dur — sans quoi elle n'est pas testable.
3. `SoundCatalog : ScriptableObject` avec `[CreateAssetMenu]`, portant `Entries`, `TryGet`, `Refresh(roles)`, `Configure` et `Validate`. **Recopier la sémantique d'`ArtCatalog` fidèlement** : un rôle connu garde sa ligne, un rôle nouveau en gagne une vide, un rôle disparu perd la sienne *sauf* s'il porte des clips — auquel cas il est gardé et signalé comme orphelin.
4. Une entrée sans clip n'est pas une erreur : c'est l'état de départ de tout le catalogue, et il doit rester silencieux.

### `4)` Les tests

> Ce que la spec exige noir sur blanc : « la règle qui associe un son à un rôle est elle-même couverte par des tests ».

1. `SoundCatalogTests` : `Refresh` garde les clips posés, ajoute les rôles nouveaux, retire les disparus vides, conserve et signale les orphelins pourvus ; `Validate` attrape le doublon, la ligne nulle et le rôle vide ; `TryGet` rend faux sur un rôle inconnu ; le tirage de variante est déterministe pour un aléa donné et couvre toutes les variantes.
2. `SoundMixTests` : bornes respectées, produit correct, indépendance des familles, volume maître à zéro qui fait tout taire.
3. Suivre le style des tests voisins (`ArtCatalogTests`, `TintGroupTests`) : mêmes conventions de nommage, mêmes formes d'assertion.

### `5)` Vérifier la compilation sans Unity

> Le batchmode est interdit ; la compilation se contrôle tout de même.

1. Bâtir les copies `zz_*.csproj` et compiler avec `dotnet`, comme le dépôt le fait déjà. Zéro avertissement nouveau.
2. Ne toucher **aucun** `.meta` : les nouveaux fichiers `.cs` n'en auront pas tant que Jules n'a pas ouvert l'éditeur, et c'est normal.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                     |
| ---- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Chaque fait nommé par la spec (coup porté, coup encaissé, mort, coffre, geste d'arme, pas, achat, fin de niveau) a son rôle, et la liste complète est lisible en une seule expression. |
| 2    | Baisser une famille à zéro fait taire cette famille et laisse les deux autres au même volume qu'avant.                                   |
| 3    | Refaire la liste des rôles ne perd aucun clip déjà posé ; un rôle disparu qui porte un clip est conservé et signalé.                     |
| 4    | Les tests nouveaux passent, et les tests EditMode qui passaient passent encore.                                                          |
| 5    | Les trois assemblies compilent, et le dépôt ne contient aucun `.meta` que l'agent aurait écrit.                                          |
