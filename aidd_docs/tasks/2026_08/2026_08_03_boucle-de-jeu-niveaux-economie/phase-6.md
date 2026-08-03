---
status: in-progress
---

<!-- Fill or omit these sections; never add, rename, or reorder one. -->

# Instruction: Interface et générateur de montage

## Architecture projection

> Tree of the final files. ✅ create · ✏️ modify · ❌ delete

```txt
.
├── Assets/
│   ├── Scripts/
│   │   ├── UI/
│   │   │   ├── SessionScreen.cs                     ✅ écran d'ouverture : composer la session de 1 à 4, puis jouer
│   │   │   ├── SessionPlayerRow.cs                  ✅ une ligne de joueur : nom, hôte, type d'arme équipé
│   │   │   ├── WalletHud.cs                         ✅ cagnotte commune et composition, visibles en permanence dans le hub
│   │   │   ├── LevelSelectionPanel.cs               ✅ présente les trois propositions et relaie le lancement
│   │   │   ├── LevelOfferCard.cs                    ✅ une proposition : difficulté, nom, gain, bouton
│   │   │   ├── ShopPanel.cs                         ✅ pilote les quatre pistes et affiche les refus
│   │   │   ├── UpgradeTrackRow.cs                   ✅ une piste : paliers acquis, prochain prix, bouton
│   │   │   └── ShopInteractable.cs                  ✏️ ouvre le panneau piloté au lieu d'un simple SetActive
│   │   └── Editor/
│   │       ├── Donjon.Editor.asmdef                 ✅ assembly éditeur, exclue du build
│   │       ├── SceneBuilder.cs                      ✅ construit les scènes Session, Hub et les scènes de niveau
│   │       ├── UiBuilder.cs                         ✅ construit les hiérarchies uGUI et affecte les liaisons
│   │       ├── CatalogBuilder.cs                    ✅ crée et renseigne les assets de catalogues et de définitions
│   │       └── ProjectSetupMenu.cs                  ✅ le point d'entrée du menu qui enchaîne les trois builders
│   └── Scenes/
│       ├── Session.unity                            ✅ généré : écran d'ouverture
│       └── Hub.unity                                ✏️ SampleScene renommée dans l'éditeur, puis complétée par le générateur
```

## User Journey

```mermaid
flowchart TD
  A[Lancement] --> B[Écran de session]
  B --> C[Ajouter jusqu'à 3 joueurs, chacun choisit son arme]
  C --> D[Jouer]
  D --> E[Hub : cagnotte affichée en permanence]
  E --> F{Que fait le joueur ?}
  F -- s'approche du shop --> G[Panneau : quatre pistes d'amélioration]
  G --> H{Achat}
  H -- solde suffisant --> I[Palier acquis pour toute l'équipe]
  H -- insuffisant ou palier max --> J[Bouton inactif, motif affiché]
  F -- ouvre la sélection --> K[Trois cartes, une par pool]
  K --> L{Est-il l'hôte ?}
  L -- oui --> M[Il lance le niveau de son choix]
  L -- non --> N[Cartes lisibles mais inertes]
```

## Wireframe

