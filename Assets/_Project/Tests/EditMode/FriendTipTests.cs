using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Reporting a crew member at a snitch box.</summary>
    public class FriendTipTests
    {
        readonly SnitchSettings m_Settings = new SnitchSettings();

        [Test]
        public void Snitching_AlwaysRaisesTheCrewsHeat()
        {
            Assert.Greater(m_Settings.FriendHeat, m_Settings.FriendRelief, "or friends could pass heat back and forth to lose it");
        }

        [Test]
        public void Check_SaysWhyNot()
        {
            Assert.AreEqual(FriendTipResult.Posted, FriendTipRules.Check(true, true, false, false, true, false, false, true));
            Assert.AreEqual(FriendTipResult.SwitchedOff, FriendTipRules.Check(false, true, false, false, true, false, false, true));
            Assert.AreEqual(FriendTipResult.TooFar, FriendTipRules.Check(true, false, false, false, true, false, false, true));
            Assert.AreEqual(FriendTipResult.Busy, FriendTipRules.Check(true, true, true, false, true, false, false, true));
            Assert.AreEqual(FriendTipResult.UsedToday, FriendTipRules.Check(true, true, false, true, true, false, false, true));
            Assert.AreEqual(FriendTipResult.NotFound, FriendTipRules.Check(true, true, false, false, false, false, false, true));
            Assert.AreEqual(FriendTipResult.InJail, FriendTipRules.Check(true, true, false, false, true, true, false, true));
            Assert.AreEqual(FriendTipResult.SameName, FriendTipRules.Check(true, true, false, false, true, false, true, true));
            Assert.AreEqual(FriendTipResult.NoPhoto, FriendTipRules.Check(true, true, false, false, true, false, false, false));
        }

        [Test]
        public void OneTipADay()
        {
            Assert.IsFalse(FriendTipRules.UsedToday(0, 1), "never snitched");
            Assert.IsTrue(FriendTipRules.UsedToday(3, 3));
            Assert.IsFalse(FriendTipRules.UsedToday(3, 4), "a new day");
        }

        [Test]
        public void TheClockStartsWithTheWarning_AndWaitsForThemToBeFree()
        {
            Assert.AreEqual(FriendTipStep.Hold, FriendTipRules.Step(false, true, 5.0, 4.0), "away or in a cell");
            Assert.AreEqual(FriendTipStep.Warn, FriendTipRules.Step(true, false, 5.0, 0.0), "never collected without a warning");
            Assert.AreEqual(FriendTipStep.Wait, FriendTipRules.Step(true, true, 5.0, 5.1));
            Assert.AreEqual(FriendTipStep.Collect, FriendTipRules.Step(true, true, 5.1, 5.1));
        }

        [Test]
        public void TheyHaveAboutAMinute()
        {
            Assert.AreEqual(60, FriendTipRules.SecondsToReach(m_Settings, 1200f), 5);
            Assert.AreEqual(3.0 + m_Settings.FriendCollectHours / 24.0, FriendTipRules.CollectAt(3.0, m_Settings), 1e-9);
        }

        [Test]
        public void OnlyNotesAboutYou_InThatBox_ShowTheirHandwriting()
        {
            var tips = new List<SnitchTip>
            {
                new SnitchTip { Box = 1, Player = "Mats", Author = "Priya" },
                new SnitchTip { Box = 1, Player = "mats", Author = "priya" },   // the same two again
                new SnitchTip { Box = 1, Player = "Mats", Author = "Joe" },
                new SnitchTip { Box = 2, Player = "Mats", Author = "Kim" },     // another box
                new SnitchTip { Box = 1, Player = "Joe", Author = "Kim" },      // about somebody else
                new SnitchTip { Box = 1, Player = "Mats" },                     // a citizen's tip
            };
            CollectionAssert.AreEqual(new[] { "Priya", "Joe" }, FriendTipRules.AuthorsAbout(tips, 1, "Mats"));
            Assert.IsEmpty(FriendTipRules.AuthorsAbout(tips, 1, "Priya"));
        }

        [Test]
        public void Watched_WearsOff()
        {
            Assert.AreEqual(m_Settings.WatchedMultiplier, FriendTipRules.WatchMultiplier(4.0, 3.5, m_Settings));
            Assert.AreEqual(1f, FriendTipRules.WatchMultiplier(4.0, 4.0, m_Settings));
        }

        [Test]
        public void Summary_CountsEachSnitchOnce_AndStartsAgainTheNextDay()
        {
            var ledger = new DayLedger();
            ledger.Open(1, 0.3, 0f, 0, 0);
            ledger.RecordModelCitizen("Priya");
            ledger.RecordModelCitizen("priya");
            ledger.RecordModelCitizen("Joe");
            Assert.AreEqual(2, ledger.Close(true, 0, 0f, 0, 0, 0).ModelCitizens);
            ledger.Open(2, 1.3, 0f, 0, 0);
            Assert.AreEqual(0, ledger.Close(true, 0, 0f, 0, 0, 0).ModelCitizens);
        }

        [Test]
        public void FriendTips_SurviveASave_ButWarnAgain()
        {
            var data = new SaveData { FriendsCanSnitch = false };
            data.SnitchTips.Add(new SnitchTip { Box = 2, Player = "Mats", Author = "Priya", Heat = 35f, Warned = true });
            data.CrewSnitching.Add(new CrewSnitchRecord { Player = "Priya", LastTipDay = 4, WatchedUntil = 5.5 });
            var back = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.IsFalse(back.FriendsCanSnitch);
            Assert.IsTrue(back.SnitchTips[0].IsFriendTip);
            Assert.AreEqual("Priya", back.SnitchTips[0].Author);
            Assert.IsFalse(back.SnitchTips[0].Warned, "they get a fresh warning and the full time");
            Assert.AreEqual(4, back.CrewSnitching[0].LastTipDay);
            Assert.AreEqual(5.5, back.CrewSnitching[0].WatchedUntil);
        }

        [Test]
        public void OlderSaves_HaveItOn_AndTheirTipsAreCitizens()
        {
            var old = SaveRules.FromJson("{\"Version\":29,\"SnitchTips\":[{\"Box\":1,\"Player\":\"Mats\",\"Heat\":12.0}]}");
            Assert.IsTrue(old.FriendsCanSnitch);
            Assert.IsFalse(old.SnitchTips[0].IsFriendTip);
            Assert.IsNotNull(old.CrewSnitching);
        }
    }
}
