# Recette à deux, et ce qui attend le montage

<!-- Une ligne = un geste et ce qu'il faut voir. Jamais « vérifier que ça marche ». Le montage vient
avant tout le reste : tant qu'il n'est pas repassé, la pompe est absente partout et toute créature
observée serait immobile pour une raison déjà connue, pas pour celle qu'on chercherait à voir. -->

## 1. Le montage, avant tout le reste

- [ ] Rouvrir Unity, puis `Donjon > Monter le projet`. Tant que ce n'est pas fait, les créatures
      sont immobiles sur les huit niveaux (pompe absente de tous les prefabs et de toutes les
      scènes) et rien de ce qui suit ne peut se lire correctement.
- [ ] Lancer les tests EditMode (Test Runner de l'éditeur) et constater que
      `MontageValidatorTests.LeMontageDuDepot_NaAucunePlainte` passe au vert. S'il reste rouge, son
      message nomme le prefab ou la scène et le champ en cause : repasser le menu de montage plutôt
      que de continuer la recette.

## 2. À deux joueurs — les trois niveaux que Jules a vus vides

| Niveau                     | Geste                                                                          | Ce qu'il faut voir                                                                                                                          |
| --------------------------- | -------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| RatHunt (cave aux rats)     | Entrer dans le niveau à deux, laisser les sept terriers lâcher leurs rats.        | Des rats apparaissent aux terriers actifs, au même endroit chez les deux joueurs, et ils courent/fuient au lieu de rester immobiles.             |
| Vault (dédale aux coffres)  | Parcourir le dédale à deux jusqu'à croiser plusieurs coffres et le trésor final. | Coffres et trésor apparaissent au même endroit chez les deux joueurs ; chacun garde la possibilité d'ouvrir ses propres coffres (inchangé, non-goal). |
| Pirate (haute mer)          | Jouer un abordage complet, chaloupe amenée à couple, à deux.                      | Des pirates abordeurs apparaissent au même endroit chez les deux joueurs, à chacun des emplacements d'abordage sollicités.                       |

## 3. À deux joueurs — les deux questions restées ouvertes

| Question                                             | Geste                                                                          | Ce qu'il faut voir                                                                                       |
| ------------------------------------------------------ | ---------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| Le relais des intentions d'un client vers l'hôte        | Un joueur autre que l'hôte prend la barre, puis le canon.                          | Le poste s'attribue à ce joueur et l'annonce est identique chez les deux — pas seulement constatée chez l'hôte. |
| La traversée de la haute mer                            | Jouer la traversée complète du niveau Pirate à deux, de la route à un combat de boss. | Les deux joueurs voient la même étape (route, ou boss et lequel) au même moment, sans décalage entre les deux écrans. |

## 4. À un joueur — les huit niveaux

> Les cinq premiers : rien dans le relevé (`releve.md`) ne met leur montage en doute, une partie
> seule suffit à les tenir. RatHunt, Vault et Pirate suivent séparément ci-dessous : ce sont les
> trois niveaux dont le montage change au prochain passage du menu — coffre, trésor et deux
> abordeurs deviennent des prefabs au lieu d'objets de scène — donc les plus exposés à une
> régression solo, précisément ce que le done-when 5 de `spec.md` demande de tenir sur les huit.

| Niveau     | Geste                                                    | Ce qu'il faut voir                                                             |
| ---------- | ----------------------------------------------------------- | ----------------------------------------------------------------------------------- |
| Alien      | Jouer le niveau seul jusqu'à l'affrontement final.            | L'alien bouge et attaque comme avant la conversion à la pompe.                        |
| Chess      | Jouer le niveau seul, salle par salle.                        | Les pièces se réveillent et se déplacent ; un pion dédoublé apparaît.                 |
| Cleaning   | Jouer le niveau seul.                                         | Les taches apparaissent à leurs emplacements et se nettoient normalement.             |
| Colosseum  | Jouer le niveau seul sur plusieurs vagues.                     | Les ennemis de vague apparaissent et se déplacent, le gardien final se réveille.       |
| Convoy     | Jouer le niveau seul sur plusieurs vagues.                     | Les brigands apparaissent et se déplacent, la charrette réagit à leur présence.        |
| RatHunt (cave aux rats) | Jouer le niveau seul, laisser les sept terriers lâcher leurs rats. | Des rats apparaissent aux terriers actifs et courent/fuient au lieu de rester immobiles — exactement ce que la ligne à deux (section 2) vérifie aussi, mais seul. |
| Vault (dédale aux coffres) | Parcourir le dédale seul jusqu'à croiser plusieurs coffres et le trésor final. | Coffres et trésor apparaissent comme avant, à présent nés d'un prefab plutôt que recopiés depuis un objet de scène ; chacun garde la possibilité d'ouvrir ses propres coffres (inchangé, non-goal). |
| Pirate (haute mer) | Jouer un abordage complet seul, chaloupe amenée à couple. | Des pirates abordeurs apparaissent à chacun des emplacements d'abordage sollicités, y compris les deux qui étaient encore des objets de scène. |

## 5. Ce qui n'est pas une panne à ce stade

Ces trois points sont des non-goals écrits de ce chantier (`spec.md`) : les rencontrer en jeu ne
doit pas se rapporter comme une régression.

- Les points de vie d'un joueur ne voyagent pas vers l'écran de l'autre.
- La mise à terre (noyade, etc.) reste décidée par chaque machine de son côté.
- Le pseudo affiché reste « Joueur N », jamais le nom choisi.

## 6. Si une ligne tombe

Une ligne cochée à moitié n'est pas cochée. Écrire, à la place, le niveau et le symptôme observé
(ce qui manque, où, chez qui) — pas une impression d'ensemble.
