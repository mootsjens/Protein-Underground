using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>The counter at Dot's Diner. E puts eggs under it or gets them out again, the second key empties the napkin tin.
    /// Everything is decided by the host (<see cref="DinerDirector"/>).</summary>
    public class DinerCounter : MonoBehaviour, ISecondInteractable
    {
        GameObject m_Eggs, m_Closed;

        public static DinerCounter Instance { get; private set; }

        internal void Configure(GameObject eggs, GameObject closed)
        {
            m_Eggs = eggs;
            m_Closed = closed;
            Show();
        }

        void OnEnable() => Instance = this;
        void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }

        static DinerDirector Director => DinerDirector.Instance != null && DinerDirector.Instance.IsSpawned ? DinerDirector.Instance : null;

        public bool CanInteract => Director != null && GameState.Instance != null;

        static DinerAction Main(out int carried)
        {
            carried = DinerDirector.LocalEggs();
            return DinerRules.MainAction(Director.State, carried, GameState.Instance.Now);
        }

        public string InteractionText
        {
            get
            {
                if (!CanInteract)
                    return string.Empty;
                var s = Director.State;
                var now = GameState.Instance.Now;
                var expects = DinerRules.ExpectsInspector(s, now);
                switch (Main(out var carried))
                {
                    case DinerAction.Give:
                        var dozens = Mathf.Min(carried, DinerRules.Capacity - s.Dozens);
                        return $"Slip Dot {dozens} dozen eggs (${DinerDirector.PriceNow} a dozen)\nUnder the counter: {s.Dozens} of {DinerRules.Capacity}";
                    case DinerAction.TakeBack:
                        return expects ? $"Get {s.Dozens} dozen eggs out before one o'clock" : $"Take {s.Dozens} dozen eggs back";
                }
                return s.ClosedDay == GameState.Instance.Day ? "Closed by order of the Ministry, until tomorrow"
                    : expects ? "Nothing under the counter. Good. He's coming at one."
                    : "Dot's counter (bring eggs)";
            }
        }

        public void Interact()
        {
            if (!CanInteract)
                return;
            var action = Main(out _);
            if (action != DinerAction.None)
                Director.Request(action);
            else
                UI.PhoneController.Toast("Dot's Diner", Director.State.ClosedDay == GameState.Instance.Day
                    ? "\"They've shut me for today, hon.\""
                    : "\"Lentil loaf, lentil soup or lentil. Unless you know somebody with hens.\"", false);
        }

        public bool CanInteractSecond => CanInteract && Director.State.Tin > 0;
        public string SecondInteractionText => $"Empty the napkin tin (${(Director != null ? Director.State.Tin : 0)} in cash)";
        public void InteractSecond() => Director?.Request(DinerAction.Collect);

        void Update() => Show();

        void Show()
        {
            var director = Director;
            var eggs = director != null && director.State.Dozens > 0;
            var closed = director != null && GameState.Instance != null && director.State.ClosedDay == GameState.Instance.Day;
            if (m_Eggs != null && m_Eggs.activeSelf != eggs)
                m_Eggs.SetActive(eggs);
            if (m_Closed != null && m_Closed.activeSelf != closed)
                m_Closed.SetActive(closed);
        }
    }
}
