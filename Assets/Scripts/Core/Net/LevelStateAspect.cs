namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce qu'un message <see cref="NetMessageKind.EtatNiveau"/> peut annoncer : un aspect par chose
    /// que l'hôte décide et qu'un client ne saurait pas retrouver seul.
    ///
    /// L'aspect vit ici plutôt que dans le répertoire des genres parce qu'il ne coûte rien d'y
    /// ajouter. Un genre engage les deux bouts du fil ; un aspect n'engage que le niveau qui
    /// l'écrit et celui qui le lit, et un aspect qu'une machine ne connaît pas est simplement passé
    /// — la longueur du message étant écrite devant lui, l'ignorer ne décale rien de ce qui suit
    /// dans le même paquet. C'est ce qui permet aux niveaux d'en ajouter chacun les leurs sans
    /// jamais renuméroter ceux des autres.
    ///
    /// <b>La règle qui décide de ce qui mérite un aspect :</b> n'annoncer que l'indéductible. Quand
    /// les objets d'un compte sont eux-mêmes répliqués — les tas de poussière, les rats — les deux
    /// machines comptent la même chose sans échanger un octet, et un message n'y ajouterait qu'un
    /// second état à tenir d'accord avec le premier. Ce qui est ici ne l'est que parce qu'un client
    /// ne peut pas le retrouver : typiquement une décision prise sur une liste qui, chez lui, est
    /// vide par construction.
    ///
    /// Ces numéros ne se renumérotent jamais, pour la même raison que ceux des genres : ils voyagent
    /// tels quels d'une machine à l'autre.
    /// </summary>
    public enum LevelStateAspect : byte
    {
        /// <summary>Aucun aspect. Sert de valeur par défaut et de garde.</summary>
        Aucun = 0,

        /// <summary>
        /// La vague en cours, et ce qui la qualifie — répit, entrée du gardien.
        ///
        /// Indéductible s'il en est : chez un client, la liste du lâcher de vagues est vide par
        /// construction, sa fin n'y est donc jamais constatée et le compte n'avance pas tout seul.
        /// Partagé par le colisée et le convoi, qui comptent tous deux des vagues.
        /// </summary>
        NumeroDeVague = 1,

        /// <summary>Ce qui est encore debout dans la piste, tel que l'hôte le compte.</summary>
        EffectifRestant = 2,

        /// <summary>
        /// La part de route parcourue par le convoi, et le fait qu'un assaillant la retienne. Les
        /// deux voyagent ensemble parce que le second explique le premier : une jauge qui n'avance
        /// plus sans un mot pour dire pourquoi se lit comme une panne d'affichage.
        /// </summary>
        ProgressionRoute = 3,

        /// <summary>Ce qui reste de la structure de la charrette.</summary>
        PvCharrette = 4,

        /// <summary>
        /// La salle d'échecs qui vient de s'ouvrir, par son rang.
        ///
        /// Indéductible chez un client pour la même raison que le numéro de vague : c'est la salle
        /// qui recense ce qui vit chez elle, et ce recensement est tenu par celui qui simule les
        /// pièces. Un client verrait bien tomber la dernière garde, mais rien ne lui dirait qu'il
        /// n'en reste aucune — les doubles nés en cours de route ne sont comptés que chez l'hôte.
        /// </summary>
        SalleOuverte = 5,

        /// <summary>
        /// Ce à quoi l'alien s'est endurci, et ce qui lui reste à encaisser.
        ///
        /// Les deux voyagent ensemble parce qu'un seul coup les change tous les deux : c'est en
        /// retranchant qu'il apprend. Les séparer ferait deux messages là où il se passe une seule
        /// chose, et laisserait une image où la vie a baissé sans que l'adaptation ait bougé.
        ///
        /// Rien de tout cela ne se déduit d'une pose : deux joueurs qui frappent la même créature
        /// sans se le dire la voient chacun s'endurcir de son côté, et aucun des deux ne sait
        /// combien de coups l'autre a portés.
        /// </summary>
        ResistanceAlien = 6,

        /// <summary>
        /// Le temps du niveau de l'alien : le combat, la chasse, le retour au combat.
        ///
        /// C'est ce qui déclenche le creusement du dédale, dont la graine a été tirée au départ.
        /// La bascule tient à une part de vie franchie, que l'hôte seul constate au bon instant :
        /// annoncer le passage plutôt que de laisser chacun le déduire évite deux dédales creusés à
        /// deux moments, donc deux points de la suite de hasard.
        /// </summary>
        PhaseDuPatron = 7,

        /// <summary>
        /// Le gardien d'un niveau vient d'entrer. Indéductible pour la même raison que le numéro de
        /// vague : c'est le lâcher de vagues qui constate qu'il n'en reste plus une seule, et cette
        /// liste est vide chez qui ne fait naître personne. Sans cette annonce, l'arène du colisée
        /// gardait son gardien éteint sur tous les écrans sauf celui de l'hôte, qui s'y battait
        /// seul contre une créature que ses coéquipiers ne voyaient pas.
        /// </summary>
        PatronEveille = 8,

        /// <summary>
        /// Un poste du navire change de main : lequel, et qui le tient désormais.
        ///
        /// Un poste est un objet du monde, et deux joueurs ne peuvent pas le tenir chacun de leur
        /// côté — d'où une décision unique, prise chez l'hôte. Elle porte l'identifiant du tenant
        /// parce que c'est la seule façon pour une machine tierce de savoir <b>qui</b> est à la
        /// barre : elle voit bien un coéquipier planté devant le gouvernail, rien ne lui dit qu'il
        /// le tient. L'absence de tenant s'écrit par un identifiant négatif, aucun joueur n'en
        /// portant.
        /// </summary>
        PosteTenu = 9,

        /// <summary>
        /// Ce qui reste de la coque du navire.
        ///
        /// Indéductible chez un client : les boulets ennemis n'atteignent leur cible que là où on
        /// les fait voler, et c'est l'hôte qui prononce l'impact. Sans cette annonce, la teinte de
        /// la coque — seule jauge du niveau — resterait au bois neuf pendant que le navire coule.
        /// </summary>
        PvCoque = 10,

        /// <summary>
        /// Où en est la traversée : la route, ou le gardien de l'arrivée, et lequel des trois.
        ///
        /// L'arrivée se constaterait bien sur la pose répliquée du navire, mais le gardien, lui,
        /// est tiré au sort — et un tirage fait deux fois donne deux gardiens. Les deux voyagent
        /// donc ensemble : c'est le même instant, et le second n'a de sens que par le premier.
        ///
        /// La phase du gardien lui-même n'est pas ici. Un gardien est une créature du réseau comme
        /// les autres, et ce qu'il arme part par sa posture, sur le canal des ennemis, exactement
        /// comme le patron du vaisseau alien. Le redire ici ferait deux états à tenir d'accord.
        /// </summary>
        EtapeDeLaTraversee = 11,

        /// <summary>
        /// La graine du tracé de la mer : où tombe l'arrivée, et où sont semées les chaloupes.
        ///
        /// Indéductible s'il en est, et la plus coûteuse à manquer : un client qui ne l'a pas
        /// cherche une arrivée qui n'est pas là, sur une mer dont les chaloupes ne sont pas où il
        /// les voit. Quatre octets, d'où six positions se reproduisent de part et d'autre — voir
        /// <see cref="Donjon.Core.Levels.PirateRoute"/>, qui dit pourquoi le tracé se reproduit au
        /// lieu de se transmettre.
        ///
        /// Annoncée avant toute autre chose au démarrage, et re-annoncée à qui entre en retard :
        /// c'est la seule dont tout le reste du niveau dépend.
        /// </summary>
        TraceDeLaMer = 12
    }
}