```txt
┌──────────────────────────────────────────────┐
│ (1) Titre du jeu                              │
├──────────────────────────────────────────────┤
│ (2) Joueurs de la session                     │
│     ▸ Joueur 1  (hôte)   [ épée ▾ ]           │
│     ▸ Joueur 2           [ massue ▾ ]         │
│                                               │
│     (3) [ + Ajouter un joueur ]  1/4          │
├──────────────────────────────────────────────┤
│                            (4) [ Jouer ]      │
└──────────────────────────────────────────────┘

┌────────────────────────────────────────────────────────────┐
│ (5) Bandeau : cagnotte de l'équipe · joueurs connectés      │
├───────────────┬───────────────┬────────────────────────────┤
│ (6) Carte     │ (7) Carte     │ (8) Carte                   │
│   FACILE      │   MOYEN       │   DIFFICILE                 │
│   nom niveau  │   nom niveau  │   nom niveau                │
│   gain        │   gain        │   gain                      │
│   [ Lancer ]  │   [ Lancer ]  │   [ Lancer ]                │
├───────────────┴───────────────┴────────────────────────────┤
│ (9) Ligne d'état : à qui revient la décision                │
└────────────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────┐
│ (10) Titre du shop · cagnotte de l'équipe       │
├────────────────────────────────────────────────┤
│ (11) ARMURE      ● ● ○   prochain PV   [ prix ] │
├────────────────────────────────────────────────┤
│ (12) ÉPÉE        ● ○ ○   prochains dgt [ prix ] │
│ (13) RAPIÈRE     ● ● ●   palier maximal         │
│ (14) MASSUE      ● ○ ○   prochains dgt [ prix ] │
├────────────────────────────────────────────────┤
│ (15) Zone de message : refus ou palier maximal  │
├────────────────────────────────────────────────┤
│                              (16) [ Fermer ]    │
└────────────────────────────────────────────────┘
```

1. Titre : identifie l'écran d'ouverture, sans autre fonction.
2. Liste des joueurs de la session, avec l'hôte marqué et l'arme équipée de chacun, modifiable ici.
3. Ajout d'un joueur local, avec le compteur qui rappelle le plafond de quatre.
4. Départ vers le hub, seule action qui quitte l'écran.
5. Bandeau permanent du hub : cagnotte commune et composition, visibles sans ouvrir de panneau.
6. Carte du pool facile : ce qui est proposé et ce qu'il rapporte.
7. Carte du pool moyen, structure identique pour que la comparaison soit immédiate.
8. Carte du pool difficile, structure identique.
9. Ligne d'état : rappelle que la décision revient à l'hôte, et l'attente côté client.
10. En-tête du shop : rappelle la cagnotte au moment de dépenser.
11. Piste d'armure, séparée des armes car elle profite à tous quel que soit l'équipement.
12. Piste de l'épée : paliers acquis, effet et prix du prochain.
13. Piste de la rapière, ici au palier maximal, donc sans bouton.
14. Piste de la massue, structure identique aux deux autres armes.
15. Zone de message : porte le motif d'un refus plutôt qu'un bouton muet.
16. Fermeture explicite, en plus de l'éloignement du joueur.

## Tasks to do

### `1)` L'écran de session

> Le point d'entrée, et le seul endroit où la composition se décide.

1. `SessionPlayerRow` : affiche un joueur, le marque hôte le cas échéant, et expose le choix de son type d'arme.
2. `SessionScreen` : liste les joueurs de la `GameSession`, permet d'en ajouter jusqu'à quatre et d'en retirer, puis charge le hub.
3. Le bouton d'ajout se désactive à quatre joueurs, sans message d'erreur.
4. Le choix d'arme d'une ligne modifie l'équipement de ce joueur seul.

### `2)` Le hub

> Une seule vérité affichée, la même pour tous.

1. `WalletHud` : s'abonne à la variation de cagnotte et à la composition de session, met à jour un texte TextMeshPro, et se désabonne à la désactivation.
2. `LevelOfferCard` : affiche difficulté, nom et gain, et expose un bouton de lancement.
3. `LevelSelectionPanel` : reçoit l'offre courante du `GameFlowController` et alimente les trois cartes.
4. Un pool sans proposition affiche une carte vide et désactivée, pas une carte absente.
5. Les boutons ne sont actifs que pour l'hôte ; pour un client, les cartes restent lisibles mais inertes.
6. Le panneau ne décide rien : il relaie la demande et laisse le contrôleur trancher.

### `3)` Le shop

> Le panneau existant n'est qu'un `SetActive` : il devient piloté par la progression.

