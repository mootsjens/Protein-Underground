using System.Collections.Generic;
using ProteinUnderground.Days;
using UnityEngine;

namespace ProteinUnderground.Base
{
    /// <summary>Pure rules for the starter lock-up and the garage you buy (0.1.17).</summary>
    public static class HideoutRules
    {
        // Persisted catalogue indices. New stock must be appended, never inserted.
        public const int BenchUpgrade = 8;
        public const int StashId = 7;
        public static int StarterUpgrade(int piece) => piece switch
        {
            1 => BenchUpgrade,
            2 => 9,
            4 => 10,
            StashId => 11,
            _ => -1
        };

        public static void KeepStarterFurniture(SaveData data, int id, Vector2 position, float yaw)
        {
            int upgrade = StarterUpgrade(id);
            if (data.Version >= 27 || upgrade < 0) return;
            data.Upgrades |= 1 << upgrade;
            data.Furniture ??= new List<FurnitureSave>();
            if (!data.Furniture.Exists(piece => piece.Id == id))
                data.Furniture.Add(new FurnitureSave { Id = id, X = position.x, Z = position.y, Yaw = yaw });
        }

        /// <summary>A piece's pose in the garage before 0.1.17.</summary>
        public struct LegacyPiece
        {
            public int Id;
            public float X;
            public float Z;
            public float Yaw;
            /// <summary>Catalogue entry it needs (the folding packing table), or -1.</summary>
            public int RequiresUpgrade;
        }

        /// <summary>Whether a save from before the lock-up shows the crew had started (they keep the garage).</summary>
        public static bool HadProgress(SaveData data) =>
            data.Reputation > 0 || data.Upgrades != 0 || data.PlanSteps != 0 || data.LoanPaidOff;

        /// <summary>
        /// Version 9: a save from before 0.1.17 with any progress owns the garage, and every piece stands where it stood in it
        /// (the third packing spot becomes the folding packing table, already put up). A fresh one starts in the lock-up.
        /// Returns whether the garage was given. Upgrades the crew bought stay bought; nothing is refunded or lost.
        /// </summary>
        public static bool Migrate(SaveData data, int garageUpgrade, IReadOnlyList<LegacyPiece> pieces)
        {
            if (data == null || data.Version >= 9 || garageUpgrade < 0 || garageUpgrade >= 31)
                return false;
            if (!HadProgress(data))
            {
                // Nothing to keep: start in the lock-up. Poses from 0.1.16 were in the garage, which this crew doesn't own.
                data.Furniture?.Clear();
                return false;
            }
            data.Upgrades |= 1 << garageUpgrade;
            data.Furniture ??= new List<FurnitureSave>();
            foreach (var piece in pieces)
            {
                if (piece.RequiresUpgrade >= 0 && (piece.RequiresUpgrade >= 31 || (data.Upgrades & (1 << piece.RequiresUpgrade)) == 0))
                    continue;
                if (data.Furniture.Exists(f => f.Id == piece.Id))
                    continue;
                data.Furniture.Add(new FurnitureSave { Id = piece.Id, X = piece.X, Z = piece.Z, Yaw = piece.Yaw });
            }
            return true;
        }
    }
}
