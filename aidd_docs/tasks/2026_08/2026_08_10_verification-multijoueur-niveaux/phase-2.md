---
status: done
---

<!--
Constat d'exécution (2026-08-10) : `releve.md` porte les huit verdicts, chacun cité sur un champ lu
sur le disque ou un compte d'objets. Pour les trois niveaux nommés par Jules, la cause du symptôme
rapporté est écrite comme non établie plutôt qu'inventée — c'est le résultat attendu de cette
phase, pas un manque : le disque ne pouvait pas trancher, elle le dit. Ce que ce constat ne
recouvre pas — voir la phase 3 : les lignes de `recette.md` qui trancheront à l'écran.
-->


<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Le relevé des huit niveaux, lu sur le disque

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
aidd_docs/tasks/2026_08/2026_08_10_verification-multijoueur-niveaux/
└── releve.md                     ✅ un verdict par niveau, sa cause quand elle est établie
```

## User Journey

```mermaid
flowchart TD
  A[Jules nomme trois niveaux vides] --> B[Le verificateur relit les huit montages]
  B --> C{Le niveau peuple-t-il, et de quoi ?}
  C -- population nee d un champ serialise --> D[Le champ est lu sur le disque]
  C -- population posee dans la scene --> E[Les objets sont comptes sur le disque]
  D --> F[Verdict ecrit avec sa cause]
  E --> F
  F --> G{La cause est-elle etablie ?}
  G -- non --> H[Ecrit indecidable sans ecran, et ce qu il faut voir]
```

## Tasks to do

### `0)` Ce qui est déjà établi, et qui ne se redémontre pas

> Constaté sur le disque le 2026-08-10. À reprendre tel quel, pas à refaire.

1. Le montage entier est **périmé** par rapport aux fabriques : la pompe n'est sur aucun des seize prefabs ni aucune des huit scènes, le coffre et le trésor du dédale sont restés objets de scène, et deux abordeurs sur cinq en haute mer aussi. Tous les assets ont été écrits en un seul passage le 2026-08-10 vers 09:04, avant les dernières retouches des fabriques.
2. La cave aux rats est **bien montée aujourd'hui** : son champ de créature pointe un prefab, et ses sept terriers sont là. Son vide n'est donc pas une référence manquante dans l'état actuel du dépôt.
3. La déclaration auprès du simulateur est **saine** : les seize prefabs de créatures la portent. Ce n'est pas la piste.
4. Les trois niveaux nommés par Jules — cave aux rats, dédale aux coffres, haute mer — sont trois des niveaux dont la **population principale naît d'un champ sérialisé** à l'exécution, là où échecs, alien, colisée et convoi peuplent autrement.

### `1)` Les huit verdicts

1. Un niveau, une ligne : d'où vient sa population, ce que le montage en porte réellement aujourd'hui, et le verdict — peuple, ne peuple pas, ou indécidable sans écran.
2. Pour les trois niveaux nommés par Jules, écrire ce que le disque dit et ce qu'il ne peut pas dire. Une cause non établie s'écrit comme non établie ; c'est un non-goal de la spec d'en inventer une.
3. Rattacher chaque verdict à ce qui le trancherait : une plainte du vérificateur, ou une observation à l'écran qui ira en phase 3.

### `2)` Ce que le relevé doit refuser de faire

1. Ne corriger aucun niveau. Cette phase constate, elle ne répare pas.
2. Ne pas conclure qu'un niveau marche parce que son montage est correct : un montage sain ne prouve pas un peuplement, seulement qu'il n'est pas empêché par ce qu'on sait mesurer.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                              |
| ---- | -------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Les huit niveaux portent chacun un verdict, sans exception et sans ligne vide.                                                                    |
| 1    | Chacun des trois niveaux nommés par Jules porte soit une cause établie, soit la mention explicite qu'elle ne l'est pas et ce qui la trancherait.   |
| 1    | Chaque verdict cite ce sur quoi il repose — un champ lu sur le disque, un compte d'objets — et non une impression.                                 |
| 2    | Aucun fichier de `Assets/` n'apparaît dans le diff de la phase.                                                                                   |
