---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Les modèles restés dans la scène

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Net/
└── NetSpawner.cs                 ✏️ un modèle non conforme se plaint à voix haute au lieu d'échouer poliment

Assets/Scripts/Editor/
├── EnemyPrefabBuilder.cs         ✏️ les modèles encore parqués dans les scènes deviennent des prefabs
└── LevelSceneBuilder.cs          ✏️ alien, chambre forte et pirate référencent des prefabs, plus des objets de scène

Assets/Scenes/Levels/
├── Alien.unity                   ✏️ régénérée : le modèle de rangée vient d'un prefab
├── Vault.unity                   ✏️ régénérée : coffre et trésor viennent de prefabs
└── Pirate.unity                  ✏️ régénérée : les deux modèles d'assaillant restés en scène viennent du prefab

Assets/Tests/EditMode/
└── NetSpawnerContractTests.cs    ✅ un modèle sans identité réseau est refusé bruyamment
```

## User Journey

```mermaid
flowchart TD
  A[Un niveau veut peupler] --> B{Le modele est-il un prefab declare ?}
  B -- non --> C[NetSpawner se plaint et le montage est corrige]
  B -- oui --> D[L hote le fait naitre une seule fois]
  D --> E[Le simulateur le recopie chez les autres]
  E --> F[Les deux joueurs voient la meme creature au meme endroit]
```

## Tasks to do

### `0)` Nommer les niveaux vides

> Jules a rapporté « certains niveaux » sans les nommer, et la spec en a fait un TBD. Le relevé ci-dessous est la piste, pas la réponse.

1. Relever, à deux joueurs, quels niveaux ne peuplent rien. C'est la réponse au TBD de la spec, et elle s'écrit.
2. Confronter au relevé fait au plan : les modèles suivants sont référencés depuis la scène et non depuis un prefab —
   `Alien.unity` `_rowTemplate`, `Vault.unity` `_chestTemplate` et `_treasureTemplate`,
   `Pirate.unity` `_boarderTemplate` à deux emplacements sur cinq.
3. Un modèle de scène porteur d'une identité réseau fait échouer la naissance chez l'hôte, et le niveau reste vide partout. Un modèle sans identité se recopie chez chacun, et les deux joueurs voient deux mondes. Distinguer lequel des deux cas frappe chaque niveau relevé.

> **Constat (revue du 2026-08-10) : la cause n'est pas trouvée.** Aucune liste de niveaux vides
> n'a été écrite, et le relevé à deux joueurs demandé au point `1.` n'a pas eu lieu — la tâche a
> été close sans que la question du TBD de la spec ait reçu de réponse.
>
> Deux pistes ont été examinées et éliminées, ce qui n'est pas la même chose que trouver la cause :
> - **`_rowTemplate`** (`ShopPanel.cs:16`, `ArmoryPanel.cs:19`) est un gabarit de rangée d'UI, sans
>   rapport avec le peuplement d'un niveau ou avec `NetSpawner`. Fausse piste.
> - **Aucun modèle passé à `NetSpawner.Spawn` au commit de base ne combinait objet de scène et
>   `NetworkObject`** — c'est-à-dire le seul chemin qui, dans ce fichier, échoue en silence. Le
>   repli local (`prefab.GetComponent<NetworkObject>() == null`) s'appliquait donc systématiquement,
>   et ce chemin ne pouvait produire aucun niveau vide au commit de base. Fausse piste aussi.
>
> Ce que ces deux éliminations laissent ouvert, faute d'un relevé en jeu pour trancher entre elles :
> un modèle passé nul à `Spawn` (silencieux jusqu'à ce correctif, voir `NetSpawner.cs` et
> `NetSpawnerContractTests.UnPrefabNul_NeLeveRienMaisSePlaintNommement`), un prefab absent de la
> table Fusion au moment testé par Jules (chemin déjà bruyant, `NetSpawner.cs:101`), ou une cause
> encore hors de ce fichier — une vague qui ne se déclenche pas, un niveau dont le montage a changé
> entre le rapport de Jules et cette revue. Le symptôme original « certains niveaux ne peuplent
> aucun ennemi » reste donc sans explication écrite. La tâche `0)` reste à faire : elle demande le
> relevé à deux joueurs, pas une revue de code.

> **Réponse partielle à la tâche `0)` (2026-08-10, chantier `2026_08_10_verification-multijoueur-niveaux`).**
> [`../2026_08_10_verification-multijoueur-niveaux/releve.md`](../2026_08_10_verification-multijoueur-niveaux/releve.md)
> porte désormais un verdict pour les huit niveaux, avec ce que le disque dit pour chacun des trois
> niveaux nommés par Jules — cave aux rats, dédale aux coffres, haute mer. Elle ne ferme pas la
> tâche : pour ces trois-là, la cause du symptôme rapporté reste explicitement **non établie**, ce
> que ce relevé écrit noir sur blanc plutôt que de l'inventer. Ce qui tranchera est en jeu, pas sur
> le disque : les trois lignes dédiées de
> [`../2026_08_10_verification-multijoueur-niveaux/recette.md`](../2026_08_10_verification-multijoueur-niveaux/recette.md).
> Cette phase reste `pending` tant que ces lignes n'ont pas été cochées par Jules.

### `1)` Le refus bruyant

> Le repli silencieux est ce qui a laissé la panne partir en jeu. Un montage incomplet doit s'annoncer à la première image, pas se déduire d'un niveau vide.

1. `NetSpawner` distingue trois cas et les traite différemment : hors ligne il recopie, sur un prefab déclaré il fait naître chez l'hôte, sur un modèle de scène **en partie** il se plaint nommément.
2. Le message dit quel modèle, dans quel niveau, et quoi faire — pas « échec de naissance ».
3. Ne pas transformer le repli hors ligne en erreur : c'est lui qui garde une scène ouverte seule jouable, et c'est un critère de recette.

### `2)` Les modèles qui manquent

1. Écrire en prefabs les modèles relevés en `0)`, par la fabrique, comme les autres.
2. Le montage des trois scènes les charge **après** l'ouverture de la scène de destination — le piège documenté du dépôt, qui écrit « None » sans la moindre erreur.
3. Le coffre du dédale reste à récolte individuelle : c'est une règle de jeu voulue, écrite dans la spec parente. Le faire naître de l'hôte ne doit pas la changer.

### `3)` Vérification

1. Tests EditMode sur le contrat de `NetSpawner`.
2. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                        |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| 0    | La liste des niveaux qui ne peuplaient rien est écrite, et chacun est rattaché à sa cause.                                                  |
| 1    | Un modèle de scène employé en partie produit un message nommant le modèle et le niveau ; hors ligne, le même modèle se recopie sans bruit.  |
| 2    | Dans **chaque** niveau joué à deux, des ennemis apparaissent chez les deux joueurs, au même endroit — aucun niveau vide sur aucun écran.    |
| 2    | Le dédale du coffre-fort présente le même tracé pour les deux joueurs, et chacun y ouvre toujours ses propres coffres.                      |
| 3    | Les tests EditMode passent et les assemblies compilent.                                                                                    |
