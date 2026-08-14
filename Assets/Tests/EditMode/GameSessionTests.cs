using System.Text.RegularExpressions;
using Donjon.Core.Economy;
using Donjon.Core.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Donjon.Tests.EditMode
{
    public class GameSessionTests
    {
        private GameObject _host;
        private GameSession _session;

        /// <summary>
        /// Le pseudo enregistré sur cette machine, mis de côté le temps des épreuves.
        ///
        /// <see cref="PlayerIdentity"/> ne vit pas en mémoire mais dans les préférences du joueur :
        /// c'est de l'état de la machine, qui survit à un test, à une suite entière et au
        /// redémarrage de l'éditeur. Une épreuve qui attend le repli numéroté échouait donc pour de
        /// bon dès qu'un pseudo avait été saisi une fois — en jouant, ou par une autre épreuve — et
        /// l'échec suivait la machine plutôt que le code. Il est rendu tel qu'il était : personne
        /// n'aime perdre son nom parce qu'il a lancé les tests.
        /// </summary>
        private string _savedName;

        [SetUp]
        public void SetUp()
        {
            _savedName = PlayerIdentity.Name;
            PlayerIdentity.SetName(string.Empty);

            _host = new GameObject(nameof(GameSession));
            _session = _host.AddComponent<GameSession>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            PlayerIdentity.SetName(_savedName);
        }

        [Test]
        public void PremierJoueurAjoute_DevientHoteEtJoueurLocal()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out SessionPlayer premier);

            Assert.IsTrue(premier.IsHost);
            Assert.AreSame(premier, _session.LocalPlayer);
            Assert.AreSame(premier, _session.Host);
            Assert.IsTrue(_session.HasHostAuthority);
        }

        [Test]
        public void JoueursSuivants_SontDesClientsSansAutorite()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out _);
            _session.TryAddPlayer("p2", "Joueur 2", out SessionPlayer second);

            Assert.IsFalse(second.IsHost);
            Assert.AreEqual(1, CompteHotes());
        }

        [Test]
        public void CinquiemeJoueur_EstRefuseEtLaCompositionNeBougePas()
        {
            RemplirLaSession();

            LogAssert.Expect(LogType.Warning, new Regex(".*session déjà complète.*"));
            bool ajoute = _session.TryAddPlayer("p5", "Joueur 5", out SessionPlayer cinquieme);

            Assert.IsFalse(ajoute);
            Assert.IsNull(cinquieme);
            Assert.AreEqual(GameSession.MaxPlayers, _session.Players.Count);
        }

        [Test]
        public void IdentifiantDejaPris_EstRefuse()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out _);

            LogAssert.Expect(LogType.Warning, new Regex(".*déjà pris.*"));
            bool ajoute = _session.TryAddPlayer("p1", "Doublon", out _);

            Assert.IsFalse(ajoute);
            Assert.AreEqual(1, _session.Players.Count);
        }

        [Test]
        public void RetirerLHote_EnPromeutExactementUnAutre()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out _);
            _session.TryAddPlayer("p2", "Joueur 2", out _);
            _session.TryAddPlayer("p3", "Joueur 3", out _);

            _session.RemovePlayer("p1");

            Assert.AreEqual(2, _session.Players.Count);
            Assert.AreEqual(1, CompteHotes());
            Assert.IsNotNull(_session.Host);
        }

        [Test]
        public void RetirerLeDernierJoueur_LaisseUneSessionSansHote()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out _);

            _session.RemovePlayer("p1");

            Assert.IsEmpty(_session.Players);
            Assert.IsNull(_session.Host);
            Assert.IsFalse(_session.HasHostAuthority);
        }

        [Test]
        public void RetirerUnJoueurInconnu_NeChangeRien()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out _);

            Assert.IsFalse(_session.RemovePlayer("inconnu"));
            Assert.AreEqual(1, _session.Players.Count);
        }

        [Test]
        public void ChangerDArme_NAffectePasLesAutresJoueurs()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out SessionPlayer premier);
            _session.TryAddPlayer("p2", "Joueur 2", out SessionPlayer second);

            Assert.IsTrue(_session.TrySetEquippedWeapon("p2", WeaponType.Massue));

            Assert.AreEqual(WeaponType.Massue, second.EquippedWeapon);
            Assert.AreEqual(WeaponType.Epee, premier.EquippedWeapon);
        }

        [Test]
        public void ChangerDArme_EmetLEvenementUneSeuleFois()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out _);
            int emissions = 0;
            _session.PlayerEquipmentChanged += _ => emissions++;

            _session.TrySetEquippedWeapon("p1", WeaponType.Rapiere);
            _session.TrySetEquippedWeapon("p1", WeaponType.Rapiere);

            Assert.AreEqual(1, emissions);
        }

        [Test]
        public void ToutChangementDeComposition_EmetLEvenement()
        {
            int emissions = 0;
            _session.RosterChanged += () => emissions++;

            _session.TryAddPlayer("p1", "Joueur 1", out _);
            _session.TryAddPlayer("p2", "Joueur 2", out _);
            _session.RemovePlayer("p2");

            Assert.AreEqual(3, emissions);
        }

        [Test]
        public void UneSessionVide_SeDonneUnJoueurLocalHote()
        {
            SessionPlayer local = _session.EnsureLocalPlayer();

            Assert.IsNotNull(local);
            Assert.AreSame(local, _session.LocalPlayer);
            Assert.IsTrue(_session.HasHostAuthority);
            Assert.AreEqual(1, _session.Players.Count);
        }

        [Test]
        public void UneSessionDejaComposee_NEstPasCompleteeUneSecondeFois()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out SessionPlayer premier);

            Assert.AreSame(premier, _session.EnsureLocalPlayer());
            Assert.AreEqual(1, _session.Players.Count);
        }

        [Test]
        public void UnAjoutSansIdentifiant_NeReprendPasCeluiDUnJoueurPresent()
        {
            _session.TryAddPlayer("p1", "Joueur 1", out _);

            _session.TryAddPlayer(out SessionPlayer second);

            Assert.AreEqual("p2", second.Id);
            Assert.IsNull(_session.FindPlayer("p3"));
        }

        [Test]
        public void UnAjoutSansIdentifiant_SurUneSessionPleine_EstRefuse()
        {
            RemplirLaSession();

            LogAssert.Expect(LogType.Warning, new Regex(".*session déjà complète.*"));

            Assert.IsFalse(_session.TryAddPlayer(out SessionPlayer refuse));
            Assert.IsNull(refuse);
            Assert.AreEqual(GameSession.MaxPlayers, _session.Players.Count);
        }

        [Test]
        public void OuvrirUneSessionReseau_OublieLaCompositionSolo()
        {
            _session.EnsureLocalPlayer();

            _session.BeginNetworkSession(true);

            Assert.IsTrue(_session.IsNetworked);
            Assert.IsEmpty(_session.Players);
            Assert.IsNull(_session.LocalPlayer);
        }

        [Test]
        public void LHoteEstLeJoueurDuDernierIndex_PasLePremierArrive()
        {
            // Fusion réserve le dernier index au joueur serveur : sur un client, le premier
            // joueur signalé n'est donc pas l'hôte.
            _session.BeginNetworkSession(false);

            _session.OnNetworkPlayerJoined(0, true);
            _session.OnNetworkPlayerJoined(3, false);

            Assert.AreEqual(3, _session.Host.NetworkId);
            Assert.AreEqual(1, CompteHotes());
        }

        [Test]
        public void LAutoriteHote_SuitLeRunnerEtNonLaComposition()
        {
            _session.BeginNetworkSession(false);
            _session.OnNetworkPlayerJoined(0, true);

            // Le joueur local est bien là, mais c'est un client : il ne lance ni niveau ni achat.
            Assert.IsNotNull(_session.LocalPlayer);
            Assert.IsFalse(_session.HasHostAuthority);
        }

        [Test]
        public void LAutoriteHote_EstAcquiseDesLouvertureDeLaPartie()
        {
            _session.BeginNetworkSession(true);

            Assert.IsTrue(_session.HasHostAuthority);
        }

        [Test]
        public void LeJoueurLocal_EstCeluiSignaleParLeReseau()
        {
            _session.BeginNetworkSession(false);

            _session.OnNetworkPlayerJoined(3, false);
            SessionPlayer local = _session.OnNetworkPlayerJoined(1, true);

            Assert.AreSame(local, _session.LocalPlayer);
            Assert.IsFalse(local.IsHost);
        }

        [Test]
        public void UneArriveeRejouee_NeCreePasDeDoublon()
        {
            _session.BeginNetworkSession(true);

            SessionPlayer premier = _session.OnNetworkPlayerJoined(3, true);
            SessionPlayer rejoue = _session.OnNetworkPlayerJoined(3, true);

            Assert.AreSame(premier, rejoue);
            Assert.AreEqual(1, _session.Players.Count);
        }

        [Test]
        public void UnDepartReseau_RetireLeJoueurEtRenumeroteLesAutres()
        {
            _session.BeginNetworkSession(true);
            _session.OnNetworkPlayerJoined(0, false);
            _session.OnNetworkPlayerJoined(1, false);
            _session.OnNetworkPlayerJoined(3, true);

            Assert.IsTrue(_session.OnNetworkPlayerLeft(0));

            Assert.AreEqual(2, _session.Players.Count);
            Assert.AreEqual("Joueur 1", _session.Players[0].DisplayName);
            Assert.AreEqual("Joueur 2", _session.Players[1].DisplayName);
            Assert.AreSame(_session.LocalPlayer, _session.Host);
        }

        [Test]
        public void UnDepartInconnu_NeChangeRien()
        {
            _session.BeginNetworkSession(true);
            _session.OnNetworkPlayerJoined(3, true);

            Assert.IsFalse(_session.OnNetworkPlayerLeft(2));
            Assert.AreEqual(1, _session.Players.Count);
        }

        [Test]
        public void UnRetraitALaMain_EstRefuseEnLigne()
        {
            _session.BeginNetworkSession(true);
            SessionPlayer joueur = _session.OnNetworkPlayerJoined(3, true);

            LogAssert.Expect(LogType.Warning, new Regex(".*composition est celle de la partie en ligne.*"));

            Assert.IsFalse(_session.RemovePlayer(joueur.Id));
            Assert.AreEqual(1, _session.Players.Count);
        }

        [Test]
        public void EnLigne_AucunJoueurDeSecoursNEstPose()
        {
            _session.BeginNetworkSession(false);

            Assert.IsNull(_session.EnsureLocalPlayer());
            Assert.IsEmpty(_session.Players);
        }

        [Test]
        public void UneArriveeHorsSessionReseau_EstIgnoree()
        {
            LogAssert.Expect(LogType.Warning, new Regex(".*hors session réseau.*"));

            Assert.IsNull(_session.OnNetworkPlayerJoined(0, true));
            Assert.IsEmpty(_session.Players);
        }

        [Test]
        public void FermerLaSessionReseau_RepasseEnSolo()
        {
            _session.BeginNetworkSession(true);
            _session.OnNetworkPlayerJoined(3, true);

            _session.EndNetworkSession();

            Assert.IsFalse(_session.IsNetworked);
            Assert.IsEmpty(_session.Players);
            Assert.IsNotNull(_session.EnsureLocalPlayer());
        }

        private void RemplirLaSession()
        {
            for (int i = 1; i <= GameSession.MaxPlayers; i++)
            {
                _session.TryAddPlayer($"p{i}", $"Joueur {i}", out _);
            }
        }

        private int CompteHotes()
        {
            int hotes = 0;

            foreach (SessionPlayer player in _session.Players)
            {
                if (player.IsHost)
                {
                    hotes++;
                }
            }

            return hotes;
        }
    }
}
