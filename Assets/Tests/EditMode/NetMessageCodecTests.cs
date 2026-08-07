using System;
using Donjon.Core.Net;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Ce que le canal écrit doit se relire à l'identique, et un envoi groupé doit rendre ses
    /// messages dans l'ordre où ils y ont été posés.
    ///
    /// Ces essais valent pour tout le chantier multijoueur : c'est le seul endroit où l'on peut
    /// vérifier sans deux machines que deux joueurs liront la même chose. Le reste — qu'un rat meure
    /// au même instant chez les deux — ne s'observe qu'à l'écran.
    /// </summary>
    public class NetMessageCodecTests
    {
        [Test]
        public void Ecriture_puis_lecture_rendent_les_memes_valeurs()
        {
            byte[] buffer = new byte[64];
            NetWriter writer = new NetWriter(buffer);

            writer.WriteByte(200);
            writer.WriteBool(true);
            writer.WriteShort(-12345);
            writer.WriteUShort(54321);
            writer.WriteInt(-1234567);
            writer.WriteUInt(4000000000u);
            writer.WriteFloat(3.5f);
            writer.WriteQuantized(42.75f, 100f);
            writer.WriteObjectId(987654u);

            Assert.IsFalse(writer.HasOverflowed);

            NetReader reader = new NetReader(buffer, 0, writer.Position);

            Assert.AreEqual(200, reader.ReadByte());
            Assert.IsTrue(reader.ReadBool());
            Assert.AreEqual(-12345, reader.ReadShort());
            Assert.AreEqual(54321, reader.ReadUShort());
            Assert.AreEqual(-1234567, reader.ReadInt());
            Assert.AreEqual(4000000000u, reader.ReadUInt());
            Assert.AreEqual(3.5f, reader.ReadFloat());
            Assert.AreEqual(42.75f, reader.ReadQuantized(100f), 0.005f);
            Assert.AreEqual(987654u, reader.ReadObjectId());

            Assert.IsTrue(reader.IsIntact, "Une lecture exacte ne doit rien abîmer.");
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void Une_lecture_au_dela_du_message_rompt_au_lieu_de_deborder()
        {
            byte[] buffer = new byte[4];
            NetWriter writer = new NetWriter(buffer);
            writer.WriteUShort(7);

            NetReader reader = new NetReader(buffer, 0, writer.Position);

            Assert.AreEqual(7, reader.ReadUShort());

            reader.ReadInt();

            Assert.IsFalse(reader.IsIntact, "Un message tronqué doit se signaler, pas se laisser lire.");
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void Une_ecriture_plus_longue_que_le_tampon_se_signale()
        {
            NetWriter writer = new NetWriter(new byte[3]);

            writer.WriteInt(1);

            Assert.IsTrue(writer.HasOverflowed);
        }

        /// <summary>
        /// Le critère du groupement : vingt messages produits dans le même pas tiennent dans un seul
        /// envoi, et en ressortent tous, dans l'ordre, avec leur auteur et leur cible.
        /// </summary>
        [Test]
        public void Vingt_messages_groupes_se_relisent_tous_dans_l_ordre()
        {
            const int Count = 20;

            byte[] packet = new byte[1200];
            NetWriter writer = new NetWriter(packet);
            byte[] payload = new byte[2];

            for (int i = 0; i < Count; i++)
            {
                NetWriter body = new NetWriter(payload);
                body.WriteUShort((ushort)(1000 + i));

                new NetMessage(
                        NetMessageKind.EtatEnnemi,
                        i,
                        (uint)(500 + i),
                        new ArraySegment<byte>(payload, 0, body.Position))
                    .Write(ref writer);
            }

            Assert.IsFalse(writer.HasOverflowed, "Vingt messages doivent tenir dans un paquet.");

            NetReader reader = new NetReader(packet, 0, writer.Position);

            for (int i = 0; i < Count; i++)
            {
                Assert.IsTrue(NetMessage.TryRead(ref reader, out NetMessage message), $"Message {i} manquant.");
                Assert.AreEqual(NetMessageKind.EtatEnnemi, message.Kind);
                Assert.AreEqual(i, message.AuthorId);
                Assert.AreEqual((uint)(500 + i), message.TargetId);

                NetReader body = message.OpenPayload();
                Assert.AreEqual(1000 + i, body.ReadUShort(), "L'ordre de production doit être celui de lecture.");
            }

            Assert.IsFalse(NetMessage.TryRead(ref reader, out NetMessage _), "Le paquet doit être épuisé.");
        }

        [Test]
        public void Un_paquet_tronque_ne_fait_perdre_que_sa_fin()
        {
            byte[] packet = new byte[64];
            NetWriter writer = new NetWriter(packet);
            byte[] payload = new byte[1];

            new NetMessage(NetMessageKind.Graine, 3, 11u, new ArraySegment<byte>(payload, 0, 1)).Write(ref writer);
            new NetMessage(NetMessageKind.Graine, 4, 12u, new ArraySegment<byte>(payload, 0, 1)).Write(ref writer);

            // Le paquet est coupé au milieu du second message.
            NetReader reader = new NetReader(packet, 0, writer.Position - 4);

            Assert.IsTrue(NetMessage.TryRead(ref reader, out NetMessage first));
            Assert.AreEqual(3, first.AuthorId);
            Assert.IsFalse(NetMessage.TryRead(ref reader, out NetMessage _));
        }

        [Test]
        public void L_auteur_reecrit_remplace_celui_que_le_message_declare()
        {
            NetMessage claimed = new NetMessage(NetMessageKind.GesteAvatar, 99, 0u, default);

            Assert.AreEqual(7, claimed.SignedBy(7).AuthorId);
            Assert.AreEqual(NetMessageKind.GesteAvatar, claimed.SignedBy(7).Kind);
        }
    }
}
