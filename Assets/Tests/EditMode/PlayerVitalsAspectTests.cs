using System;
using Donjon.Core.Net;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le contrat de fil des messages de barre de vie, tenu pour la même raison que celui des
    /// aspects d'ennemi : ces numéros voyagent tels quels d'une machine à l'autre, et rien dans le
    /// code ne signale qu'on vient d'en décaler un. Une renumérotation ferait lire une demande de
    /// soin là où l'autre machine a écrit un état — c'est-à-dire une barre de vie remplie au hasard
    /// des octets d'à côté.
    ///
    /// La règle est celle du dépôt : on ajoute à la fin, on ne réordonne pas, et un aspect
    /// abandonné garde son numéro plutôt que de le céder au suivant.
    /// </summary>
    public class PlayerVitalsAspectTests
    {
        [Test]
        public void LesNumerosDAspect_NeBougentPas()
        {
            Assert.AreEqual(0, (int)PlayerVitalsAspect.Etat);
            Assert.AreEqual(1, (int)PlayerVitalsAspect.DemandeDeReleve);
            Assert.AreEqual(2, (int)PlayerVitalsAspect.DemandeDeSoin);
        }

        /// <summary>
        /// L'aspect part sur un octet, comme tous les autres discriminants de ce canal. Ce test dit
        /// à partir de quand cela cesserait d'être vrai.
        /// </summary>
        [Test]
        public void ChaqueAspect_TientDansUnOctet()
        {
            foreach (PlayerVitalsAspect aspect in Enum.GetValues(typeof(PlayerVitalsAspect)))
            {
                Assert.LessOrEqual((int)aspect, byte.MaxValue, $"L'aspect {aspect} ne tient plus dans un octet.");
                Assert.GreaterOrEqual((int)aspect, 0, $"L'aspect {aspect} est négatif.");
            }
        }

        /// <summary>
        /// Le genre de message qui les porte ne bouge pas non plus. Il était déclaré depuis le
        /// premier jour du socle réseau et n'avait jamais servi : ce test est ce qui empêchera de
        /// croire qu'un numéro inutilisé peut se réattribuer.
        /// </summary>
        [Test]
        public void LeGenreQuiLesPorte_GardeSonNumero()
        {
            Assert.AreEqual(4, (int)NetMessageKind.PvJoueur);
        }
    }
}
