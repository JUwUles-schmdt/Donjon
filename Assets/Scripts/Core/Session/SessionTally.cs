using Donjon.Core.Levels;

namespace Donjon.Core.Session
{
    /// <summary>
    /// Ce qu'une partie aura laissé derrière elle : combien de niveaux tentés, combien tenus, et
    /// combien la traversée aura rapporté.
    ///
    /// La boucle du jeu n'a pas de fin, et ce n'est pas un oubli — il n'y a pas de dernier niveau à
    /// battre, on repart au hub tant qu'on en a envie. Mais une partie sans fin n'est pas une partie
    /// sans bilan : quitter renvoyait jusqu'ici au menu principal sans un mot, comme si rien ne
    /// s'était passé. Ce relevé existe pour que la dernière chose qu'on voie soit ce qu'on a fait.
    ///
    /// Il est en logique pure et ne se sauvegarde pas : il porte une session, pas une équipe. La
    /// progression, elle, est déjà écrite sur le disque et se retrouve d'une partie à l'autre — ce
    /// compte-là repart à zéro à chaque fois, et c'est précisément ce qui le rend lisible.
    /// </summary>
    public class SessionTally
    {
        /// <summary>Combien de niveaux ont été menés jusqu'à leur issue, quelle qu'elle soit.</summary>
        public int LevelsPlayed => LevelsWon + LevelsLost;

        /// <summary>Combien se sont terminés par une réussite.</summary>
        public int LevelsWon { get; private set; }

        /// <summary>Combien se sont terminés par un échec.</summary>
        public int LevelsLost { get; private set; }

        /// <summary>
        /// Ce que les réussites auront rapporté en tout. C'est le versé, et non le gagnable : un
        /// niveau réussi de justesse ne rapporte pas ce qu'annonçait son offre, et c'est le montant
        /// réel qui a du sens dans un bilan.
        /// </summary>
        public int GoldEarned { get; private set; }

        /// <summary>
        /// La plus longue suite de réussites d'affilée. Retenue plutôt que déduite : elle ne se
        /// relit nulle part une fois la suite rompue, et c'est la seule ligne du bilan qui dise
        /// quelque chose de la façon dont on a joué plutôt que de la quantité.
        /// </summary>
        public int BestStreak { get; private set; }

        /// <summary>La suite de réussites en cours, rompue par le premier échec.</summary>
        public int CurrentStreak { get; private set; }

        /// <summary>Vrai tant qu'aucun niveau n'a été mené à son terme.</summary>
        public bool IsEmpty => LevelsPlayed == 0;

        /// <summary>
        /// Inscrit l'issue d'un niveau et ce qu'elle a versé.
        ///
        /// Le montant n'est compté que pour une réussite, quoi qu'on lui passe : un échec ne verse
        /// rien, et un appelant qui se tromperait de montant fausserait un bilan que rien ne
        /// viendrait corriger.
        /// </summary>
        public void Record(LevelOutcome outcome, int reward)
        {
            if (outcome == LevelOutcome.Reussite)
            {
                LevelsWon++;
                CurrentStreak++;

                if (CurrentStreak > BestStreak)
                {
                    BestStreak = CurrentStreak;
                }

                if (reward > 0)
                {
                    GoldEarned += reward;
                }

                return;
            }

            LevelsLost++;
            CurrentStreak = 0;
        }

        /// <summary>Repart de zéro. C'est ce que fait l'ouverture d'une nouvelle partie.</summary>
        public void Reset()
        {
            LevelsWon = 0;
            LevelsLost = 0;
            GoldEarned = 0;
            BestStreak = 0;
            CurrentStreak = 0;
        }
    }
}
