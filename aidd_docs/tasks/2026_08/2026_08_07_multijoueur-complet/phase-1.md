---
status: pending
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Socle — autorité unique, canal d'état, hasard commun

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
Assets/Scripts/Core/Net/
├── NetworkAuthority.cs          ✅ une seule réponse à « qui simule cet objet ? »
├── NetMessageKind.cs            ✅ le répertoire des messages du jeu
├── NetMessage.cs                ✅ un message : son genre, sa cible, sa charge utile
├── NetMessageRelay.cs           ✅ le canal : groupe les messages du pas, envoie, distribue
├── NetWriter.cs                 ✅ écriture d'octets sans allocation par message
├── NetReader.cs                 ✅ lecture correspondante, bornée
├── SessionRandom.cs             ✅ le hasard de la partie, descendu d'une graine d'hôte
├── AvatarGestureRelay.cs        ✏️ passe sous NetMessageRelay au lieu d'envoyer seul
├── AvatarGesture.cs             ✏️ s'écrit et se lit par NetWriter/NetReader
└── NetworkLauncher.cs           ✏️ remet les données reçues au canal ; émet la graine à l'ouverture

Assets/Scripts/Core/Session/
└── GameSession.cs               ✏️ porte la graine de la partie, la donne à SessionRandom

Assets/Scripts/Gameplay/Player/
├── WeaponAnimator.cs            ✏️ interroge NetworkAuthority au lieu de l'objet réseau
└── PlayerPowerUps.cs            ✏️ idem

Assets/Tests/EditMode/
├── NetMessageCodecTests.cs      ✅ ce qui est écrit se relit à l'identique
└── SessionRandomTests.cs        ✅ même graine, même suite de tirages
```

## User Journey

```mermaid
flowchart TD
  A[Hote ouvre un salon] --> B[GameSession tire une graine]
  B --> C[La graine part aux clients par le canal]
  C --> D[SessionRandom donne partout la meme suite]
  E[Un objet veut agir] --> F{NetworkAuthority.Simulates ?}
  F -->|hors ligne| G[Il agit]
  F -->|hote| G
  F -->|client| H[Il attend le message de l hote]
  I[L hote produit des messages] --> J[NetMessageRelay les groupe sur le pas]
  J --> K[Un paquet par pas, distribue a tous]
```

## Tasks to do

### `1)` Une seule réponse à « qui simule ? »

> Aujourd'hui la question se pose de trois façons (`IsLocalPlayer`, `HasHostAuthority`, `IsConnected`) et se répond différemment selon l'endroit.

1. Créer `NetworkAuthority`, statique, sans état propre, qui lit le runner en cours.
2. Exposer `IsOffline`, `Simulates(NetworkObject)` (hors ligne ou autorité d'état), `Owns(NetworkObject)` (autorité d'entrée), `IsHost`.
3. Répondre `true` à `Simulates` hors ligne et sur un objet non réseau : c'est ce qui garde une scène ouverte seule dans l'éditeur entièrement jouable.
4. Documenter en tête pourquoi la question a une seule maison, et que tout `Gameplay/` doit passer par là.

### `2)` Le canal de messages

> Le seul chemin disponible vers les autres machines. Il doit supporter le débit d'un niveau entier, donc grouper.

1. `NetWriter` / `NetReader` : écriture et lecture d'octets, entiers courts, flottants quantifiés, identifiants d'objet ; lecture bornée qui refuse un message tronqué plutôt que de lire au-delà.
2. `NetMessageKind` : un genre par famille (geste d'avatar, état d'ennemi, PV de joueur, issue de niveau, économie, roster, graine). Les genres sont des octets stables, jamais renumérotés.
3. `NetMessage` : genre, identifiant de cible, charge utile.
4. `NetMessageRelay` : accumule les messages produits pendant le pas, en fait **un seul envoi par destinataire à la fin du pas**, distribue à l'arrivée en événements typés par genre.
5. Chez l'hôte, un message produit est aussi remis localement : l'hôte doit voir ce qu'il annonce sans passer par le réseau.
6. Réécrire l'auteur avec l'expéditeur réel pour tout message venu d'un client, comme le fait déjà le relais de gestes.
7. Journaliser une fois, sans répéter, tout message d'un genre inconnu : c'est le symptôme d'une version différente entre deux machines.

### `3)` Les gestes passent sous le canal

> Le relais de gestes est le prototype de ce canal ; il doit devenir son premier client, sans quoi deux mécanismes coexisteraient.

1. Faire écrire et lire `AvatarGesture` par `NetWriter`/`NetReader`.
2. Remplacer les envois directs de `AvatarGestureRelay` par des messages du genre « geste d'avatar ».
3. Garder l'API vue par `WeaponAnimator` et `PlayerPowerUps` inchangée, hormis le passage à `NetworkAuthority`.

### `4)` Le hasard de la partie

> Le dédale, les vagues et les salles d'échecs diffèrent d'un écran à l'autre parce que chaque machine tire seule.

1. `SessionRandom` : une suite pseudo-aléatoire déterministe, semée par une graine, exposant les tirages dont le jeu se sert (entier borné, flottant, choix dans une liste).
2. `GameSession` tire la graine à l'ouverture du salon et la conserve ; un client la reçoit par le canal avant d'entrer dans le premier niveau.
3. Hors ligne, la graine vient de l'horloge : le solo garde son imprévisibilité.
4. Exposer une suite **par niveau**, dérivée de la graine de partie et du niveau lancé, pour qu'un niveau rejoué ne rejoue pas le même tirage.
5. Ne convertir aucun appelant dans cette phase : les quatorze fichiers qui tirent au sort seront repris avec leur niveau.

### `5)` Vérification

1. Ajouter les tests EditMode d'aller-retour d'écriture et de déterminisme de la graine.
2. Compiler par copies `zz_*.csproj` + `dotnet build`, puis les supprimer.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                                                    |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------------------------ |
| 1    | Une scène de niveau ouverte seule dans l'éditeur reste entièrement jouable, et une partie solo se comporte comme avant.                                   |
| 2    | Vingt messages produits dans le même pas de simulation arrivent chez le destinataire en un seul envoi, tous lus dans l'ordre où ils ont été produits.      |
| 3    | En partie à deux, les coups, tours et souffles d'un coéquipier restent visibles exactement comme avant cette phase.                                        |
| 4    | Deux machines d'une même partie, interrogeant la suite du même niveau, obtiennent la même succession de tirages ; deux parties différentes en obtiennent deux. |
| 5    | Les trois assemblies compilent sans erreur et les tests EditMode ajoutés passent dans le Test Runner.                                                     |
