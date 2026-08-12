using System.Collections.Generic;

namespace Donjon.Core.Audio
{
    /// <summary>
    /// Le vocabulaire des faits de jeu qui s'entendent, une bonne fois pour toutes.
    ///
    /// Le rôle d'art est le nom d'un matériau, donc d'une matière ; un rôle sonore est un
    /// <b>fait de jeu</b> — « un coup part », « un coffre s'ouvre » — et les deux ne se recouvrent
    /// pas. Relever les sons sur les soixante-huit matériaux donnerait autant de rôles muets et
    /// aucun des faits qui comptent : ce vocabulaire est donc déclaré ici, en constantes, plutôt que
    /// relevé sur un dossier. C'est aussi ce qui permet aux tests de le tenir dans une seule liste.
    ///
    /// Aucune retombée par créature (<c>RatMort</c>, <c>PirateMort</c>…) n'est déclarée : les sources
    /// sonores retenues pour ce chantier sont des packs génériques (impacts, ambiance, interface), et
    /// une distinction que rien ne vient habiller ne serait qu'un rôle de plus resté silencieux. Le
    /// jour où une créature mérite son propre cri, elle se rabattra ici sur son générique — c'est la
    /// même règle que le catalogue d'art : un rôle sans clip reste silencieux, jamais en erreur.
    /// </summary>
    public static class SoundRoles
    {
        /// <summary>Un coup d'arme du joueur atteint sa cible.</summary>
        public const string CoupPorte = "CoupPorte";

        /// <summary>Le joueur encaisse un coup.</summary>
        public const string CoupEncaisseJoueur = "CoupEncaisseJoueur";

        /// <summary>Une créature encaisse un coup sans en mourir.</summary>
        public const string CoupEncaisseEnnemi = "CoupEncaisseEnnemi";

        /// <summary>Une créature tombe.</summary>
        public const string EnnemiMort = "EnnemiMort";

        /// <summary>Une créature annonce le coup qui vient — l'oreille suit ce que l'œil voit déjà.</summary>
        public const string EnnemiAnnonce = "EnnemiAnnonce";

        /// <summary>Un coffre s'ouvre.</summary>
        public const string CoffreOuvert = "CoffreOuvert";

        /// <summary>Le geste d'une arme qui part, avant même de savoir si elle touche.</summary>
        public const string GesteArme = "GesteArme";

        /// <summary>Un pas du joueur, au sol.</summary>
        public const string PasJoueur = "PasJoueur";

        /// <summary>Un achat conclu à la boutique.</summary>
        public const string AchatBoutique = "AchatBoutique";

        /// <summary>Un niveau se termine par une réussite.</summary>
        public const string NiveauReussi = "NiveauReussi";

        /// <summary>Un niveau se termine par un échec.</summary>
        public const string NiveauEchoue = "NiveauEchoue";

        /// <summary>
        /// La liste complète, dans l'ordre de déclaration. C'est elle et elle seule que la fabrique
        /// donne à <see cref="SoundCatalog.Refresh"/> — aucun autre endroit du montage ne doit tenir
        /// sa propre copie de ce vocabulaire.
        /// </summary>
        public static readonly IReadOnlyList<string> All = new[]
        {
            CoupPorte,
            CoupEncaisseJoueur,
            CoupEncaisseEnnemi,
            EnnemiMort,
            EnnemiAnnonce,
            CoffreOuvert,
            GesteArme,
            PasJoueur,
            AchatBoutique,
            NiveauReussi,
            NiveauEchoue
        };

        /// <summary>
        /// La famille de volume par défaut d'un rôle, à la création de sa ligne dans le catalogue.
        ///
        /// Fixée ici et non laissée vide : une ligne neuve doit tomber dans une famille qui a du
        /// sens dès le premier montage, sans que Jules ait à régler quoi que ce soit à l'œil. Ce
        /// n'est qu'un point de départ — <see cref="SoundCatalog.Refresh"/> ne le réapplique jamais
        /// à une ligne déjà connue, exactement comme il ne touche jamais à un clip déjà posé.
        /// </summary>
        public static SoundFamily DefaultFamily(string role)
        {
            switch (role)
            {
                case CoupPorte:
                case CoupEncaisseJoueur:
                case GesteArme:
                case PasJoueur:
                    return SoundFamily.Geste;

                case CoupEncaisseEnnemi:
                case EnnemiMort:
                case EnnemiAnnonce:
                    return SoundFamily.Creature;

                case CoffreOuvert:
                    return SoundFamily.Decor;

                case AchatBoutique:
                case NiveauReussi:
                case NiveauEchoue:
                    return SoundFamily.Interface;

                default:
                    return SoundFamily.Decor;
            }
        }
    }
}
