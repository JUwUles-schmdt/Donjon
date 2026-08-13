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
        /// La matière d'un rôle et l'échelle de son plaquage, ou rien quand le rôle reste en aplat —
        /// ce qui est le cas de la moitié d'entre eux, et sans que ce soit un manque.
        /// </summary>
        public static bool TryGet(string role, out string family, out float metresParMotif)
        {
            family = null;
            metresParMotif = 1f;

            if (string.IsNullOrEmpty(role) || !s_familles.TryGetValue(role, out family))
            {
                return false;
            }

            metresParMotif = s_metresParMotif.TryGetValue(family, out float metres) ? metres : 2f;
            return true;
        }
    }
}
