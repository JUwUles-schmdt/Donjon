using Donjon.Gameplay.Combat;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le contrat de fil des messages d'ennemi : ce que vaut chaque aspect, et le fait que deux
    /// choses différentes ne voyagent pas sous le même numéro.
    ///
    /// Ce fichier existe à cause d'une panne réelle et longtemps invisible. La posture d'un ennemi
    /// — celle qui lui donne sa couleur — et le détail de sa conduite partaient tous deux sous
    /// l'aspect 1. Les deux lecteurs d'un client lisaient donc chacun le message de l'autre : la
    /// couleur d'un pirate y valait le rang de son action, si bien qu'un homme qui armait son coup
    /// (action 1) s'affichait « il vient » (posture 1) au lieu de « il prépare » (posture 2). Le
    /// coéquipier de l'hôte encaissait ainsi des coups qu'il aurait dû voir venir, et l'hôte, chez
    /// qui tout allait bien, n'avait aucun moyen de s'en apercevoir.
    ///
    /// Rien de tout cela ne se voyait dans un test : les deux constantes étaient justes chacune de
    /// son côté, et c'est leur égalité qui était la panne. C'est exactement le genre de chose qu'on
    /// écrit une fois et qu'on ne relit jamais — d'où ces quatre lignes.
    /// </summary>
    public class EnemyAspectTests
    {
        /// <summary>
        /// Deux aspects distincts, sans quoi chaque lecteur reprend le message de l'autre. La
        /// plainte de ce test ne dit pas « une constante a changé », elle dit « le télégraphe et la
        /// conduite se relisent l'un l'autre ».
        /// </summary>
        [Test]
        public void ChaqueAspect_APropreNumero()
        {
            Assert.AreNotEqual(NetworkedEnemy.AspectPointsDeVie, NetworkedEnemy.AspectPosture);
            Assert.AreNotEqual(NetworkedEnemy.AspectPointsDeVie, NetworkedEnemy.AspectConduite);
            Assert.AreNotEqual(NetworkedEnemy.AspectPosture, NetworkedEnemy.AspectConduite);
        }

        /// <summary>
        /// Ces numéros voyagent tels quels d'une machine à l'autre : les renuméroter ferait lire des
        /// points de vie là où l'autre a écrit une posture. On ajoute à la fin, on ne réordonne pas
        /// — la même règle que les genres de message.
        /// </summary>
        [Test]
        public void LesNumerosDAspect_NeBougentPas()
        {
            Assert.AreEqual(0, NetworkedEnemy.AspectPointsDeVie);
            Assert.AreEqual(1, NetworkedEnemy.AspectPosture);
            Assert.AreEqual(2, NetworkedEnemy.AspectConduite);
        }

        /// <summary>
        /// La posture voyage sur un octet : ajouter une valeur à la fin ne coûte rien tant qu'elles
        /// tiennent dedans, et ce test dit à partir de quand cela cesserait d'être vrai.
        /// </summary>
        [Test]
        public void LaPostureDeFuite_TientDansUnOctetEtGardeSonRang()
        {
            Assert.AreEqual(4, (int)EnemyStance.Fuite);
            Assert.LessOrEqual((int)EnemyStance.Fuite, byte.MaxValue);
        }
    }
}
