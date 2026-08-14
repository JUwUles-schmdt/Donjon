using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Chess;
using Donjon.Gameplay.Levels.Cleaning;
using Donjon.Gameplay.Levels.Pirate;
using Donjon.Gameplay.Levels.Vault;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// La fabrique des ennemis : elle écrit en prefabs les créatures que le jeu ne posait jusqu'ici
    /// que dans ses scènes.
    ///
    /// C'est le verrou de tout le chantier multijoueur. <c>runner.Spawn</c> n'accepte qu'un prefab
    /// déclaré, alors que le jeu recopiait des modèles parqués sous le sol de chaque scène — une
    /// créature de scène ne peut donc naître que localement, c'est-à-dire deux fois, une par machine,
    /// aux deux endroits que deux tirages ont choisis. Les écrire ici prolonge la règle du dépôt
    /// — le montage est produit par script, jamais cliqué — au lieu de la contredire : ces prefabs
    /// se regénèrent d'un coup de menu, et une créature réglée à la main dans l'inspecteur serait
    /// perdue au montage suivant, comme tout le reste.
    ///
    /// Chaque créature reçoit une identité réseau et la réplication de sa transformation, comme
    /// l'avatar. La pose voyage ainsi d'elle-même, interpolée ; ce qui change par sauts — points de
    /// vie, posture, mort — passe par le canal de messages, où il ne coûte que ses changements.
    ///
    /// Les fichiers de métadonnées ne sont jamais écrits ici : c'est l'éditeur qui les produit à
    /// l'import, et c'est lui aussi qui inscrit alors la créature dans la table de prefabs de
    /// Fusion — sans quoi elle ne saurait pas la faire naître.
    /// </summary>
    public static class EnemyPrefabBuilder
    {
        public const string EnemiesFolder = PrefabBuilder.PrefabsFolder + "/Enemies";

        /// <summary>Le rat de cave, ennemi pilote du chantier. Il détale, et il ne mord que mené.</summary>
        public const string RatName = "Rat";

        /// <summary>Le rat enragé : il vient de lui-même, et rien ne le fait décrocher.</summary>
        public const string RagingRatName = "RagingRat";

        /// <summary>Le rat toxique : il mord moins fort, mais ce qu'il laisse continue de descendre.</summary>
        public const string ToxicRatName = "ToxicRat";

        /// <summary>L'alpha : rare, gros, et il entraîne les rats communs qui l'entourent.</summary>
        public const string AlphaRatName = "AlphaRat";

        /// <summary>La tache du ménage. Elle n'attaque personne, mais elle naît et meurt comme un ennemi.</summary>
        public const string DustPileName = "DustPile";

        /// <summary>
        /// La toile du ménage : la même saleté que la tache, mais au plafond.
        ///
        /// Elle porte le composant de la tache et non un jumeau. Ce qu'une toile fait est mot pour
        /// mot ce qu'une tache fait — encaisser, maigrir, disparaître, s'annoncer — et ce qui les
        /// distingue tient dans trois chiffres et une hauteur. Un second fichier n'aurait donné
        /// qu'un endroit de plus où corriger le même défaut, comme le brigand du convoi qui est le
        /// pirate d'abordage sous un autre nom.
        /// </summary>
        public const string CobwebName = "Cobweb";

        /// <summary>La garde d'échecs de l'arène : elle charge, et rien d'autre.</summary>
        public const string ArenaPieceName = "ArenaPiece";

        /// <summary>Le spadassin de l'arène : le pirate d'abordage, à pied et sans navire.</summary>
        public const string ArenaBrawlerName = "ArenaBrawler";

        /// <summary>Le rat de l'arène, au territoire plus large que celui de la cave.</summary>
        public const string ArenaRatName = "ArenaRat";

        /// <summary>Le brigand du convoi : le pirate d'abordage, sous un autre nom.</summary>
        public const string BrigandName = "Brigand";

        /// <summary>Le géant du dédale aux coffres, qui arpente les couloirs.</summary>
        public const string VaultBeastName = "VaultBeast";

        /// <summary>Le pirate d'abordage, celui que les chaloupes déposent sur le pont.</summary>
        public const string PirateBoarderName = "PirateBoarder";

        /// <summary>Le spectre du vaisseau fantôme : un pirate qui tombe au premier coup.</summary>
        public const string GhostSpectreName = "GhostSpectre";

        /// <summary>
        /// Le boulet de canon, tiré par le navire comme par les chaloupes.
        ///
        /// Il n'est pas une créature et n'en porte donc pas le composant, mais il passe par la même
        /// fabrique et pour la même raison : il vole vite, il décide d'un impact, et deux boulets
        /// recopiés chacun de son côté partent de deux bouches, se dispersent de deux tirages et
        /// touchent deux choses différentes.
        /// </summary>
        public const string CannonBallName = "CannonBall";

        /// <summary>
        /// Le coffre du dédale : il n'est pas une créature et ne se combat pas, mais il naît de
        /// l'hôte pour la même raison qu'un ennemi — deux coffres tirés chacun de son côté ne sont
        /// au même endroit que si le tirage qui les place ne dévie jamais d'un octet entre les deux
        /// machines, ce que rien ne garantit vraiment. Une fois né, son ouverture reste pourtant
        /// affaire de chacun : voir <see cref="Chest"/>, qui ne change pas pour autant.
        /// </summary>
        public const string ChestName = "Chest";

        /// <summary>Le trésor du fond du dédale, qui marque la sortie.</summary>
        public const string TreasureName = "VaultTreasure";

        /// <summary>
        /// Les six gardes des salles d'échecs. Chacune se définit par ses chiffres et par le tour
        /// qu'elle sait jouer, aucune n'ayant de code à elle.
        ///
        /// Le pion est délibérément dérisoire au corps à corps : sa menace n'est pas son coup mais
        /// son nombre, et lui donner des dégâts convenables en plus du dédoublement en ferait la
        /// salle la plus dure du niveau — la première.
        ///
        /// La table vit ici et non dans le montage des scènes parce que ces chiffres définissent
        /// désormais deux choses à la fois : la garde posée dans sa salle, et le prefab dont naît
        /// son double. Deux tables les auraient laissés diverger au premier réglage, et l'on aurait
        /// vu un pion se dédoubler en quelque chose qui n'est pas lui.
        /// </summary>
        public static readonly ChessProfile[] ChessProfiles =
        {
            // Le pion est la seule pièce qui rompe. C'est celle qu'on sacrifie, et la seule qu'on
            // puisse imaginer céder : un roi qui détalerait devant l'équipe ne serait plus le roi,
            // et une tour ne recule pas.
            new ChessProfile("Pion", 35f, 5f, 2.2f, 3f, 2.2f, new[] { ChessAbility.Clonage }, true),

            new ChessProfile("Fou", 80f, 16f, 1.9f, 3.2f, 3.2f, new[] { ChessAbility.Teleportation }),

            // La tour est lente : ses chiffres la rendent redoutable de près, sa lenteur laisse
            // le temps de choisir si l'on veut y aller.
            new ChessProfile("Tour", 240f, 32f, 1.5f, 3.6f, 1.8f, new ChessAbility[0]),

            new ChessProfile("Cavalier", 120f, 18f, 1.8f, 3.2f, 4.5f, new[] { ChessAbility.Charge }),

            // La dame a les chiffres du fou : ce qui la rend redoutable n'est pas sa force, c'est
            // qu'on ne sait pas lequel des tours déjà vus elle va jouer.
            new ChessProfile("Dame", 80f, 16f, 1.9f, 3.2f, 3.2f, new ChessAbility[0]),

            new ChessProfile("Roi", 340f, 26f, 1.6f, 3.8f, 3f, new[] { ChessAbility.Teleportation, ChessAbility.Charge })
        };

        /// <summary>Épaisseur d'une tache, assez basse pour qu'on marche dessus sans la sentir.</summary>
        private const float DustStainThickness = 0.03f;

        /// <summary>
        /// Épaisseur d'une toile. Elle occupe la tranche qui va du plafond au-dessus de la tête :
        /// plus épaisse, on la traverserait en marchant ; plus mince, elle sortirait de la portée
        /// du balai, laquelle se mesure depuis un point situé à hauteur de torse.
        /// </summary>
        public const float CobwebThickness = 1.4f;

        /// <summary>
        /// Hauteur du centre d'une toile au-dessus du sol de sa salle. Choisie pour que le dessus
        /// de la toile affleure le plafond de la cave — une toile suspendue dans le vide se lirait
        /// comme un objet flottant, pas comme une saleté accrochée.
        /// </summary>
        public const float CobwebHeight = 3.5f;

        /// <summary>Demi-côté de l'arène, dont le rat d'arène fait son territoire.</summary>
        private const float ArenaHalfSize = 20f;

        /// <summary>Côté d'une case de dédale, qui est le pas du géant d'un centre au suivant.</summary>
        private const float MazeCellSize = 6f;

        /// <summary>Le nom du prefab d'une garde d'échecs, dérivé de celui de la pièce.</summary>
        public static string ChessPieceName(int index)
        {
            return $"Chess{ChessProfiles[index].Name}";
        }

        /// <summary>
        /// Écrit tous les prefabs d'ennemis. Appelée avant la construction des scènes, qui les
        /// chargeront ensuite depuis le disque — et seulement une fois leur propre scène ouverte.
        /// </summary>
        public static void BuildAll()
        {
            EditorFolders.Ensure(EnemiesFolder);

            // Les créatures se montent dans une scène jetable : sans elle, les objets de travail
            // atterriraient dans la scène ouverte par l'utilisateur.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Save(RatName, BuildRat());
            Save(RagingRatName, BuildRagingRat());
            Save(ToxicRatName, BuildToxicRat());
            Save(AlphaRatName, BuildAlphaRat());
            Save(DustPileName, BuildDustPile());
            Save(CobwebName, BuildCobweb());
            SaveArenaPiece();
            Save(ArenaBrawlerName, BuildArenaBrawler());
            Save(ArenaRatName, BuildArenaRat());
            Save(BrigandName, BuildBrigand());
            Save(VaultBeastName, BuildVaultBeast());
            Save(PirateBoarderName, BuildPirateBoarder());
            Save(GhostSpectreName, BuildGhostSpectre());
            SaveProp(CannonBallName, BuildCannonBall());
            SaveProp(ChestName, BuildChest());
            SaveProp(TreasureName, BuildTreasure());

            for (int i = 0; i < ChessProfiles.Length; i++)
            {
                BuildChessPiecePrefab(i);
            }
        }

        /// <summary>
        /// Charge un prefab d'ennemi. <b>À n'appeler qu'une fois la scène de destination ouverte</b> :
        /// l'ouverture d'une scène décharge les assets que plus rien ne retient, et un prefab chargé
        /// trop tôt devient une référence morte qui s'écrit « None » sans la moindre erreur.
        /// </summary>
        public static GameObject Load(string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesFolder}/{name}.prefab");

            if (prefab == null)
            {
                Debug.LogError($"{nameof(EnemyPrefabBuilder)} : prefab {name} introuvable, lance d'abord « Monter le projet ».");
            }

            return prefab;
        }

        /// <summary>
        /// Le rat de cave : peu de points de vie, beaucoup de jambes. Ce qui coûte au joueur, c'est
        /// de le toucher, pas de l'abattre.
        /// </summary>
        private static GameObject BuildRat()
        {
            GameObject rat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rat.name = RatName;
            rat.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
            MaterialBuilder.Paint(rat, "Rat", Palette.Rat);

            EditorSerialization.SetFloat(rat.AddComponent<EnemyHealth>(), "_maxHealth", 8f);

            // La couleur d'annonce, comme le reste du bestiaire. Elle porte ici deux choses qu'on ne
            // peut lire nulle part ailleurs : le bleu d'un rat qui détale, et l'orange battant d'un
            // rat commun qu'un alpha vient d'entraîner — c'est-à-dire l'instant précis où la cave
            // cesse d'être une chasse et devient un combat.
            rat.AddComponent<EnemyTelegraph>();

            Donjon.Gameplay.Levels.Hunt.Rat component = rat.AddComponent<Donjon.Gameplay.Levels.Hunt.Rat>();
            EditorSerialization.SetEnum(component, "_breed", (int)Donjon.Gameplay.Levels.Hunt.RatBreed.Commun);
            EditorSerialization.SetFloat(component, "_fleeRadius", 7f);
            EditorSerialization.SetFloat(component, "_fleeSpeed", 6.5f);
            EditorSerialization.SetFloat(component, "_wanderSpeed", 1.8f);
            EditorSerialization.SetFloat(component, "_roamRadius", 12f);

            // Mené par un alpha, il mord. Faible et lent à mordre : c'est le nombre qui fait sa
            // menace, jamais la bête — quatre communs entraînés doivent inquiéter, un seul non.
            EditorSerialization.SetFloat(component, "_chaseSpeed", 5f);
            EditorSerialization.SetFloat(component, "_damagePerBite", 4f);
            EditorSerialization.SetFloat(component, "_secondsBetweenBites", 1.6f);
            EditorSerialization.SetFloat(component, "_biteRange", 1.6f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.35f);

            return rat;
        }

        /// <summary>
        /// Le rat enragé : il vient de lui-même, et rien ne le fait décrocher.
        ///
        /// Il est ce qui empêche de désamorcer la cave d'un seul coup. L'alpha abattu, tout ce qu'il
        /// menait redevient un fuyard ; s'il n'y avait que cela, une équipe qui trouve l'alpha en
        /// premier n'aurait plus rien à craindre du reste du niveau. L'enragé mord avant, pendant et
        /// après, et il oblige à regarder ce qu'on poursuit.
        ///
        /// Plus rapide qu'un commun mais moins qu'un fuyard : il rattrape un joueur qui recule, il
        /// ne rattrape pas un joueur qui court. C'est ce qui laisse le choix de le combattre.
        /// </summary>
        private static GameObject BuildRagingRat()
        {
            GameObject rat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rat.name = RagingRatName;
            rat.transform.localScale = new Vector3(0.55f, 0.4f, 0.55f);
            MaterialBuilder.Paint(rat, "RatEnrage", Palette.RatEnrage);

            // Deux fois la vie d'un commun : il vient à vous, donc il se frappe sans avoir à être
            // rattrapé, et un enragé qui tomberait aussi vite qu'un fuyard ne coûterait rien.
            EditorSerialization.SetFloat(rat.AddComponent<EnemyHealth>(), "_maxHealth", 16f);
            rat.AddComponent<EnemyTelegraph>();

            Donjon.Gameplay.Levels.Hunt.Rat component = rat.AddComponent<Donjon.Gameplay.Levels.Hunt.Rat>();
            EditorSerialization.SetEnum(component, "_breed", (int)Donjon.Gameplay.Levels.Hunt.RatBreed.Enrage);
            EditorSerialization.SetFloat(component, "_chaseSpeed", 5.8f);
            EditorSerialization.SetFloat(component, "_damagePerBite", 7f);
            EditorSerialization.SetFloat(component, "_secondsBetweenBites", 1.3f);
            EditorSerialization.SetFloat(component, "_biteRange", 1.7f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.35f);

            return rat;
        }

        /// <summary>
        /// Le rat toxique : il mord moins fort, mais ce qu'il laisse continue de descendre.
        ///
        /// C'est le seul mal de la cave qu'on ne règle pas en reculant. Tout le reste du jeu
        /// s'évite en n'étant plus là au moment du coup, et c'est la leçon que le télégraphe
        /// enseigne ; le venin dit l'inverse — le coup est passé, il est trop tard, et il reste à
        /// décider si l'on continue la chasse ou si l'on prend le temps de se retirer. Sans lui, ce
        /// rat ne serait qu'un enragé qui mord moins fort.
        ///
        /// Il est lent, et c'est ce qui rend le venin acceptable : on peut choisir de ne pas
        /// l'approcher. Un rat rapide qui empoisonne aurait été une taxe et non une décision.
        /// </summary>
        private static GameObject BuildToxicRat()
        {
            GameObject rat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rat.name = ToxicRatName;
            rat.transform.localScale = new Vector3(0.55f, 0.4f, 0.55f);
            MaterialBuilder.Paint(rat, "RatToxique", Palette.RatToxique);

            EditorSerialization.SetFloat(rat.AddComponent<EnemyHealth>(), "_maxHealth", 14f);
            rat.AddComponent<EnemyTelegraph>();

            Donjon.Gameplay.Levels.Hunt.Rat component = rat.AddComponent<Donjon.Gameplay.Levels.Hunt.Rat>();
            EditorSerialization.SetEnum(component, "_breed", (int)Donjon.Gameplay.Levels.Hunt.RatBreed.Toxique);
            EditorSerialization.SetFloat(component, "_chaseSpeed", 4.4f);
            EditorSerialization.SetFloat(component, "_damagePerBite", 4f);
            EditorSerialization.SetFloat(component, "_secondsBetweenBites", 1.8f);
            EditorSerialization.SetFloat(component, "_biteRange", 1.7f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            // Le venin retire plus que la morsure elle-même, et lentement : c'est lui qu'on doit
            // craindre, pas le coup de dent. Six secondes laissent le temps de choisir quoi faire —
            // une durée courte n'aurait été qu'un supplément de dégâts déguisé.
            EditorSerialization.SetFloat(component, "_poisonDamage", 12f);
            EditorSerialization.SetFloat(component, "_poisonSeconds", 6f);

            return rat;
        }

        /// <summary>
        /// L'alpha : rare, gros, solide, et il entraîne les rats communs qui l'entourent.
        ///
        /// C'est la seule bête du niveau qui change ce que font les autres, et donc la seule qui
        /// pose une question à l'équipe : le chercher d'abord dans une cave qui mord, ou vider la
        /// cave d'abord en se faisant mordre. Sa vie est celle d'un petit boss — l'abattre doit être
        /// un engagement, sans quoi la réponse serait toujours la même.
        ///
        /// Sa taille est ce qui le signale, avant sa couleur. Presque noir dans une cave éclairée à
        /// la torche, il se remarque par sa masse et non par sa teinte : c'est la lecture qu'on veut
        /// d'un chef de meute, et une couleur criarde n'en aurait fait qu'un enragé un peu plus gros.
        /// </summary>
        private static GameObject BuildAlphaRat()
        {
            GameObject rat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rat.name = AlphaRatName;
            rat.transform.localScale = new Vector3(1f, 0.7f, 1f);
            MaterialBuilder.Paint(rat, "RatAlpha", Palette.RatAlpha);

            EditorSerialization.SetFloat(rat.AddComponent<EnemyHealth>(), "_maxHealth", 55f);
            rat.AddComponent<EnemyTelegraph>();

            Donjon.Gameplay.Levels.Hunt.Rat component = rat.AddComponent<Donjon.Gameplay.Levels.Hunt.Rat>();
            EditorSerialization.SetEnum(component, "_breed", (int)Donjon.Gameplay.Levels.Hunt.RatBreed.Alpha);
            EditorSerialization.SetFloat(component, "_bodyRadius", 0.6f);
            EditorSerialization.SetFloat(component, "_chaseSpeed", 5.2f);
            EditorSerialization.SetFloat(component, "_damagePerBite", 9f);
            EditorSerialization.SetFloat(component, "_secondsBetweenBites", 1.5f);
            EditorSerialization.SetFloat(component, "_biteRange", 2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.5f);

            // Son ascendant porte à peu près sur la moitié d'une salle de cave, laquelle en fait
            // trente de côté. Assez pour que la salle où il se trouve soit hostile d'un bout à
            // l'autre, pas assez pour que la cave entière le soit — sans quoi il n'y aurait plus
            // aucun intérêt à savoir où il est.
            EditorSerialization.SetFloat(component, "_rallyRadius", 18f);

            return rat;
        }

        /// <summary>
        /// La tache du ménage. Elle ne riposte pas, mais elle passe par la même fabrique que les
        /// créatures, et pour la même raison : la faire naître de l'hôte évite d'inventer un second
        /// espace d'identifiants, cohabitant avec celui du simulateur, qu'il faudrait ensuite
        /// empêcher de se croiser. Le montage ne pose plus que des emplacements.
        /// </summary>
        private static GameObject BuildDustPile()
        {
            GameObject stain = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stain.name = DustPileName;
            stain.transform.localScale = new Vector3(2.6f, DustStainThickness, 2.6f);
            MaterialBuilder.Paint(stain, "DustPile", Palette.DustPile);

            // Le collisionneur de la primitive est une capsule, qui reste une demi-sphère une fois
            // la forme aplatie : elle poserait un dôme invisible au milieu de la salle. Une boîte
            // suit la tache, assez basse pour qu'on marche dessus sans la sentir.
            RemoveCollider(stain);
            stain.AddComponent<BoxCollider>();

            // Trois coups de balai, là où elle en demandait deux. Le ménage tient maintenant sur
            // plusieurs salles : une tache qu'on efface d'un revers ferait de la traversée le seul
            // contenu du niveau.
            EditorSerialization.SetFloat(stain.AddComponent<DustPile>(), "_resistance", 32f);
            return stain;
        }

        /// <summary>
        /// La toile d'araignée : la saleté du plafond.
        ///
        /// Sa raison d'être est qu'on ne la voit pas. Les taches sont au sol, c'est-à-dire dans
        /// l'axe où l'on regarde en marchant : les trouver n'a jamais rien demandé d'autre que de
        /// traverser la salle. Une toile oblige à lever les yeux, et c'est la seule chose qui rende
        /// une salle vide encore intéressante — on la croit finie, et il en reste deux au-dessus de
        /// soi.
        ///
        /// Sa hauteur est le seul chiffre délicat de ce prefab, et il est pris entre deux bornes
        /// étroites. Le bas de la toile doit rester au-dessus de la tête du joueur (deux unités,
        /// la capsule mesurant deux de haut) sans quoi il la traverserait en marchant ; et il doit
        /// rester à moins de la portée du balai depuis le point de frappe, lequel est à un peu plus
        /// d'une unité du sol — le coup part d'une sphère autour de ce point, pas d'une visée. La
        /// toile occupe donc la tranche du dessus, du plafond jusqu'à deux unités et huit dixièmes.
        ///
        /// Elle ne demande pas de viser en l'air : le coup est une sphère, il suffit de se tenir
        /// dessous. Ce qu'elle demande est de la voir, et c'est bien assez.
        /// </summary>
        private static GameObject BuildCobweb()
        {
            GameObject web = GameObject.CreatePrimitive(PrimitiveType.Cube);
            web.name = CobwebName;
            web.transform.localScale = new Vector3(2.8f, CobwebThickness, 2.8f);
            MaterialBuilder.Paint(web, "Cobweb", Palette.Cobweb);

            // Cinq coups de balai : une toile résiste plus qu'une tache, et c'est ce qui fait
            // qu'on ne la balaie pas d'un revers en passant dessous.
            DustPile grime = web.AddComponent<DustPile>();
            EditorSerialization.SetFloat(grime, "_resistance", 60f);

            // Elle se resserre vers son centre en restant collée au plafond : la tache ne réduit
            // que ses deux dimensions au sol, ce qui est exactement ce qu'il faut ici aussi.
            EditorSerialization.SetFloat(grime, "_minimumScale", 0.2f);

            return web;
        }

        /// <summary>La garde d'échecs de l'arène : elle charge, et rien d'autre.</summary>
        /// <summary>
        /// Sauve la garde de l'arène et lui donne son propre prefab pour modèle de dédoublement.
        ///
        /// Les pièces d'échecs le reçoivent depuis toujours ; celle de l'arène, non — elle était
        /// simplement sauvée, et son <c>_clonePrefab</c> restait vide. Une garde qui se dédouble
        /// sans modèle ne fait naître personne : le dédoublement, qui est tout ce que cette pièce
        /// apporte à l'arène, ne se produisait jamais.
        ///
        /// La référence est posée après la sauvegarde, et sur le prefab et non sur l'objet de
        /// scène : c'est l'asset qui doit se désigner lui-même, pour que la copie née en jeu sache
        /// à son tour se dédoubler.
        /// </summary>
        private static void SaveArenaPiece()
        {
            GameObject prefab = Save(ArenaPieceName, BuildArenaPiece());

            if (prefab == null)
            {
                return;
            }

            EditorSerialization.SetReference(prefab.GetComponent<ChessPiece>(), "_clonePrefab", prefab);
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildArenaPiece()
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            piece.name = ArenaPieceName;
            MaterialBuilder.Paint(piece, "ChessPiece3", Palette.ChessPieces[2]);
            piece.AddComponent<EnemyTelegraph>();

            ChessPiece component = piece.AddComponent<ChessPiece>();
            EditorSerialization.SetString(component, "_displayName", "Garde");
            EditorSerialization.SetFloat(component, "_maxHealth", 55f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 12f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 2f);
            EditorSerialization.SetFloat(component, "_range", 3f);
            EditorSerialization.SetFloat(component, "_moveSpeed", 3f);

            // Le secteur couvre l'arène entière : ailleurs il retient la pièce dans sa salle, ici
            // il n'y a qu'une salle et rien à retenir.
            EditorSerialization.SetFloat(component, "_roamRadius", ArenaHalfSize * 2f);
            EditorSerialization.SetEnumArray(component, "_abilities", (int)ChessAbility.Charge);
            EditorSerialization.SetFloat(component, "_abilityChance", 0.5f);
            EditorSerialization.SetFloat(component, "_secondsBetweenAbilities", 7f);
            EditorSerialization.SetInt(component, "_cloneBudget", 0);
            EditorSerialization.SetFloat(component, "_chargeRange", 16f);
            EditorSerialization.SetFloat(component, "_chargeSpeed", 20f);
            EditorSerialization.SetFloat(component, "_chargeSeconds", 0.8f);
            EditorSerialization.SetFloat(component, "_chargeDamage", 16f);
            EditorSerialization.SetFloat(component, "_chargeKnockback", 12f);

            return piece;
        }

        /// <summary>Le spadassin de l'arène : le pirate d'abordage, à pied et sans navire.</summary>
        private static GameObject BuildArenaBrawler()
        {
            GameObject brawler = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            brawler.name = ArenaBrawlerName;
            brawler.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(brawler, "Pirate", Palette.Pirate);

            brawler.AddComponent<EnemyTelegraph>();
            EditorSerialization.SetFloat(brawler.AddComponent<EnemyHealth>(), "_maxHealth", 30f);

            // Une arène est vaste et découverte : un spadassin entamé a de la place pour détaler,
            // et l'équipe a le choix de le poursuivre ou de le laisser à la vague suivante.
            SetMorale(brawler, true, 0.3f, 3.5f, 16f);

            PirateBoarder component = brawler.AddComponent<PirateBoarder>();
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.8f);

            // Une arène est vaste et découverte : il a de la place pour décrocher vraiment.
            EditorSerialization.SetFloat(component, "_fleeLeash", 15f);

            EditorSerialization.SetFloat(component, "_damagePerHit", 8f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.6f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            return brawler;
        }

        /// <summary>
        /// Le rat de l'arène. Il ne blesse personne et c'est tout son intérêt : au milieu d'une
        /// vague, il oblige à distinguer ce qui menace de ce qui court, et une équipe qui frappe
        /// tout ce qui bouge perdra son temps sur lui.
        /// </summary>
        private static GameObject BuildArenaRat()
        {
            GameObject rat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rat.name = ArenaRatName;
            rat.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
            MaterialBuilder.Paint(rat, "Rat", Palette.Rat);

            EditorSerialization.SetFloat(rat.AddComponent<EnemyHealth>(), "_maxHealth", 8f);

            Donjon.Gameplay.Levels.Hunt.Rat component = rat.AddComponent<Donjon.Gameplay.Levels.Hunt.Rat>();

            // Commun, et il le reste : un rat commun ne mord que mené par un alpha, et il n'y a pas
            // d'alpha dans une arène. C'est ce qui garde à cette bête son rôle — celui de ce qui
            // court sans menacer, au milieu de ce qui menace.
            EditorSerialization.SetEnum(component, "_breed", (int)Donjon.Gameplay.Levels.Hunt.RatBreed.Commun);
            EditorSerialization.SetFloat(component, "_fleeRadius", 6f);
            EditorSerialization.SetFloat(component, "_fleeSpeed", 6f);
            EditorSerialization.SetFloat(component, "_roamRadius", ArenaHalfSize);

            return rat;
        }

        /// <summary>
        /// Le brigand du convoi : le pirate d'abordage, sous un autre nom. Il fait déjà exactement
        /// ce qu'on attend ici — marcher vers l'équipe sur un plateau qui bouge, annoncer son coup,
        /// frapper — et lui écrire un jumeau n'aurait produit qu'un second fichier à corriger deux
        /// fois.
        ///
        /// Ni charrette ni objectif ne sont posés ici, et ils ne peuvent pas l'être : un prefab ne
        /// porte aucune référence à un objet de scène. C'est le contrôleur du convoi qui les lui
        /// donne au moment où il paraît — chez l'hôte comme chez ceux qui le reçoivent.
        /// </summary>
        private static GameObject BuildBrigand()
        {
            GameObject brigand = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            brigand.name = BrigandName;
            brigand.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(brigand, "Brigand", Palette.Brigand);

            brigand.AddComponent<EnemyTelegraph>();
            EditorSerialization.SetFloat(brigand.AddComponent<EnemyHealth>(), "_maxHealth", 34f);

            // Un brigand entamé lâche la charrette et décroche. C'est le seul ennemi du jeu dont la
            // fuite soulage vraiment l'équipe : tant qu'il court, il ne frappe plus ce qu'on escorte.
            SetMorale(brigand, true, 0.3f, 3f, 15f);

            PirateBoarder component = brigand.AddComponent<PirateBoarder>();
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.6f);

            // Une route de convoi est longue mais étroite : il décroche vers l'arrière, pas au large.
            EditorSerialization.SetFloat(component, "_fleeLeash", 12f);

            EditorSerialization.SetFloat(component, "_damagePerHit", 9f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.8f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            return brigand;
        }

        /// <summary>
        /// Le géant du dédale aux coffres : une masse qui arpente les couloirs.
        ///
        /// Il passe par la fabrique parce que c'est la seule façon qu'il soit au même endroit chez
        /// les deux équipiers. Sa ronde se décide au tirage, couloir après couloir : deux machines
        /// qui la joueraient chacune l'enverraient à gauche chez l'une et à droite chez l'autre dès
        /// le premier carrefour, et un dédale n'offre aucun moyen de rattraper cet écart.
        ///
        /// Lent, il ne rattrape pas qui l'a vu venir ; large, il ne se contourne pas dans un
        /// couloir de cinq unités ; solide, il ne s'abat pas en passant. Les trois ensemble font de
        /// lui un mur qui avance, et un dédale a déjà assez de murs pour qu'on sache ce que cela
        /// coûte. Il ne monte la garde sur rien : un géant posté devant le trésor n'aurait rien
        /// ajouté au plan, seulement un combat à la fin.
        /// </summary>
        private static GameObject BuildVaultBeast()
        {
            GameObject beast = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            beast.name = VaultBeastName;
            beast.transform.localScale = new Vector3(2.4f, 2.4f, 2.4f);
            MaterialBuilder.Paint(beast, "VaultBeast", Palette.VaultBeast);

            beast.AddComponent<EnemyTelegraph>();
            EditorSerialization.SetFloat(beast.AddComponent<EnemyHealth>(), "_maxHealth", 150f);

            MazeStalker component = beast.AddComponent<MazeStalker>();
            EditorSerialization.SetFloat(component, "_cellSize", MazeCellSize);
            EditorSerialization.SetFloat(component, "_patrolSpeed", 2.2f);
            EditorSerialization.SetFloat(component, "_chaseSpeed", 3.4f);
            EditorSerialization.SetFloat(component, "_bodyRadius", 1.4f);

            // Il voit loin, mais seulement en ligne droite : dans un dédale, cela revient à voir
            // jusqu'au bout de son couloir et pas un pas au-delà.
            EditorSerialization.SetFloat(component, "_sightRange", 22f);
            EditorSerialization.SetFloat(component, "_memorySeconds", 3f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 22f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 2.2f);

            // Sa portée tient compte de sa taille : mesurée entre les centres, celle d'un homme le
            // laisserait frapper depuis l'intérieur de sa propre carcasse.
            EditorSerialization.SetFloat(component, "_range", 3.6f);

            // Son coup s'annonce longtemps : c'est ce qui laisse le temps de reculer d'un couloir,
            // et donc ce qui fait de lui un obstacle plutôt qu'une sanction.
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.8f);

            return beast;
        }

        /// <summary>
        /// Le pirate d'abordage : ce qu'une chaloupe dépose sur le pont du navire.
        ///
        /// C'est le même homme que le spadassin de l'arène et que le brigand du convoi, à ses
        /// chiffres près — un seul comportement pour les trois, et trois profils plutôt que trois
        /// fichiers. Il ne porte ici ni navire ni objectif, et il ne le peut pas : un prefab ne
        /// tient aucune référence à un objet de scène. C'est le contrôleur du niveau pirate qui lui
        /// donne le pont sur lequel il vient de sauter, chez l'hôte comme chez ceux qui le voient
        /// paraître.
        /// </summary>
        private static GameObject BuildPirateBoarder()
        {
            GameObject boarder = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            boarder.name = PirateBoarderName;
            boarder.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(boarder, "Pirate", Palette.Pirate);

            boarder.AddComponent<EnemyTelegraph>();
            EditorSerialization.SetFloat(boarder.AddComponent<EnemyHealth>(), "_maxHealth", 30f);

            // Un pont de navire est étroit : il rompt comme les autres, mais il n'a que quelques pas
            // derrière lui et se retrouve vite acculé au bastingage, où il fait de nouveau face.
            // C'est voulu — la fuite doit coûter quelque chose à celui qui fuit, aussi.
            SetMorale(boarder, true, 0.3f, 2.5f, 10f);

            PirateBoarder component = boarder.AddComponent<PirateBoarder>();
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.4f);

            // Un pont ne fait que quelques pas de large, et rien n'en garde le bord : la coque
            // porte des points de vie, et la sonde de contournement ignore par principe ce qui en
            // porte. C'est cette longe, et elle seule, qui empêche un pirate effrayé de finir
            // au-dessus de la mer, où sa marche — qui n'a pas de pesanteur et garde son altitude —
            // l'emporterait tout droit.
            EditorSerialization.SetFloat(component, "_fleeLeash", 5f);

            EditorSerialization.SetFloat(component, "_damagePerHit", 9f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.8f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            return boarder;
        }

        /// <summary>
        /// Le spectre du vaisseau fantôme : le même pirate, avec un point de vie.
        ///
        /// Ce point de vie est écrit ici et non posé au moment où il paraît. Imposé après coup par
        /// le vaisseau, il n'aurait été vrai que chez celui qui le pose : ailleurs, le spectre
        /// aurait gardé les trente points du pirate ordinaire jusqu'au premier coup encaissé, et
        /// n'aurait pas tombé du même nombre de coups sur les deux écrans.
        /// </summary>
        private static GameObject BuildGhostSpectre()
        {
            GameObject spectre = BuildPirateBoarder();
            spectre.name = GhostSpectreName;
            MaterialBuilder.Paint(spectre, "GhostShip", Palette.GhostShip);

            EditorSerialization.SetFloat(spectre.GetComponent<EnemyHealth>(), "_maxHealth", 1f);

            // Il hérite du pirate, moral compris, et on le lui retire : un spectre qui tombe au
            // premier coup n'a pas le temps d'avoir peur, et un seuil de rupture à trente pour cent
            // d'un unique point de vie ne se franchit jamais qu'en mourant. Le composant n'aurait
            // rien fait, sinon donner à lire une intention qui n'existe pas.
            SetMorale(spectre, false);
            return spectre;
        }

        /// <summary>
        /// Le boulet de canon : une bille qui file droit. Sans collisionneur — il cherche lui-même
        /// ce qu'il croise, un déclencheur physique le laissant passer au travers d'une chaloupe
        /// entre deux pas de simulation.
        /// </summary>
        private static GameObject BuildCannonBall()
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = CannonBallName;
            ball.transform.localScale = Vector3.one * 0.5f;
            RemoveCollider(ball);
            MaterialBuilder.Paint(ball, "Cannon", Palette.Cannon);

            ball.AddComponent<CannonBall>();
            return ball;
        }

        /// <summary>
        /// Le coffre du dédale : une caisse qu'on ouvre, et l'invite qui va avec.
        ///
        /// Le coffre lui-même n'est plus qu'un point sans forme ni échelle — c'est ce qui permet à
        /// la trouvaille de faire face à la caméra au-dessus du couvercle, un panneau qui tourne
        /// sous un parent étiré se déformant à chaque pas qu'on fait autour de lui. La caisse qu'on
        /// voit est un enfant, réglé une fois pour toutes.
        /// </summary>
        private static GameObject BuildChest()
        {
            GameObject chest = new GameObject(ChestName);

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Box";
            box.transform.SetParent(chest.transform, false);
            box.transform.localPosition = Vector3.zero;
            box.transform.localScale = new Vector3(1.1f, 0.8f, 0.8f);
            RemoveCollider(box);
            MaterialBuilder.Paint(box, "Chest", Palette.Chest);

            // Le volume d'approche est bien plus large que la caisse elle-même, sans quoi il
            // faudrait se coller au bois pour que l'invite apparaisse.
            SphereCollider reach = chest.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.radius = 2.2f;

            Chest component = chest.AddComponent<Chest>();
            EditorSerialization.SetReference(component, "_interactAction", PrefabBuilder.FindPlayerAction("Interact"));
            EditorSerialization.SetReference(component, "_lid", box.GetComponent<Renderer>());
            EditorSerialization.SetReference(component, "_popup", UiBuilder.BuildLootPopup(chest.transform));

            // Deux invites, parce qu'il y a deux gestes : lever le couvercle, puis prendre. La
            // seconde est ce qui apprend au joueur que le premier appui ne lui a rien donné — sans
            // elle, un coffre ouvert dont on n'a rien reçu se lirait comme un coffre vide.
            EditorSerialization.SetReference(
                component,
                "_promptUI",
                UiBuilder.BuildStationPrompt("ChestPrompt", "E — Ouvrir le coffre", 120f));

            EditorSerialization.SetReference(
                component,
                "_takePromptUI",
                UiBuilder.BuildStationPrompt("ChestTakePrompt", "E — Prendre la trouvaille", 160f));
            EditorSerialization.SetArray(component, "_lootIcons", PowerUpIconBuilder.BuildAll());

            return chest;
        }

        /// <summary>
        /// Le trésor du fond du dédale, et sa lueur. Le dédale est une grille de couloirs
        /// identiques où toutes les directions se valent ; une lueur dorée au bout de l'un d'eux est
        /// la seule chose qui puisse distinguer la bonne, et elle le fait sans rien dire ni afficher.
        /// </summary>
        private static GameObject BuildTreasure()
        {
            GameObject treasure = GameObject.CreatePrimitive(PrimitiveType.Cube);
            treasure.name = TreasureName;
            treasure.transform.localScale = new Vector3(3.2f, 2.2f, 2.4f);
            MaterialBuilder.Paint(treasure, "Chest", Palette.Chest);

            // Le couvercle est décrit dans le repère du coffre, qui est étiré : ses proportions y
            // sont celles d'un cube, et c'est l'étirement de la caisse qui les rend justes.
            GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lid.name = "Lid";
            lid.transform.SetParent(treasure.transform, false);
            lid.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            lid.transform.localScale = new Vector3(1.06f, 0.3f, 1.06f);
            RemoveCollider(lid);
            MaterialBuilder.Paint(lid, "TreasureLid", Palette.TreasureLid);

            GameObject glow = new GameObject("Glow");
            glow.transform.SetParent(treasure.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.4f, 0f);

            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Palette.Torch;
            light.range = 22f;
            light.intensity = 3.2f;
            light.shadows = LightShadows.None;

            return treasure;
        }

        /// <summary>
        /// Écrit le prefab d'une garde d'échecs, puis lui donne son propre prefab comme modèle de
        /// dédoublement.
        ///
        /// Ce renvoi à soi-même est ce qui règle le dédoublement à plusieurs. Le simulateur ne sait
        /// recopier que ce qu'on lui a déclaré, jamais un objet posé dans une scène : un pion qui
        /// se recopiait lui-même faisait naître son double sur chaque machine, à deux endroits que
        /// deux tirages avaient choisis. En naissant de son prefab, le double naît une fois, chez
        /// l'hôte, et paraît chez tout le monde au même pas.
        ///
        /// Le renvoi ne peut s'écrire qu'après coup : tant que le prefab n'est pas sur le disque,
        /// il n'y a rien à désigner.
        /// </summary>
        private static void BuildChessPiecePrefab(int index)
        {
            ChessProfile profile = ChessProfiles[index];

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = ChessPieceName(index);
            MaterialBuilder.Paint(go, $"ChessPiece{index + 1}", Palette.ChessPieces[index % Palette.ChessPieces.Length]);
            go.AddComponent<EnemyTelegraph>();

            ChessPiece piece = go.AddComponent<ChessPiece>();
            ConfigurePiece(piece, profile);

            // La barre suspendue est montée ici plutôt que par le montage de la scène : un double
            // né en jeu n'a personne pour lui en accrocher une, et sans elle il serait la seule
            // pièce de la salle dont on ne verrait pas la vie descendre.
            UiBuilder.BuildPieceHealthBar(piece);

            GameObject prefab = Save(ChessPieceName(index), go);

            if (prefab == null)
            {
                return;
            }

            EditorSerialization.SetReference(prefab.GetComponent<ChessPiece>(), "_clonePrefab", prefab);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Règle une pièce d'échecs sur son profil. Partagée par la fabrique de prefabs et par le
        /// montage des salles : la garde posée dans sa salle et le prefab dont naît son double
        /// doivent porter les mêmes chiffres, sans quoi se dédoubler serait devenir autre chose.
        /// </summary>
        public static void ConfigurePiece(ChessPiece piece, ChessProfile profile)
        {
            EditorSerialization.SetString(piece, "_displayName", profile.Name);
            EditorSerialization.SetFloat(piece, "_maxHealth", profile.Health);
            EditorSerialization.SetFloat(piece, "_damagePerHit", profile.Damage);
            EditorSerialization.SetFloat(piece, "_secondsBetweenHits", profile.Delay);
            EditorSerialization.SetFloat(piece, "_range", profile.Range);
            EditorSerialization.SetEnumArray(piece, "_abilities", ToInts(profile.Abilities));

            // La vitesse distingue les pièces autant que leurs chiffres : le cavalier fond sur
            // l'équipe quand la tour se contente d'arriver.
            EditorSerialization.SetFloat(piece, "_moveSpeed", profile.Speed);

            // Le secteur tient dans la salle : le déplacement se fait au transform, qui ne teste
            // aucune collision, et c'est l'ancrage qui retient la pièce chez elle.
            EditorSerialization.SetFloat(piece, "_roamRadius", 6f);

            // Une chance sur deux d'employer son tour plutôt que de frapper : c'est ce qui rend le
            // pion imprévisible, et c'est exactement le chiffre qui définit son dédoublement.
            EditorSerialization.SetFloat(piece, "_abilityChance", 0.5f);
            EditorSerialization.SetFloat(piece, "_secondsBetweenAbilities", 6f);

            // Deux dédoublements, transmis en décroissant : un pion en fait deux, qui en font
            // chacun un. Au-delà, la première salle deviendrait la plus dure du niveau.
            EditorSerialization.SetInt(piece, "_cloneBudget", 2);

            // Chaque coup s'annonce avant de partir : ces deux délais sont ce qui rend une salle
            // jouable autrement qu'en reculant. Les raccourcir ne rend pas les pièces plus dures,
            // seulement plus injustes.
            EditorSerialization.SetFloat(piece, "_telegraphSeconds", 0.5f);
            EditorSerialization.SetFloat(piece, "_abilityTelegraphSeconds", 0.7f);

            // Le droit de rompre, ou son absence : c'est le profil qui le porte, et lui seul.
            // Le pion cède tôt et ne va pas loin — sa salle est petite, et il n'a nulle part où
            // aller qu'à l'autre bout de son secteur.
            SetMorale(piece.gameObject, profile.Breaks, 0.35f, 2.5f, 9f);

            EditorSerialization.SetFloat(piece, "_teleportDistance", 2.5f);
            EditorSerialization.SetFloat(piece, "_chargeRange", 14f);
            EditorSerialization.SetFloat(piece, "_chargeSpeed", 20f);
            EditorSerialization.SetFloat(piece, "_chargeSeconds", 0.8f);
            EditorSerialization.SetFloat(piece, "_chargeDamage", 16f);
            EditorSerialization.SetFloat(piece, "_chargeKnockback", 12f);
        }

        /// <summary>
        /// Pose ou retire le moral d'une créature — le composant par lequel elle rompt le combat
        /// quand elle est à bout, et revient ensuite.
        ///
        /// Partagée par la fabrique de prefabs et par le montage des scènes, comme le reste des
        /// réglages de créature : la garde posée dans sa salle et le prefab dont naît son double
        /// doivent rompre au même seuil, sans quoi se dédoubler serait devenir plus courageux.
        ///
        /// Elle sait aussi retirer. Le montage se repasse sur un dépôt où les créatures existent
        /// déjà, et une pièce à qui l'on retire le droit de rompre garderait sinon son moral d'un
        /// passage à l'autre — le montage cesserait alors de dire ce que le jeu fait, ce qui est
        /// exactement ce que ce dépôt refuse.
        /// </summary>
        /// <param name="breakBelow">Part de points de vie restants sous laquelle elle rompt.</param>
        /// <param name="fleeSeconds">Durée d'une fuite.</param>
        /// <param name="safeDistance">Distance à laquelle elle se juge tirée d'affaire.</param>
        public static void SetMorale(
            GameObject creature,
            bool breaks,
            float breakBelow = 0.3f,
            float fleeSeconds = 3.5f,
            float safeDistance = 14f)
        {
            EnemyMorale morale = creature.GetComponent<EnemyMorale>();

            if (!breaks)
            {
                if (morale != null)
                {
                    Object.DestroyImmediate(morale, true);
                }

                return;
            }

            if (morale == null)
            {
                morale = creature.AddComponent<EnemyMorale>();
            }

            EditorSerialization.SetFloat(morale, "_breakBelow", breakBelow);
            EditorSerialization.SetFloat(morale, "_fleeSeconds", fleeSeconds);
            EditorSerialization.SetFloat(morale, "_safeDistance", safeDistance);

            // Elle doit tenir plus longtemps qu'elle n'a fui avant de pouvoir repartir : sans cet
            // écart, une créature restée sous le seuil — et rien ne la soigne — repartirait à la
            // seconde où elle revient, et passerait le combat à faire l'aller-retour.
            EditorSerialization.SetFloat(morale, "_regroupSeconds", fleeSeconds * 1.8f);

            // Deux ruptures, pas davantage. La troisième fois, elle reste et se bat : un combat qui
            // se gagnerait en attendant que l'adversaire s'épuise à courir n'est plus un combat.
            EditorSerialization.SetInt(morale, "_breakLimit", 2);

            EditorSerialization.SetFloat(morale, "_fleeSpeedFactor", 1.4f);
        }

        /// <summary>Convertit des capacités en index, seule forme qu'un champ sérialisé accepte.</summary>
        private static int[] ToInts(ChessAbility[] abilities)
        {
            int[] values = new int[abilities.Length];

            for (int i = 0; i < abilities.Length; i++)
            {
                values[i] = (int)abilities[i];
            }

            return values;
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();

            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        /// <summary>Ce qui fait une garde d'échecs : ses chiffres et le tour qu'elle sait jouer.</summary>
        public readonly struct ChessProfile
        {
            public ChessProfile(
                string name,
                float health,
                float damage,
                float delay,
                float range,
                float speed,
                ChessAbility[] abilities,
                bool breaks = false)
            {
                Name = name;
                Health = health;
                Damage = damage;
                Delay = delay;
                Range = range;
                Speed = speed;
                Abilities = abilities;
                Breaks = breaks;
            }

            public string Name { get; }

            public float Health { get; }

            public float Damage { get; }

            /// <summary>Temps entre deux coups.</summary>
            public float Delay { get; }

            public float Range { get; }

            public float Speed { get; }

            public ChessAbility[] Abilities { get; }

            /// <summary>Vrai si la pièce a le droit de rompre le combat quand elle est à bout.</summary>
            public bool Breaks { get; }
        }

        /// <summary>
        /// Pose l'identité réseau sur la créature et l'écrit sur le disque.
        ///
        /// Le prefab est laissé allumé, contrairement aux modèles de scène qu'il remplace : ceux-ci
        /// étaient éteints pour ne pas jouer sous le sol, alors qu'un prefab ne joue nulle part tant
        /// qu'on ne l'instancie pas. Un prefab éteint donnerait des créatures nées immobiles, que
        /// rien ne rallumerait chez ceux qui les reçoivent.
        /// </summary>
        private static GameObject Save(string name, GameObject root)
        {
            if (root == null)
            {
                return null;
            }

            root.SetActive(true);

            // NetworkedEnemy avant l'objet réseau : c'est lui que toutes les conduites interrogent,
            // et il doit être là dès la première image de la créature.
            root.AddComponent<NetworkedEnemy>();
            return SaveProp(name, root);
        }

        /// <summary>
        /// La même chose pour ce qui naît de l'hôte sans être une créature : un boulet de canon.
        ///
        /// Il lui faut une identité et une pose répliquée comme aux autres, mais pas le composant
        /// des créatures — celui-ci tient le recensement de ce qui est en jeu, et un niveau qui
        /// compterait les boulets en vol parmi ce qu'il lui reste à abattre ne se terminerait plus.
        /// </summary>
        private static GameObject SaveProp(string name, GameObject root)
        {
            if (root == null)
            {
                return null;
            }

            root.SetActive(true);
            root.AddComponent<Fusion.NetworkObject>();
            root.AddComponent<Fusion.NetworkTransform>();

            // La pompe accompagne toujours ces deux-là, et pour la même raison qu'eux : c'est elle
            // qui joue au pas de simulation ce qu'une conduite écrivait jusqu'ici dans Update, où le
            // NetworkTransform l'aurait effacé avant qu'on le voie. Elle ne coûte rien à un objet qui
            // n'a aucune conduite — son tableau de conduites est alors vide, et son pas ne fait rien.
            root.AddComponent<SimulationPump>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{EnemiesFolder}/{name}.prefab");
            Object.DestroyImmediate(root);

            if (prefab == null)
            {
                Debug.LogError($"{nameof(EnemyPrefabBuilder)} : échec de l'écriture du prefab {name}.");
            }

            return prefab;
        }
    }
}
