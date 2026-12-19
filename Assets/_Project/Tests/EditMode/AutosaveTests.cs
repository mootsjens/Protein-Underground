using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Autosave (save version 22): mid-day saves, where players stand, and the rules that stop quitting from helping.</summary>
    public class AutosaveTests
    {
        static readonly Bounds k_Jail = new Bounds(new Vector3(-47f, 2f, 41f), new Vector3(18f, 6f, 16f));

        static PlayerSave Saved(string name, Vector3 position, float yaw = 90f) => new PlayerSave
        {
            Name = name, Heat = 42f, Muscle = 0.3f, Anger = 0.1f, Look = 7,
            HasPosition = true, Position = position, Yaw = yaw,
            Bicycle = new Vector4(1f, 0f, 2f, 390f),
            Backpack = new List<StackSave> { new StackSave { Product = 0, Quantity = 6, Cover = 1, Grade = 2 }, new StackSave() },
        };

        [Test]
        public void NextAutosave_IsThreeHoursOfGameTimeLater()
        {
            Assert.AreEqual(1.25 + 3.0 / 24.0, SaveRules.NextAutosave(1.25, 3f), 1e-9);
        }

        [Test]
        public void NextAutosave_NeverWhenTurnedOff()
        {
            Assert.IsTrue(double.IsPositiveInfinity(SaveRules.NextAutosave(1.25, 0f)));
        }

        [Test]
        public void Autosave_WaitsDuringSearchesChasesAndRaids()
        {
            Assert.IsFalse(SaveRules.AutosaveBlocked(false, false, false));
            Assert.IsTrue(SaveRules.AutosaveBlocked(true, false, false), "someone is being searched");
            Assert.IsTrue(SaveRules.AutosaveBlocked(false, true, false), "someone is being chased");
            Assert.IsTrue(SaveRules.AutosaveBlocked(false, false, true), "a raid is on");
        }

        [Test]
        public void PlayerState_SurvivesTheSaveFile()
        {
            var data = new SaveData { Time = 2.5, Cash = 321 };
            data.Players.Add(Saved("Brock", new Vector3(12.5f, 0.2f, -30f)));
            data.SpecialOrders.Add(new SpecialOrderSave { Customer = 3, Product = 1, Quantity = 4, Price = 80, Spot = -2, Dust = 1, Peptides = 2, PeptidePrice = 30, WindowEnd = 2.6 });

            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));

            Assert.IsNotNull(loaded);
            Assert.AreEqual(2.5, loaded.Time, 1e-9);
            Assert.AreEqual(321, loaded.Cash);
            var p = loaded.Players[0];
            Assert.AreEqual("Brock", p.Name);
            Assert.IsTrue(p.HasPosition);
            Assert.AreEqual(new Vector3(12.5f, 0.2f, -30f), p.Position);
            Assert.AreEqual(90f, p.Yaw);
            Assert.AreEqual(42f, p.Heat);
            Assert.AreEqual(0.3f, p.Muscle);
            Assert.AreEqual(0.1f, p.Anger);
            Assert.AreEqual(7, p.Look);
            Assert.AreEqual(new Vector4(1f, 0f, 2f, 390f), p.Bicycle);
            Assert.AreEqual(6, p.Backpack[0].Quantity);
            Assert.AreEqual(2, p.Backpack[0].Grade);
            Assert.IsFalse(p.FledArrest);

            var order = loaded.SpecialOrders[0].ToOrder(9);
            Assert.AreEqual(9, order.Id);
            Assert.AreEqual(1, order.Dust);
            Assert.AreEqual(2, order.Peptides);
            Assert.AreEqual(30, order.PeptidePrice);
            Assert.IsTrue(order.IsDelivery);
            Assert.AreEqual(OrderState.Accepted, order.State);
        }

        [Test]
        public void OlderSave_HasNoPositions_SoEveryoneWakesAtTheirSpawn()
        {
            const string version21 = "{\"Version\":21,\"Time\":1.3,\"Cash\":50,\"Players\":[{\"Name\":\"Priya\",\"Heat\":5.0}]}";
            var loaded = SaveRules.FromJson(version21);

            Assert.IsNotNull(loaded);
            Assert.IsFalse(loaded.Players[0].HasPosition);
            Assert.IsFalse(loaded.Players[0].FledArrest);
            Assert.IsFalse(SaveRules.TryRestorePosition(loaded.Players[0], k_Jail, out _, out _));
        }

        [Test]
        public void ReturningPlayer_GoesBackWhereTheyStood()
        {
            var saved = Saved("Brock", new Vector3(10f, 0f, 10f), 45f);
            Assert.IsTrue(SaveRules.TryRestorePosition(saved, k_Jail, out var position, out var yaw));
            Assert.AreEqual(new Vector3(10f, 0f, 10f), position);
            Assert.AreEqual(45f, yaw);
        }

        [Test]
        public void ReturningPlayer_NeverAppearsInTheJailOrWhileJailed()
        {
            Assert.IsFalse(SaveRules.TryRestorePosition(Saved("A", k_Jail.center), k_Jail, out _, out _), "a spot in the jail");
            var jailed = Saved("B", new Vector3(10f, 0f, 10f));
            jailed.Jailed = true;
            Assert.IsFalse(SaveRules.TryRestorePosition(jailed, k_Jail, out _, out _), "in a cell");
            var fled = Saved("C", new Vector3(10f, 0f, 10f));
            fled.FledArrest = true;
            Assert.IsFalse(SaveRules.TryRestorePosition(fled, k_Jail, out _, out _), "left mid-search: arrested instead");
            Assert.IsFalse(SaveRules.TryRestorePosition(Saved("D", new Vector3(float.NaN, 0f, 0f)), k_Jail, out _, out _), "a broken spot");
        }

        [Test]
        public void UnknownPlayer_GetsNothing_AndSpawnsNormally()
        {
            var data = new SaveData();
            data.Players.Add(Saved("Brock", Vector3.one));
            var claimed = new HashSet<string>();

            Assert.IsNull(SaveRules.ClaimPlayer(data, "Somebody New", claimed));
            Assert.IsNotNull(SaveRules.ClaimPlayer(data, "brock", claimed), "names match whatever the case");
            Assert.IsNull(SaveRules.ClaimPlayer(data, "Brock", claimed), "only once per session");
        }

        [Test]
        public void FriendWhoLeaves_ReplacesTheirOlderState_AndCanClaimItAgain()
        {
            var data = new SaveData();
            data.Players.Add(Saved("Brock", Vector3.zero));
            data.Players.Add(Saved("Priya", Vector3.one));
            var claimed = new HashSet<string> { "brock" };

            var left = Saved("BROCK", new Vector3(5f, 0f, 5f));
            left.Heat = 80f;
            SaveRules.UpsertPlayer(data, left);
            claimed.Remove("brock"); // what the host does when they leave

            Assert.AreEqual(2, data.Players.Count);
            var back = SaveRules.ClaimPlayer(data, "Brock", claimed);
            Assert.AreEqual(80f, back.Heat, "quitting keeps the heat");
            Assert.AreEqual(new Vector3(5f, 0f, 5f), back.Position);
        }

        [Test]
        public void UpsertPlayer_AddsSomebodyNew()
        {
            var data = new SaveData();
            SaveRules.UpsertPlayer(data, Saved("Gary", Vector3.one));
            SaveRules.UpsertPlayer(data, new PlayerSave { Name = "  " });
            Assert.AreEqual(1, data.Players.Count);
        }
    }
}
