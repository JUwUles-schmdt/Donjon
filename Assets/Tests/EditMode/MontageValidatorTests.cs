using System.Collections.Generic;
using Donjon.Editor;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Exige un montage sans plainte — voir <see cref="MontageValidator"/>.
    ///
    /// <b>Ce test est attendu rouge sur l'état actuel du dépôt, et c'est le livrable, pas un bug.</b>
    /// Un vérificateur écrit après coup qui passerait du premier coup n'aurait rien prouvé : il
    /// aurait été taillé sur l'état qu'il observe. Celui-ci tombe aujourd'hui sur des trous déjà
    /// constatés sur le disque — la pompe de simulation absente des seize prefabs de créatures et
    /// des huit scènes de niveau, le coffre et le trésor du dédale aux coffres restés objets de
    /// scène, deux des cinq abordeurs de la haute mer aussi — parce que tous les assets ont été
    /// écrits en un seul passage du menu de montage le 2026-08-10 vers 09:04, avant les dernières
    /// retouches des fabriques qui posent la pompe (<c>EnemyPrefabBuilder.cs</c>, 10:34 le même
    /// jour). Il ne passera qu'une fois Jules ayant repassé <c>Donjon &gt; Monter le projet</c>
    /// depuis un éditeur à jour — ce test ne peut pas provoquer ce passage lui-même, il ne fait que
    /// le constater.
    ///
    /// Ce que ce test ne couvre pas, et ne peut pas couvrir ici : ouvrir l'éditeur ou lancer une
    /// partie ne se simule pas depuis EditMode. <see cref="MontageValidator.Validate"/> ouvre
    /// chaque scène de niveau en mode Édition pour la lire — jamais en mode Lecture, jamais avec un
    /// simulateur démarré — ce qui reste vrai y compris exécuté d'ici.
    /// </summary>
    public class MontageValidatorTests
    {
        [Test]
        public void LeMontageDuDepot_NaAucunePlainte()
        {
            IReadOnlyList<string> complaints = MontageValidator.Validate();

            if (complaints.Count == 0)
            {
                return;
            }

            Assert.Fail(
                $"Le montage a {complaints.Count} plainte(s) — repasse « Donjon > Monter le projet » "
                + $"depuis un éditeur à jour, puis relance ce test :\n" + string.Join("\n", complaints));
        }
    }
}
