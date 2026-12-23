using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Snitch boxes and block wardens.</summary>
    public class SnitchTests
    {
        readonly SnitchSettings m_Settings = new SnitchSettings();

        [Test]
        public void Boxes_GoBesideShopDoors_SpreadOut()
        {
            var doors = new List<Doorway>
            {
                new Doorway(new Vector3(0f, 0f, 0f), Vector3.forward, false),
                new Doorway(new Vector3(5f, 0f, 0f), Vector3.forward, false),   // too close to the first
                new Doorway(new Vector3(40f, 0f, 0f), Vector3.forward, true),   // a home
                new Doorway(new Vector3(60f, 0f, 0f), Vector3.back, false),
            };
            var sites = SnitchRules.ChooseBoxSites(doors, 6, 22f);
            Assert.AreEqual(2, sites.Count);
            Assert.Less(sites[0].Position.magnitude, 3f, "the middle of town comes first");
            Assert.Greater(sites[1].Position.x, 55f);
            Assert.AreEqual(Vector3.back, sites[1].Forward);
        }

        [Test]
        public void Boxes_AreUpWhileADecreeIsInForceAndTheyAreNotSmashed()
        {
            Assert.IsTrue(SnitchRules.BoxUp(true, 0, 5));
            Assert.IsFalse(SnitchRules.BoxUp(false, 0, 5), "no decrees");
            Assert.IsFalse(SnitchRules.BoxUp(true, 6, 5), "smashed");
            Assert.IsTrue(SnitchRules.BoxUp(true, 6, 6), "back the next day");
        }

        [Test]
        public void OnlyCitizensWhoDislikeTheCrew_PostTips()
        {
            Assert.IsFalse(SnitchRules.WantsToTip(false, 10f, 1f, true, 0, 0, 0f, m_Settings), "they like you");
            Assert.IsFalse(SnitchRules.WantsToTip(false, -10f, 1f, false, 0, 0, 0f, m_Settings), "they didn't see anyone");
            Assert.IsFalse(SnitchRules.WantsToTip(true, -30f, 1f, true, 1, 2, 0f, m_Settings), "posted one recently");
            Assert.IsTrue(SnitchRules.WantsToTip(false, -10f, 1f, true, 0, 0, 0.2f, m_Settings), "wary and loyal");
            Assert.IsFalse(SnitchRules.WantsToTip(false, -10f, 0f, true, 0, 0, 0f, m_Settings), "hates the regime");
            Assert.IsTrue(SnitchRules.WantsToTip(true, 0f, 0.5f, true, 0, 0, 0.2f, m_Settings), "upset doubles the chance");
        }

        [Test]
        public void CustomersWhoDislikeTheCrew_TipAboutDealsTheySee()
        {
            Assert.IsTrue(SnitchRules.WitnessTips(false, -10f, true, false, true, 0, 0, 0.5f, m_Settings), "wary and saw it");
            Assert.IsTrue(SnitchRules.WitnessTips(true, 0f, true, false, true, 0, 0, 0.5f, m_Settings), "upset");
            Assert.IsFalse(SnitchRules.WitnessTips(false, 10f, true, false, true, 0, 0, 0f, m_Settings), "they like you");
            Assert.IsFalse(SnitchRules.WitnessTips(true, -30f, false, false, true, 0, 0, 0f, m_Settings), "didn't see it");
            Assert.IsFalse(SnitchRules.WitnessTips(true, -30f, true, true, true, 0, 0, 0f, m_Settings), "their own deal");
            Assert.IsFalse(SnitchRules.WitnessTips(true, -30f, true, false, false, 0, 0, 0f, m_Settings), "busy: meeting, runner job or rage");
            Assert.IsFalse(SnitchRules.WitnessTips(true, -30f, true, false, true, 1, 2, 0f, m_Settings), "posted one lately");
            Assert.IsFalse(SnitchRules.WitnessTips(true, -30f, true, false, true, 0, 0, 0.95f, m_Settings), "the chance");
        }

        [Test]
        public void TrueBelievers_ReportEveryOffer()
        {
            var street = ScriptableObject.CreateInstance<StreetSaleSettings>();
            try
            {
                var target = new OfferTarget { Likes = true, Budget = 1000, RegimeLoyalty = 0f, Relationship = 0.4f, AlwaysReports = true };
                foreach (var tier in new[] { PriceTier.Cheap, PriceTier.Fair, PriceTier.Greedy })
                    for (var roll = 0f; roll <= 1f; roll += 0.25f)
                        Assert.AreEqual(OfferOutcome.Reported, StreetSaleRules.Resolve(target, tier, 1, false, roll, 1f - roll, street));
            }
            finally { Object.DestroyImmediate(street); }
        }

        [Test]
        public void TrueBelievers_AlwaysHaveSomethingToShout()
        {
            for (var i = -2; i < 20; i++)
            {
                Assert.IsNotEmpty(SnitchRules.Outrage(i, true));
                Assert.AreNotEqual(SnitchRules.Outrage(i, true), SnitchRules.Outrage(i, false));
            }
        }

        [Test]
        public void TheVegansInTown_AllSnitch_AndLookThePart()
        {
            var roster = UnityEditor.AssetDatabase.LoadAssetAtPath<CitizenRoster>("Assets/_Project/Data/CitizenRoster.asset");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Burrows.unity");
            try
            {
                var believers = 0;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var npc in root.GetComponentsInChildren<CitizenNpc>(true))
                {
                    var profile = roster.Get(npc.CitizenIndex);
                    Assert.IsNotNull(profile, npc.name);
                    if (!profile.AlwaysSnitches)
                        continue;
                    believers++;
                    Assert.IsEmpty(profile.Likes, profile.DisplayName);
                    var look = npc.GetComponent<ModularNpc>();
                    Assert.IsTrue(look.appearance.scrawny, profile.DisplayName);
                    Assert.AreEqual(0f, look.muscle, profile.DisplayName);
                    Color.RGBToHSV(look.appearance.hairColour, out _, out var saturation, out var value);
                    Assert.Greater(saturation * value, 0.55f, profile.DisplayName + "'s hair is dyed");
                }
                Assert.AreEqual(6, believers);
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void NearestBox_SkipsSmashedOnes()
        {
            var sites = new List<BoxSite> { new BoxSite(Vector3.zero, Vector3.forward), new BoxSite(new Vector3(30f, 0f, 0f), Vector3.forward) };
            Assert.AreEqual(0, SnitchRules.NearestBox(sites, new List<bool> { true, true }, new Vector3(5f, 0f, 0f)));
            Assert.AreEqual(1, SnitchRules.NearestBox(sites, new List<bool> { false, true }, new Vector3(5f, 0f, 0f)));
            Assert.AreEqual(-1, SnitchRules.NearestBox(sites, new List<bool> { false, false }, Vector3.zero));
        }

        [Test]
        public void SmashingABox_LosesTheTipsInIt()
        {
            var tips = new List<SnitchTip> { new SnitchTip { Box = 1 }, new SnitchTip { Box = 2 }, new SnitchTip { Box = 1 }, new SnitchTip { Box = -1 } };
            Assert.AreEqual(2, SnitchRules.DropTipsIn(tips, 1));
            Assert.AreEqual(2, tips.Count);
            Assert.AreEqual(0, SnitchRules.DropTipsIn(tips, -1), "a phoned-in tip can't be smashed");
        }

        [Test]
        public void Tips_AreCollectedAfterAFewHours()
        {
            Assert.AreEqual(3.0 + 2.0 / 24.0, SnitchRules.CollectAt(3.0, m_Settings), 1e-9);
        }

        [Test]
        public void Wardens_AreTheMostLoyal_OnePerStreet()
        {
            var loyalty = new List<float> { 0.9f, 0.95f, 0.2f, 0.7f, 0.8f };
            var homes = new List<Vector3?> { new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(100f, 0f, 0f), new Vector3(100f, 0f, 0f), null };
            var wardens = SnitchRules.ChooseWardens(loyalty, homes, 3, 0.5f, 30f);
            CollectionAssert.AreEqual(new[] { 1, 3 }, wardens, "0 lives next to 1; 2 isn't loyal; 4 has no home");
        }

        [Test]
        public void WardensWatch_OnlyWhileHomeWithTheLightOn()
        {
            Assert.IsTrue(SnitchRules.LightOn(true, 20f, m_Settings));
            Assert.IsFalse(SnitchRules.LightOn(false, 20f, m_Settings), "out");
            Assert.IsFalse(SnitchRules.LightOn(true, 2f, m_Settings), "asleep");
        }

        [Test]
        public void WardensLookAway_WhenFriendlyOrPaid()
        {
            Assert.IsFalse(SnitchRules.LooksAway(false, 0, 5));
            Assert.IsTrue(SnitchRules.LooksAway(true, 0, 5));
            Assert.IsTrue(SnitchRules.LooksAway(false, 6, 5));
        }

        [Test]
        public void SnitchState_SurvivesASave()
        {
            var data = new SaveData();
            data.SnitchTips.Add(new SnitchTip { Box = 2, Player = "Mats", CollectAt = 4.5, Heat = 12f, Warden = true, Customer = true });
            data.SnitchBoxesDownUntil.Add(7.25);
            data.WardenBribes.Add(new WardenBribeSave { Citizen = 3, Until = 9 });
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual("Mats", back.SnitchTips[0].Player);
            Assert.IsTrue(back.SnitchTips[0].Warden);
            Assert.IsTrue(back.SnitchTips[0].Customer);
            Assert.AreEqual(7.25, back.SnitchBoxesDownUntil[0]);
            Assert.AreEqual(3, back.WardenBribes[0].Citizen);
            var old = JsonUtility.FromJson<SaveData>("{\"Version\":24}");
            Assert.IsNotNull(old.SnitchTips, "older saves load with no tips");
        }
    }
}
