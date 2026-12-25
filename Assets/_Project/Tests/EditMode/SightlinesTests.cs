using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Who can be left out of the picture because a wall hides them, and which of their parts are too small to see.</summary>
    public class SightlinesTests
    {
        static readonly Vector3 k_Eye = new(0f, 1.6f, 0f);
        // A town wall across the view, 20 m away, with a gate 12 m wide in the middle.
        static readonly List<SolidBox> k_Town = new()
        {
            new SolidBox(new Vector3(-36f, 3f, 20f), new Vector3(60f, 6f, 1f), 0f),
            new SolidBox(new Vector3(36f, 3f, 20f), new Vector3(60f, 6f, 1f), 0f),
        };
        readonly Vector3[] m_Corners = new Vector3[Sightlines.Corners];

        bool Hidden(Vector3 eye, Vector3 feet, List<SolidBox> boxes, Vector3? sun = null)
        {
            var last = -1;
            return Sightlines.Hidden(eye, m_Corners, Sightlines.Outline(feet, sun, m_Corners), boxes, ref last);
        }

        [Test]
        public void BehindTheWall_YouAreHidden_AndInTheGateYouAreNot()
        {
            Assert.That(Hidden(k_Eye, new Vector3(40f, 0f, 40f), k_Town), Is.True);
            Assert.That(Hidden(k_Eye, new Vector3(0f, 0f, 40f), k_Town), Is.False, "seen through the gate");
            Assert.That(Hidden(k_Eye, new Vector3(12.5f, 0f, 40f), k_Town), Is.False, "half behind the gate post");
            Assert.That(Hidden(k_Eye, new Vector3(40f, 0f, 10f), k_Town), Is.False, "on this side");
        }

        [Test]
        public void FromARoof_YouLookOverTheWall()
        {
            var feet = new Vector3(40f, 0f, 60f);
            Assert.That(Hidden(k_Eye, feet, k_Town), Is.True);
            Assert.That(Hidden(new Vector3(0f, 12f, 0f), feet, k_Town), Is.False);
        }

        [Test]
        public void ACameraInsideAWall_HidesNobody()
        {
            Assert.That(Hidden(new Vector3(40f, 1.6f, 20f), new Vector3(40f, 0f, 40f), k_Town), Is.False);
        }

        [Test]
        public void TwoWallsThatEachHideHalf_HideNobody()
        {
            var boxes = new List<SolidBox>
            {
                new(new Vector3(-5f, 3f, 20f), new Vector3(10f, 6f, 1f), 0f),
                new(new Vector3(5f, 3f, 20f), new Vector3(10f, 6f, 1f), 0f),
            };
            Assert.That(Hidden(k_Eye, new Vector3(0f, 0f, 40f), boxes), Is.False);
        }

        [Test]
        public void ATurnedHouse_HidesWhereItReallyStands()
        {
            var feet = new Vector3(0f, 0f, 60f);
            var along = new List<SolidBox> { new(new Vector3(9f, 4f, 20f), new Vector3(30f, 8f, 6f), 0f) };
            var turned = new List<SolidBox> { new(new Vector3(9f, 4f, 20f), new Vector3(30f, 8f, 6f), 90f) };
            Assert.That(Hidden(k_Eye, feet, along), Is.True);
            Assert.That(Hidden(k_Eye, feet, turned), Is.False);
        }

        [Test]
        public void ALongShadowThatReachesIntoView_KeepsThemDrawn()
        {
            var feet = new Vector3(12f, 0f, 24.5f);
            Assert.That(Hidden(k_Eye, feet, k_Town), Is.True);
            Assert.That(Hidden(k_Eye, feet, k_Town, new Vector3(-1f, -.2f, 0f).normalized), Is.False, "it falls into the gate");
            Assert.That(Hidden(k_Eye, feet, k_Town, new Vector3(1f, -.2f, 0f).normalized), Is.True, "it falls behind the wall");
        }

        [Test]
        public void TheGroundHidesTheSewers_ExceptAtAGrate()
        {
            var grate = Sewers.GratePoint(0);
            bool Between(Vector3 eye, Vector3 feet)
            {
                Sightlines.Outline(feet, null, m_Corners);
                return Sightlines.GroundBetween(eye, m_Corners);
            }
            var below = Vector3.up * SewerRules.Ledge;
            Assert.That(Between(new Vector3(0f, 1.6f, -40f), new Vector3(0f, SewerRules.Ledge, -60f)), Is.True);
            Assert.That(Between(new Vector3(0f, SewerRules.Ledge + 1.6f, -60f), new Vector3(0f, 0f, -40f)), Is.True);
            Assert.That(Between(grate + Vector3.up * 1.6f, grate + below), Is.False, "straight down the shaft");
            Assert.That(Between(grate + below + Vector3.up * 1.6f, grate), Is.False, "straight up the shaft");
            Assert.That(Between(new Vector3(0f, 1.6f, -40f), new Vector3(0f, 0f, -60f)), Is.False, "both in the street");
        }

        [Test]
        public void SmallPartsGoFirst_AndNothingGoesUpClose()
        {
            Assert.That(Sightlines.SmallestSeen(3f, 70f, 1080), Is.Zero);
            var street = Sightlines.SmallestSeen(40f, 70f, 1080);
            Assert.That(street, Is.InRange(.03f, .1f), "a button, not a head");
            Assert.That(Sightlines.SmallestSeen(80f, 70f, 1080), Is.GreaterThan(street));
            Assert.That(Sightlines.SmallestSeen(40f, 70f, 2160), Is.LessThan(street), "a sharper screen shows more");
            Assert.That(Sightlines.SmallestSeen(40f, 20f, 1080), Is.LessThan(street), "and so does zooming in");
        }
    }
}
