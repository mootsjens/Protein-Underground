using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Base;
using ProteinUnderground.Days;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.17: the starter lock-up, and older saves keeping the garage.</summary>
    public class HideoutTests
    {
        [Test]
        public void NewCrewGetsNoInstalledEquipmentOrFreeStorage()
        {
            var data = new SaveData();
            foreach (int id in new[] { 1, 2, 3, 4, 5, 6, 7, 20 })
                HideoutRules.KeepStarterFurniture(data,id,default,0);
            Assert.That(data.Upgrades,Is.Zero);
            Assert.That(data.Furniture,Is.Empty);
            Assert.That(HideoutRules.StarterUpgrade(3),Is.EqualTo(-1), "bed remains available");
        }

        [Test]
        public void ExistingCrewKeepsEquipmentAndCustomPositionsExactlyOnce()
        {
            var data = new SaveData { Version = 26, Upgrades = 1 << 3 };
            data.Furniture.Add(new FurnitureSave { Id = 2, X = 13, Z = -16, Yaw = 45 });
            for (int pass=0;pass<2;pass++)
                foreach (int id in new[] { 1, 2, 3, 4, 5, 6, 7, 20 })
                    HideoutRules.KeepStarterFurniture(data,id,new UnityEngine.Vector2(10,-12),90);
            Assert.That(data.Upgrades,Is.EqualTo((15 << 8) | (1 << 3)));
            Assert.That(data.Furniture.Count,Is.EqualTo(4));
            Assert.That(data.Furniture.Find(f => f.Id == 2).Yaw,Is.EqualTo(45));
            Assert.That(data.Furniture.Find(f => f.Id == 7).X,Is.EqualTo(10));
        }

        [Test]
        public void CurrentSaveKeepsBoxedBenchUnplaced()
        {
            var data = new SaveData { Upgrades = 1 << HideoutRules.BenchUpgrade };
            HideoutRules.KeepStarterFurniture(data,1,default,0);
            Assert.That(data.Furniture,Is.Empty);
            Assert.That(data.Upgrades,Is.EqualTo(1 << HideoutRules.BenchUpgrade));
        }

        const int k_Garage = 5;
        const int k_Table = 3;

        static readonly List<HideoutRules.LegacyPiece> k_Pieces = new List<HideoutRules.LegacyPiece>
        {
            new HideoutRules.LegacyPiece { Id = 1, X = 20.8f, Z = 3f, Yaw = 0f, RequiresUpgrade = -1 },
            new HideoutRules.LegacyPiece { Id = 2, X = 21.1f, Z = -0.8f, Yaw = 270f, RequiresUpgrade = -1 },
            new HideoutRules.LegacyPiece { Id = 5, X = 20.9f, Z = 5.6f, Yaw = 0f, RequiresUpgrade = k_Table },
        };

        [Test]
        public void OlderSaveWithProgress_KeepsTheGarage_LaidOutAsItWas()
        {
            var data = new SaveData { Version = 8, Reputation = 40, Upgrades = 1 << k_Table };
            Assert.That(HideoutRules.Migrate(data, k_Garage, k_Pieces), Is.True);
            Assert.That(data.Upgrades, Is.EqualTo((1 << k_Table) | (1 << k_Garage)), "the garage is added; nothing bought is lost");
            Assert.That(data.Furniture.ConvertAll(f => f.Id), Is.EquivalentTo(new[] { 1, 2, 5 }), "the folding table stands where the third spot was");
            var bench = data.Furniture.Find(f => f.Id == 1);
            Assert.That(bench.X, Is.EqualTo(20.8f));
            Assert.That(bench.Z, Is.EqualTo(3f));
        }

        [Test]
        public void OlderSave_WithoutTheThirdSpot_GetsNoTable()
        {
            var data = new SaveData { Version = 7, LoanPaidOff = true };
            Assert.That(HideoutRules.Migrate(data, k_Garage, k_Pieces), Is.True);
            Assert.That(data.Furniture.ConvertAll(f => f.Id), Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void OlderSave_KeepsPosesItAlreadyHad()
        {
            var data = new SaveData { Version = 8, Reputation = 5 };
            data.Furniture.Add(new FurnitureSave { Id = 1, X = 12f, Z = 1f, Yaw = 90f });
            HideoutRules.Migrate(data, k_Garage, k_Pieces);
            var bench = data.Furniture.Find(f => f.Id == 1);
            Assert.That(bench.X, Is.EqualTo(12f), "a bench the crew moved in 0.1.16 stays where they put it");
            Assert.That(data.Furniture.FindAll(f => f.Id == 1).Count, Is.EqualTo(1));
        }

        [Test]
        public void FreshOlderSave_StartsInTheLockUp()
        {
            var data = new SaveData { Version = 8 };
            data.Furniture.Add(new FurnitureSave { Id = 2, X = 20f, Z = 0f, Yaw = 0f });
            Assert.That(HideoutRules.Migrate(data, k_Garage, k_Pieces), Is.False);
            Assert.That(data.Upgrades, Is.Zero, "no garage without progress");
            Assert.That(data.Furniture, Is.Empty, "garage poses would put the fridge in a place the crew doesn't own");
        }

        [Test]
        public void CurrentSave_IsLeftAlone()
        {
            var data = new SaveData { Reputation = 300 };
            Assert.That(data.Version, Is.GreaterThanOrEqualTo(9));
            Assert.That(HideoutRules.Migrate(data, k_Garage, k_Pieces), Is.False);
            Assert.That(data.Upgrades, Is.Zero);
            Assert.That(data.Furniture, Is.Empty);
        }
    }
}
