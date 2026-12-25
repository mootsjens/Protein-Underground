using ProteinUnderground.World;
using ProteinUnderground.Sales;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// Who this player is: slot (colour), spawn point and display name.
    /// The host confirms the owner's requested name and appearance.
    /// </summary>
    public class PlayerIdentity : NetworkBehaviour
    {
        public static readonly Color[] Palette =
        {
            new Color(0.95f, 0.36f, 0.24f), // tomato
            new Color(0.24f, 0.60f, 0.95f), // sky
            new Color(0.40f, 0.85f, 0.32f), // lime
            new Color(0.98f, 0.80f, 0.20f), // yolk
        };

        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Renderer[] m_TintedRenderers = new Renderer[0];
        [SerializeField] TextMesh m_NameTag;

        /// <summary>Player slot, 0..3. Decides the colour and spawn point. -1 until the host assigns it.</summary>
        public readonly NetworkVariable<int> Slot = new NetworkVariable<int>(-1);
        public readonly NetworkVariable<Vector3> SpawnPosition = new NetworkVariable<Vector3>();
        public readonly NetworkVariable<float> SpawnYaw = new NetworkVariable<float>();
        public readonly NetworkVariable<FixedString64Bytes> DisplayName = new NetworkVariable<FixedString64Bytes>();
        readonly NetworkVariable<ushort> m_Look = new NetworkVariable<ushort>();
        readonly NetworkVariable<FlexPose> m_Pose = new NetworkVariable<FlexPose>(FlexPose.Relaxed,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        internal FlexPose Pose => m_Pose.Value;

        internal void SetPose(FlexPose pose)
        {
            if (IsSpawned && IsOwner)
                m_Pose.Value = pose;
        }

        void OnPoseChanged(FlexPose previous, FlexPose current)
        {
            if (m_Model != null)
                m_Model.Pose = current;
            if (IsServer && Raids.RaidDirector.IsSearching)
                Raids.RaidDirector.Instance.ServerPose(OwnerClientId, current);
            if (IsServer && current is FlexPose.Wave or FlexPose.FlipOff)
                StartCoroutine(WaitForReply(current));
        }

        System.Collections.IEnumerator WaitForReply(FlexPose pose)
        {
            // Let the hand rise before anyone reacts.
            yield return new WaitForSeconds(.35f);
            if (!IsSpawned || Pose != pose) yield break;
            var listener = ModularNpc.Listener(transform);
            if (!listener) yield break;
            if (SalesDirector.Instance && listener.TryGetComponent<IOfferTarget>(out var target)
                && SalesDirector.BuyerKey(target) is int buyer)
                SalesDirector.Instance.ServerRemember(buyer, pose == FlexPose.Wave ? Encounter.Wave : Encounter.Insult);
            // Moving civilians have network identities. Stationary townsfolk like Fern are local scene props.
            if (listener.TryGetComponent<NetworkObject>(out var obj) && obj.IsSpawned)
                ReplyRpc(obj.NetworkObjectId, default, pose);
            else
                ReplyRpc(0, new FixedString64Bytes(listener.name), pose);
        }

        internal void ServerRecognizedBy(NetworkObject npc, bool friendly)
        {
            if (IsServer && IsSpawned)
                ReplyRpc(npc.NetworkObjectId, default, friendly ? FlexPose.Wave : FlexPose.Relaxed, true);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void ReplyRpc(ulong objectId, FixedString64Bytes sceneName, FlexPose pose, bool unsolicited = false)
        {
            GameObject target;
            if (sceneName.Length > 0) target = GameObject.Find(sceneName.ToString());
            else if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(objectId, out var obj)) target = obj.gameObject;
            else return;
            if (!target || !target.TryGetComponent<ModularNpc>(out var npc)) return;
            npc.Respond(transform, pose, IsServer, unsolicited);
        }
        public ushort Look => m_Look.Value;
        CharacterModel m_Model;
        internal CharacterModel Model => m_Model;
        public void SetPhysique(float fraction) => m_Model?.SetPhysique(fraction);
        /// <summary>Past the muscle maximum (steroids): 0 to 1.</summary>
        public void SetOvergrowth(float amount) => m_Model?.SetOvergrowth(amount);
        bool m_RestoredLook;

        MaterialPropertyBlock m_Block;

        public bool HasSpawn => Slot.Value >= 0;
        public Color Color => Slot.Value >= 0 ? Palette[Slot.Value % Palette.Length] : Color.white;

        public override void OnNetworkSpawn()
        {
            m_RestoredLook = false;
            if (IsServer)
            {
                var slot = FindFreeSlot();
                PlayerSpawnPoints.TryGet(slot, out var position, out var yaw);
                SpawnPosition.Value = position;
                SpawnYaw.Value = yaw;
                DisplayName.Value = new FixedString64Bytes($"Player {slot + 1}");
                Slot.Value = slot;
            }

            Slot.OnValueChanged += OnSlotChanged;
            DisplayName.OnValueChanged += OnNameChanged;
            m_Look.OnValueChanged += ShowCharacter;
            m_Pose.OnValueChanged += OnPoseChanged;
            SetPose(FlexPose.Relaxed);
            ShowCharacter(0, Look);
            ApplyColor();
            ApplyName();

            if (IsOwner)
            {
                // The owner never sees its own floating tag.
                if (m_NameTag != null)
                    m_NameTag.gameObject.SetActive(false);
                RequestProfileRpc(new FixedString64Bytes(PlayerProfile.LocalName), PlayerProfile.Look,
                    new FixedString64Bytes(Networking.SessionService.AccountId));
            }
        }

        public override void OnNetworkDespawn()
        {
            Slot.OnValueChanged -= OnSlotChanged;
            DisplayName.OnValueChanged -= OnNameChanged;
            m_Look.OnValueChanged -= ShowCharacter;
            m_Pose.OnValueChanged -= OnPoseChanged;
        }

        public void ServerRestoreLook(ushort look)
        {
            if (!IsServer)
                return;
            m_RestoredLook = true;
            m_Look.Value = look;
        }

        void ShowCharacter(ushort previous, ushort current)
        {
            var body = transform.Find("Body");
            if (body == null)
                return;
            var capsule = body.GetComponent<Renderer>();
            capsule.enabled = false;
            body.Find("Visor")?.gameObject.SetActive(false);
            var dust = body.Find("DustCoat");
            if (dust != null)
            {
                dust.localPosition = new Vector3(0, .18f, 0);
                dust.localScale = new Vector3(.36f, .27f, .26f);
            }
            if (m_Model != null)
            {
                m_Model.gameObject.SetActive(false);
                Destroy(m_Model.gameObject);
            }
            m_Model = CharacterModel.Create(body, capsule.sharedMaterial, new CharacterLook(current), IsOwner);
            m_Model.Pose = Pose;
            m_Model.Wearer = GetComponent<FirstPersonController>();
            if (IsOwner) m_Model.AttachHands(GetComponentInChildren<Camera>(true), new CharacterLook(current));
            // Feet at the capsule base. Keep crouch and training pose on the parent.
            m_Model.transform.localPosition = Vector3.down;
            m_Model.transform.localScale = new Vector3(1f / .7f, 1f / .9f, 1f / .7f);
        }

        /// <summary>Owner asks for a name; the host sanitizes it and confirms it through <see cref="DisplayName"/>.</summary>
        [Rpc(SendTo.Server)]
        void RequestProfileRpc(FixedString64Bytes requested, ushort look, FixedString64Bytes account, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId)
                return;

            var name = PlayerProfile.Sanitize(requested.ToString());
            if (!m_RestoredLook)
                m_Look.Value = look;
            m_Account = account;
            StartCoroutine(TakeName(name));
        }

        /// <summary>Host only: the player's anonymous account with the online services. Empty offline.</summary>
        FixedString64Bytes m_Account;

        /// <summary>
        /// Host: somebody whose game crashed can be back before we notice that they were gone (up to 30 seconds). Their old self
        /// leaves first. That keeps their backpack, which goes to whoever has the name next, and frees their colour.
        /// </summary>
        System.Collections.IEnumerator TakeName(string name)
        {
            var old = System.Array.Find(FindObjectsByType<PlayerIdentity>(), p => p != this && p.IsSpawned
                && Networking.HostRules.IsOldSelf(m_Account.ToString(), p.m_Account.ToString(), p.OwnerClientId == NetworkManager.ServerClientId));
            if (old != null)
            {
                var slot = old.Slot.Value;
                NetworkManager.DisconnectClient(old.OwnerClientId);
                var giveUpAt = Time.unscaledTime + 2f; // DayDirector stops waiting for the name after three
                while (old != null && old.IsSpawned && Time.unscaledTime < giveUpAt)
                    yield return null;
                if (IsSpawned && slot >= 0 && (old == null || !old.IsSpawned))
                    Slot.Value = slot;
            }
            if (IsSpawned)
                DisplayName.Value = new FixedString64Bytes(string.IsNullOrEmpty(name) ? $"Player {Slot.Value + 1}" : name);
        }

        int FindFreeSlot()
        {
            var used = new bool[Palette.Length];
            foreach (var other in FindObjectsByType<PlayerIdentity>())
            {
                if (other == this || !other.IsSpawned || other.Slot.Value < 0)
                    continue;
                used[other.Slot.Value % used.Length] = true;
            }

            for (var i = 0; i < used.Length; i++)
            {
                if (!used[i])
                    return i;
            }
            return (int)(OwnerClientId % (ulong)Palette.Length);
        }

        void OnSlotChanged(int previous, int current) => ApplyColor();

        void OnNameChanged(FixedString64Bytes previous, FixedString64Bytes current) => ApplyName();

        void ApplyColor()
        {
            m_Block ??= new MaterialPropertyBlock();
            var color = Color;
            foreach (var tinted in m_TintedRenderers)
            {
                if (tinted == null)
                    continue;
                tinted.GetPropertyBlock(m_Block);
                m_Block.SetColor(k_BaseColor, color);
                tinted.SetPropertyBlock(m_Block);
            }

            if (m_NameTag != null)
                m_NameTag.color = Color.Lerp(color, Color.white, 0.35f);
        }

        void ApplyName()
        {
            var displayName = DisplayName.Value.ToString();
            gameObject.name = $"Player [{displayName}]";
            if (m_NameTag != null)
                m_NameTag.text = displayName;
        }
    }
}
