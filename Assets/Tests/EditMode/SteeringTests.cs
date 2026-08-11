using Donjon.Core.Ai;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// L'arithmétique de la marche du bestiaire : l'éventail de contournement, la poussée des
    /// voisins et l'approche de biais.
    ///
    /// Elle se vérifie ici et pas en jouant, et c'est la raison d'être de sa séparation d'avec le
    /// jeu. Un contournement qui tourne du mauvais côté ne se voit pas : il donne une créature qui
    /// va « à peu près » où il faut, et la seule chose qu'on constate à l'écran, trois salles plus
    /// loin, c'est que le combat est moins bon qu'avant sans savoir dire pourquoi.
    /// </summary>
    public class SteeringTests
    {
        [Test]
        public void LePremierEssai_EstLaDirectionVoulue()
        {
            Vector3 essai = Steering.Detour(new Vector3(0f, 0f, 3f), 0, true);

            Assert.AreEqual(Vector3.forward, essai);
        }

        /// <summary>Une direction est plate : la hauteur n'est pas ce qu'une conduite décide.</summary>
        [Test]
        public void UneDirectionInclinee_EstRameneeAuSol()
        {
            Vector3 essai = Steering.Detour(new Vector3(0f, 5f, 3f), 0, true);

            Assert.AreEqual(0f, essai.y, 0.0001f);
            Assert.AreEqual(1f, essai.magnitude, 0.0001f);
        }

        /// <summary>
        /// L'éventail alterne d'un côté puis de l'autre en s'écartant. C'est ce qui donne le
        /// longement de mur : contre une paroi oblique, le premier essai qui passe est celui qui
        /// la suit.
        /// </summary>
        [Test]
        public void LEventail_AlterneDeCoteEtSEcarteDePlusEnPlus()
        {
            float precedent = 0f;

            for (int attempt = 1; attempt < Steering.DetourAttempts; attempt++)
            {
                Vector3 essai = Steering.Detour(Vector3.forward, attempt, true);
                float angle = Vector3.SignedAngle(Vector3.forward, essai, Vector3.up);

                Assert.AreEqual(attempt % 2 == 1, angle > 0f, $"essai {attempt} du mauvais côté");
                Assert.Greater(Mathf.Abs(angle), precedent - 0.001f, $"essai {attempt} ne s'écarte pas");
                precedent = Mathf.Abs(angle);
            }
        }

        /// <summary>
        /// La règle qui empêche deux gardes de contourner le même pilier par le même bord, de se
        /// pousser l'une l'autre et d'en ressortir en file indienne.
        /// </summary>
        [Test]
        public void DeuxPreferencesOpposees_ContournentParDesCotesOpposes()
        {
            Vector3 droite = Steering.Detour(Vector3.forward, 1, true);
            Vector3 gauche = Steering.Detour(Vector3.forward, 1, false);

            Assert.Greater(Vector3.SignedAngle(Vector3.forward, droite, Vector3.up), 0f);
            Assert.Less(Vector3.SignedAngle(Vector3.forward, gauche, Vector3.up), 0f);
        }

        [Test]
        public void UneDirectionNulle_NeSeContournePas()
        {
            Assert.AreEqual(Vector3.zero, Steering.Detour(Vector3.zero, 3, true));
        }

        [Test]
        public void UnVoisinHorsDePortee_NePoussePas()
        {
            Vector3 push = Steering.Push(Vector3.zero, new Vector3(10f, 0f, 0f), 3f);

            Assert.AreEqual(Vector3.zero, push);
        }

        [Test]
        public void UnVoisinProche_PousseALOppose()
        {
            Vector3 push = Steering.Push(Vector3.zero, new Vector3(1f, 0f, 0f), 3f);

            Assert.Less(push.x, 0f);
            Assert.AreEqual(0f, push.z, 0.0001f);
        }

        /// <summary>
        /// La poussée croît à mesure qu'on se rapproche : c'est ce qui fait qu'une vague s'ouvre au
        /// contact plutôt que de garder ses distances d'un bout à l'autre de la salle.
        /// </summary>
        [Test]
        public void PlusLeVoisinEstPres_PlusIlPousse()
        {
            float loin = Steering.Push(Vector3.zero, new Vector3(2.5f, 0f, 0f), 3f).magnitude;
            float pres = Steering.Push(Vector3.zero, new Vector3(0.5f, 0f, 0f), 3f).magnitude;

            Assert.Greater(pres, loin);
        }

        /// <summary>
        /// Deux corps au même point ne se poussent pas : il n'y a pas de direction à rendre, et en
        /// inventer une reviendrait à tirer un côté au sort.
        /// </summary>
        [Test]
        public void DeuxCorpsAuMemePoint_NeSePoussentPas()
        {
            Assert.AreEqual(Vector3.zero, Steering.Push(Vector3.zero, Vector3.zero, 3f));
        }

        [Test]
        public void SansVoisin_LeMelangeRendLaDirectionVoulue()
        {
            Vector3 melange = Steering.Blend(new Vector3(0f, 0f, 4f), Vector3.zero, 0.7f);

            Assert.AreEqual(Vector3.forward, melange);
        }

        [Test]
        public void LeMelange_RendToujoursUneDirectionUnitaire()
        {
            Vector3 melange = Steering.Blend(Vector3.forward, new Vector3(0.6f, 0f, 0f), 0.7f);

            Assert.AreEqual(1f, melange.magnitude, 0.0001f);
            Assert.Greater(melange.x, 0f, "la poussée n'a rien infléchi");
            Assert.Greater(melange.z, 0f, "la poussée a pris le pas sur la direction voulue");
        }

        /// <summary>
        /// La poussée pèse mais ne commande pas : une créature qui suivrait ses voisins plus que sa
        /// cible tournerait le dos au combat dès qu'elles sont trois.
        /// </summary>
        [Test]
        public void UnePousseeContraire_NeRetournePasLaCreature()
        {
            Vector3 melange = Steering.Blend(Vector3.forward, Vector3.back, 0.7f);

            Assert.Greater(melange.z, 0f);
        }

        [Test]
        public void AuContact_LApprocheVaDroitAuBut()
        {
            Vector3 direction = Steering.Approach(Vector3.zero, new Vector3(0f, 0f, 2f), 1f, 4f, 40f);

            Assert.AreEqual(Vector3.forward, direction);
        }

        /// <summary>
        /// Ce qui casse la file indienne : de loin, chacun aborde par son côté, et deux biais
        /// opposés se présentent des deux côtés de la cible au lieu d'occuper la même ligne de tir.
        /// </summary>
        [Test]
        public void DeLoin_DeuxBiaisOpposesAbordentParDesCotesOpposes()
        {
            Vector3 cible = new Vector3(0f, 0f, 30f);
            Vector3 droite = Steering.Approach(Vector3.zero, cible, 1f, 4f, 40f);
            Vector3 gauche = Steering.Approach(Vector3.zero, cible, -1f, 4f, 40f);

            Assert.Greater(Vector3.SignedAngle(Vector3.forward, droite, Vector3.up), 1f);
            Assert.Less(Vector3.SignedAngle(Vector3.forward, gauche, Vector3.up), -1f);
        }

        /// <summary>
        /// Le biais se referme à l'approche. Sans cela, une créature arrivée au contact
        /// continuerait de tourner autour de sa cible sans jamais la frapper.
        /// </summary>
        [Test]
        public void LeBiais_SeRefermeAMesureQuOnApproche()
        {
            float loin = Ecart(new Vector3(0f, 0f, 40f));
            float moyen = Ecart(new Vector3(0f, 0f, 6f));
            float pres = Ecart(new Vector3(0f, 0f, 4.2f));

            Assert.Greater(loin, moyen);
            Assert.Greater(moyen, pres);
        }

        [Test]
        public void SansBiais_LApprocheResteDansLAxe()
        {
            Vector3 direction = Steering.Approach(Vector3.zero, new Vector3(0f, 0f, 30f), 0f, 4f, 40f);

            Assert.AreEqual(Vector3.forward, direction);
        }

        [Test]
        public void UneCibleSurSoi_NeDonneAucuneApproche()
        {
            Assert.AreEqual(Vector3.zero, Steering.Approach(Vector3.zero, Vector3.zero, 1f, 4f, 40f));
        }

        [Test]
        public void UnQuartDeTourADroite_DonneLaDroiteDeLaDirection()
        {
            Vector3 tournee = Steering.Turn(Vector3.forward, 90f);

            Assert.AreEqual(1f, tournee.x, 0.0001f);
            Assert.AreEqual(0f, tournee.z, 0.0001f);
        }

        /// <summary>L'écart à l'axe d'une approche prise par la droite, en degrés.</summary>
        private static float Ecart(Vector3 cible)
        {
            Vector3 direction = Steering.Approach(Vector3.zero, cible, 1f, 4f, 40f);
            return Mathf.Abs(Vector3.SignedAngle(cible.normalized, direction, Vector3.up));
        }
    }
}
