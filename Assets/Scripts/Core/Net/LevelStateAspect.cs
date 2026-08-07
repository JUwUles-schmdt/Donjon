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
        PhaseDuPatron = 7
    }
}
