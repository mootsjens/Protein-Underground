using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Tests
{
    /// <summary>No picture, no tip: photos as evidence for every kind of snitching.</summary>
    public class PhotoTests
    {
        readonly SnitchSettings m_Settings = new SnitchSettings();

        AimStep Aim(params (bool inView, float seconds)[] steps)
        {
            float aimed = 0f, lost = 0f;
            var result = AimStep.Aiming;
            foreach (var (inView, seconds) in steps)
            {
                result = PhotoRules.Aim(ref aimed, ref lost, inView, seconds, m_Settings);
                if (result != AimStep.Aiming)
                    break;
            }
            return result;
        }

        [Test]
        public void APhotoTakesAMoment()
        {
            Assert.AreEqual(AimStep.Aiming, Aim((true, m_Settings.PhotoSeconds * 0.5f)));
            Assert.AreEqual(AimStep.Taken, Aim((true, m_Settings.PhotoSeconds * 0.5f), (true, m_Settings.PhotoSeconds * 0.6f)));
        }

        [Test]
        public void GettingOutOfSight_RuinsIt_ButABlinkDoesNot()
        {
            Assert.AreEqual(AimStep.Missed, Aim((true, 1f), (false, m_Settings.PhotoGraceSeconds + 0.1f)));
            Assert.AreEqual(AimStep.Aiming, Aim((true, 1f), (false, m_Settings.PhotoGraceSeconds * 0.8f), (true, 0.1f), (false, m_Settings.PhotoGraceSeconds * 0.8f)));
        }

        [Test]
        public void ASale_StaysPhotographableForLongerThanAPhotoTakes()
        {
            Assert.Greater(m_Settings.RedHandedSeconds, m_Settings.PhotoSeconds + 1f, "or nobody could ever photograph one");
        }

        [Test]
        public void HoldingProtein_IsLessInterestingThanSellingIt()
        {
            Assert.AreEqual(0f, PhotoRules.Interest(IllegalAct.None));
            Assert.Greater(PhotoRules.Interest(IllegalAct.Carrying), 0f);
            Assert.Greater(PhotoRules.Interest(IllegalAct.Selling), PhotoRules.Interest(IllegalAct.Carrying));
        }

        [Test]
        public void EveryAct_HasACaption()
        {
            var seen = new HashSet<string>();
            foreach (IllegalAct act in Enum.GetValues(typeof(IllegalAct)))
                Assert.IsTrue(seen.Add(PhotoRules.Describe(act)), $"{act} needs its own words");
        }

        [Test]
        public void OnePhotoPerFriend_TheNewest()
        {
            var photos = new List<CrewPhoto>();
            PhotoRules.Keep(photos, new CrewPhoto { Author = "Priya", Subject = "Mats", Act = IllegalAct.Carrying, TakenAt = 2.0 }, 2.0, m_Settings);
            PhotoRules.Keep(photos, new CrewPhoto { Author = "priya", Subject = "mats", Act = IllegalAct.Selling, TakenAt = 2.1 }, 2.1, m_Settings);
            PhotoRules.Keep(photos, new CrewPhoto { Author = "Priya", Subject = "Joe", Act = IllegalAct.Carrying, TakenAt = 2.2 }, 2.2, m_Settings);
            Assert.AreEqual(2, photos.Count);
            Assert.AreEqual(IllegalAct.Selling, PhotoRules.Find(photos, "Priya", "Mats", 2.3, m_Settings).Act);
            Assert.IsNull(PhotoRules.Find(photos, "Mats", "Priya", 2.3, m_Settings), "the other way round is another photo");
        }

        [Test]
        public void Photos_GoStale()
        {
            var photos = new List<CrewPhoto> { new CrewPhoto { Author = "Priya", Subject = "Mats", TakenAt = 2.0 } };
            Assert.IsNotNull(PhotoRules.Find(photos, "Priya", "Mats", 2.0 + m_Settings.PhotoDays * 0.9, m_Settings));
            Assert.IsNull(PhotoRules.Find(photos, "Priya", "Mats", 2.0 + m_Settings.PhotoDays, m_Settings));
        }

        [Test]
        public void OnlyPictures_AreAccepted()
        {
            Assert.IsTrue(PhotoRules.Acceptable(Array.Empty<byte>()), "no graphics: the photo still counts");
            Assert.IsTrue(PhotoRules.Acceptable(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));
            Assert.IsFalse(PhotoRules.Acceptable(new byte[] { 1, 2, 3, 4 }));
            var huge = new byte[PhotoRules.MaxBytes + 1];
            huge[0] = 0xFF;
            huge[1] = 0xD8;
            Assert.IsFalse(PhotoRules.Acceptable(huge));
        }

        [Test]
        public void Pictures_SurviveASave()
        {
            var jpeg = new byte[] { 0xFF, 0xD8, 7, 0, 255 };
            var data = new SaveData();
            data.SnitchTips.Add(new SnitchTip { Box = 1, Player = "Mats", Act = IllegalAct.Selling, By = "Gladys", Picture = PhotoRules.Pack(jpeg) });
            data.CrewPhotos.Add(new CrewPhoto { Author = "Priya", Subject = "Mats", Act = IllegalAct.Blending, TakenAt = 3.5, Picture = PhotoRules.Pack(jpeg) });
            var back = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.AreEqual(IllegalAct.Selling, back.SnitchTips[0].Act);
            Assert.AreEqual("Gladys", back.SnitchTips[0].By);
            CollectionAssert.AreEqual(jpeg, PhotoRules.Unpack(back.SnitchTips[0].Picture));
            Assert.AreEqual(IllegalAct.Blending, back.CrewPhotos[0].Act);
            CollectionAssert.AreEqual(jpeg, PhotoRules.Unpack(back.CrewPhotos[0].Picture));
            Assert.IsEmpty(PhotoRules.Unpack("not a picture"));
        }

        [Test]
        public void OlderSaves_HaveTipsWithoutPhotos()
        {
            var old = SaveRules.FromJson("{\"Version\":32,\"SnitchTips\":[{\"Box\":1,\"Player\":\"Mats\",\"Heat\":12.0}]}");
            Assert.AreEqual(1, old.SnitchTips.Count);
            Assert.AreEqual(IllegalAct.None, old.SnitchTips[0].Act);
            Assert.IsEmpty(PhotoRules.Unpack(old.SnitchTips[0].Picture));
            Assert.IsEmpty(old.CrewPhotos);
        }
    }
}
