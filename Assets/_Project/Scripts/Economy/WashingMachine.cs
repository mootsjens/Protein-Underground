using System.Collections.Generic;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>A washing machine at the Suds &amp; Duds laundrette. E puts the crew's dirty cash in, or takes the clean money out once the
    /// wash is done. Everything is decided by the host (<see cref="LaundryDirector"/>).</summary>
    public class WashingMachine : MonoBehaviour, IInteractable
    {
        static readonly List<WashingMachine> s_All = new List<WashingMachine>();

        [SerializeField] int m_Index;
        Transform m_Drum;

        public int Index => m_Index;

        internal void Configure(int index, Transform drum)
        {
            m_Index = index;
            m_Drum = drum;
        }

        public static WashingMachine Find(int index)
        {
            foreach (var machine in s_All)
                if (machine != null && machine.m_Index == index)
                    return machine;
            return null;
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        static LaundryDirector Director => LaundryDirector.Instance != null && LaundryDirector.Instance.IsSpawned ? LaundryDirector.Instance : null;

        public bool CanInteract => Director != null && GameState.Instance != null;

        public string InteractionText
        {
            get
            {
                var director = Director;
                var state = GameState.Instance;
                if (director == null || state == null)
                    return string.Empty;
                var load = director.Load(m_Index);
                switch (LaundryRules.State(load, state.Now))
                {
                    case MachineState.Done:
                        return $"Take out ${LaundryRules.CleanFrom(load.Dirty, director.Cut)} clean (washed ${load.Dirty})";
                    case MachineState.Washing:
                        return $"Spinning ${load.Dirty}. Done at {GameClock.Format(load.ReadyAt).Substring(GameClock.Format(load.ReadyAt).Length - 5)}";
                }
                var amount = LaundryRules.LoadSize(state.Cash, director.MaxLoad);
                if (amount <= 0)
                    return "Washing machine (no dirty cash to wash)";
                var clean = LaundryRules.CleanFrom(amount, director.Cut);
                var over = director.WashedToday + amount > director.DailyLimit ? ". Over today's takings: the Ministry will notice" : string.Empty;
                return $"Wash ${amount} of dirty cash into ${clean} clean ({director.WashHours:0.#}h){over}";
            }
        }

        public void Interact() => Director?.RequestUse(m_Index);

        void Update()
        {
            // The drum turns while it washes, so you can tell from across the room.
            var director = Director;
            if (m_Drum == null || director == null || GameState.Instance == null)
                return;
            if (director.State(m_Index) == MachineState.Washing)
                m_Drum.Rotate(0f, 0f, 240f * Time.deltaTime, Space.Self);
        }
    }
}
