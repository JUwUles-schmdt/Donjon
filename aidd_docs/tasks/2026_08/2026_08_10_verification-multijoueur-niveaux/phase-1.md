---
status: pending
---

<!--
Constat d'exécution (2026-08-10) : le code de cette phase est écrit et compile — voir plan.md pour
le détail. Ce qui la garde `pending` plutôt que `done` : Unity ne peut pas être lancé par l'agent
(interdiction explicite de `CLAUDE.md`), et c'est le seul moyen d'exécuter réellement le test
EditMode et de constater sa couleur. La tâche `3.3` demandait d'écrire noir sur blanc que le test
est attendu rouge aujourd'hui, et pourquoi — c'est fait dans la documentation XML de
`MontageValidatorTests.cs` et répété ci-dessous ; ce n'est pas la même chose que l'avoir vu rouge à
l'écran. Passe `done` quand Jules a constaté, dans l'éditeur : le test rouge avant le montage, puis
vert après `Donjon > Monter le projet` (première et deuxième ligne de `../.../recette.md`).
-->

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Le vérificateur de montage

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Editor/
├── MontageValidator.cs           ✅ constate ce que les assets portent vraiment, et rend ses plaintes nommées
└── ProjectSetupMenu.cs           ✏️ une entrée de menu affiche les plaintes, comme pour les catalogues

Assets/Tests/EditMode/
├── MontageValidatorTests.cs      ✅ le montage du dépôt n'a aucune plainte — rouge tant qu'il n'est pas régénéré
└── Donjon.Tests.EditMode.asmdef  ✏️ référence l'assembly d'éditeur pour atteindre le vérificateur
```

## User Journey

```mermaid
flowchart TD
  A[Une fabrique gagne un composant] --> B[Le menu de montage est passe]
  B --> C{Le verificateur relit les assets}
  C -- une plainte --> D[Le niveau et l element manquant sont nommes]
  D --> E[Le montage est repasse]
  C -- aucune plainte --> F[Le depot atteste son propre montage]
  G[Personne ne passe le menu] --> C
  C -.- H[Le test EditMode reste rouge et dit pourquoi]
```

## Tasks to do

### `0)` Ce que le vérificateur doit attraper

> Il est taillé sur des pannes réelles, déjà constatées sur le disque, pas sur des inquiétudes.

1. Un modèle que l'hôte doit faire naître qui est resté **un objet de scène** au lieu d'un prefab — le cas du coffre et du trésor du dédale, et de deux emplacements d'abordeur sur cinq en haute mer.
2. Un champ sérialisé de modèle laissé **vide** : c'est le piège documenté du dépôt, celui qui donne un niveau qui se lance et ne peuple rien, sans la moindre erreur.
3. Une créature ou un mobile de scène qui porte une identité réseau **sans porter la pompe** — le trou qui rend inertes les douze conduites converties.
4. Un prefab que l'hôte doit faire naître **non déclaré** auprès du simulateur.

### `1)` La routine de constat

1. Elle parcourt les prefabs de créatures et les scènes de niveau, et rend une liste de plaintes ; liste vide veut dire montage sain.
2. Chaque plainte nomme **l'asset, l'objet et l'élément manquant**, et se lit sans connaître le code — c'est ce qui la rend actionnable au réveil.
3. Elle ne journalise rien elle-même et ne dépend d'aucune partie en cours : elle lit des assets, et c'est tout.
4. Les modèles à contrôler sont trouvés par ce que les composants exposent, pas par une liste écrite à la main : une liste se périmerait au premier niveau ajouté, ce qui est exactement la panne qu'on répare.

### `2)` Les deux consommateurs

1. Une entrée de menu affiche les plaintes, sur le modèle de celle des catalogues.
2. Un test EditMode exige la liste vide. Son message d'échec porte les plaintes, pour qu'un rouge se lise sans rouvrir le code.
3. L'assembly de tests atteint l'assembly d'éditeur ; les deux sont déjà réservées à l'éditeur, rien d'autre ne bouge.

### `3)` Vérification

1. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer. Le csproj de tests généré par Unity est périmé : la copie reçoit les cinq DLL Fusion et la référence vers l'assembly Fusion d'Unity. Les `.csproj` générés par Unity ne listent que les fichiers déjà importés (donc déjà pourvus d'un `.meta`) : tout fichier `.cs` créé depuis la dernière génération — ici `MontageValidator.cs` et `MontageValidatorTests.cs` — en est absent et fait échouer la copie en `CS0103`. Ajouter un `<Compile Include="…" />` par fichier neuf dans la copie `zz_` concernée avant de lancer `dotnet build`.
2. Ne toucher aucun `.meta`, aucune scène, aucun prefab.
3. Écrire noir sur blanc que le test est attendu **rouge** tant que le menu de montage n'a pas été repassé, et ce qu'il dira alors.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                                                    |
| ---- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Sur l'état actuel des assets, le vérificateur rend au moins une plainte par trou déjà connu : la pompe absente des créatures, le coffre et le trésor du dédale restés objets de scène, les deux abordeurs de la haute mer. |
| 1    | Chaque plainte nomme l'asset et l'élément manquant ; aucune ne dit seulement qu'un montage est invalide.                                                                |
| 2    | L'entrée de menu affiche les mêmes plaintes que celles rendues à un test, sans en inventer ni en taire.                                                                 |
| 2    | Le test EditMode échoue aujourd'hui, et son message d'échec suffit à savoir quoi régénérer.                                                                             |
| 3    | Les trois assemblies compilent, et aucun asset ni `.meta` n'apparaît dans le diff.                                                                                     |
