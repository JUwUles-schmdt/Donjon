---
status: in-progress
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Économie partagée et sauvegarde JSON

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   └── Core/
│   │       ├── Economy/
│   │       │   ├── Wallet.cs                        ✅ la cagnotte unique : crédit, débit, jamais négative
│   │       │   ├── UpgradeState.cs                  ✅ le palier atteint sur chaque piste, achat dans l'ordre, plafonné à trois
│   │       │   └── ProgressionState.cs              ✅ réunit cagnotte et pistes : le seul point de mutation
│   │       └── Save/
│   │           ├── SaveData.cs                      ✅ la forme sérialisée de la progression
│   │           └── SaveRepository.cs                ✅ écrit et relit le JSON dans persistentDataPath
│   └── Tests/
│       └── EditMode/
│           ├── WalletTests.cs                       ✅ prouve le refus de dépense et l'absence de solde négatif
│           ├── UpgradeStateTests.cs                 ✅ prouve l'ordre des paliers, le plafond et l'étanchéité des pistes
│           ├── ProgressionStateTests.cs             ✅ prouve l'atomicité de l'achat et l'autorité hôte
│           └── SaveRepositoryTests.cs               ✅ prouve qu'un aller-retour disque restitue la progression
```

## User Journey

```mermaid
flowchart TD
  A[Lancement] --> B[La progression sauvegardée est relue]
  B --> C[Cagnotte et paliers de chaque piste sont restaurés]
  C --> D{Achat demandé sur une piste}
  D -- hôte, solde suffisant, palier suivant existant --> E[Débit, palier acquis pour toute l'équipe]
  D -- solde insuffisant --> F[Refus, rien ne change]
  D -- palier 3 atteint --> G[Refus, plus rien à acheter]
  D -- demandeur non hôte --> H[Refus, signalé en console]
  E --> I[La progression est réécrite sur le disque]
```

## Tasks to do

### `1)` La cagnotte

> Un seul solde pour toute l'équipe, jamais négatif.

1. `Wallet` : classe C# pure exposant le solde en lecture seule.
2. Créditer un montant strictement positif ; refuser et signaler un montant nul ou négatif.
3. Débiter seulement si le solde couvre le montant, sinon rendre un refus explicite sans rien modifier.
4. Publier un événement à chaque variation, consommé par l'interface en phase 6.

### `2)` Les pistes d'amélioration

> Une piste par type d'arme, plus l'armure, chacune étanche aux autres.

1. Les pistes sont indexées par la `UpgradeKey` livrée en phase 1, qui désigne soit l'armure, soit un type d'arme.
2. `UpgradeState` : porte le palier atteint par piste ; toute piste démarre au palier 1, gratuit et déjà acquis.
3. Acheter le palier suivant d'une piste : jamais sauter un palier, jamais dépasser le troisième.
4. Exposer le prix du prochain palier d'une piste, et l'absence de prochain palier quand le troisième est atteint.
5. Prix et valeurs viennent du `UpgradeCatalog` de la phase 1, jamais de constantes recopiées ici.
6. Acheter sur une piste ne change aucune autre piste.

### `3)` Réunir la progression

> Un seul objet à sauvegarder, un seul point de mutation.

1. `ProgressionState` : réunit une `Wallet` et un `UpgradeState`.
2. Exposer l'achat comme opération atomique : elle vérifie la piste, vérifie le solde, débite et acquiert, ou échoue sans rien changer.
3. Exposer le versement d'une récompense de niveau comme opération unique.
4. Refuser toute mutation demandée par une instance qui n'est pas l'hôte de la session, et le signaler en console.
5. Exposer les dégâts courants d'un type d'arme et les points de vie maximum courants, calculés depuis les paliers et le catalogue, pour que la phase 4 les consomme sans recalculer.

### `4)` La sauvegarde JSON

> Ce qui doit survivre à la fermeture du jeu.

1. `SaveData` : classe sérialisable plate portant le solde, le palier de chaque piste et un numéro de version de format.
2. `SaveRepository` : écrit et relit ce `SaveData` en JSON via `JsonUtility`, dans un fichier de `Application.persistentDataPath`.
3. Fichier absent, vide ou illisible : rendre une progression neuve et laisser une trace en console, sans exception remontée au joueur.
4. Une sauvegarde portant une piste inconnue est relue en ignorant cette piste, pour qu'ajouter un type d'arme n'invalide pas les sauvegardes existantes.
5. Sauvegarder après chaque versement et après chaque achat, jamais à chaque image.
6. Seul l'hôte lit et écrit le fichier : la progression d'un joueur qui rejoint n'est ni lue ni modifiée.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                        |
| ---- | ------------------------------------------------------------------------------------------------------------------------------ |
| 1    | Débiter plus que le solde est refusé et la cagnotte reste exactement à sa valeur d'avant la tentative.                       |
| 1    | Aucune suite d'opérations ne produit un solde négatif.                                                                      |
| 2    | Toute piste démarre au palier 1 sans qu'aucun achat n'ait eu lieu et sans qu'aucun montant n'ait été débité.                 |
| 2    | Acheter le palier 3 alors que le palier 2 n'est pas acquis est refusé.                                                      |
| 2    | Une fois le palier 3 atteint sur une piste, aucun prix suivant n'est proposé et tout achat supplémentaire est refusé.        |
| 2    | Acheter le palier 2 de l'épée laisse rapière, massue et armure à leur palier antérieur.                                     |
| 3    | Un achat refusé faute de solde laisse à la fois la cagnotte et tous les paliers inchangés.                                  |
| 3    | Une demande d'achat émise par un joueur non hôte est refusée.                                                               |
| 3    | Les dégâts rendus pour un type d'arme augmentent après achat d'un palier sur ce type, et pas après un achat sur un autre.    |
| 4    | Écrire une progression puis la relire restitue exactement le même solde et les mêmes paliers sur les quatre pistes.          |
| 4    | Supprimer ou corrompre le fichier de sauvegarde donne une progression neuve au lancement, sans plantage.                     |
| 4    | Une sauvegarde contenant une piste inconnue se relit sans erreur, les pistes connues intactes.                              |
