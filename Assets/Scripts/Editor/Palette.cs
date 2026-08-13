using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Les couleurs du jeu, rassemblées.
    ///
    /// Réunies ici plutôt qu'écrites au fil des constructeurs, parce qu'une couleur ne se juge
    /// jamais seule : c'est côte à côte qu'on voit si la porte se détache du mur et si l'ennemi
    /// se détache du sol. Le montage n'étant fait que de primitives, la couleur est pour l'instant
    /// le seul moyen de distinguer un cube d'un autre.
    /// </summary>
    public static class Palette
    {
        // --- Décor commun ---
        public static readonly Color Ground = new Color(0.28f, 0.32f, 0.26f);

        /// <summary>
        /// L'enceinte qui ferme chaque carte. Sombre et sans caractère à dessein : elle marque le
        /// bout du monde, et rien de ce qui s'y joue ne s'y passe.
        /// </summary>
        public static readonly Color Boundary = new Color(0.16f, 0.16f, 0.18f);
        public static readonly Color Player = new Color(0.95f, 0.82f, 0.35f);

        // --- Armes : trois matières, partagées par les trois armes ---

        /// <summary>L'acier des lames, assez clair pour se détacher de tous les décors du jeu.</summary>
        public static readonly Color WeaponSteel = new Color(0.76f, 0.79f, 0.84f);

        public static readonly Color WeaponGrip = new Color(0.33f, 0.21f, 0.13f);

        /// <summary>Le laiton des gardes et des pommeaux, qui sépare la lame de la main.</summary>
        public static readonly Color WeaponGuard = new Color(0.72f, 0.58f, 0.24f);

        /// <summary>La tête de la massue, plus sombre que l'acier : c'est une masse, pas un fil.</summary>
        public static readonly Color MaceHead = new Color(0.4f, 0.4f, 0.45f);

        public static readonly Color BroomHandle = new Color(0.55f, 0.4f, 0.22f);

        /// <summary>La paille du balai : terne à dessein, c'est un outil et non une arme.</summary>
        public static readonly Color BroomBristles = new Color(0.72f, 0.62f, 0.34f);

        // --- Hub : un point d'intérêt, une couleur, pour les reconnaître de loin ---
        public static readonly Color ShopCounter = new Color(0.85f, 0.65f, 0.2f);
        public static readonly Color ArmoryRack = new Color(0.6f, 0.16f, 0.18f);
        public static readonly Color QuestBoard = new Color(0.35f, 0.5f, 0.75f);

        // --- Ménage, dans une cave ---
        public static readonly Color DustPile = new Color(0.62f, 0.55f, 0.42f);

        /// <summary>La pierre des murs, assez sombre pour que la poussière s'y détache.</summary>
        public static readonly Color CaveWall = new Color(0.24f, 0.23f, 0.25f);

        public static readonly Color CaveFloor = new Color(0.31f, 0.29f, 0.28f);

        /// <summary>
        /// Les toiles du plafond. Presque blanches, et c'est ce qui les rend trouvables : elles se
        /// détachent de la pierre sombre au-dessus de la tête, là où le regard ne va pas de
        /// lui-même. Une toile de la couleur de la poussière aurait doublé le nombre de saletés
        /// sans rien ajouter à la recherche.
        /// </summary>
        public static readonly Color Cobweb = new Color(0.86f, 0.87f, 0.84f);

        /// <summary>Le bois des caisses et des étagères d'une réserve.</summary>
        public static readonly Color CaveCrate = new Color(0.44f, 0.33f, 0.2f);

        /// <summary>La pierre humide d'une citerne, plus froide que celle des murs.</summary>
        public static readonly Color CaveCistern = new Color(0.25f, 0.3f, 0.32f);

        /// <summary>Les torches, seule source de lumière de la cave.</summary>
        public static readonly Color Torch = new Color(1f, 0.72f, 0.36f);

        // --- Effets ---

        /// <summary>La traînée d'une lame : claire et à peine teintée, elle ne doit rien cacher.</summary>
        public static readonly Color Sweep = new Color(1f, 0.97f, 0.85f, 0.75f);

        /// <summary>L'onde de choc de l'alien, de sa couleur à lui.</summary>
        public static readonly Color Shockwave = new Color(0.6f, 1f, 0.65f, 0.6f);

        // --- Haute mer ---
        public static readonly Color Sea = new Color(0.12f, 0.3f, 0.5f);

        /// <summary>
        /// Les reliefs du tour d'horizon. Sombres et froids, presque décolorés : à cette distance
        /// une montagne n'a plus de couleur propre, elle n'est qu'une découpe sur le ciel. C'est
        /// aussi ce qui la tient à sa place — une crête colorée se lirait comme une île qu'on peut
        /// atteindre, et l'on partirait vers un bord qui recule toujours.
        /// </summary>
        public static readonly Color Horizon = new Color(0.19f, 0.22f, 0.3f);

        /// <summary>
        /// Les étoiles. Blanches à peine bleutées, et c'est tout ce qu'on leur demande : elles ne
        /// portent pas de matière, ne s'éclairent pas, et n'ont d'autre rôle que de donner au ciel
        /// des points fixes contre lesquels un virement de bord se voit.
        /// </summary>
        public static readonly Color Star = new Color(0.92f, 0.94f, 1f);

        public static readonly Color ShipHull = new Color(0.42f, 0.27f, 0.15f);

        /// <summary>Les mâts et les vergues, d'un bois plus clair que la coque goudronnée.</summary>
        public static readonly Color ShipMast = new Color(0.56f, 0.42f, 0.26f);

        /// <summary>La toile des voiles : écrue, la seule surface claire du navire.</summary>
        public static readonly Color ShipSail = new Color(0.88f, 0.85f, 0.76f);

        /// <summary>
        /// Le bastingage. Plus clair que la coque à dessein : c'est la seule pièce du navire qui
        /// arrête un joueur, et l'on doit voir où elle s'arrête — les deux ouvertures de flanc se
        /// lisent alors comme des ouvertures, et non comme un défaut de montage.
        /// </summary>
        public static readonly Color ShipRail = new Color(0.6f, 0.45f, 0.28f);
        public static readonly Color ShipHelm = new Color(0.72f, 0.55f, 0.28f);
        public static readonly Color Skiff = new Color(0.25f, 0.15f, 0.12f);
        public static readonly Color FinishZone = new Color(0.95f, 0.85f, 0.3f);

        /// <summary>La chaloupe d'abordage, plus claire que la canonnière : les deux menaces ne se traitent pas pareil, elles ne doivent pas se ressembler.</summary>
        public static readonly Color BoardingSkiff = new Color(0.46f, 0.31f, 0.16f);

        /// <summary>La voile des chaloupes : noire, pour qu'on les repère avant de les identifier.</summary>
        public static readonly Color PirateSail = new Color(0.14f, 0.13f, 0.15f);

        /// <summary>Le fer des cages, froid au milieu des bois chauds de la chaloupe.</summary>
        public static readonly Color CageBar = new Color(0.35f, 0.36f, 0.4f);

        /// <summary>
        /// Le prisonnier. Une teinte claire et un peu terne : il doit se distinguer des pirates qui
        /// le gardent au premier coup d'œil, sans quoi l'équipe le prendrait pour l'un d'eux et le
        /// canonnerait avec le reste.
        /// </summary>
        public static readonly Color Captive = new Color(0.86f, 0.82f, 0.7f);

        public static readonly Color Pirate = new Color(0.62f, 0.22f, 0.24f);

        public static readonly Color Cannon = new Color(0.22f, 0.22f, 0.25f);

        /// <summary>Le kraken, sombre et froid : rien d'autre dans la mer n'a cette couleur-là.</summary>
        public static readonly Color Kraken = new Color(0.35f, 0.18f, 0.45f);

        public static readonly Color Megalodon = new Color(0.32f, 0.38f, 0.44f);

        /// <summary>Le vaisseau fantôme, blafard : il se voit de loin sur une mer sombre.</summary>
        public static readonly Color GhostShip = new Color(0.62f, 0.78f, 0.72f);

        /// <summary>Le bois mort de ses mâts, plus sombre que sa coque : elle est ce qui luit.</summary>
        public static readonly Color GhostMast = new Color(0.3f, 0.36f, 0.36f);

        /// <summary>
        /// Ses voiles en lambeaux. Presque blanches et à peine bleutées : c'est ce qu'on aperçoit en
        /// premier au-dessus de la brume, avant même de distinguer la coque.
        /// </summary>
        public static readonly Color GhostSail = new Color(0.82f, 0.88f, 0.87f);

        // --- Salles d'échecs ---
        public static readonly Color ChessWall = new Color(0.2f, 0.2f, 0.24f);

        /// <summary>La porte tranche volontairement sur le mur : c'est ce qui indique la sortie.</summary>
        public static readonly Color ChessDoor = new Color(0.75f, 0.6f, 0.2f);

        /// <summary>
        /// Une teinte par garde, du clair au sombre : la salle où l'on se trouve se lit sur la
        /// pièce qui la tient, sans compteur à l'écran.
        /// </summary>
        public static readonly Color[] ChessPieces =
        {
            new Color(0.92f, 0.9f, 0.85f),
            new Color(0.78f, 0.74f, 0.68f),
            new Color(0.64f, 0.58f, 0.52f),
            new Color(0.5f, 0.43f, 0.38f),
            new Color(0.36f, 0.29f, 0.26f),
            new Color(0.18f, 0.14f, 0.13f)
        };

        // --- Cave aux rats, convoi, colisée ---

        /// <summary>Le rat : plus clair que la pierre de la cave, sans quoi on ne le verrait pas fuir.</summary>
        public static readonly Color Rat = new Color(0.55f, 0.5f, 0.45f);

        /// <summary>
        /// Le rat enragé. Rouge franc, la couleur que le jeu emploie déjà pour ce qui frappe : un
        /// joueur qui n'a jamais vu ce rat sait quoi en penser avant qu'il n'arrive sur lui.
        /// </summary>
        public static readonly Color RatEnrage = new Color(0.74f, 0.24f, 0.18f);

        /// <summary>
        /// Le rat toxique. Vert acide, et c'est le seul vert vif du bestiaire hors de l'alien :
        /// dans une cave brune éclairée à la torche, il ne se confond avec rien.
        /// </summary>
        public static readonly Color RatToxique = new Color(0.44f, 0.78f, 0.24f);

        /// <summary>
        /// L'alpha. Presque noir, à contre-emploi de tout ce qui précède : ce n'est pas sa couleur
        /// qui le signale mais sa taille, et une teinte criarde en aurait fait un rat enragé un peu
        /// plus gros. Sombre, il se distingue d'abord par sa masse, ce qui est exactement ce qu'on
        /// veut qu'un joueur remarque de lui.
        /// </summary>
        public static readonly Color RatAlpha = new Color(0.16f, 0.13f, 0.18f);

        public static readonly Color Cart = new Color(0.46f, 0.33f, 0.18f);

        /// <summary>Le coffre : doré, il se repère au bout d'un couloir sombre.</summary>
        public static readonly Color Chest = new Color(0.78f, 0.62f, 0.24f);

        /// <summary>Le couvercle du trésor du fond, plus clair que la caisse : il attrape la lueur.</summary>
        public static readonly Color TreasureLid = new Color(0.95f, 0.83f, 0.42f);

        /// <summary>
        /// Le géant du dédale : sourd et terreux, presque la couleur des murs. Il doit se confondre
        /// avec eux d'assez loin pour qu'on le prenne d'abord pour un cul-de-sac.
        /// </summary>
        public static readonly Color VaultBeast = new Color(0.3f, 0.26f, 0.3f);

        /// <summary>Le cadran de la boussole : un laiton mat, lisible sous la brume.</summary>
        public static readonly Color CompassDial = new Color(0.72f, 0.63f, 0.38f);

        /// <summary>L'aiguille, rouge : la seule chose du pont qu'on doive trouver d'un coup d'œil.</summary>
        public static readonly Color CompassNeedle = new Color(0.85f, 0.22f, 0.2f);

        /// <summary>Le minotaure : brun sombre et chaud, la seule masse vivante d'une salle nue.</summary>
        public static readonly Color Minotaur = new Color(0.42f, 0.2f, 0.16f);

        /// <summary>Ses cornes, en os clair : c'est à elles qu'on le reconnaît de loin.</summary>
        public static readonly Color MinotaurHorn = new Color(0.88f, 0.85f, 0.74f);

        public static readonly Color Brigand = new Color(0.5f, 0.28f, 0.3f);

        /// <summary>La muraille de l'arène : plus claire que celle du vaisseau, on y voit ce qui entre.</summary>
        public static readonly Color ArenaWall = new Color(0.46f, 0.42f, 0.35f);

        /// <summary>Le sable de la piste, sur lequel toute silhouette se détache.</summary>
        public static readonly Color ArenaSand = new Color(0.72f, 0.62f, 0.42f);

        /// <summary>Les portes tranchent sur la muraille : c'est par là que ça entre.</summary>
        public static readonly Color ArenaGate = new Color(0.6f, 0.34f, 0.2f);

        // --- Alien ---
        public static readonly Color Alien = new Color(0.35f, 0.8f, 0.35f);

        /// <summary>La paroi du vaisseau : froide et sourde, pour que l'alien s'y détache.</summary>
        public static readonly Color AlienWall = new Color(0.19f, 0.21f, 0.24f);

        /// <summary>La cloison du dédale, qui tranche sur le mur : c'est par là qu'il fuira.</summary>
        public static readonly Color AlienDoor = new Color(0.55f, 0.42f, 0.18f);

        // Les couleurs des trouvailles ne sont pas ici : elles vivent dans le jeu
        // (Donjon.Gameplay.Player.PowerUpVisuals), parce que le butin qui sort d'un coffre et
        // l'actif affiché sous le viseur sont peints en cours de partie, et non au montage.
    }
}
