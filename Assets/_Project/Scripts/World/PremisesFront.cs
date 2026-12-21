using ProteinUnderground.Base;
using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed class PremisesFront : MonoBehaviour
    {
        int deed;
        string address, club;
        TextMesh sign;
        UI.MapPin pin;
        GameObject shutter, partition, wing;
        int last = -1;

        internal void Setup(int index, string place, string business, TextMesh marquee, UI.MapPin marker,
            GameObject door, GameObject divider, GameObject gym)
        {
            deed = index;
            address = place;
            club = business;
            sign = marquee;
            pin = marker;
            shutter = door;
            partition = divider;
            wing = gym;
            Update();
        }

        void Update()
        {
            bool owned = Application.isPlaying && FurnitureDirector.Owned(deed);
            bool open = owned && wing && FurnitureDirector.Owned(deed+1);
            int state = open ? 2 : owned ? 1 : 0;
            if (last == state) return;
            last = state;
            shutter.SetActive(!owned);
            if (partition) partition.SetActive(!open);
            if (wing) wing.SetActive(open);
            sign.text = (open ? club : address).ToUpperInvariant();
            pin.SetLabel(sign.text + (owned ? "" : " · FOR SALE"), owned ? new Color(.37f,1,.73f) : new Color(1,.73f,.28f));
        }
    }
}
