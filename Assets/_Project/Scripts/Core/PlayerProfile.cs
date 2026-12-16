using System.Text;
using UnityEngine;

namespace ProteinUnderground
{
    /// <summary>
    /// The local player's chosen name, kept between runs. This is only a request:
    /// the host sanitizes it and decides the name everyone sees.
    /// </summary>
    public static class PlayerProfile
    {
        const string k_NameKey = "ProteinUnderground.PlayerName";
        const string k_LookKey = "ProteinUnderground.CharacterLook";
        public static ushort Look
        {
            get => (ushort)PlayerPrefs.GetInt(k_LookKey, 0);
            set => PlayerPrefs.SetInt(k_LookKey, value);
        }
        public const int MaxNameLength = 16;

        public static string LocalName
        {
            get
            {
                var stored = Sanitize(PlayerPrefs.GetString(k_NameKey, string.Empty));
                return string.IsNullOrEmpty(stored) ? $"Smuggler{Random.Range(100, 1000)}" : stored;
            }
            set
            {
                PlayerPrefs.SetString(k_NameKey, Sanitize(value));
                PlayerPrefs.Save();
            }
        }

        /// <summary>Trims, drops control and markup characters, and caps the length.</summary>
        public static string Sanitize(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var builder = new StringBuilder(MaxNameLength);
            foreach (var c in raw.Trim())
            {
                if (char.IsControl(c) || c == '<' || c == '>')
                    continue;
                builder.Append(c);
                if (builder.Length >= MaxNameLength)
                    break;
            }
            return builder.ToString().Trim();
        }
    }
}
