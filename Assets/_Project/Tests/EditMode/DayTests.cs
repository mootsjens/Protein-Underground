using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class DayTests
    {
        DaySettings m_Settings;

        /// <summary>Game time for calendar day <paramref name="day"/> (Day 1 starts at 0) at an hour.</summary>
        static double At(int day, double hour) => day - 1 + hour / 24.0;

        [SetUp]
        public void SetUp() => m_Settings = ScriptableObject.CreateInstance<DaySettings>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Settings);

        // --- Curfew and the shape of a day ---

        [TestCase(20.98, false)]
        [TestCase(21.0, true)]
        [TestCase(23.5, true)]
        [TestCase(1.0, true)]
        [TestCase(6.99, true)]
        [TestCase(7.0, false)]
        [TestCase(12.0, false)]
        public void Curfew_RunsFromCurfewHourUntilWake(double hour, bool expected)
        {
            Assert.AreEqual(expected, DayRules.IsCurfew(At(3, hour), m_Settings));
        }

        [Test]
        public void Curfew_HourComesFromData()
        {
            m_Settings.CurfewHour = 19f;
            Assert.IsTrue(DayRules.IsCurfew(At(1, 19.5), m_Settings));
            Assert.IsFalse(DayRules.IsCurfew(At(1, 18.9), m_Settings));
        }

        [Test]
        public void GameDay_RunsFromWakeUntilTwoAtNight()
        {
            Assert.AreEqual(1, DayRules.GameDay(At(1, 7), m_Settings));
            Assert.AreEqual(1, DayRules.GameDay(At(1, 23.9), m_Settings));
            Assert.AreEqual(1, DayRules.GameDay(At(2, 1.9), m_Settings), "after midnight it is still day 1's night");
            Assert.AreEqual(2, DayRules.GameDay(At(2, 2.0), m_Settings));
        }

        [Test]
        public void EndOfDayAndNextWake()
        {
            Assert.AreEqual(At(2, 2), DayRules.EndOfDay(1, m_Settings), 1e-9);
            // Day 1 ends at 02:00 on calendar day 2; the morning after day 1 is 07:00 that day.
            var next = DayRules.NextWake(1, m_Settings);
            Assert.AreEqual(2, DayRules.GameDay(next, m_Settings), "waking up starts day 2");
            Assert.AreEqual(At(2, 7), next, 1e-9);
            Assert.AreEqual(7.0, DayRules.HourOfDay(next), 1e-6);
        }

        [Test]
        public void TheDayWaitsForAChaseButNotForEver()
        {
            Assert.IsFalse(DayRules.TimeIsUp(At(2, 1.9), 1, false, false, m_Settings), "too early");
            Assert.IsTrue(DayRules.TimeIsUp(At(2, 2.1), 1, false, false, m_Settings));
            Assert.IsFalse(DayRules.TimeIsUp(At(2, 2.1), 1, false, true, m_Settings), "running from the police");
            Assert.IsTrue(DayRules.TimeIsUp(At(2, 5.1), 1, false, true, m_Settings), "long enough");
            Assert.IsFalse(DayRules.TimeIsUp(At(2, 5.1), 1, true, true, m_Settings), "a search is always finished");
            Assert.Less(DayRules.EndOfDay(1, m_Settings) + m_Settings.ChaseOvertimeHours / 24.0, DayRules.NextWake(1, m_Settings), "over before breakfast");
        }

        [Test]
        public void AGameSavedAfterTwoStillBelongsToThatDay()
        {
            Assert.AreEqual(1, DayRules.GameDay(DayRules.SaveTime(At(2, 3.5), 1, m_Settings), m_Settings));
            Assert.AreEqual(At(1, 15), DayRules.SaveTime(At(1, 15), 1, m_Settings), 1e-9, "any other time is kept");
            Assert.AreEqual(At(2, 7), DayRules.SaveTime(At(2, 7), 2, m_Settings), 1e-9, "the next morning");
        }

        [TestCase(17.9, false)]
        [TestCase(18.0, true)]
        [TestCase(1.5, true)]
        [TestCase(8.0, false)]
        public void CanSleep_FromSleepHourUntilMorning(double hour, bool expected)
        {
            Assert.AreEqual(expected, DayRules.CanSleep(At(4, hour), m_Settings));
        }

        [Test]
        public void EveryoneInBed_IgnoresJailedButNeedsSomeone()
        {
            Assert.IsTrue(DayRules.EveryoneInBed(2, 2));
            Assert.IsFalse(DayRules.EveryoneInBed(2, 1));
            Assert.IsTrue(DayRules.EveryoneInBed(1, 1), "one free player, one jailed: the free one decides");
            Assert.IsFalse(DayRules.EveryoneInBed(0, 0), "nobody free: the clock ends the day");
        }

        [Test]
        public void SafePlaces_AreTheGarageAndTheJail()
        {
            Assert.IsTrue(DayRules.IsSafe(new Vector3(14f, 0f, 0f), m_Settings), "garage");
            Assert.IsTrue(DayRules.IsSafe(new Vector3(-52.5f, 0.1f, 46.5f), m_Settings), "jail cell");
            Assert.IsFalse(DayRules.IsSafe(new Vector3(0f, 0f, -64f), m_Settings), "checkpoint");
            Assert.IsFalse(DayRules.IsSafe(new Vector3(30f, 0f, 0f), m_Settings), "street outside the garage");
        }

        [Test]
        public void SpoiledBetween_CountsOnlyWhatWentOffInThatWindow()
        {
            var slots = new[]
            {
                ItemStack.Create(0, 4, At(1, 20)),  // spoils during the day
                ItemStack.Create(1, 2, At(2, 1)),   // spoils in the night, before the end
                ItemStack.Create(0, 3, At(1, 6)),   // already spoiled before the day started
                ItemStack.Create(1, 5, At(3, 0)),   // still fresh
                ItemStack.Empty,
            };
            Assert.AreEqual(6, DayRules.CountSpoiledBetween(slots, At(1, 7), At(2, 2)));
        }

        // --- End-of-day summary ---

        [Test]
        public void Ledger_SummarisesTheDay()
        {
            var ledger = new DayLedger();
            ledger.Open(3, At(3, 7), 20f, 10, 4);
            ledger.RecordCash(-60);  // stock from Edda
            ledger.RecordCash(45);   // a deal
            ledger.RecordCash(30);   // another deal
            ledger.RecordCash(-25);  // a fine
            ledger.RecordDeal();
            ledger.RecordDeal();
            ledger.RecordMissed();
            ledger.RecordArrest();

            var s = ledger.Close(true, 190, 34.5f, 13, 5, 7);

            Assert.AreEqual(3, s.Day);
            Assert.IsTrue(s.EndedBySleep);
            Assert.AreEqual(75, s.Earned);
            Assert.AreEqual(85, s.Spent);
            Assert.AreEqual(-10, s.Profit);
            Assert.AreEqual(190, s.CashAtEnd);
            Assert.AreEqual(2, s.Deals);
            Assert.AreEqual(1, s.Missed);
            Assert.AreEqual(7, s.Spoiled);
            Assert.AreEqual(20f, s.DistrictHeatStart);
            Assert.AreEqual(34.5f, s.DistrictHeatEnd);
            Assert.AreEqual(3, s.LoyaltyChange);
            Assert.AreEqual(1, s.NewCustomers);
            Assert.AreEqual(1, s.Arrests);
        }

        [Test]
        public void Ledger_OpenResetsTheTally()
        {
            var ledger = new DayLedger();
            ledger.Open(1, At(1, 7), 0f, 0, 2);
            ledger.RecordCash(100);
            ledger.RecordDeal();
            ledger.RecordArrest();
            ledger.Close(false, 100, 0f, 0, 2, 0);

            ledger.Open(2, At(2, 7), 5f, 0, 2);
            var s = ledger.Close(false, 100, 5f, -2, 2, 0);
            Assert.AreEqual(2, s.Day);
            Assert.AreEqual(0, s.Earned);
            Assert.AreEqual(0, s.Spent);
            Assert.AreEqual(0, s.Deals);
            Assert.AreEqual(0, s.Arrests);
            Assert.AreEqual(-2, s.LoyaltyChange);
            Assert.AreEqual(0, s.NewCustomers);
        }

        // --- Save and load ---

        static SaveData FullSave()
        {
            var data = new SaveData
            {
                SavedAtUtc = "2026-12-07T00:00:00Z",
                Time = At(4, 7),
                Cash = 345,
                DistrictHeat = 27.5f,
                VendorTrust = new List<int> { 3 },
                CoverStock = new List<int> { 6, 2 },
                CoverFlags = new List<float> { 12.5f, 0f },
            };
            data.Players.Add(new PlayerSave
            {
                Name = "Mats",
                Heat = 14f,
                Backpack = SaveRules.FromSlots(new[] { ItemStack.Create(0, 6, At(5, 3), 1), ItemStack.Empty, ItemStack.Create(1, 2, At(4, 20)) }),
            });
            data.Players.Add(new PlayerSave { Name = "Buddy", Heat = 60f, Jailed = true, ReleaseAt = At(4, 9) });
            data.Fridge = SaveRules.FromSlots(new[] { ItemStack.Create(1, 10, At(6, 12)), ItemStack.Empty });
            data.Customers.Add(new CustomerSave { Known = true, Loyalty = 4, Deals = 7, ReferralsGiven = 1 });
            data.Customers.Add(new CustomerSave { Known = false });
            return data;
        }

        [Test]
        public void Save_RoundTripKeepsEverything()
        {
            var original = FullSave();
            var json = SaveRules.ToJson(original);
            var loaded = SaveRules.FromJson(json);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(SaveData.CurrentVersion, loaded.Version);
            Assert.AreEqual(original.SavedAtUtc, loaded.SavedAtUtc);
            Assert.AreEqual(original.Time, loaded.Time, 1e-12);
            Assert.AreEqual(original.Cash, loaded.Cash);
            Assert.AreEqual(original.DistrictHeat, loaded.DistrictHeat);
            CollectionAssert.AreEqual(original.VendorTrust, loaded.VendorTrust);
            CollectionAssert.AreEqual(original.CoverStock, loaded.CoverStock);
            CollectionAssert.AreEqual(original.CoverFlags, loaded.CoverFlags);

            Assert.AreEqual(2, loaded.Players.Count);
            for (var i = 0; i < 2; i++)
            {
                var a = original.Players[i];
                var b = loaded.Players[i];
                Assert.AreEqual(a.Name, b.Name);
                Assert.AreEqual(a.Heat, b.Heat);
                Assert.AreEqual(a.Jailed, b.Jailed);
                Assert.AreEqual(a.ReleaseAt, b.ReleaseAt, 1e-12);
                AssertStacks(a.Backpack, b.Backpack);
            }
            AssertStacks(original.Fridge, loaded.Fridge);

            Assert.AreEqual(2, loaded.Customers.Count);
            for (var i = 0; i < 2; i++)
            {
                Assert.AreEqual(original.Customers[i].Known, loaded.Customers[i].Known);
                Assert.AreEqual(original.Customers[i].Loyalty, loaded.Customers[i].Loyalty);
                Assert.AreEqual(original.Customers[i].Deals, loaded.Customers[i].Deals);
                Assert.AreEqual(original.Customers[i].ReferralsGiven, loaded.Customers[i].ReferralsGiven);
            }

            // And back into a container, covers included.
            var backpack = SaveRules.ToSlots(loaded.Players[0].Backpack, 3);
            Assert.AreEqual(ItemStack.Create(0, 6, At(5, 3), 1), backpack[0]);
            Assert.IsTrue(backpack[1].IsEmpty);
            Assert.AreEqual(ItemStack.Create(1, 2, At(4, 20)), backpack[2]);
        }

        static void AssertStacks(List<StackSave> expected, List<StackSave> actual)
        {
            Assert.AreEqual(expected.Count, actual.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].Product, actual[i].Product, $"slot {i} product");
                Assert.AreEqual(expected[i].Quantity, actual[i].Quantity, $"slot {i} quantity");
                Assert.AreEqual(expected[i].SpoilAt, actual[i].SpoilAt, 1e-12, $"slot {i} spoil time");
                Assert.AreEqual(expected[i].Cover, actual[i].Cover, $"slot {i} cover");
            }
        }

        [Test]
        public void ToSlots_FitsTheContainer()
        {
            var saved = SaveRules.FromSlots(new[] { ItemStack.Create(0, 1, 2), ItemStack.Create(1, 2, 3), ItemStack.Create(0, 3, 4) });
            var smaller = SaveRules.ToSlots(saved, 2);
            Assert.AreEqual(2, smaller.Length);
            Assert.AreEqual(2, smaller[1].Quantity);
            var bigger = SaveRules.ToSlots(saved, 5);
            Assert.AreEqual(5, bigger.Length);
            Assert.IsTrue(bigger[4].IsEmpty);
            Assert.AreEqual(4, SaveRules.ToSlots(null, 4).Length);
        }

        [Test]
        public void ClaimPlayer_WithoutASave_GivesNothing()
        {
            var claimed = new HashSet<string>();
            Assert.IsNull(SaveRules.ClaimPlayer(null, "Lena", claimed), "a new game that was never saved");
            Assert.IsEmpty(claimed, "so Lena can still claim her things after leaving and coming back");
        }

        [Test]
        public void ClaimPlayer_MatchesByNameOnce()
        {
            var data = FullSave();
            var claimed = new HashSet<string>();
            var mats = SaveRules.ClaimPlayer(data, " mats ", claimed);
            Assert.IsNotNull(mats);
            Assert.AreEqual("Mats", mats.Name);
            Assert.IsNull(SaveRules.ClaimPlayer(data, "MATS", claimed), "a second player with the same name gets a fresh backpack");
            Assert.IsNull(SaveRules.ClaimPlayer(data, "Stranger", claimed), "unknown joiners start empty");
            Assert.IsNotNull(SaveRules.ClaimPlayer(data, "Buddy", claimed));
        }

        [Test]
        public void FromJson_RejectsBadOrFutureSaves()
        {
            Assert.IsNull(SaveRules.FromJson(null));
            Assert.IsNull(SaveRules.FromJson("   "));
            Assert.IsNull(SaveRules.FromJson("not json at all"));
            var future = FullSave();
            future.Version = SaveData.CurrentVersion + 1;
            Assert.IsNull(SaveRules.FromJson(SaveRules.ToJson(future)));
            var ancient = FullSave();
            ancient.Version = 0;
            Assert.IsNull(SaveRules.FromJson(SaveRules.ToJson(ancient)));
        }

        [Test]
        public void ClockFormat_WakeTimeShowsAsSevenSharp()
        {
            for (var day = 1; day < 40; day++)
                Assert.AreEqual($"Day {day + 1}  07:00", GameClock.Format(DayRules.NextWake(day, m_Settings)));
        }
    }

    public class SaveFileTests
    {
        string m_Directory;
        string m_Path;

        [SetUp]
        public void SetUp()
        {
            m_Directory = Path.Combine(Path.GetTempPath(), "ProteinUnderground-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Directory);
            m_Path = Path.Combine(m_Directory, SaveFile.FileName);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(m_Directory, recursive: true);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Read_RecoversPreviousSaveWhenPrimaryIsMissingOrCorrupt(bool missing)
        {
            Assert.IsNull(SaveFile.Read(m_Path));
            File.WriteAllText(m_Path, "{\"Version\":10,\"Cash\":100}");
            Assert.AreEqual(10, SaveFile.Read(m_Path).Version);
            SaveFile.Write(new SaveData { Cash = 250 }, m_Path);
            Assert.AreEqual(250, SaveFile.Read(m_Path).Cash);

            if (missing)
                File.Delete(m_Path);
            else
                File.WriteAllText(m_Path, "corrupt");

            Assert.AreEqual(100, SaveFile.Read(m_Path).Cash);
            SaveFile.Write(new SaveData { Cash = 300 }, m_Path);
            Assert.AreEqual(300, SaveFile.Read(m_Path).Cash);

            File.Delete(m_Path);
            Assert.AreEqual(100, SaveFile.Read(m_Path).Cash, "Saving after recovery should keep the good backup.");
        }

        [Test]
        public void Write_WaitsForAFileThatIsHeldForAMoment()
        {
            SaveFile.Write(new SaveData { Cash = 100 }, m_Path);
            var held = File.Open(m_Path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var letGo = System.Threading.Tasks.Task.Run(async () =>
            {
                await System.Threading.Tasks.Task.Delay(150);
                held.Dispose();
            });
            SaveFile.Write(new SaveData { Cash = 250 }, m_Path, 5000);
            letGo.Wait();
            Assert.AreEqual(250, SaveFile.Read(m_Path).Cash);
            Assert.IsEmpty(Directory.GetFiles(m_Directory, "*.tmp"));
        }

        [Test]
        public void Write_LockedPrimaryKeepsOldSaveAndAllowsRetry()
        {
            SaveFile.Write(new SaveData { Cash = 50 }, m_Path);
            SaveFile.Write(new SaveData { Cash = 100 }, m_Path);
            using (File.Open(m_Path, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => SaveFile.Write(new SaveData { Cash = 250 }, m_Path));

            Assert.AreEqual(100, SaveFile.Read(m_Path).Cash);
            Assert.IsEmpty(Directory.GetFiles(m_Directory, "*.tmp"));

            SaveFile.Write(new SaveData { Cash = 250 }, m_Path);
            Assert.AreEqual(250, SaveFile.Read(m_Path).Cash);
            File.Delete(m_Path);
            Assert.AreEqual(100, SaveFile.Read(m_Path).Cash);
        }
    }
}
