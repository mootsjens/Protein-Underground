using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Progress;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>The steroids story (the old book, Big Ron, the Professor) and cooking at the lab table.</summary>
    public class SteroidTests
    {
        const int k_Supplier = 2;

        static SteroidProgress Done() => new SteroidProgress
        {
            LoanPaid = true,
            Rank = k_Supplier,
            OwnsGarage = true,
            OwnsBlender = true,
            HasBrand = true,
            MapleHeightsOpen = true,
        };

        [Test]
        public void TheBookTurnsUpOnlyOnceTheFirstTwoChaptersAreDone()
        {
            Assert.IsTrue(SteroidRules.BookAvailable(Done(), k_Supplier));
            var p = Done(); p.LoanPaid = false;
            Assert.IsFalse(SteroidRules.BookAvailable(p, k_Supplier), "Ron still owed");
            p = Done(); p.OwnsGarage = false;
            Assert.IsFalse(SteroidRules.BookAvailable(p, k_Supplier), "no garage");
            p = Done(); p.OwnsBlender = false;
            Assert.IsFalse(SteroidRules.BookAvailable(p, k_Supplier), "no blender");
            p = Done(); p.HasBrand = false;
            Assert.IsFalse(SteroidRules.BookAvailable(p, k_Supplier), "no brand");
            p = Done(); p.Rank = k_Supplier - 1;
            Assert.IsFalse(SteroidRules.BookAvailable(p, k_Supplier), "not a Supplier yet");
            p = Done(); p.MapleHeightsOpen = false;
            Assert.IsFalse(SteroidRules.BookAvailable(p, k_Supplier), "Maple Heights shut");
        }

        [Test]
        public void TheStoryOnlyMovesForwardInOrder()
        {
            Assert.AreEqual(SteroidStep.None, SteroidRules.AfterReading(SteroidStep.None, false), "no book yet");
            Assert.AreEqual(SteroidStep.ReadBook, SteroidRules.AfterReading(SteroidStep.None, true));
            Assert.AreEqual(SteroidStep.AskedRon, SteroidRules.AfterReading(SteroidStep.AskedRon, true), "reading again changes nothing");
            Assert.AreEqual(SteroidStep.None, SteroidRules.AfterAskingRon(SteroidStep.None), "nothing to ask about yet");
            Assert.AreEqual(SteroidStep.AskedRon, SteroidRules.AfterAskingRon(SteroidStep.ReadBook));
            Assert.AreEqual(SteroidStep.AskedRon, SteroidRules.AfterAskingRon(SteroidStep.AskedRon));
        }

        [Test]
        public void TheProfessorOnlyDealsWithSomeoneRonSent()
        {
            Assert.IsFalse(SteroidRules.ChemistDeals(SteroidStep.None));
            Assert.IsFalse(SteroidRules.ChemistDeals(SteroidStep.ReadBook));
            Assert.IsTrue(SteroidRules.ChemistDeals(SteroidStep.AskedRon));
        }

        [Test]
        public void ABatchNeedsTheLabWheyAndSyringes()
        {
            Assert.AreEqual(CookResult.NoLab, SteroidRules.CanCook(false, 5, 5, 1, 2));
            Assert.AreEqual(CookResult.NoWhey, SteroidRules.CanCook(true, 0, 5, 1, 2));
            Assert.AreEqual(CookResult.NoSyringes, SteroidRules.CanCook(true, 1, 1, 1, 2));
            Assert.AreEqual(CookResult.Ok, SteroidRules.CanCook(true, 1, 2, 1, 2));
        }

        [Test]
        public void SavedStepsAreCleaned()
        {
            Assert.AreEqual(SteroidStep.None, SteroidRules.Clean(-3));
            Assert.AreEqual(SteroidStep.ReadBook, SteroidRules.Clean(1));
            Assert.AreEqual(SteroidStep.AskedRon, SteroidRules.Clean(99));
        }

        [Test]
        public void TheLabIsNotInTheBoltAndBrickCatalogue()
        {
            var lab = ScriptableObject.CreateInstance<UpgradeDefinition>();
            lab.Cost = 10;
            lab.SoldElsewhere = true;
            lab.Effect = UpgradeEffect.Lab;
            lab.Kind = CatalogueKind.Furniture;
            var upgrades = new List<UpgradeDefinition> { lab };
            Assert.AreEqual(UpgradeResult.Unknown, ProgressRules.CanBuy(upgrades, 0, 0, 5, true, 1000));
            // Once the Professor sells it, it counts like any owned upgrade.
            Assert.IsTrue(ProgressRules.Has(ProgressRules.WithUpgrade(0, 0), upgrades, UpgradeEffect.Lab));
            Object.DestroyImmediate(lab);
        }

        [Test]
        public void TheStepIsSaved()
        {
            var data = new SaveData { SteroidStep = (int)SteroidStep.AskedRon };
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.AreEqual((int)SteroidStep.AskedRon, loaded.SteroidStep);
            Assert.That(SaveData.CurrentVersion, Is.GreaterThanOrEqualTo(20));
        }

        [Test]
        public void TheGamesData_HasSteroidsSyringesAndTheLabInPlace()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>("Assets/_Project/Data/ProductCatalog.asset");
            var progress = AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset");
            Assert.That(catalog.Get(21).Id, Is.EqualTo("peptides"), "saves store positions: the old products stay put");
            Assert.That(catalog.Get(22), Is.EqualTo(progress.Steroids));
            Assert.That(catalog.Get(23), Is.EqualTo(progress.Syringes));
            Assert.That(progress.Steroids.IsContraband, Is.True);
            Assert.That(progress.Syringes.IsContraband, Is.False);
            Assert.That(progress.Upgrades[7], Is.EqualTo(progress.Lab), "saves store positions: newer upgrades go after the lab");
            Assert.That(progress.Lab.Effect, Is.EqualTo(UpgradeEffect.Lab));
            Assert.That(progress.Lab.Kind, Is.EqualTo(CatalogueKind.Furniture));
            Assert.That(progress.Lab.SoldElsewhere, Is.True);
        }

        [Test]
        public void Signs_DontShowThroughWalls()
        {
            var parent = new GameObject("Sign test");
            try
            {
                // The lettering is part of the models now, so ask the library and the crate themselves.
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
                var settings = ScriptableObject.CreateInstance<ProgressSettings>();
                foreach (var build in new[] { "BuildBook", "BuildChemist" })
                    typeof(SteroidWorld).GetMethod(build, any).Invoke(null, new object[] { parent.transform, settings });
                var signs = parent.GetComponentsInChildren<World.StreetPiece>(true);
                Assert.That(signs.Length, Is.EqualTo(3));
                foreach (var sign in signs)
                {
                    typeof(World.GeneratedModel).GetMethod("RebuildModel", any).Invoke(sign, null);
                    var drawn = sign.GetComponentsInChildren<MeshRenderer>(true);
                    Assert.That(drawn, Is.Not.Empty, sign.name);
                    foreach (var renderer in drawn)
                    {
                        var paint = renderer.sharedMaterial;
                        if (renderer.GetComponent<TextMesh>())
                            Assert.That(paint.shader.name, Is.EqualTo("ProteinUnderground/WorldText"), renderer.name);
                        // Drawn in front of everything is what a sign must never be.
                        Assert.That(paint.shader.name, Does.Not.Contain("GUI/"), renderer.name);
                        Assert.That(paint.renderQueue, Is.LessThan(4000), renderer.name);
                        if (paint.HasProperty("_ZTest"))
                            Assert.That(paint.GetFloat("_ZTest"), Is.EqualTo((float)UnityEngine.Rendering.CompareFunction.LessEqual), renderer.name);
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(parent); }
        }
    }
}
