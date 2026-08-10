---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: La pompe de simulation, et le rat pour la prouver

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Net/
├── ISimulatedBrain.cs            ✅ ce qu'une conduite expose pour être jouée au pas de simulation
└── SimulationPump.cs             ✅ le NetworkBehaviour qui joue les conduites au tick, et rien hors ligne

Assets/Scripts/Gameplay/Levels/Hunt/
└── Rat.cs                        ✏️ conduite pilote : son Update devient un Simulate(delta)

Assets/Scripts/Editor/
└── EnemyPrefabBuilder.cs         ✏️ la pompe est posée sur tout prefab qui porte une pose répliquée

Assets/Tests/EditMode/
└── SimulationPumpTests.cs        ✅ le régime hors ligne et le régime client, sans ouvrir de partie
```

## User Journey

```mermaid
flowchart TD
  A[Hors ligne : pas de simulateur] --> B[Update joue la conduite]
  B --> C[Le rat court comme avant]
  D[En partie chez l hote] --> E[FixedUpdateNetwork joue la conduite]
  E --> F[Le NetworkTransform capte la pose du tick]
  F --> G[Le rat court sur les deux ecrans]
  H[En partie chez un client] --> I[La conduite ne decide rien]
  I --> J[La pose arrive repliquee et n est pas contredite]
```

## Tasks to do

### `0)` Établir la preuve avant de corriger

> Le diagnostic est écrit ici, mais il n'a pas été vu à l'écran. Le confirmer coûte une partie à deux et évite de bâtir quatre phases sur une erreur.

1. Constater qu'un ennemi porte bien `NetworkObject` + `NetworkTransform` (`Assets/Prefabs/Enemies/Rat.prefab`) et que sa conduite déplace `transform.position` depuis `Update` (`Rat.cs:66`, `Rat.cs:134`).
2. Constater que l'avatar, lui, applique son déplacement dans `FixedUpdateNetwork` (`PlayerMovement.cs:25`, `PlayerMovement.cs:323`) — c'est le seul mobile du jeu qui marche à deux.
3. Si la partie à deux montre un rat qui tressaute plutôt qu'un rat figé, le diagnostic tient quand même : c'est la même cause, vue à une autre cadence. Si le rat bouge normalement, **s'arrêter et le dire** : la suite du plan ne vaut plus.

### `1)` L'interface et la pompe

1. `ISimulatedBrain` expose un seul geste : jouer un pas de conduite pour une durée donnée.
2. `SimulationPump` est un `NetworkBehaviour` — pas de `[Networked]`, pas de `[Rpc]`, seulement l'écoute du tick, ce que l'avatar fait déjà sans rien enfreindre.
3. Il joue les conduites dans `FixedUpdateNetwork`, avec le delta du simulateur, et seulement là où l'objet est simulé.
4. Hors ligne, il n'y a pas de tick : c'est `Update` qui joue les conduites, avec `Time.deltaTime`. Une conduite ne doit jamais être jouée deux fois dans la même image.
5. La pompe recense ses conduites à l'éveil, pas à chaque pas : un `GetComponents` par image sur chaque créature d'une vague se paierait à l'écran.

### `2)` Le rat, conduite pilote

1. Le corps de `Rat.Update` devient `Simulate(float delta)`, et chaque `Time.deltaTime` du corps devient le `delta` reçu.
2. `Rat` n'a plus d'`Update` à lui : c'est la pompe qui l'appelle, dans les deux régimes.
3. La garde existante — `NetworkedEnemy.Simulates` — reste où elle est : la pompe dit *quand* jouer, la garde dit *si* on décide.

### `3)` La fabrique pose la pompe

1. Tout prefab qui reçoit `NetworkObject` + `NetworkTransform` reçoit aussi la pompe, au même endroit et pour la même raison.
2. Ne pas écrire de `.meta` à la main : la régénération des prefabs passe par le menu de montage, et c'est l'éditeur qui les produit.

> **Constat (2026-08-10, après la revue) : la pompe est dans les deux fabriques, et sur aucun asset.**
> Le GUID de `SimulationPump` (`f927c80824e6075438ccc10324ade678`) n'apparaît dans **aucun** des
> 16 prefabs d'ennemis ni dans **aucune** des 8 scènes de niveau. Les assets sur disque ont tous
> été écrits le 2026-08-10 entre 09:04:34 et 09:04:42, en un seul passage du menu de montage,
> **avant** les dernières retouches des deux fabriques (`EnemyPrefabBuilder.cs` à 10:34) — et à un
> moment où l'assembly de tests était cassée depuis le 2026-08-08, si bien que l'éditeur travaillait
> sur des assemblies périmées.
>
> Conséquence : les 12 conduites converties en phases 1 et 2 n'ont plus d'`Update` à elles et
> personne pour appeler leur `Simulate`. **Elles sont inertes, y compris en solo** — un rat de la
> cave ne bouge plus du tout, hors ligne comme à deux. Le code est juste, le montage ne l'a jamais
> reçu.
>
> Ce que ça demande, et que seul Jules peut faire : rouvrir Unity (les assemblies se recompilent
> maintenant que l'asmdef est corrigée), puis `Donjon > Monter le projet` pour réécrire les 16
> prefabs et les 8 scènes. Vérification ensuite sans ouvrir l'éditeur : le GUID ci-dessus doit
> apparaître dans les 16 prefabs et dans les scènes qui portent un mobile monté (navire, charrette).

> **Ce qui referme cette phase (2026-08-10, chantier `2026_08_10_verification-multijoueur-niveaux`).**
> Le constat ci-dessus est maintenant mécanique : `MontageValidator`
> (`Assets/Scripts/Editor/MontageValidator.cs`) relit les prefabs et les scènes et se plaint
> nommément si `SimulationPump` manque là où une identité réseau est posée — plainte vérifiée
> aujourd'hui rouge par construction, tant que le passage du menu ci-dessus n'a pas eu lieu. La
> ligne 1 de
> [`../2026_08_10_verification-multijoueur-niveaux/recette.md`](../2026_08_10_verification-multijoueur-niveaux/recette.md)
> est ce passage du menu, sa ligne 2 est ce test. Cette phase reste `pending` : elle ne passe
> `done` qu'une fois ces deux lignes cochées par Jules, pas avant.

### `4)` Vérification

1. Tests EditMode : hors ligne la pompe joue les conduites, et une conduite non simulée n'est pas jouée.
2. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
3. Écrire à Jules ce qu'il doit constater, et sur quel niveau.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                                  |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------------------------ |
| 0    | Le diagnostic est confirmé ou infirmé à l'écran, et la réponse est écrite. Un rat qui bouge normalement à deux arrête la phase.                          |
| 1    | Hors ligne, une conduite est jouée une fois par image ; en partie, une fois par pas de simulation ; chez un client, jamais.                              |
| 2    | Dans la cave aux rats jouée seule, les rats fuient et vagabondent exactement comme avant — même vitesse, même rayon, aucun changement visible.           |
| 3    | Un rat régénéré porte la pompe, et le prefab s'écrit sans qu'aucun `.meta` ait été touché à la main.                                                    |
| 4    | Les tests EditMode passent, les assemblies compilent, et à deux joueurs les rats de la cave courent et fuient **sur les deux écrans, au même endroit**. |
