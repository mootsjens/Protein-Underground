using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Raids;
using ProteinUnderground.Regime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Tests
{
    /// <summary>Minister Basil Thyme runs the town, as at the end of the intro film.</summary>
    public class MinisterTests
    {
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/{path}");

        [Test]
        public void DecreesAndRaids_ComeFromTheSameMinister()
        {
            var regime = Load<RegimeSettings>("Data/Regime/RegimeSettings.asset");
            var raids = Load<RaidSettings>("Data/Raids/RaidSettings.asset");
            Assert.That(regime.MinisterName, Is.EqualTo("Minister Basil Thyme"));
            Assert.That(raids.MinisterName, Is.EqualTo(regime.MinisterName), "his texts share one chat on the phone");
        }

        [Test]
        public void TheBroadcastPanel_HasRoomForHisPortrait()
        {
            var panel = Load<VisualTreeAsset>("UI/Regime.uxml").CloneTree();
            Assert.That(panel.Q("broadcastPortrait"), Is.Not.Null);
            Assert.That(panel.Q<Label>("broadcastName").text, Is.EqualTo("Minister Basil Thyme"));
        }

        [Test]
        public void ARepealText_DoesNotSayCitizensTwice()
        {
            // The text on the phone starts with "Citizens." (RegimeDirector.RepealBroadcastRpc).
            foreach (var decree in Load<RegimeSettings>("Data/Regime/RegimeSettings.asset").Decrees)
                Assert.That(RepealRules.PlanFor(decree).Broadcast, Does.Not.StartWith("Citizens"), decree.DisplayName);
        }

        [Test]
        public void NobodyMentionsTheChancellor()
        {
            var files = new[] { "Data", "Scripts", "UI" }
                .SelectMany(folder => Directory.EnumerateFiles($"Assets/_Project/{folder}", "*.*", SearchOption.AllDirectories))
                .Where(file => file.EndsWith(".asset") || file.EndsWith(".cs") || file.EndsWith(".uxml"));
            var found = new List<string>();
            foreach (var file in files)
            {
                if (File.ReadAllText(file).IndexOf("chancellor", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    found.Add(file);
            }
            Assert.That(found, Is.Empty);
        }
    }
}
