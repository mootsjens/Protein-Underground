using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    // Local fixture. Orders and the customer's network state determine whether the button is active.
    public sealed class HomeBell : MonoBehaviour, IInteractable
    {
        readonly List<Object> owned = new();
        int customer;
        BoxCollider button;
        Transform indicator;
        HomeBell housemate;
        float side = 1;
        public string Address { get; private set; }
        /// <summary>Where they stand when they open. Two people at one address each keep to their own half of the step.</summary>
        public Vector3 Step => transform.position + transform.forward * .85f + transform.right * (housemate ? .5f * side : 0);
        public bool Available => SalesRules.DeliveryAvailable(Address, ProgressDirector.MapleHeightsOpen, ProgressDirector.CrownParkOpen);

        internal static HomeBell Install(int index, string address, Doorway door, float height, HomeBell housemate = null)
        {
            var bell = new GameObject("Doorbell " + address).AddComponent<HomeBell>();
            bell.customer = index;
            bell.Address = address;
            if (housemate)
            {
                bell.side = -1;
                bell.housemate = housemate;
                housemate.housemate = bell;
            }
            bell.transform.SetPositionAndRotation(door.Position + Vector3.up * height, Quaternion.LookRotation(door.Outward));
            bell.button = bell.gameObject.AddComponent<BoxCollider>();
            bell.button.isTrigger = true;
            bell.Fit(false);
            bell.button.enabled = false;

            var mesh = new FarmMesh(bell.transform, bell.owned);
            var p = new Vector3(.9f * bell.side, 1.38f, .08f);
            mesh.Box(p, new(.24f,.38f,.17f), 0x204642, .045f);
            mesh.Box(p + Vector3.forward*.08f, new(.2f,.33f,.04f), 0xDEAA50, .019f);
            mesh.Oval(p + Vector3.forward*.11f, new(.077f,.077f,.034f), 0x34392D);
            mesh.Oval(p + Vector3.forward*.14f, new(.053f,.053f,.027f), 0xFFF1BE);
            mesh.Batch("Brass doorbell");
            mesh.Box(p + new Vector3(0,.116f,.11f), new(.13f,.035f,.024f), 0x68FFAF, .01f);
            bell.indicator = mesh.Batch("Delivery light", true);
            mesh.Finish();
            bell.indicator.gameObject.SetActive(false);
            return bell;
        }

        // The whole door is the button, unless both people here expect you: then each has the half with their bell.
        void Fit(bool half)
        {
            button.center = new Vector3((half ? .56f : .15f) * side, 1.17f, .16f);
            button.size = new Vector3(half ? 1.1f : 1.93f, 2.34f, .32f);
        }

        void OnDestroy()
        {
            foreach (var part in owned) if (part) Destroy(part);
        }

        Order current;
        internal void Refresh(SalesDirector sales)
        {
            current = default;
            for (int i = 0; i < sales.OrderCount; i++)
            {
                var order = sales.GetOrderAt(i);
                if (order.CustomerIndex == customer && order.IsDelivery && order.State == OrderState.Accepted)
                {
                    current = order;
                    break;
                }
            }
            enabled = current.Id > 0;
            Update();
        }

        void Update()
        {
            var npc = CustomerNpc.Find(customer);
            bool active = enabled && npc && !npc.IsAtMeetingFor(current.Id);
            if (button.enabled != active)
            {
                button.enabled = active;
                bool both = housemate && housemate.button.enabled && active;
                Fit(both);
                if (housemate) housemate.Fit(both);
            }
            bool lit = active && !npc.Answering && GameState.Instance && GameState.Instance.Now >= current.WindowStart;
            if (indicator.gameObject.activeSelf != lit) indicator.gameObject.SetActive(lit);
        }

        string Name => housemate ? $"{SalesDirector.Instance.Roster.Get(customer).DisplayName}, {Address}" : Address;

        public bool CanInteract => button.enabled;
        public string InteractionText => GameState.Instance.Now < current.WindowStart
            ? $"{Name} · Come back at {SalesText.Clock(current.WindowStart)}"
            : CustomerNpc.Find(customer).Answering ? $"{Name} · Coming!" : $"Ring doorbell · {Name}";

        public void Interact()
        {
            if (GameState.Instance.Now >= current.WindowStart)
                SalesDirector.Instance.RingRpc(current.Id);
        }
    }
}
