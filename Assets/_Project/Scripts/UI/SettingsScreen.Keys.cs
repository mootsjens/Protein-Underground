using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>The Keys page: every control in the game. The ones in <see cref="KeyBinds"/> can be changed.</summary>
    public sealed partial class SettingsScreen
    {
        /// <summary>In the order of the page, with the gamepad button, which is fixed.</summary>
        public static readonly (GameKey key, string name, string pad)[] Keys =
        {
            (GameKey.Forward, "Walk forward", "Left stick"),
            (GameKey.Back, "Walk back", "Left stick"),
            (GameKey.Left, "Walk left", "Left stick"),
            (GameKey.Right, "Walk right", "Left stick"),
            (GameKey.Sprint, "Sprint", "Left stick press"),
            (GameKey.Jump, "Jump, lift, strike a pose", "A / Cross"),
            (GameKey.Crouch, "Crouch", "B / Circle"),
            (GameKey.Use, "Use, talk, buy, deal, train", "X / Square"),
            (GameKey.Second, "Second choice, put down a crate", "Y / Triangle"),
            (GameKey.Eat, "Eat or drink your own stock", "D-pad up"),
            (GameKey.Throw, "Throw the food in your hand", "RB / R1"),
            (GameKey.Emotes, "Emotes (hold, aim, let go)", "-"),
            (GameKey.Phone, "Burner phone", "View / Select"),
            (GameKey.Map, "Phone, straight to the map", "-"),
            (GameKey.Camera, "Phone camera", "D-pad down"),
            (GameKey.Bike, "Get on or off the bicycle", "D-pad down"),
            (GameKey.Bell, "Bicycle bell", "Right stick press"),
            (GameKey.Turn, "Turn furniture you're moving", "LB / RB"),
        };

        static readonly (string name, string keys, string pad)[] s_Fixed =
        {
            ("Look around", "Mouse", "Right stick"),
            ("Walk", "Arrow keys work too", "Left stick"),
            ("Pick what you hold", "1 to 9, or the wheel", "-"),
            ("Move furniture", "Hold the Use key", "Hold X / Square"),
            ("Take the photo", "Left click", "RT / R2"),
            ("Workbench: grab", "Left click", "A / Cross"),
            ("Workbench: pour milk", "Drag up", "RT / R2"),
            ("Workbench: done, skip the stamp", "Space", "Y / Triangle"),
            ("Close a panel, stop packing", "Esc", "B / Circle"),
            ("Dismiss a summary or broadcast", "Enter / Esc", "A / Cross"),
            ("This menu", "Esc", "Start / Menu"),
        };

        readonly Button[] m_KeyButtons = new Button[KeyBinds.Count];
        GameKey? m_Listening;
        /// <summary>The key or button that started it has been let go, so the next one counts.</summary>
        bool m_Armed;
        /// <summary>A key was just picked and is still down. Space or Enter would press the button again.</summary>
        bool m_Settling;

        void BuildKeys(ScrollView page)
        {
            // Otherwise a gamepad gets stuck in the scroll bar.
            page.verticalScroller.Query<VisualElement>().ForEach(e => e.focusable = false);
            page.RegisterCallback<FocusInEvent>(e =>
            {
                // A click is on something you can see already, and moving it away from under the mouse would lose the click.
                if (Mouse.current?.leftButton.isPressed == true || e.target is not VisualElement row || row == page.contentContainer
                    || !page.contentContainer.Contains(row))
                    return;
                while (row.hierarchy.parent != page.contentContainer)
                    row = row.hierarchy.parent;
                if (page.contentContainer.IndexOf(row) <= 1)
                    page.scrollOffset = UnityEngine.Vector2.zero; // with the title above it
                else
                    page.ScrollTo(row);
            });

            KeysTitle(page, "YOUR KEYS");
            foreach (var (key, name, pad) in Keys)
            {
                var row = Row(page, "key" + key + "Row", name, null);
                // The whole row is the stop for a gamepad, as on the other pages. The mouse clicks the button.
                row.focusable = true;
                row.RegisterCallback<NavigationSubmitEvent>(_ => StartListening(key));
                var button = new Button { name = "key" + key, focusable = false };
                button.AddToClassList("game-button");
                button.AddToClassList("settings-key");
                button.clicked += () => StartListening(key);
                m_KeyButtons[(int)key] = button;
                row.Add(button);
                row.Add(Text(pad, "settings-pad"));
                m_Show.Add(() =>
                {
                    var listening = m_Listening == key;
                    button.text = listening ? "PRESS A KEY" : KeyBinds.Label(key);
                    button.EnableInClassList("settings-key--listening", listening);
                    button.EnableInClassList("settings-key--changed", !listening && KeyBinds.Get(key) != KeyBinds.Default(key));
                });
            }

            KeysTitle(page, "ALWAYS THE SAME");
            foreach (var (name, keys, pad) in s_Fixed)
            {
                var row = Row(page, null, name, null);
                row.focusable = true; // or a gamepad could never scroll down to them
                row.Add(Text(keys, "settings-fixed"));
                row.Add(Text(pad, "settings-pad"));
            }

            // While it waits for a key, that key does nothing else in the menu.
            m_Panel.RegisterCallback<KeyDownEvent>(Swallow, TrickleDown.TrickleDown);
            m_Panel.RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
            m_Panel.RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
            m_Panel.RegisterCallback<PointerDownEvent>(_ => StopListening(), TrickleDown.TrickleDown);
        }

        static void KeysTitle(VisualElement page, string text)
        {
            var row = new VisualElement();
            row.AddToClassList("settings-head");
            row.Add(Text(text, "settings-title"));
            row.Add(Text("GAMEPAD", "settings-pad"));
            page.Add(row);
        }

        void Swallow(EventBase e)
        {
            if (m_Listening == null && !m_Settling)
                return;
            e.StopImmediatePropagation();
            m_Panel.focusController?.IgnoreEvent(e);
        }

        void StartListening(GameKey key)
        {
            m_Listening = key;
            m_Armed = false;
            ShowAll();
            Help("Press the new key. Esc leaves it as it was.");
        }

        /// <summary>False when it wasn't waiting for a key.</summary>
        bool StopListening()
        {
            if (m_Listening == null)
                return false;
            m_Listening = null;
            m_Settling = true;
            ShowAll();
            Help(null);
            return true;
        }

        /// <summary>True while a key press belongs to the Keys page alone.</summary>
        bool Listen()
        {
            var keyboard = Keyboard.current;
            if (m_Settling && (keyboard == null || !keyboard.anyKey.isPressed))
                m_Settling = false;
            if (m_Listening is not GameKey action)
                return m_Settling;
            if (keyboard == null)
                return true;
            if (!m_Armed)
            {
                m_Armed = !keyboard.anyKey.isPressed;
                return true;
            }
            foreach (var control in keyboard.allKeys)
            {
                if (control != null && control.wasPressedThisFrame && control.keyCode != Key.Escape)
                {
                    Pick(action, control.keyCode);
                    break;
                }
            }
            return true;
        }

        /// <summary>The player pressed this key for this action. Public for the tests.</summary>
        public void Pick(GameKey action, Key key)
        {
            if (!KeyBinds.IsFree(key))
            {
                Help($"{KeyBinds.Label(key)} always does the same thing. Try another key, or Esc to leave it as it was.");
                return;
            }
            var swapped = KeyBinds.Set(action, key);
            StopListening();
            ShowAll();
            m_KeyButtons[(int)action].parent.Focus();
            Help(swapped is GameKey other
                ? $"{KeyBinds.Label(key)} was taken, so they swapped: \"{NameOf(other)}\" is now {KeyBinds.Label(other)}."
                : $"\"{NameOf(action)}\" is now {KeyBinds.Label(key)}.");
        }

        static string NameOf(GameKey action)
        {
            foreach (var (key, name, _) in Keys)
                if (key == action)
                    return name;
            return action.ToString();
        }
    }
}
