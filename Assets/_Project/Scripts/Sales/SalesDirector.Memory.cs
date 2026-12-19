using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;

namespace ProteinUnderground.Sales
{
    public partial class SalesDirector
    {
        // Uses the same stable buyer keys as physique and anger. Reputation belongs to the crew.
        NetworkList<NpcMemory> m_Memories;

        int MemoryIndex(int buyer)
        {
            for (int i = 0; i < m_Memories.Count; i++)
                if (m_Memories[i].Buyer == buyer) return i;
            return -1;
        }

        public NpcMemory MemoryOf(int buyer)
        {
            int i = MemoryIndex(buyer);
            return i >= 0 ? m_Memories[i] : new NpcMemory { Buyer = buyer };
        }

        public static int? BuyerKey(IOfferTarget target) => target switch
        {
            CitizenNpc citizen => BuyerGrowth.CitizenKey(citizen.CitizenIndex),
            CustomerNpc customer => customer.CustomerIndex,
            _ => null
        };

        internal void ServerRemember(int buyer, Encounter what, int product = -1)
        {
            if (!IsServer || !IsSpawned || !GameState.Instance || what == Encounter.None) return;
            int i = MemoryIndex(buyer);
            var memory = i >= 0 ? m_Memories[i] : new NpcMemory { Buyer = buyer };
            if (!memory.Remember(what, GameState.Instance.Now, product)) return;
            if (i >= 0) m_Memories[i] = memory;
            else m_Memories.Add(memory);
            // A fair deal on the street wins the town over: it counts against decrees whose repeal task is winning it over.
            if (what is Encounter.StreetSale or Encounter.Delivery or Encounter.OnTime)
                Regime.RegimeDirector.Instance?.ServerResistanceAct(Regime.RepealTask.WinOver);
        }

        public static string MemoryLine(in NpcMemory memory, GameState state)
        {
            var product = memory.Purchases > 0 ? state.Catalog.Get(memory.LastProduct) : null;
            return $"{memory.Standing(state.Now)}  ·  “{memory.Greeting(state.Now, product?.SaleNameInText)}”";
        }

        public string RelationshipSuffix(int buyer)
        {
            var memory = MemoryOf(buyer);
            return memory.Last == Encounter.None || !GameState.Instance ? "" : $" · {memory.Standing(GameState.Instance.Now)}";
        }

        void OnMemoryChanged(NetworkListEvent<NpcMemory> e) => Changed?.Invoke();

        internal void ServerCaptureMemories(Days.SaveData data)
        {
            foreach (var memory in m_Memories) data.Memories.Add(memory);
        }

        internal void ServerLoadMemories(List<NpcMemory> records)
        {
            m_Memories.Clear();
            if (records == null) return;
            foreach (var memory in records)
            {
                int key = memory.Buyer;
                if (key >= 0 ? key >= m_Roster.Count : !m_Citizens || ~key >= m_Citizens.Count) continue;
                if (MemoryIndex(key) < 0) m_Memories.Add(memory);
            }
        }
    }
}