1. `UpgradeTrackRow` : pour une piste, affiche les paliers acquis, l'effet et le prix du prochain, et expose le bouton d'achat.
2. `ShopPanel` : instancie une ligne par piste du catalogue, relaie l'achat à la progression et affiche le refus rendu.
3. Les lignes sont générées depuis le catalogue, jamais codées en dur : ajouter un type d'arme ajoute sa ligne sans toucher au panneau.
4. Bouton inactif quand le solde est insuffisant ou le palier maximal atteint, motif en zone de message.
5. Après un achat, rafraîchir toutes les lignes et la cagnotte, puisque les paliers sont communs à l'équipe.
6. Dans `ShopInteractable`, remplacer le basculement de `GameObject` par l'ouverture et la fermeture du `ShopPanel`, en conservant l'invite de proximité et la fermeture à l'éloignement déjà en place.

### `4)` Le générateur de montage

> Ce qui remplace le montage manuel dans l'inspecteur, et le rend reproductible.

1. `CatalogBuilder` : crée sous `Assets/Settings/` les assets `UpgradeCatalog`, les trois `WeaponDefinition` et le `LevelCatalog`, et les renseigne aux valeurs du spec.
2. `SceneBuilder` : crée la scène `Session`, complète la scène `Hub`, crée les quatre scènes de niveau vides, et déclare l'ensemble dans les Build Settings, `Session` en premier.
3. `UiBuilder` : construit les hiérarchies uGUI des trois écrans et affecte chaque référence sérialisée des scripts ci-dessus.
4. `ProjectSetupMenu` : une entrée de menu qui enchaîne les trois builders, et qui peut être rejouée sans dupliquer ce qui existe déjà.
5. Le générateur ne crée jamais de `.meta` lui-même : il passe par les API d'asset d'Unity, qui s'en chargent.
6. Placer le tout sous `Assets/Scripts/Editor/` avec son `.asmdef` limité à l'éditeur, pour qu'il ne parte pas dans le build.

### `5)` Étapes manuelles restantes

> Ce que le générateur ne peut pas faire à ta place.

1. Renommer `SampleScene` en `Hub` depuis la fenêtre Project d'Unity, jamais en éditant le `.meta`.
2. Lancer l'entrée de menu du générateur, puis vérifier la console.

## Test acceptance criteria

| Task | Acceptance criteria                                                                                                 |
| ---- | ----------------------------------------------------------------------------------------------------------------------- |
| 1    | L'écran d'ouverture permet de porter la session de un à quatre joueurs, et le bouton d'ajout se désactive à quatre.   |
| 1    | Changer l'arme d'une ligne ne change l'équipement d'aucun autre joueur.                                              |
| 1    | Le bouton Jouer mène au hub avec la composition affichée à l'écran précédent.                                        |
| 2    | La cagnotte affichée change immédiatement après un gain de niveau ou un achat, sans rechargement de scène.            |
| 2    | Le hub présente trois cartes, une par difficulté, portant chacune le gain de son pool.                               |
| 2    | Pour un joueur non hôte, aucun bouton de lancement n'est actionnable, et la ligne d'état l'explique.                  |
| 2    | Après un retour de niveau, les cartes affichent les nouvelles propositions.                                          |
| 3    | Le shop affiche quatre lignes : armure, épée, rapière, massue.                                                       |
| 3    | Acheter un palier fait baisser la cagnotte du prix exact et remplit un cran sur la seule ligne concernée.             |
| 3    | Avec un solde insuffisant, le bouton est inactif et la zone de message porte le motif.                               |
| 3    | Au palier maximal d'une piste, sa ligne n'offre plus d'achat.                                                        |
| 3    | S'approcher du shop affiche l'invite, s'en éloigner referme le panneau, comme avant la refonte.                       |
| 4    | Sur un projet où rien n'est monté, l'entrée de menu produit les scènes, les assets et une partie jouable de bout en bout. |
| 4    | Rejouer l'entrée de menu ne crée aucun doublon d'asset ni d'objet de scène.                                          |
| 4    | Un build du projet ne contient aucun des scripts du dossier Editor.                                                  |
