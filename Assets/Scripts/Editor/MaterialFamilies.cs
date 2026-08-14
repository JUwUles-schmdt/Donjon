using System.Collections.Generic;

namespace Donjon.Editor
{
    /// <summary>
    /// De quelle matière est fait chaque rôle.
    ///
    /// <b>Une texture par matière et non par rôle</b> : soixante-douze rôles pour sept matières.
    /// Le bastingage, le coffre, la charrette et le manche du balai sont tous en bois, et rien ne
    /// gagnerait à ce qu'ils portent quatre fichiers différents — ce qui les distingue est déjà leur
    /// teinte, que la palette donne. Même découpage grossier que
    /// <see cref="Donjon.Core.Audio.SoundFamily"/>, et pour la même raison : un vocabulaire qu'on
    /// tient de tête.
    ///
    /// <b>Ce qui n'a pas de famille reste en aplat</b>, et c'est voulu pour trois sortes de rôles.
    /// Les effets et les repères — l'onde de choc, la zone d'arrivée, la limite du terrain, la
    /// boussole — doivent se lire d'un coup et non paraître matériels. Les créatures portent déjà un
    /// modèle avec sa propre texture, et leur primitive est éteinte dessous. Et l'avatar garde sa
    /// couleur franche : c'est à elle qu'on reconnaît son coéquipier d'un bout du couloir à l'autre.
    /// </summary>
    public static class MaterialFamilies
    {
        /// <summary>Où vivent les cartes de couleur, une par matière.</summary>
        public const string TexturesFolder = "Assets/Art/Textures";

        // Les familles. Le nom est celui du fichier attendu sous TexturesFolder, sans extension —
        // c'est aussi ce que tools/fetch-assets.ps1 relit ici avant de copier quoi que ce soit.
        public const string Pierre = "Pierre";
        public const string Maconnerie = "Maconnerie";
        public const string Bois = "Bois";
        public const string Metal = "Metal";
        public const string Sable = "Sable";
        public const string Terre = "Terre";
        public const string Tissu = "Tissu";

        /// <summary>
        /// Combien de mètres du monde couvre un motif. C'est le seul réglage qui demande du goût :
        /// trop petit, la pierre devient du gravier et scintille de loin ; trop grand, le motif se
        /// répète si lentement qu'on ne voit plus qu'une tache. Les valeurs vont de un mètre pour
        /// une tôle, dont les rivets doivent se compter, à quatre pour un sol, dont la répétition
        /// serait le premier défaut qu'on remarquerait.
        /// </summary>
        private static readonly Dictionary<string, float> s_metresParMotif = new Dictionary<string, float>
        {
            { Pierre, 2.5f },
            { Maconnerie, 2f },
            { Bois, 2f },
            { Metal, 1f },
            { Sable, 3f },
            { Terre, 4f },
            { Tissu, 1.5f },
        };

        /// <summary>
        /// Ce que porte quelque chose qui se déplace, et dont la matière doit donc voyager avec lui.
        ///
        /// Le plaquage se fait en espace monde, ce qui suppose que l'objet n'en bouge pas. Un mur
        /// n'en bouge pas ; une arme tenue en main, un navire qui fait route, une charrette qu'on
        /// pousse, si — et le motif leur glisse dessus, accroché au décor pendant qu'ils le
        /// traversent. Sur une lame qui suit chaque pas, c'est ce qui se voit en premier.
        ///
        /// Ces rôles-là se plaquent depuis l'objet, à la même taille en mètres qu'ailleurs. Rien ne
        /// change quand ils sont à l'arrêt ; ce qui change est qu'ils cessent de baver en marchant.
        /// </summary>
        private static readonly HashSet<string> s_ancresSurObjet = new HashSet<string>
        {
            // Ce qu'on tient à la main, et qui bouge donc en permanence.
            "WeaponSteel", "WeaponGuard", "WeaponGrip", "MaceHead", "BroomHandle", "BroomBristles",

            // Ce qui fait route, et ce qu'on pousse.
            "ShipHull", "ShipMast", "ShipRail", "ShipHelm", "ShipSail",
            "GhostShip", "GhostMast", "GhostSail",
            "Skiff", "BoardingSkiff", "PirateSail", "CageBar", "Cannon",
            "Cart",
        };

