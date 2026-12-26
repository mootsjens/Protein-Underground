using ProteinUnderground.Interaction;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The long table behind the fountain in Maple Square: what the crew has put on it, and the notice that says when Protein Liberation Day
    /// is. It comes out when the Ministry's gate opens (<see cref="LiberationDirector.TableOut"/>).
    /// </summary>
    public sealed class LiberationTable : GeneratedModel, IInteractable
    {
        const int Oak = 0xAF6D3C, Bark = 0x78452F, Cloth = 0xFFF1C7, Red = 0xDB5A3C, Plate = 0xF7F3E6, Paper = 0xFFF7DC, Iron = 0x354453;
        const float Length = 5.6f, Width = 1.15f, Top = .8f;
        const int Across = 10;

        /// <summary>In town, and on the square (its own zero is the old north wall).</summary>
        public static readonly Vector3 Place = new(0f, 0f, 128.2f);
        static readonly Vector3 s_OnSquare = new(0f, 0f, 64.2f);

        Material lettering;
        HandProp[] food;
        int[] shown;
        TextMesh notice;

        protected override string[] PlaceholderNames => System.Array.Empty<string>();

        internal static void Add(Transform square, Material lettering)
        {
            var go = new GameObject("Liberation table") { hideFlags = HideFlags.DontSave };
            go.SetActive(false);
            go.transform.SetParent(square, false);
            go.transform.localPosition = s_OnSquare;
            go.AddComponent<LiberationTable>().lettering = lettering;
            go.SetActive(true);
        }

        protected override void Sculpt()
        {
            // Two boards on trestles, and a checked cloth somebody found in Dot's cellar.
            foreach (var s in new[] { -1, 1 })
            {
                m.Box(new(0f, Top - .06f, s * .28f), new(Length, .07f, .54f), Oak, .015f);
                foreach (var end in new[] { -2.2f, 0f, 2.2f })
                {
                    m.Tube(Bark, .035f, new(end - .2f, 0f, s * .42f), new(end + .05f, Top - .09f, s * .3f));
                    m.Tube(Bark, .035f, new(end + .2f, 0f, s * .42f), new(end - .05f, Top - .09f, s * .3f));
                }
            }
            m.Box(new(0f, Top - .015f, 0f), new(Length - .3f, .02f, Width + .02f), Cloth, .004f);
            foreach (var s in new[] { -1, 1 })
            {
                m.Box(new(0f, Top - .11f, s * (Width / 2f + .01f)), new(Length - .3f, .2f, .015f), Cloth, .004f);
                for (var i = 0; i < 13; i++)
                    m.Box(new(-2.52f + i * .42f, Top - .11f, s * (Width / 2f + .019f)), new(.21f, .2f, .006f), Red, 0f);
            }
            for (var i = 0; i < LiberationRules.Portions; i++)
            {
                m.Space(PlateAt(i));
                m.Profile(Plate, 180, (0f, .13f, .13f, 0f), (.012f, .17f, .17f, 0f), (.02f, .175f, .175f, 0f), (.008f, .1f, .1f, 0f), (.008f, .001f, .001f, 0f));
            }
            m.Space(Vector3.zero);
            m.Batch("Table");

            // The notice, on a post at the front.
            m.Box(new(0f, .52f, -.68f), new(1.72f, .62f, .03f), Oak, .01f);
            m.Box(new(0f, .52f, -.7f), new(1.6f, .52f, .012f), Paper, .002f);
            foreach (var s in new[] { -1, 1 })
                m.Oval(new(s * .74f, .73f, -.71f), Vector3.one * .018f, Iron, 8);
            m.Batch("Notice board");
            notice = Letters();

            food = new HandProp[LiberationRules.Portions];
            shown = new int[food.Length];
            for (var i = 0; i < food.Length; i++)
            {
                var go = new GameObject("Portion") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(model, false);
                go.transform.localRotation = Quaternion.Euler(0f, 165f + i * 37 % 30, 0f);
                food[i] = go.AddComponent<HandProp>();
                shown[i] = -1;
            }

            var solid = model.gameObject.AddComponent<BoxCollider>();
            solid.center = new(0f, Top / 2f, 0f);
            solid.size = new(Length, Top, Width);
            var carve = model.gameObject.AddComponent<NavMeshObstacle>();
            carve.shape = NavMeshObstacleShape.Box;
            carve.center = new(0f, .5f, 0f);
            carve.size = new(Length, 1f, Width);
            carve.carving = true;
            model.gameObject.SetActive(false);
        }

        static Vector3 PlateAt(int i) => new((i % Across - (Across - 1) / 2f) * .52f, Top, i < Across ? -.27f : .27f);

        TextMesh Letters()
        {
            var go = new GameObject("Notice") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            // Read from the fountain: TextMesh reads from its -Z side.
            go.transform.localPosition = new(0f, .52f, -.712f);
            var text = go.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 64;
            text.fontStyle = FontStyle.Bold;
            text.characterSize = .0145f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(.3f, .035f, .02f);
            go.GetComponent<MeshRenderer>().sharedMaterial = lettering ? lettering : text.font.material;
            return text;
        }

        void Update()
        {
            if (!Application.isPlaying || !model)
                return;
            var show = LiberationDirector.TableOut;
            if (model.gameObject.activeSelf != show)
                model.gameObject.SetActive(show);
            if (!show)
                return;
            var words = Words;
            if (notice.text != words)
                notice.text = words;
            var catalog = GameState.Instance.Catalog;
            for (var i = 0; i < food.Length; i++)
            {
                var product = LiberationDirector.Portion(i);
                if (shown[i] == product)
                    continue;
                shown[i] = product;
                food[i].Display(product >= 0 ? catalog.Get(product)?.Id : null);
                Stand(food[i].transform, PlateAt(i));
            }
        }

        /// <summary>On its plate and no wider than it: every product has its own size.</summary>
        static void Stand(Transform goods, Vector3 plate)
        {
            goods.localScale = Vector3.one;
            goods.localPosition = plate;
            var shape = goods.GetComponentInChildren<MeshFilter>();
            if (!shape)
                return;
            var bounds = shape.sharedMesh.bounds;
            var scale = Mathf.Min(1.25f, .34f / Mathf.Max(.01f, Mathf.Max(bounds.size.x, bounds.size.z)));
            goods.localScale = Vector3.one * scale;
            goods.localPosition = plate + Vector3.up * (.016f - (shape.transform.localPosition.y + bounds.min.y) * scale);
        }

        static string Words => LiberationDirector.Stage switch
        {
            LiberationStage.Posted => LiberationDirector.IsToday ? "PROTEIN LIBERATION DAY\nTODAY AT NOON" : "PROTEIN LIBERATION DAY\nTOMORROW AT NOON",
            LiberationStage.March or LiberationStage.Square => "PROTEIN LIBERATION DAY\nTODAY. NOW.",
            _ => LiberationDirector.Fed ? "THIS TABLE IS TAKEN\nWATCH THIS SPACE" : "PLEASE FEED THE TABLE\nIT IS EXPECTING GUESTS",
        };

        // ---------------------------------------------------------------- interaction (local)

        public bool CanInteract => LiberationDirector.TableOut && !LiberationDirector.OnTheDay;

        public string InteractionText
        {
            get
            {
                if (LiberationDirector.Stage == LiberationStage.Posted)
                    return "Read the notice\nIt starts at noon, right here";
                if (!LiberationDirector.Fed)
                {
                    var count = $"{LiberationDirector.Portions} of {LiberationRules.Portions} portions";
                    var mine = LiberationDirector.LocalFood(LiberationRules.Portions - LiberationDirector.Portions);
                    return mine != null ? $"Put {mine} on the table\n{count}" : $"A long, empty table\n{count}. Bring anything you sell";
                }
                if (LiberationDirector.GoalsDone)
                    return "Nail up the notice\nPROTEIN LIBERATION DAY, TOMORROW AT NOON";
                var (jacked, regulars) = Sales.SalesDirector.Jacked;
                if (jacked < regulars)
                    return $"The table is ready, the muscle isn't\n{jacked} of your {regulars} customers are jacked. See Contacts";
                return !MinistryDirector.Told
                    ? "The table is ready, the town isn't\nGo on air in the Ministry's studio and tell them the truth"
                    : "The table is ready, the proof isn't\nGet a crate of steak home from the Minister's freezer";
            }
        }

        public void Interact()
        {
            var director = LiberationDirector.Instance;
            if (director == null || LiberationDirector.Stage != LiberationStage.None)
                return;
            if (!LiberationDirector.Fed)
                director.RequestPutDown();
            else if (LiberationDirector.GoalsDone)
                director.RequestNotice();
        }
    }
}
