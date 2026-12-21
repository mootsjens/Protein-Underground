using ProteinUnderground.Law;
using ProteinUnderground.Raids;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Base
{
    public partial class FurnitureDirector
    {
        // Property slots follow the same order as raids. Public buildings use separate bits.
        const int Kitchen = 24, Market = 25, Lobby = 26;
        readonly WorkingDoor[] m_Doors = new WorkingDoor[Lobby+1];
        readonly NetworkVariable<int> m_OpenDoors = new NetworkVariable<int>();
        readonly NetworkVariable<bool> m_SwingOutside = new NetworkVariable<bool>();
        internal bool SwingOutside => m_SwingOutside.Value;
        int m_WantedDoors;
        float m_NextSensorTick;

        void InstallDoors()
        {
            void Add(int index, string label, Vector3 point, float angle, float width, float height,
                DoorStyle style, int paint, int accent)
            {
                var go = new GameObject(label);
                go.transform.SetParent(transform,false);
                go.transform.SetPositionAndRotation(point,Quaternion.Euler(0,angle,0));
                var door = go.AddComponent<WorkingDoor>();
                door.Build(this,index,width,height,style,paint,accent);
                go.SetActive(false);
                m_Doors[index] = door;
            }

            for (int i=0; i<m_Areas.Length && i<Kitchen; i++)
            {
                var area = m_Areas[i];
                if (area.Doors == null || area.Doors.Length == 0) continue;
                var entry = area.Doors[0];
                if (area.Name == "Garage" || area.Name == "Lock-up")
                {
                    bool garage = area.Name == "Garage";
                    Add(i, garage ? "Garage shutter" : "Lock-up shutter",
                        new(area.Room.xMin-.2f,.07f,entry.center.y),-90,garage ? 8 : 1.8f,garage ? 3.73f : 2.23f,
                        DoorStyle.Shutter, garage ? 0x506078 : 0x26645F,garage ? 0xF7A64C : 0xFFE2A1);
                }
                else if (area.WallFaces.HasValue)
                {
                    bool workshop = area.RequiresUpgrade == 13;
                    Add(i,area.Name+" door",new(entry.center.x,.025f,entry.yMax-.13f),0,2.8f,2.62f,
                        workshop ? DoorStyle.Shutter : DoorStyle.Sliding,workshop ? 0x944334 :
                        area.RequiresUpgrade == 14 ? 0x19645F : 0x49355B,0xFFC653);
                }
            }

            var farm = FindAnyObjectByType<EddaFarm>();
            if (farm)
            {
                var old = farm.transform.Find("Farmhouse/Door");
                if (old) old.gameObject.SetActive(false);
                Add(Kitchen,"Kitchen door",farm.transform.TransformPoint(new Vector3(22.5f,.149f,-138.1f)),
                    farm.transform.eulerAngles.y,1.58f,2.24f,DoorStyle.Hinged,0x225B49,0x8FB575);
            }
            var shop = FindAnyObjectByType<GreenLeafMarket>();
            if (shop)
                Add(Market,"Co-op doors",shop.transform.TransformPoint(new Vector3(0,.08f,0)),
                    shop.transform.eulerAngles.y,2.78f,2.92f,DoorStyle.Automatic,0x18564B,0xFFBE45);
            foreach (var building in FindObjectsByType<TownExterior>())
                if (building.site == TownExterior.Site.DetentionWing)
                {
                    Add(Lobby,"Ministry lobby",new(-47,.07f,33.2f),180,2.8f,3.21f,DoorStyle.Automatic,0x31465A,0xCCDFDA);
                    break;
                }
        }

        void ResetDoors()
        {
            m_NextSensorTick = 0;
            if (!IsServer) return;
            m_WantedDoors = 1 << Kitchen;
            m_SwingOutside.Value = false;
            m_OpenDoors.Value = m_WantedDoors;
        }

        bool Accessible(int id) => id >= Kitchen || (id < m_Areas.Length && Owned(m_Areas[id].RequiresUpgrade));

        internal static bool SquadEntering(int id)
        {
            var raid = RaidDirector.Instance;
            return raid && raid.IsSpawned && DoorRules.HeldByRaid(id,raid.Place,raid.Phase,raid.SecondsLeft);
        }

        internal void RequestDoor(int id, bool open) => DoorRpc(id, open);

        [Rpc(SendTo.Server)]
        void DoorRpc(int id, bool open, RpcParams args = default)
        {
            if (id < 0 || id >= m_Doors.Length || !m_Doors[id] || !Accessible(id) ||
                m_Doors[id].Automatic || SquadEntering(id)) return;
            var player = HeatDirector.FindPlayer(args.Receive.SenderClientId);
            if (!player || player.IsBusy || !m_Doors[id].Near(player.transform.position,4f)) return;
            // An explicit target makes two simultaneous "open" requests idempotent.
            if (id == Kitchen && open && (m_OpenDoors.Value & (1 << Kitchen)) == 0 && !m_Doors[id].Moving)
                m_SwingOutside.Value = m_Doors[id].transform.InverseTransformPoint(player.transform.position).z < 0;
            if (open) m_WantedDoors |= 1 << id;
            else m_WantedDoors &= ~(1 << id);
            m_NextSensorTick = 0;
        }

        void TickDoors()
        {
            bool sense = IsServer && Time.unscaledTime >= m_NextSensorTick;
            if (sense) m_NextSensorTick = Time.unscaledTime+.08f;
            int mask = m_OpenDoors.Value;
            for (int i=0; i<m_Doors.Length; i++)
            {
                var door = m_Doors[i];
                if (!door) continue;
                bool available = Accessible(i);
                if (door.gameObject.activeSelf != available) door.gameObject.SetActive(available);
                int bit = 1 << i;
                bool open = (mask & bit) != 0;
                if (sense)
                {
                    bool occupied = false;
                    bool held = available && door.Sensor(out occupied);
                    open = DoorRules.ShouldOpen(available,(m_WantedDoors & bit) != 0,held || SquadEntering(i),
                        available && occupied,open || door.Moving);
                    mask = open ? mask | bit : mask & ~bit;
                }
                if (available) door.Animate(open);
            }
            if (sense && mask != m_OpenDoors.Value) m_OpenDoors.Value = mask;
        }
    }
}
