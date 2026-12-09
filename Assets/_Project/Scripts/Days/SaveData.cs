using System;
using System.Collections.Generic;
using System.IO;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Days
{
    /// <summary>Everything the host saves at the end of a day (JSON through JsonUtility).</summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>
        /// 2: decrees and muscle (milestone 7). 3: reputation, Big Ron's loan and upgrades (0.1.8). 4: hired runners and the wage tin (0.1.9).
        /// Older saves still load: missing values start fresh, and a version 2 save gets the loan with a few days to pay.
        /// </summary>
        public const int CurrentVersion = 5;

        public int Version = CurrentVersion;
        public string SavedAtUtc = string.Empty;
        public double Time;
        public int Cash;
        public float DistrictHeat;
        public List<PlayerSave> Players = new List<PlayerSave>();
        public List<StackSave> Fridge = new List<StackSave>();
        public List<CustomerSave> Customers = new List<CustomerSave>();
        public List<int> VendorTrust = new List<int>();
        /// <summary>Unused since 0.1.3 (covers are backpack items now); kept so older saves still load.</summary>
        public List<int> CoverStock = new List<int>();
        public List<float> CoverFlags = new List<float>();

        // The regime (version 2).
        public List<string> ActiveDecrees = new List<string>();
        public string LastDecree = string.Empty;
        public Regime.TeamActivity Activity = new Regime.TeamActivity();
        public int ArrestsToday;
        public int ArrestsYesterday;

        // Progress (version 3).
        public int Reputation;
        public int LoanOwed;
        public int LoanDueDay;
        public bool LoanPaidOff;
        public int LoanMissed;
        public int Upgrades;
        public int PermitUsedDay;
        public bool DmitriTexted;

        // Runners (version 4).
        public List<RunnerSave> Runners = new List<RunnerSave>();
        public int WageTin;
        public bool RunnersPackedOnly = true;
        public long RunnerOffers;

        // Bench shelf (0.1.10, version 5): the empty packaging stored under the garage workbench. Older saves have none,
        // so it starts empty.
        public List<StackSave> BenchShelf = new List<StackSave>();
    }

    /// <summary>A hired runner (0.1.9): the customer who works for the crew.</summary>
    [Serializable]
    public class RunnerSave
    {
        public int Customer;
        public int UnpaidDays;
        public bool Auto = true;
        public double JailedUntil;
        public bool OffDuty;
    }

    [Serializable]
    public class PlayerSave
    {
        public string Name = string.Empty;
        public float Heat;
        public bool Jailed;
        public double ReleaseAt;
        public List<StackSave> Backpack = new List<StackSave>();
        // Gains (version 2).
        public float Muscle;
        public bool Toned;
    }

    [Serializable]
    public class StackSave
    {
        public int Product = -1;
        public int Quantity;
        public double SpoilAt;
        public int Cover;
        public int Quality;
    }

    [Serializable]
    public class CustomerSave
    {
        public bool Known;
        public int Loyalty;
        public int Deals;
        public int ReferralsGiven;
    }

    /// <summary>Converting the game's state to and from save data (pure).</summary>
    public static class SaveRules
    {
        public static List<StackSave> FromSlots(ItemStack[] slots)
        {
            var list = new List<StackSave>(slots.Length);
            foreach (var s in slots)
            {
                list.Add(s.IsEmpty
                    ? new StackSave()
                    : new StackSave { Product = s.ProductIndex, Quantity = s.Quantity, SpoilAt = s.SpoilAt, Cover = s.Cover, Quality = s.Quality });
            }
            return list;
        }

        /// <summary>Slots for a container of <paramref name="capacity"/>; extra saved slots are dropped, missing ones are empty.</summary>
        public static ItemStack[] ToSlots(List<StackSave> saved, int capacity)
        {
            var slots = InventoryRules.CreateEmpty(capacity);
            if (saved == null)
                return slots;
            for (var i = 0; i < saved.Count && i < capacity; i++)
            {
                var s = saved[i];
                if (s != null && s.Product >= 0 && s.Quantity > 0)
                    slots[i] = ItemStack.Create(s.Product, s.Quantity, s.SpoilAt, s.Cover, s.Quality);
            }
            return slots;
        }

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        /// <summary>Null when the text is not a save this version of the game can read.</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                return data != null && data.Version >= 1 && data.Version <= SaveData.CurrentVersion ? data : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>The saved player with this name that has not been handed out yet (names compare case-insensitively).</summary>
        public static PlayerSave ClaimPlayer(SaveData data, string name, HashSet<string> claimed)
        {
            if (data == null || string.IsNullOrWhiteSpace(name))
                return null;
            var key = name.Trim().ToLowerInvariant();
            if (claimed.Contains(key))
                return null;
            foreach (var player in data.Players)
            {
                if (player != null && string.Equals(player.Name?.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    claimed.Add(key);
                    return player;
                }
            }
            return null;
        }
    }

    /// <summary>The single local save slot in <see cref="Application.persistentDataPath"/>.</summary>
    public static class SaveFile
    {
        public const string FileName = "protein_underground_save1.json";

        /// <summary>Set by the main menu before hosting: the host loads this game once everything has spawned.</summary>
        public static SaveData PendingLoad { get; set; }

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool Exists => File.Exists(FilePath);

        public static void Write(SaveData data)
        {
            data.Version = SaveData.CurrentVersion;
            data.SavedAtUtc = DateTime.UtcNow.ToString("o");
            // Write to a temporary file first, so a crash mid-write never leaves a broken save.
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, SaveRules.ToJson(data));
            if (File.Exists(FilePath))
                File.Delete(FilePath);
            File.Move(temp, FilePath);
        }

        public static SaveData Read()
        {
            try
            {
                return Exists ? SaveRules.FromJson(File.ReadAllText(FilePath)) : null;
            }
            catch (IOException e)
            {
                Debug.LogWarning($"Could not read the save file: {e.Message}");
                return null;
            }
        }
    }
}
