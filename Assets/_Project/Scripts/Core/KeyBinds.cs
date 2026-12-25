using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground
{
    /// <summary>What a player does with a key of their own choice. The names are kept in PlayerPrefs, so don't rename them.</summary>
    public enum GameKey
    {
        Forward, Back, Left, Right, Jump, Sprint, Crouch, Use, Second, Eat, Throw, Phone, Map, Camera, Emotes, Bike, Bell, Turn
    }

    /// <summary>
    /// The keyboard keys, which the player can change in the settings. Kept in PlayerPrefs on this PC. Keys are places on the
    /// keyboard, as in the Input System, and <see cref="Label(GameKey)"/> says what is printed there. No two actions ever share
    /// a key: taking one that is in use swaps the two. The gamepad is not part of this.
    /// </summary>
    public static class KeyBinds
    {
        const string k_Prefix = "ProteinUnderground.Key.";

        static readonly Key[] s_Defaults =
        {
            Key.W, Key.S, Key.A, Key.D, Key.Space, Key.LeftShift, Key.LeftCtrl, Key.E, Key.Q, Key.F, Key.G, Key.Tab, Key.M, Key.V,
            Key.C, Key.B, Key.H, Key.R
        };
        public static readonly int Count = Enum.GetValues(typeof(GameKey)).Length;

        static Key[] s_Keys;
        static readonly List<(InputAction action, int binding, GameKey key)> s_Tracked = new();

        static Key[] Keys => s_Keys ??= Load();

        public static Key Default(GameKey action) => s_Defaults[(int)action];
        public static Key Get(GameKey action) => Keys[(int)action];

        // ---------------------------------------------------------------- reading them

        public static bool Pressed(GameKey action) => Keyboard.current?[Get(action)].wasPressedThisFrame == true;
        public static bool Held(GameKey action) => Keyboard.current?[Get(action)].isPressed == true;
        public static bool Released(GameKey action) => Keyboard.current?[Get(action)].wasReleasedThisFrame == true;

        /// <summary>A button action on the player's key. It follows the player's choice until <see cref="Forget"/>.</summary>
        public static InputAction Button(string name, GameKey key)
        {
            var action = new InputAction(name, InputActionType.Button, Path(Get(key)));
            Track(action, 0, key);
            return action;
        }

        /// <summary>Keeps one binding of an action on the player's key, also when they change it halfway through a game.</summary>
        public static void Track(InputAction action, int binding, GameKey key) => s_Tracked.Add((action, binding, key));

        /// <summary>Call it before an action is disposed.</summary>
        public static void Forget(InputAction action) => s_Tracked.RemoveAll(t => t.action == action);

        // ---------------------------------------------------------------- choosing them

        /// <summary>
        /// Esc always opens the menu, the arrows and Enter work the menus, and the digits pick a backpack slot. F9 opens the
        /// development menu, and Windows keeps some keys to itself.
        /// </summary>
        public static bool IsFree(Key key) => key switch
        {
            Key.None or Key.Escape or Key.Enter or Key.NumpadEnter or Key.F9 => false,
            Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow => false,
            Key.LeftMeta or Key.RightMeta or Key.ContextMenu or Key.PrintScreen => false,
#pragma warning disable CS0618 // Not a key at all: the keyboard says with it that you are typing Chinese, Japanese or Korean.
            Key.IMESelected => false,
#pragma warning restore CS0618
            >= Key.Digit1 and <= Key.Digit0 => false,
            _ => Enum.IsDefined(typeof(Key), key)
        };

        /// <summary>Gives the action this key. Whoever had it gets the old key in return, and is returned.</summary>
        public static GameKey? Assign(Key[] keys, GameKey action, Key key)
        {
            var other = Array.IndexOf(keys, key);
            if (other == (int)action)
                return null;
            if (other >= 0)
                keys[other] = keys[(int)action];
            keys[(int)action] = key;
            return other >= 0 ? (GameKey)other : null;
        }

        public static GameKey? Set(GameKey action, Key key)
        {
            if (!IsFree(key))
                return null;
            var swapped = Assign(Keys, action, key);
            Keep();
            return swapped;
        }

        public static void ResetAll()
        {
            s_Keys = (Key[])s_Defaults.Clone();
            Keep();
        }

        /// <summary>What was kept, or the standard keys when that makes no sense (an unusable key, or one key twice).</summary>
        public static Key[] Read(Func<GameKey, string> kept)
        {
            var keys = (Key[])s_Defaults.Clone();
            for (var i = 0; i < keys.Length; i++)
                if (Enum.TryParse(kept((GameKey)i), out Key key) && IsFree(key))
                    keys[i] = key;
            return keys.Distinct().Count() == keys.Length ? keys : (Key[])s_Defaults.Clone();
        }

        static Key[] Load() => Read(action => PlayerPrefs.GetString(k_Prefix + action, string.Empty));

        static void Keep()
        {
            for (var i = 0; i < Count; i++)
            {
                // Only what the player picked is kept, so a better standard key reaches everybody else.
                if (s_Keys[i] == s_Defaults[i])
                    PlayerPrefs.DeleteKey(k_Prefix + (GameKey)i);
                else
                    PlayerPrefs.SetString(k_Prefix + (GameKey)i, s_Keys[i].ToString());
            }
            PlayerPrefs.Save();
            foreach (var (action, binding, key) in s_Tracked)
                action.ApplyBindingOverride(binding, Path(Get(key)));
        }

        // ---------------------------------------------------------------- names

        /// <summary>The key's address in the Input System: "&lt;Keyboard&gt;/leftShift".</summary>
        public static string Path(Key key)
        {
            var name = key.ToString();
            if (name.StartsWith("Digit", StringComparison.Ordinal))
                name = name.Substring(5);
            else if (!name.StartsWith("OEM", StringComparison.Ordinal))
                name = char.ToLowerInvariant(name[0]) + name.Substring(1);
            return "<Keyboard>/" + name;
        }

        /// <summary>What is printed on the player's key: "E", "Space", "Left Ctrl".</summary>
        public static string Label(GameKey action) => Label(Get(action));

        public static string Label(Key key)
        {
            switch (key)
            {
                case Key.LeftShift: return "Left Shift";
                case Key.RightShift: return "Right Shift";
                case Key.LeftCtrl: return "Left Ctrl";
                case Key.RightCtrl: return "Right Ctrl";
                case Key.LeftAlt: return "Left Alt";
                case Key.RightAlt: return "Right Alt";
                case Key.Space: return "Space";
                case Key.Tab: return "Tab";
                case Key.Backspace: return "Backspace";
                case Key.CapsLock: return "Caps Lock";
            }
            // The name depends on the keyboard's language: the key next to Tab is Q here and A in France.
            var shown = Keyboard.current?[key].displayName;
            return string.IsNullOrWhiteSpace(shown) ? key.ToString() : shown.Length == 1 ? shown.ToUpperInvariant() : shown;
        }
    }
}
