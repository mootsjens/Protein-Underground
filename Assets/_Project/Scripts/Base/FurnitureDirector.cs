using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Base
{
    /// <summary>Where one piece of furniture stands: synced by the host, saved with the day.</summary>
    public struct FurniturePose : INetworkSerializable, IEquatable<FurniturePose>
    {
        public int Id;
        public float X;
        public float Z;
        public float Yaw;
        public float MountY;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref X);
            serializer.SerializeValue(ref Z);
            serializer.SerializeValue(ref Yaw);
            serializer.SerializeValue(ref MountY);
        }

        public bool Equals(FurniturePose other) => Id == other.Id && X.Equals(other.X) && Z.Equals(other.Z) && Yaw.Equals(other.Yaw) && MountY.Equals(other.MountY);
    }

    /// <summary>A room furniture can stand in, and the strips inside its doorways that must stay clear (ground rects: x, z).</summary>
    [Serializable]
    public class PropertyArea
    {
        public string Name = "Garage";
        public Rect Room;
        // Some shop floors have a small clearance margin inside their finished walls.
        [NonSerialized] public Rect? WallFaces;
        public Rect Walls => WallFaces ?? Room;
        public float WallTop => Name == "Garage" ? 4.6f : 2.95f;
        public Rect[] Doors = new Rect[0];
        [Tooltip("Catalogue entry (upgrade index) that buys this place, or -1 when the crew always has it (0.1.17).")]
        public int RequiresUpgrade = -1;
        [Tooltip("Shown while the place isn't the crew's (the garage's rolled-down door).")]
        public GameObject LockedDoor;
    }

    /// <summary>
    /// Furniture placement (0.1.16). The host owns every pose: a client asks to move a piece, the host checks it (in reach,
    /// not in use, inside the room, clear of the doors, nothing in the way) and writes the synced list; every machine puts
    /// the furniture where the list says. Pieces never moved keep their scene pose. Saved in <see cref="Days.SaveData.Furniture"/>.
    /// </summary>
    public partial class FurnitureDirector : NetworkBehaviour
    {
        [SerializeField] FurnitureSettings m_Settings;
        [SerializeField] PropertyArea[] m_Areas = new PropertyArea[0];
        [Tooltip("Where flat-pack boxes are left (outside the lock-up door), and the step between boxes.")]
        [SerializeField] Vector3 m_DeliverySpot = new Vector3(7.2f, 0f, -15.2f);
        [SerializeField] Vector3 m_DeliveryStep = new Vector3(0f, 0f, -0.9f);
        [SerializeField] Material m_BoxMaterial;
        [SerializeField] Material m_TapeMaterial;

        int m_SeenMask = -1;
        int m_SeenPoses = -1;
        readonly Dictionary<int, GameObject> m_Boxes = new Dictionary<int, GameObject>();

        NetworkList<FurniturePose> m_Poses;
        static readonly Collider[] s_Overlaps = new Collider[32];

        public static FurnitureDirector Instance { get; private set; }

        /// <summary>The host's answer to this player's last move request.</summary>
        public static event Action<uint, PlaceCheck> MoveAnswered;

        public FurnitureSettings Settings => m_Settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            MoveAnswered = null;
        }

        void Awake()
        {
            m_Poses = new NetworkList<FurniturePose>();
            var progress = FindAnyObjectByType<Progress.ProgressDirector>();
            if (progress && progress.Settings) GarageDecor.Install(transform, progress.Settings);
            foreach (var area in m_Areas)
                GarageMirror.Install(transform, area);
            var areas = new List<PropertyArea>(m_Areas);
            var blocks = FindObjectsByType<World.ModularBuilding>();
            Array.Sort(blocks, (a,b) => a.premises.CompareTo(b.premises));
            foreach (var block in blocks)
                if (block.premises != World.ModularBuilding.Site.None) areas.Add(block.PropertyArea());
            m_Areas = areas.ToArray();
            InstallDoors();
            if (m_Settings == null)
                m_Settings = ScriptableObject.CreateInstance<FurnitureSettings>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            ResetDoors();
            m_Poses.OnListChanged += OnPosesChanged;
            m_SeenMask = m_SeenPoses = -1;
            ApplyAll();
        }

        public override void OnNetworkDespawn()
        {
            m_Poses.OnListChanged -= OnPosesChanged;
            foreach (var door in m_Doors) if (door) door.gameObject.SetActive(false);
            if (Instance == this)
                Instance = null;
            foreach (var box in m_Boxes.Values)
                if (box != null)
                    Destroy(box);
            m_Boxes.Clear();
            foreach (var piece in Furniture.All)
                if (piece) piece.RestoreDefault();
        }

        void OnPosesChanged(NetworkListEvent<FurniturePose> change)
        {
            // Two saves can have the same count but different pieces still in boxes.
            if (change.Type != NetworkListEvent<FurniturePose>.EventType.Value)
                m_SeenPoses = -1;
            ApplyAll();
        }

        // ------------------------------------------------------------------ owning (0.1.17)

        static int UpgradeMask => Progress.ProgressDirector.Instance != null && Progress.ProgressDirector.Instance.IsSpawned
            ? Progress.ProgressDirector.Instance.UpgradeMask : 0;

        /// <summary>Whether the crew has this catalogue entry (-1: always).</summary>
        public static bool Owned(int upgrade) => upgrade < 0 || Progress.ProgressRules.Owns(UpgradeMask, upgrade);

        public bool IsPlaced(int id)
        {
            foreach (var pose in m_Poses)
                if (pose.Id == id)
                    return true;
            return false;
        }

        /// <summary>Bought, but still in its flat-pack box at the door.</summary>
        public bool IsBoxed(Furniture furniture) =>
            furniture != null && furniture.RequiresUpgrade >= 0 && Owned(furniture.RequiresUpgrade) && !IsPlaced(furniture.Id);

        /// <summary>Whether a position is inside one of the crew's places (curfew-safe, can sleep).</summary>
        public bool IsAtHome(Vector3 position) => AreaAt(position) >= 0;

        /// <summary>Which of the crew's places a position is in (0.1.30), or -1.</summary>
        public int AreaAt(Vector3 position)
        {
            for (var i = 0; i < m_Areas.Length; i++)
            {
                if (!Owned(m_Areas[i].RequiresUpgrade))
                    continue;
                var room = m_Areas[i].Room;
                if (position.x >= room.xMin - 0.4f && position.x <= room.xMax + 0.4f && position.z >= room.yMin - 0.4f
                    && position.z <= room.yMax + 0.4f && position.y > -1f && position.y < 5f)
                    return i;
            }
            return -1;
        }

        public Vector3 DeliveryPosition(int id) =>
            m_Boxes.TryGetValue(id,out var box) && box ? box.transform.position : m_DeliverySpot;

        public int AreaCount => m_Areas.Length;
        public PropertyArea GetArea(int index) => index >= 0 && index < m_Areas.Length ? m_Areas[index] : null;

        /// <summary>The centre of the crew's first place (the lock-up), for texts and the map.</summary>
        public Vector3 HomeCentre => m_Areas.Length > 0 ? new Vector3(m_Areas[0].Room.center.x, 0f, m_Areas[0].Room.center.y) : Vector3.zero;

        void Update()
        {
            if (IsSpawned) TickDoors();
            var mask = UpgradeMask;
            if (mask == m_SeenMask && m_Poses.Count == m_SeenPoses)
                return;
            m_SeenMask = mask;
            m_SeenPoses = m_Poses.Count;
            Refresh();
        }

        /// <summary>Shows bought and placed furniture, leaves boxes at the door for the rest, opens bought places.</summary>
        void Refresh()
        {
            var slot = 0;
            foreach (var furniture in Furniture.All)
            {
                if (furniture == null || furniture.RequiresUpgrade < 0)
                    continue;
                var boxed = IsBoxed(furniture);
                furniture.SetShown(Owned(furniture.RequiresUpgrade) && IsPlaced(furniture.Id));
                m_Boxes.TryGetValue(furniture.Id, out var box);
                if (boxed && box == null)
                    m_Boxes[furniture.Id] = box = BuildBox(furniture);
                else if (!boxed && box != null)
                {
                    Destroy(box);
                    m_Boxes.Remove(furniture.Id);
                    box = null;
                }
                if (box != null)
                {
                    // Stack overflow deliveries instead of trailing across the next garage entrance.
                    box.transform.position = m_DeliverySpot + m_DeliveryStep * (slot % 5)
                        + Vector3.up * (box.transform.localScale.y * (.5f + slot / 5));
                    slot++;
                }
            }
            foreach (var area in m_Areas)
            {
                if (area.LockedDoor != null)
                    area.LockedDoor.SetActive(!Owned(area.RequiresUpgrade));
            }
            Physics.SyncTransforms();
        }

        GameObject BuildBox(Furniture furniture)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = $"FlatPack_{furniture.DisplayName}";
            box.transform.localScale = new Vector3(1.1f, 0.35f, 0.7f);
            // Keep the narrow side along the row, so neighbouring cartons never intersect.
            box.transform.rotation = Quaternion.LookRotation(m_DeliveryStep.sqrMagnitude > .001f ? m_DeliveryStep : Vector3.forward);
            if (m_BoxMaterial != null)
                box.GetComponent<Renderer>().sharedMaterial = m_BoxMaterial;
            var tape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tape.GetComponent<Collider>());
            tape.transform.SetParent(box.transform, false);
            tape.transform.localScale = new Vector3(1.02f, 1.02f, 0.18f);
            if (m_TapeMaterial != null)
                tape.GetComponent<Renderer>().sharedMaterial = m_TapeMaterial;
            box.AddComponent<DeliveryBox>().Furniture = furniture;
            return box;
        }

        void ApplyAll()
        {
            // Saves only contain pieces moved away from their scene defaults.
            foreach (var piece in Furniture.All)
                if (piece && !IsPlaced(piece.Id)) piece.RestoreDefault();
            foreach (var pose in m_Poses)
                Furniture.Find(pose.Id)?.SetPose(pose.X, pose.Z, pose.Yaw, pose.MountY);
            Physics.SyncTransforms();
        }

        // ------------------------------------------------------------------ checks (host and client ghost)

        /// <summary>
        /// Whether <paramref name="furniture"/> could stand at this ground position and yaw. <paramref name="mover"/> is the
        /// moving player's root (the host checks reach; the ghost checks it the same way), or null to skip that.
        /// </summary>
        public PlaceCheck Check(Furniture furniture, Vector2 position, float yaw, Transform mover) =>
            Check(furniture,position,yaw,mover,out _);

        internal PlaceCheck Check(Furniture furniture, Vector2 position, float yaw, Transform mover, out Furniture blocker, float mountY = 0f)
        {
            blocker = null;
            if (furniture == null || !FurnitureRules.ValidPose(position,yaw))
                return PlaceCheck.Invalid;
            if (!furniture.Movable)
                return PlaceCheck.NotMovable;
            if (!Owned(furniture.RequiresUpgrade))
                return PlaceCheck.Invalid;
            if (furniture.InUse)
                return PlaceCheck.InUse;
            if (furniture.WallMounted)
            {
                if (!mover) return PlaceCheck.NeedsWall;
                var area = GetArea(AreaAt(mover.position));
                if (area == null || !area.Walls.Contains(new Vector2(mover.position.x,mover.position.z))) return PlaceCheck.NeedsWall;
                var support = WallMountRules.Check(area,position,mountY,yaw,furniture.Footprint,furniture.Height);
                if (support != PlaceCheck.Ok) return support;
                if (Vector3.Distance(mover.position+Vector3.up*1.5f,new Vector3(position.x,mountY,position.y)) > m_Settings.MoveReach)
                    return PlaceCheck.TooFar;
            }
            if (mover != null)
            {
                var at = new Vector2(mover.position.x, mover.position.z);
                // You carry it, so only where it goes counts (the room check keeps it in your place).
                var centre = FurnitureRules.ToWorld(furniture.Footprint.Center, position, yaw);
                if (Vector2.Distance(at, centre) > m_Settings.MoveReach)
                    return PlaceCheck.TooFar;
            }
            if (Raids.RaidDirector.IsSearching && Raids.RaidDirector.InPlace(new Vector3(position.x,0,position.y), Raids.RaidDirector.Instance.Place))
                return PlaceCheck.InUse;
            var room = furniture.WallMounted ? PlaceCheck.Ok : PlaceCheck.OutsideRoom;
            foreach (var area in m_Areas)
            {
                if (furniture.WallMounted) break;
                if (!Owned(area.RequiresUpgrade))
                    continue;
                var check = FurnitureRules.CheckRoom(position, yaw, furniture.Footprint, area.Room, area.Doors);
                if (check != PlaceCheck.OutsideRoom && furniture.OnlyIn.Length > 0 && furniture.OnlyIn != area.Name)
                    check = PlaceCheck.WrongPlace;
                if (check == PlaceCheck.Ok || room == PlaceCheck.OutsideRoom)
                    room = check;
                if (check == PlaceCheck.Ok)
                    break;
            }
            if (room != PlaceCheck.Ok)
                return room;
            foreach (var other in Furniture.All)
            {
                if (!other || other == furniture || !other.isActiveAndEnabled || !Owned(other.RequiresUpgrade) || IsBoxed(other))
                    continue;
                if ((furniture.WallMounted || other.WallMounted) &&
                    !WallMountRules.OverlapVertically(furniture.WallMounted ? mountY-furniture.Height*.5f : furniture.transform.position.y,
                        furniture.Height, other.transform.position.y-(other.WallMounted ? other.Height*.5f : 0f), other.Height)) continue;
                if (!FurnitureRules.Intersects(furniture.Footprint,position,yaw,other.Footprint,other.GroundPosition,
                    other.Yaw,m_Settings.OverlapSlack)) continue;
                blocker = other;
                return PlaceCheck.Blocked;
            }
            return Clear(furniture, position, yaw, mountY) ? PlaceCheck.Ok : PlaceCheck.Blocked;
        }

        /// <summary>Nothing solid (walls, other furniture, people) inside the footprint, above the floor.</summary>
        bool Clear(Furniture furniture, Vector2 position, float yaw, float mountY)
        {
            var f = furniture.Footprint;
            var centre = FurnitureRules.ToWorld(f.Center, position, yaw);
            var height = Mathf.Clamp(furniture.Height, 0.3f, 2.4f);
            var floor = furniture.transform.position.y + 0.12f;
            var slack = m_Settings.OverlapSlack;
            var half = new Vector3(Mathf.Max(0.02f, f.Size.x * 0.5f - slack), Mathf.Max(0.02f, (height - 0.12f) * 0.5f), Mathf.Max(0.02f, f.Size.y * 0.5f - slack));
            if (furniture.WallMounted)
                half = new Vector3(f.Size.x*.5f, height*.5f, f.Size.y*.5f);
            var count = Physics.OverlapBoxNonAlloc(new Vector3(centre.x, furniture.WallMounted ? mountY : floor + half.y, centre.y),
                half, s_Overlaps, Quaternion.Euler(0f, yaw, 0f), ~0,
                furniture.WallMounted ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore);
            if (count == s_Overlaps.Length) return false;
            for (var i = 0; i < count; i++)
            {
                var c = s_Overlaps[i];
                if (c && c.isTrigger && !c.GetComponentInParent<GarageMirror>()) continue;
                if (c != null && !c.transform.IsChildOf(furniture.transform))
                    return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ moving

        /// <summary>Asks the host to move this furniture.</summary>
        public void RequestMove(Furniture furniture, Vector2 position, float yaw, uint request = 0, float mountY = 0f)
        {
            if (furniture != null)
                MoveRpc(furniture.Id, position.x, position.y, yaw, request, mountY);
        }

        [Rpc(SendTo.Server)]
        void MoveRpc(int id, float x, float z, float yaw, uint request, float mountY, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerMove(sender, id, new Vector2(x, z), yaw, mountY);
            AnswerRpc(request, result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        PlaceCheck ServerMove(ulong sender, int id, Vector2 position, float yaw, float mountY)
        {
            if (!FurnitureRules.ValidPose(position,yaw))
                return PlaceCheck.Invalid;
            var furniture = Furniture.Find(id);
            if (furniture == null || !NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return PlaceCheck.Invalid;
            if (furniture.WallMounted)
            {
                mountY = WallMountRules.Snap(mountY);
                if (yaw == 0 || yaw == 180) position.x = WallMountRules.Snap(position.x);
                else position.y = WallMountRules.Snap(position.y);
            }
            else
            {
                mountY = 0f;
                position = FurnitureRules.SnapPosition(position, m_Settings.Grid);
                yaw = FurnitureRules.SnapYaw(yaw, m_Settings.RotateStep);
            }
            var check = Check(furniture, position, yaw, client.PlayerObject.transform, out _, mountY);
            if (check != PlaceCheck.Ok)
                return check;
            ServerSetPose(new FurniturePose { Id = id, X = position.x, Z = position.y, Yaw = yaw, MountY = mountY });
            return PlaceCheck.Ok;
        }

        void ServerSetPose(FurniturePose pose)
        {
            for (var i = 0; i < m_Poses.Count; i++)
            {
                if (m_Poses[i].Id == pose.Id)
                {
                    m_Poses[i] = pose;
                    ApplyAll();
                    return;
                }
            }
            m_Poses.Add(pose);
            ApplyAll();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(uint request, PlaceCheck result, RpcParams rpcParams) => MoveAnswered?.Invoke(request, result);

        // ------------------------------------------------------------------ saving

        public void ServerCapture(Days.SaveData data)
        {
            data.OpenDoors = DoorRules.PropertyMask(m_WantedDoors,m_Areas.Length);
            data.Furniture.Clear();
            foreach (var pose in m_Poses)
                data.Furniture.Add(new Days.FurnitureSave { Id = pose.Id, X = pose.X, Z = pose.Z, Yaw = pose.Yaw, MountY = pose.MountY });
        }

        public void ServerLoad(Days.SaveData data)
        {
            m_WantedDoors = DoorRules.PropertyMask(data.OpenDoors,m_Areas.Length) | (1 << Kitchen);
            m_Poses.Clear();
            m_SeenPoses = -1;
            if (data.Furniture != null)
            {
                foreach (var save in data.Furniture)
                {
                    var piece = Furniture.Find(save.Id);
                    var at = new Vector2(save.X,save.Z);
                    if (!piece || !FurnitureRules.ValidPose(at,save.Yaw)) continue;
                    if (piece.WallMounted && !Array.Exists(m_Areas, area => WallMountRules.Check(area,at,save.MountY,
                        save.Yaw,piece.Footprint,piece.Height) == PlaceCheck.Ok)) continue;
                    m_Poses.Add(new FurniturePose { Id = save.Id, X = save.X, Z = save.Z, Yaw = save.Yaw,
                        MountY = piece.WallMounted ? save.MountY : 0f });
                }
            }
            ApplyAll();
        }

        /// <summary>Where each piece stood in the garage before 0.1.17, and what it needs owned, for older saves.</summary>
        public List<HideoutRules.LegacyPiece> LegacyPieces()
        {
            var list = new List<HideoutRules.LegacyPiece>();
            foreach (var f in Furniture.All)
            {
                if (f != null && f.HasLegacyPose)
                    list.Add(new HideoutRules.LegacyPiece { Id = f.Id, X = f.LegacyPose.x, Z = f.LegacyPose.y, Yaw = f.LegacyPose.z, RequiresUpgrade = HideoutRules.StarterUpgrade(f.Id) >= 0 ? -1 : f.RequiresUpgrade });
            }
            return list;
        }

        /// <summary>The catalogue entry that buys the garage, or -1.</summary>
        public int GarageUpgrade
        {
            get
            {
                foreach (var area in m_Areas)
                    if (area.RequiresUpgrade >= 0)
                        return area.RequiresUpgrade;
                return -1;
            }
        }

        /// <summary>Host, for tests and playtests: every pose as it is now.</summary>
        public List<FurniturePose> Poses()
        {
            var list = new List<FurniturePose>();
            foreach (var pose in m_Poses)
                list.Add(pose);
            return list;
        }
    }
}
