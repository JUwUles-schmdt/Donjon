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
        PvCharrette = 4
    }
}
