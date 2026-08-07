---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: L'économie commune et les pseudos

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Economy/
├── Wallet.cs                    ✏️ le solde n'est écrit que chez l'hôte
└── ProgressionState.cs          ✏️ les paliers ne sont acquis que chez l'hôte

Assets/Scripts/Core/Session/
├── GameSession.cs               ✏️ relaie achats et choix d'arme vers l'hôte ; porte les pseudos
├── SessionPlayer.cs             ✏️ le nom affiché vient du réseau pour un distant
└── PlayerIdentity.cs            ✏️ le nom saisi ici part à la jonction

Assets/Scripts/Core/Save/
└── SaveRepository.cs            ✏️ n'écrit que chez l'hôte ; la sauvegarde d'un invité reste intacte

Assets/Scripts/Core/Net/
├── NetMessageKind.cs            ✏️ genres « achat demandé », « économie », « roster »
└── NetworkLauncher.cs           ✏️ envoie le pseudo à la jonction

Assets/Scripts/UI/
├── ShopPanel.cs                 ✏️ un achat est une demande, pas une écriture
├── ArmoryPanel.cs               ✏️ idem pour le choix d'arme
├── WalletHud.cs                 ✏️ affiche le solde reçu
├── UpgradeTrackRow.cs           ✏️ affiche les paliers reçus
├── RosterPanel.cs               ✏️ affiche les vrais noms
├── SessionPlayerRow.cs          ✏️ idem
└── PlayerNameplate.cs           ✏️ affiche le vrai nom au-dessus de l'avatar

Assets/Tests/EditMode/
└── EconomyAuthorityTests.cs     ✅ un client ne peut ni créditer ni s'attribuer un palier
```

## User Journey

```mermaid
flowchart TD
  A[Un client clique Acheter] --> B[Demande envoyee a l hote]
  B --> C{L hote verifie le solde}
  C -->|insuffisant| D[Refus : rien ne change]
  C -->|suffisant| E[Il debite et acquiert le palier]
  E --> F[Message economie a tous]
  F --> G[Les deux ecrans affichent le meme solde et les memes paliers]
  H[Un joueur rejoint] --> I[Son pseudo part avec la jonction]
  I --> J[L hote annonce le roster]
  J --> K[Chacun voit les vrais noms]
  L[Fin de partie] --> M{Hote ?}
  M -->|oui| N[Ecrit sa sauvegarde]
  M -->|non| O[N ecrit rien : sa progression solo reste intacte]
```

## Tasks to do

### `1)` L'argent et les paliers chez l'hôte

> `GameSession` est déjà l'unique point de mutation de l'état commun. Il reste à ce que ce point ne soit franchi que chez l'hôte.

1. `Wallet` et `ProgressionState` ne sont écrits que chez l'hôte.
2. Un achat déclenché par un client devient une **demande** envoyée à l'hôte ; l'interface n'écrit plus rien elle-même.
3. L'hôte vérifie le solde, applique, et annonce le nouvel état complet — solde et paliers — à toute la table.
4. Un refus est annoncé au seul demandeur, pour que son interface cesse d'attendre.
5. Le choix d'arme suit le même chemin : demandé, arbitré, annoncé.

### `2)` La sauvegarde

1. `SaveRepository` n'écrit que chez l'hôte.
2. La sauvegarde d'un joueur qui rejoint la partie d'un autre **n'est jamais touchée** : il retrouve sa progression solo intacte.
3. Documenter cette règle là où elle s'applique : c'est une décision de jeu de Jules, pas une conséquence technique.

### `3)` Les pseudos

1. Le nom saisi part avec la jonction et est retenu par l'hôte.
2. L'hôte annonce la composition de la session — identifiants et noms — à chaque arrivée et à chaque départ.
3. `RosterPanel`, `SessionPlayerRow` et `PlayerNameplate` affichent le vrai nom au lieu de « Joueur N ».
4. Retirer le `TODO(Fusion)` de `GameSession.RefreshNetworkRoster` une fois le chemin en place.

### `4)` Vérification

1. Ajouter les tests EditMode d'autorité : un client ne peut ni créditer la cagnotte, ni s'attribuer un palier, ni renommer un autre joueur.
2. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.
3. Écrire le protocole de recette complet que Jules doit dérouler à deux instances, niveau par niveau.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                     |
| ---- | ------------------------------------------------------------------------------------------------------------------------- |
| 1    | Un achat fait par un joueur est vu par l'autre sans qu'il ait rien à faire, et la cagnotte affiche partout la même valeur.  |
| 2    | Un joueur qui a joué chez un hôte retrouve sa progression solo inchangée en relançant seul.                                 |
| 3    | Chaque joueur voit le nom réel de ses coéquipiers, à la jonction comme au-dessus de leur avatar.                            |
| 4    | Un client qui tente de se créditer ou de s'attribuer un palier n'y parvient pas : l'état vu par les autres reste inchangé.  |
| 5    | En solo, achats, armurerie et sauvegarde se comportent comme avant ; les assemblies compilent et les tests passent.         |
