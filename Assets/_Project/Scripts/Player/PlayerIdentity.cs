using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// Who this player is: slot (colour), spawn point and display name.
    /// The host is the only writer of every value here; the owner only sends a name request.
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

        MaterialPropertyBlock m_Block;

        public bool HasSpawn => Slot.Value >= 0;
        public Color Color => Slot.Value >= 0 ? Palette[Slot.Value % Palette.Length] : Color.white;

        public override void OnNetworkSpawn()
        {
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
            ApplyColor();
            ApplyName();

            if (IsOwner)
            {
                // The owner never sees its own floating tag.
                if (m_NameTag != null)
                    m_NameTag.gameObject.SetActive(false);
                RequestNameRpc(new FixedString64Bytes(PlayerProfile.LocalName));
            }
        }

        public override void OnNetworkDespawn()
        {
            Slot.OnValueChanged -= OnSlotChanged;
            DisplayName.OnValueChanged -= OnNameChanged;
        }

        /// <summary>Owner asks for a name; the host sanitizes it and confirms it through <see cref="DisplayName"/>.</summary>
        [Rpc(SendTo.Server)]
        void RequestNameRpc(FixedString64Bytes requested, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId)
                return;

            var name = PlayerProfile.Sanitize(requested.ToString());
            if (string.IsNullOrEmpty(name))
                name = $"Player {Slot.Value + 1}";
            DisplayName.Value = new FixedString64Bytes(name);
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
