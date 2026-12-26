using System;
using System.Collections.Generic;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.World
{
    [Serializable]
    public struct NpcAppearance
    {
        // The first four of hair, beard and outfit match CharacterLook. Extra NPC options stay out of player save data.
        // Scenes store the numbers, so only ever add to the end.
        public enum Hair { SideSweep, Curls, TopKnot, Bald, SlickBack, Bob, Waves, Updo, Dreads, Mohawk, SpaceBuns, Curtains }
        public enum Beard { CleanShaven, Moustache, Goatee, FullBeard, Handlebar, Imperial }
        public enum Eyes { Bright, Suspicious, WideBlue, RaisedBrow }
        public enum Skin { Peach, Tan, Chestnut, Espresso }
        public enum Outfit { Tee, Tank, Hoodie, Stripes, Blazer, Polo, Cardigan, SunDress, Waistcoat, DinnerJacket, BallGown, FurCoat, TieDye, Poncho, FringeVest, MaxiDress }
        public enum Hat { None, Cap, Beanie, Officer, Minister, Headband, Bucket, Chef, SunHat, FlatCap, TopHat, Tiara, FlowerCrown }
        public enum Eyewear { None, RoundGlasses, Shades, CatEye, Monocle, TeaShades }
        public enum Badge { None, Star, NameTag }
        public enum Neckwear { None, BowTie, Tie, Cravat, Pearls, GoldChain, PeaceBeads }
        public enum Shoes { Trainers, Loafers, Polished, Pumps, Sandals }

        public Skin skin;
        public Eyes eyes;
        public Hair hair;
        public Beard facialHair;
        public Color hairColour;
        public Outfit clothes;
        public Color shirt;
        public Color trousers;
        public Hat hat;
        public Eyewear glasses;
        public Badge badge;
        public Neckwear neck;
        public Shoes shoes;
        [Tooltip("White gloves. With bare arms, long evening gloves.")]
        public bool gloves;
        [Tooltip("A gold-topped cane in the left hand.")]
        public bool cane;
        [Tooltip("Ties, hat bands, belts, sashes, the jumper over the shoulders, pumps and coloured glasses.")]
        public Color accent;
        [Tooltip("Lives on lentils and principles: thinner than no muscle at all.")]
        public bool scrawny;

        /// <summary>A headband, a tiara or a flower crown leaves the hair free.</summary>
        internal bool CoversHair => hat is not (Hat.None or Hat.Headband or Hat.Tiara or Hat.FlowerCrown);

        /// <summary>The parts without their colours. Two people with the same shape are near-twins, whatever they wear.</summary>
        public int Shape => (int)skin | (int)hair << 4 | (int)facialHair << 8 | (int)clothes << 12 | (int)glasses << 17 | (int)hat << 21;

        public CharacterLook Look => new CharacterLook(0)
            .Cycle(Feature.Hair,(int)hair).Cycle(Feature.FacialHair,(int)facialHair)
            .Cycle(Feature.Eyes,(int)eyes).Cycle(Feature.SkinTone,(int)skin).Cycle(Feature.Clothes,(int)clothes);

        public static NpcAppearance Default => new()
        {
            hairColour = new Color(.19f,.095f,.065f),
            shirt = new Color(.16f,.54f,.48f),
            trousers = new Color(.16f,.23f,.32f),
            accent = new Color(.62f,.14f,.2f)
        };
    }

    /// <summary>Visual layer only. Navigation, interaction and network identity stay on the NPC root.</summary>
    [ExecuteAlways, SelectionBase, DisallowMultipleComponent, AddComponentMenu("Protein Underground/Modular NPC")]
    public sealed partial class ModularNpc : MonoBehaviour
    {
        public NpcAppearance appearance = NpcAppearance.Default;
        [Range(0,100)] public float muscle = 25;
        [Range(.85f,1.15f)] public float height = 1;
        public bool seated;
        [HideInInspector] public Material characterMaterial;
        [HideInInspector] public Renderer[] placeholders = Array.Empty<Renderer>();

        readonly List<Renderer> hidden = new();
        CharacterModel rig;
        Material fallback;
        NpcAppearance built;
        Law.Clue disguise, builtDisguise;
        bool dirty;
        int? buyer;
        float bonus, nextGrowthCheck;

        /// <summary>Everybody in town, for <see cref="CrowdCulling"/>.</summary>
        internal static readonly List<ModularNpc> Everyone = new();
        /// <summary>The wall that hid them from the player the last time.</summary>
        internal int HiddenBy = -1;
        internal Vector3 Feet => rig ? rig.Feet : transform.position;
        internal float SmallestPart { set { if (rig) rig.SmallestPart = value; } }

        /// <summary>The Mandatory Mindfulness pose, or -1 to stand normally.</summary>
        internal int YogaPose { set { if (rig) rig.YogaPose = value; } }

        /// <summary>What scenery people hold in their right hand (a <see cref="HandProp"/> id), or null.</summary>
        internal string Carries { set { if (rig) rig.NpcItem = value; } }

        /// <summary>Dress as a stranger, with whatever gives them away (every peer).</summary>
        internal void Disguise(NpcAppearance look, Law.Clue clues)
        {
            appearance = look;
            disguise = clues;
            Refresh();
        }

        /// <summary>Every frame: the fake moustache keeps slipping.</summary>
        internal void SlipMoustache() { if (rig) rig.SlipMoustache(Time.time); }

        public void SetMuscle(float value)
        {
            muscle = Mathf.Clamp(value,0,100);
            if (!rig) return;
            rig.SetPhysique((muscle + bonus) / 100f);
            // Past what protein can do (steroids): the juiced look.
            rig.SetOvergrowth(BuyerGrowth.Overgrowth(bonus));
        }

        void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += Refresh;
                return;
            }
#endif
            if (TryGetComponent<CustomerNpc>(out var customer)) buyer = customer.CustomerIndex;
            else if (TryGetComponent<CitizenNpc>(out var citizen)) buyer = BuyerGrowth.CitizenKey(citizen.CitizenIndex);
            Everyone.Add(this);
            nextGrowthCheck = 0;
            Refresh();
        }

        void Start()
        {
            if (Application.isPlaying && !rig) Refresh();
        }

        void OnValidate() => dirty = true;

        void Update()
        {
            if (dirty) Refresh();
            UpdateReply();
            if (Application.isPlaying && rig)
            {
                UpdateLife();
                UpdateReaction();
            }
            if (!Application.isPlaying || !buyer.HasValue || Time.unscaledTime < nextGrowthCheck) return;
            nextGrowthCheck = Time.unscaledTime + .5f;
            var sales = SalesDirector.Instance;
            var clock = GameState.Instance;
            float growth = sales && sales.IsSpawned && clock && clock.IsSpawned
                ? sales.GrowthAt(buyer.Value, clock.Now) : 0;
            // Whoever shrank a little since they were jacked has been doing press-ups for the big day.
            if (buyer.Value >= 0 && LiberationDirector.OnTheDay)
                growth = Mathf.Max(growth, ArcRules.JackedMuscle);
            if (sales && sales.IsSpawned && sales.IsServer && clock && clock.IsSpawned)
                CheckRecognition(sales, buyer.Value, clock.Now);
            if (growth == bonus) return;
            bonus = growth;
            SetMuscle(muscle);
        }

        public void Refresh()
        {
            if (!this || !isActiveAndEnabled || !gameObject.scene.isLoaded) return;
            dirty = false;
            if (!rig || !built.Equals(appearance) || builtDisguise != disguise)
            {
                // A duplicated scene object may already contain a copy of the transient rig.
                for (int i=transform.childCount-1; i>=0; --i)
                {
                    var child = transform.GetChild(i);
                    if ((child.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0 &&
                        child.TryGetComponent<CharacterModel>(out _)) Retire(child.gameObject);
                }
                if (!characterMaterial && !fallback)
                    fallback = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.DontSave };
                rig = CharacterModel.Create(transform, characterMaterial ? characterMaterial : fallback,
                    appearance.Look, npc: appearance);
                rig.Disguise(disguise);
                built = appearance;
                builtDisguise = disguise;
                foreach (var part in placeholders)
                {
                    if (!part || part.forceRenderingOff) continue;
                    hidden.Add(part);
                    part.forceRenderingOff = true;
                }
            }
            rig.transform.localScale = Vector3.one * Mathf.Clamp(height,.85f,1.15f);
            SetMuscle(muscle);
            rig.SetSeated(seated);
        }

        void OnDisable()
        {
            Everyone.Remove(this);
            FinishReply();
            FinishReaction();
            if (walker) walker.AlignSeat(false,default);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= Refresh;
#endif
            foreach (var part in hidden) if (part) part.forceRenderingOff = false;
            hidden.Clear();
            if (rig) Retire(rig.gameObject);
            rig = null;
            if (fallback)
            {
                if (Application.isPlaying) Destroy(fallback);
                else DestroyImmediate(fallback);
            }
            fallback = null;
        }

        static void Retire(GameObject child)
        {
            child.SetActive(false);
            if (Application.isPlaying) Destroy(child);
            else
            {
                child.GetComponent<CharacterModel>().ReleaseMeshes();
                DestroyImmediate(child);
            }
        }
    }
}
