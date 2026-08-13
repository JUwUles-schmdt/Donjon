using System;
using Donjon.Core.Net;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le contrat de fil des messages de composition, tenu comme les autres : ces numéros voyagent
    /// tels quels, et en décaler un ferait lire une liste de noms là où l'autre machine a écrit un
    /// nom seul — c'est-à-dire un compte de joueurs pris dans les octets d'un pseudo.
    /// </summary>
    public class RosterAspectTests
    {
        [Test]
        public void LesNumerosDAspect_NeBougentPas()
        {
            Assert.AreEqual(0, (int)RosterAspect.MonNom);
            Assert.AreEqual(1, (int)RosterAspect.Composition);
        }

        [Test]
        public void ChaqueAspect_TientDansUnOctet()
        {
            foreach (RosterAspect aspect in Enum.GetValues(typeof(RosterAspect)))
            {
                Assert.LessOrEqual((int)aspect, byte.MaxValue, $"L'aspect {aspect} ne tient plus dans un octet.");
                Assert.GreaterOrEqual((int)aspect, 0, $"L'aspect {aspect} est négatif.");
            }
        }

        [Test]
        public void LeGenreQuiLesPorte_GardeSonNumero()
        {
            Assert.AreEqual(7, (int)NetMessageKind.Roster);
        }

        /// <summary>
        /// Un pseudo entier doit tenir dans un message, quelle que soit l'écriture employée. Le
        /// pire cas est un nom fait de caractères de quatre octets — la borne du canal doit rester
        /// au moins à cette hauteur, sans quoi un nom se ferait couper sans que rien ne le dise.
        /// </summary>
        [Test]
        public void UnPseudoEntier_TientDansUnMessage()
        {
            Assert.GreaterOrEqual(NetWriter.MaxStringByteCount, Core.Session.PlayerIdentity.MaxLength * 4);
        }
    }
}