        /// <summary>
        /// Les rôles dont l'objet est trop petit pour l'échelle de sa famille.
        ///
        /// Une lame fait deux centimètres d'épaisseur et soixante de long. À un mètre par motif —
        /// l'échelle du métal, réglée pour une cloison de vaisseau dont on doit compter les rivets —
        /// elle n'en montre qu'un cinquantième dans sa largeur : une teinte unie, et rien qui
        /// ressemble à du métal. Les armes étaient donc bien texturées depuis le début, à une
        /// échelle qui rendait la texture invisible.
        ///
        /// Ces valeurs se lisent comme les autres : combien de mètres du monde couvre un motif. À
        /// dix centimètres, une lame en montre six sur sa longueur, ce qui donne un grain et non un
        /// damier.
        /// </summary>
        private static readonly Dictionary<string, float> s_metresParMotifParRole = new Dictionary<string, float>
        {
            { "WeaponSteel", 0.1f },
            { "WeaponGuard", 0.1f },
            { "WeaponGrip", 0.08f },
            { "MaceHead", 0.12f },
            { "BroomHandle", 0.1f },
            { "BroomBristles", 0.06f },
        };

        /// <summary>
        /// Le rôle et sa matière. Écrit à la main, et c'est le bon endroit pour l'être : rien dans
        /// le nom d'un rôle ne dit de quoi il est fait, et le deviner par mot-clé donnerait un
        /// <c>ShipSail</c> en bois parce qu'il commence comme <c>ShipHull</c>.
        /// </summary>
        private static readonly Dictionary<string, string> s_familles = new Dictionary<string, string>
        {
            // La cave est creusée dans la roche ; l'arène et le damier sont bâtis de main d'homme.
            { "CaveWall", Pierre },
            { "CaveFloor", Pierre },
            { "CaveCistern", Pierre },
            { "ArenaWall", Maconnerie },
            { "ArenaGate", Maconnerie },
            { "ArenaStands", Maconnerie },
            { "ChessWall", Maconnerie },
            { "ChessDoor", Maconnerie },
            { "ChessPiece1", Maconnerie },
            { "ChessPiece2", Maconnerie },
            { "ChessPiece3", Maconnerie },
            { "ChessPiece4", Maconnerie },
            { "ChessPiece5", Maconnerie },
            { "ChessPiece6", Maconnerie },

            // Tout ce qui est charpenté : les deux navires, ce qu'on ouvre, ce qu'on pousse, et les
            // manches qu'on tient.
            { "ShipHull", Bois },
            { "ShipMast", Bois },
            { "ShipRail", Bois },
            { "ShipHelm", Bois },
            { "GhostShip", Bois },
            { "GhostMast", Bois },
            { "Skiff", Bois },
            { "BoardingSkiff", Bois },
            { "Cart", Bois },
            { "CaveCrate", Bois },
            { "Chest", Bois },
            { "TreasureLid", Bois },
            { "QuestBoard", Bois },
            { "ShopCounter", Bois },
            { "ArmoryRack", Bois },
            { "BroomHandle", Bois },
            { "WeaponGrip", Bois },

            // Ce qui est forgé, et les cloisons du vaisseau, qui sont de la tôle avant d'être un mur.
            { "WeaponSteel", Metal },
            { "WeaponGuard", Metal },
            { "MaceHead", Metal },
            { "CageBar", Metal },
            { "Cannon", Metal },
            { "AlienWall", Metal },
            { "AlienDoor", Metal },
            { "AlienArmoryRack", Metal },

            // Les sols.
            { "ArenaSand", Sable },
            { "Ground", Terre },

            // Ce qui est tissé ou filé.
            { "ShipSail", Tissu },
            { "GhostSail", Tissu },
            { "PirateSail", Tissu },
            { "BroomBristles", Tissu },
            { "Cobweb", Tissu },
        };

        /// <summary>
        /// La matière d'un rôle, l'échelle de son plaquage et l'endroit d'où celui-ci se prend, ou
        /// rien quand le rôle reste en aplat — ce qui est le cas de la moitié d'entre eux, et sans
        /// que ce soit un manque.
        ///
        /// L'échelle vient de la famille, sauf pour les rôles qui en réclament une à eux : un même
        /// métal habille une cloison de vaisseau et le fil d'une rapière, et une seule valeur ne
        /// peut pas convenir aux deux.
        /// </summary>
        public static bool TryGet(string role, out string family, out float metresParMotif, out bool ancreSurObjet)
        {
            family = null;
            metresParMotif = 1f;
            ancreSurObjet = false;

            if (string.IsNullOrEmpty(role) || !s_familles.TryGetValue(role, out family))
            {
                return false;
            }

            if (!s_metresParMotifParRole.TryGetValue(role, out metresParMotif))
            {
                metresParMotif = s_metresParMotif.TryGetValue(family, out float metres) ? metres : 2f;
            }

            ancreSurObjet = s_ancresSurObjet.Contains(role);
            return true;
        }
    }
}
