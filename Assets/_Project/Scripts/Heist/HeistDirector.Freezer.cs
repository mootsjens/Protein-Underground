using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>Minister Thyme's private freezer: crates of steak, there from the moment somebody opens the bookcase until the day ends.</summary>
    public partial class HeistDirector
    {
        /// <summary>Host: puts the crates on the freezer floor. They work like the ones off the boat, only free. Returns how many.</summary>
        internal int ServerStockFreezer(int crates)
        {
            var state = GameState.Instance;
            var steak = state.Catalog.Products.FindIndex(MinistryDirector.IsSteak);
            if (!IsServer || steak < 0)
                return 0;
            var product = Product(steak);
            for (var i = 0; i < crates; i++)
            {
                var id = ++m_LastCrate;
                m_Contents[id] = new List<ItemStack>
                {
                    ItemStack.Create(steak, MinistryRules.Steaks(i, UnitKg(product)), Spoilage.SpoilTimeForNew(state.Now, product.ShelfLifeDays, 1f)),
                };
                m_Crates.Add(new CrateState { Id = id, Holder = CrateState.Nobody, Position = Ministry.CrateSpot(i), Yaw = i * 31 % 17 - 8f, FromBoat = true, Product = steak });
                ServerRecount(m_Crates.Count - 1);
            }
            return crates;
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.Everyone)]
        void SteakHomeRpc(Unity.Collections.FixedString64Bytes who, int units, int rep)
        {
            Audio.GameAudio.PlayLocal(Audio.SoundId.CashIn);
            UI.PhoneController.Toast("Thyme's dinner is served", $"{who} got {units} steaks home (+{rep} rep). Word is going round: put them on Flexlist while people are asking.", false);
        }
    }
}
