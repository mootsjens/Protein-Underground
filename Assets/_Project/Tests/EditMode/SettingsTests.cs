using System;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.Tests
{
    public class KeyBindsTests
    {
        static Key[] Standard() => KeyBinds.Read(_ => string.Empty);

        [Test]
        public void StandardKeys_AreUsable_AndNeverShared()
        {
            var keys = Standard();
            Assert.AreEqual(KeyBinds.Count, keys.Length);
            CollectionAssert.AllItemsAreUnique(keys);
            Assert.That(keys.All(KeyBinds.IsFree));
        }

        [Test]
        public void TakingAKeyInUse_SwapsTheTwo()
        {
            var keys = Standard();
            Assert.AreEqual(GameKey.Eat, KeyBinds.Assign(keys, GameKey.Use, Key.F));
            Assert.AreEqual(Key.F, keys[(int)GameKey.Use]);
            Assert.AreEqual(Key.E, keys[(int)GameKey.Eat]);
            CollectionAssert.AllItemsAreUnique(keys);
        }

        [Test]
        public void AFreeKey_OrYourOwn_SwapsNothing()
        {
            var keys = Standard();
            Assert.IsNull(KeyBinds.Assign(keys, GameKey.Use, Key.P));
            Assert.AreEqual(Key.P, keys[(int)GameKey.Use]);
            Assert.IsNull(KeyBinds.Assign(keys, GameKey.Use, Key.P));
            Assert.AreEqual(Key.P, keys[(int)GameKey.Use]);
        }

        [Test]
        public void KeysTheMenusNeed_CantBeTaken()
        {
            foreach (var key in new[] { Key.None, Key.Escape, Key.Enter, Key.UpArrow, Key.LeftArrow, Key.Digit1, Key.Digit9, Key.Digit0, Key.LeftMeta })
                Assert.IsFalse(KeyBinds.IsFree(key), key.ToString());
        }

        [Test]
        public void KeptKeys_AreRead_ButNonsenseGivesTheStandardKeys()
        {
            Assert.AreEqual(Key.P, KeyBinds.Read(a => a == GameKey.Map ? "P" : "")[(int)GameKey.Map]);
            CollectionAssert.AreEqual(Standard(), KeyBinds.Read(a => a == GameKey.Map ? "Escape" : ""));
            CollectionAssert.AreEqual(Standard(), KeyBinds.Read(a => a == GameKey.Map ? "Banana" : ""));
            CollectionAssert.AreEqual(Standard(), KeyBinds.Read(a => a == GameKey.Map ? "E" : ""), "E is already Use");
        }

        [Test]
        public void EveryUsableKey_HasTheRightAddress()
        {
            var added = Keyboard.current == null ? InputSystem.AddDevice<Keyboard>() : null;
            try
            {
                var keyboard = Keyboard.current ?? added;
                foreach (var control in keyboard.allKeys.Where(c => c != null && KeyBinds.IsFree(c.keyCode)))
                {
                    Assert.AreSame(control, InputControlPath.TryFindControl(keyboard, KeyBinds.Path(control.keyCode)), control.keyCode.ToString());
                    Assert.IsNotEmpty(KeyBinds.Label(control.keyCode));
                }
            }
            finally
            {
                if (added != null)
                    InputSystem.RemoveDevice(added);
            }
        }
    }

    public class LatchTests
    {
        [Test]
        public void Hold_FollowsTheButton()
        {
            var latch = new Latch();
            Assert.IsTrue(latch.Read(true, true, false));
            Assert.IsTrue(latch.Read(true, false, false));
            Assert.IsFalse(latch.Read(false, false, false));
        }

        [Test]
        public void PressOnce_StaysOnUntilTheNextPress_OrUntilItIsCleared()
        {
            var latch = new Latch();
            Assert.IsTrue(latch.Read(true, true, true));
            Assert.IsTrue(latch.Read(false, false, true));
            Assert.IsFalse(latch.Read(true, true, true));
            latch.Read(true, true, true);
            latch.Clear();
            Assert.IsFalse(latch.Read(false, false, true));
        }

        [Test]
        public void SwitchingBackToHold_LetsGo()
        {
            var latch = new Latch();
            latch.Read(true, true, true);
            Assert.IsFalse(latch.Read(false, false, false));
            Assert.IsFalse(latch.Read(false, false, true));
        }
    }

    public class MenuTests
    {
        static VisualElement Menu() => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/GameMenu.uxml").CloneTree();

        [Test]
        public void Settings_HaveEveryRow_OnItsOwnPage()
        {
            var menu = Menu();
            _ = new SettingsScreen(menu, null);
            var picture = menu.Q("settingsPagePicture");
            foreach (var row in new[] { "videoMode", "videoSize", "videoVSync", "videoLimit", "videoQuality" })
            {
                Assert.IsNotNull(picture.Q<Button>(row + "Less"), row);
                Assert.IsNotNull(picture.Q<Button>(row + "More"), row);
                Assert.IsNotEmpty(picture.Q<Label>(row + "Value").text, row);
            }
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
                Assert.IsNotNull(menu.Q("settingsPageSound").Q<Slider>("volume" + bus), bus.ToString());
            foreach (var row in new[] { "mouseSensitivity", "stickSpeed", "rumble" })
                Assert.IsNotNull(menu.Q("settingsPageControls").Q<Slider>(row), row);
        }

        [Test]
        public void EveryKey_IsOnTheKeysPageOnce()
        {
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(GameKey)), SettingsScreen.Keys.Select(k => k.key));
            var menu = Menu();
            _ = new SettingsScreen(menu, null);
            foreach (GameKey key in Enum.GetValues(typeof(GameKey)))
                Assert.AreEqual(KeyBinds.Label(key), menu.Q("settingsPageKeys").Q<Button>("key" + key)?.text, key.ToString());
        }

        [Test]
        public void Tabs_ShowOnePageAtATime()
        {
            var menu = Menu();
            var settings = new SettingsScreen(menu, null);
            foreach (SettingsPage page in Enum.GetValues(typeof(SettingsPage)))
            {
                settings.Open(page);
                foreach (SettingsPage other in Enum.GetValues(typeof(SettingsPage)))
                    Assert.AreEqual(other != page, menu.Q("settingsPage" + other).ClassListContains("hidden"), $"{other} on {page}");
            }
        }

        [Test]
        public void Settings_AreNotInsideAMenuThatHides()
        {
            var menu = Menu();
            Assert.IsNull(menu.Q("pauseMenu").Q("settings"));
            Assert.IsNull(menu.Q("mainMenu").Q("settings"));
        }

        [Test]
        public void StartScreen_HasNoBoxAroundItsText()
        {
            var start = Menu().Q("mainMenu");
            foreach (var button in new[] { "continueButton", "hostButton", "joinOpenButton", "joinButton", "settingsButton", "controlsButton", "watchIntroButton", "quitButton" })
                Assert.IsTrue(start.Q<Button>(button).ClassListContains("title-item"), button);
            foreach (var field in new[] { "nameField", "joinCodeField" })
                Assert.IsNotNull(start.Q<TextField>(field), field);
            Assert.IsNull(start.Q(className: "menu-panel"));
        }

        [Test]
        public void LeaveText_SaysWhetherItSaves_AndWhoItEndsFor()
        {
            StringAssert.Contains("saved first", MenuRules.LeaveText(true, 0, false, false));
            StringAssert.DoesNotContain("friend", MenuRules.LeaveText(true, 0, false, false));
            StringAssert.Contains("your friend.", MenuRules.LeaveText(true, 1, false, false));
            StringAssert.Contains("3 friends", MenuRules.LeaveText(true, 3, false, false));
            StringAssert.Contains("can't be saved", MenuRules.LeaveText(true, 0, true, false));
            StringAssert.DoesNotContain("saved", MenuRules.LeaveText(false, 1, true, false));
            StringAssert.DoesNotContain("friend", MenuRules.LeaveText(false, 1, false, false));
        }

        [Test]
        public void UnsavedText_SaysWhatYouLose()
        {
            StringAssert.Contains("since Day 2  14:00", MenuRules.UnsavedText("Day 2  14:00"));
            StringAssert.Contains("this whole game", MenuRules.UnsavedText(null));
        }

        [Test]
        public void LeaveText_WarnsWhenYouAreChased_ExceptWhenTheOldSaveComesBack()
        {
            StringAssert.Contains("getting caught", MenuRules.LeaveText(true, 0, false, true));
            StringAssert.Contains("getting caught", MenuRules.LeaveText(false, 1, true, true));
            StringAssert.DoesNotContain("getting caught", MenuRules.LeaveText(true, 0, true, true));
        }
    }
}
