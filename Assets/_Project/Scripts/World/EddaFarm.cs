using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    // Retain the original physics, navigation, vendor and packing spots. Only the artwork is replaced.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class EddaFarm : MonoBehaviour
    {
        const int Ivory = 0xFFF1C7, Cream = 0xEBD4A0, Butter = 0xE9B865, Honey = 0xD59646;
        const int Pine = 0x235050, Sage = 0x509282, Mint = 0x86B6A0, Glass = 0x467489;
        const int Wood = 0x995B38, Oak = 0xB97945, Dark = 0x573838, Iron = 0x344052;
        const int Brick = 0xAC4235, Red = 0xC7523B, Clay = 0xDF7145, Slate = 0x39576B;
        const int Lawn = 0x87AE57, Leaf = 0x568D47, Moss = 0x366541, Lime = 0xA5C95C;
        const int Gold = 0xFFBC35, Soil = 0x77503A, Path = 0xCB9D65, Stone = 0x98887B;

        readonly List<Object> owned = new();
        readonly List<Renderer> hidden = new();
        GameObject art;
        FarmMesh m;
        System.Random random;
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

        void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += Build;
                return;
            }
#endif
            if (gameObject.scene.isLoaded) Build();
        }

        void Start()
        {
            if (Application.isPlaying) Build();
        }

        void Hide(Transform source)
        {
            if (source == null) return;
            foreach (var r in source.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.forceRenderingOff) continue;
                r.forceRenderingOff = true;
                hidden.Add(r);
            }
        }

        void Build()
        {
            if (this == null || !isActiveAndEnabled || art != null || !gameObject.scene.isLoaded) return;
            var house = transform.Find("Farmhouse");
            if (house == null) return;
            Hide(transform);
            Hide(transform.parent.Find("Signs/SignBoard_GRANNY EDDA'S FARM"));
            art = new GameObject("Edda's homestead") { hideFlags = HideFlags.DontSave };
            art.transform.SetParent(transform, false);
            random = new System.Random(713);
            m = new FarmMesh(art.transform, owned);
            m.WindowGlass(Glass, 0x78ABBA);
            Cottage();
            Kitchen();
            Barn();
            Coop();
            Yard();
            m.Finish();
            m = null;
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= Build;
#endif
            foreach (var r in hidden)
                if (r != null) r.forceRenderingOff = false;
            hidden.Clear();
            Release(art);
            art = null;
            foreach (var asset in owned) Release(asset);
            owned.Clear();
        }

        // Collision for the pieces that have no greybox original underneath.
        void Block(Vector3 center, Vector3 size, bool avoid = false)
        {
            var box = art.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            if (!avoid || !Application.isPlaying) return;
            // The baked navigation does not know about these, so carve them out while playing.
            var go = new GameObject("Farm obstacle") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(art.transform, false);
            go.transform.localPosition = center;
            var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.size = size;
            obstacle.carving = true;
        }

        static void Release(Object item)
        {
            if (item == null) return;
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }

        void Cottage()
        {
            // Centre each elevation on its outside face, local +Z looking out.
            for (int side = -1; side <= 1; side += 2)
            {
                m.Space(new(20, 0, -142 + side * 4), side == 1 ? 0 : 180);
                if (side == 1)
                {
                    Siding(-5, 1.7f);
                    Siding(3.3f, 5);
                    Siding(1.7f, 3.3f, 2.4f);
                    Porch();
                }
                else Siding(-5, 5);
                for (int i = 0; i < 3; i++)
                {
                    float x = -3.25f + 3.2f * i;
                    Window(x, 4.46f, true);
                    if (side < 0 || i < 2) Window(x, 1.65f, true);
                }

                m.Space(new(20 + 5 * side, 0, -142), 90 * side);
                Siding(-4, 4);
                for (int i = 0; i < 10; i++)
                    m.Box(new(0, 6.13f + i * .28f, -.07f), new(8.6f - i * .85f, .3f, .19f), i % 2 == 0 ? Butter : 0xF2C677);
                foreach (float x in new[] { -1.95f, 1.95f })
                {
                    Window(x, 1.65f, true);
                    Window(x, 4.46f, true);
                }
                RoundWindow(0, 6.93f, .57f);
            }
            m.Space(new(20, 0, -142));
            foreach (int x in new[] { -5, 5 })
            foreach (int z in new[] { -4, 4 })
                m.Box(new(x, 3, z), new(.26f, 6, .26f), Ivory, .048f);
            Roof(5.55f, 4.65f, 5.86f, 8.96f, Brick, true);
            for (int i = 0; i < 12; i++)
                m.Box(new(-3.7f, 7.12f + i * .2f, -.95f), new(.85f, .2f, .86f), i % 3 == 1 ? Brick : Red, .025f);
            m.Box(new(-3.7f, 9.5f, -.95f), new(1.04f, .19f, 1.03f), Dark, .055f);
            m.Box(new(-3.7f, 9.64f, -.95f), new(.76f, .13f, .76f), Iron);
            m.Batch("Honey cottage · joinery and tiled roof");
        }

        void Siding(float left, float right, float bottom = 0)
        {
            var x = (left + right) * .5f;
            var width = right - left;
            m.Box(new(x, 3 + bottom / 2, -.1f), new(width, 6 - bottom, .2f), Ivory, 0);
            for (int i = 0; i < 20; i++)
            {
                var y = .15f + i * .3f;
                if (y < bottom) continue;
                m.Box(new(x, y, .012f), new(width, .315f, .076f), i % 3 == 0 ? 0xF1C06F : Butter, .018f, new(-6, 0, 0));
            }
            if (bottom == 0)
                m.Box(new(x, .19f, .018f), new(width, .37f, .16f), Stone);
            m.Box(new(x, 3.12f, .04f), new(width, .14f, .16f), Cream);
            m.Box(new(x, 5.86f, .03f), new(width, .23f, .22f), Ivory);
        }

        void Window(float x, float y, bool shutters)
        {
            var p = new Vector3(x, y, 0);
            m.Box(p + new Vector3(0, 0, .07f), new(1.54f, 1.74f, .13f), Ivory, .055f);
            m.Box(p + new Vector3(0, 0, .15f), new(1.29f, 1.49f, .055f), Pine);
            m.Box(p + new Vector3(0, 0, .18f), new(1.2f, 1.4f, .04f), Glass);
            m.Box(p + new Vector3(0, .39f, .204f), new(1.18f, .6f, .012f), 0x78ABBA, 0);
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(p + new Vector3(side * .3f, .34f, .216f), new(.065f, .55f, .012f), 0xA3CCD1, 0, new(0, 0, -31));
                if (!shutters) continue;
                float sx = side * .98f;
                m.Box(p + new Vector3(sx, 0, .11f), new(.41f, 1.68f, .11f), Pine);
                for (int i = 0; i < 7; i++)
                    m.Box(p + new Vector3(sx, -.66f + i * .22f, .17f), new(.34f, .185f, .075f), Sage, .017f, new(-12, 0, 0));
            }
            m.Box(p + new Vector3(0, 0, .223f), new(.072f, 1.46f, .065f), Ivory);
            m.Box(p + new Vector3(0, .04f, .225f), new(1.29f, .072f, .065f), Ivory);
            m.Box(p + new Vector3(0, -.87f, .155f), new(1.77f, .135f, .34f), Cream);
            if (shutters && y < 2)
            {
                m.Box(p + new Vector3(0, -.94f, .36f), new(1.48f, .29f, .32f), Oak);
                m.Box(p + new Vector3(0, -.815f, .36f), new(1.56f, .09f, .37f), Wood);
                for (int i = 0; i < 8; i++)
                    Bloom(p + new Vector3(-.61f + i * .175f, Range(-.74f, -.61f), .4f), i % 3 == 0 ? Gold : 0xEC564B);
            }
        }

        void Bloom(Vector3 p, int colour)
        {
            m.Oval(p + Vector3.down * .09f, new(.14f, .12f, .12f), Leaf, 8);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * .4f;
                m.Oval(p + new Vector3(Mathf.Sin(a) * .052f, Mathf.Cos(a) * .052f, .068f), Vector3.one * .048f, colour, 6);
            }
            m.Oval(p + Vector3.forward * .11f, Vector3.one * .037f, Ivory, 6);
        }

        void RoundWindow(float x, float y, float radius)
        {
            m.Oval(new(x, y, .04f), new(radius, radius, .12f), Ivory, 24);
            m.Oval(new(x, y, .125f), new(radius * .79f, radius * .79f, .1f), Glass, 24);
            for (int i = 0; i < 2; i++)
                m.Box(new(x, y, .21f), new(radius * 1.65f, .08f, .065f), Ivory, .025f, new(0, 0, i * 90));
        }

        void Porch()
        {
            m.Box(new(2.5f, .045f, .94f), new(3.72f, .1f, 2.05f), Wood);
            for (int i = 0; i < 7; i++)
                m.Box(new(2.5f, .106f, .14f + i * .28f), new(3.74f, .048f, .275f), Oak, .012f);
            m.Box(new(2.5f, .133f, .63f), new(1.32f, .018f, .71f), Pine, 0);
            m.Box(new(2.5f, 2.52f, .07f), new(2.04f, .22f, .24f), Ivory);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(2.5f + s * .9f, 1.23f, .08f), new(.19f, 2.46f, .24f), Ivory);
                float x = 2.5f + 1.59f * s;
                m.Box(new(x, 1.46f, 1.69f), new(.18f, 2.76f, .18f), Ivory);
                m.Box(new(x, .45f, 1.69f), new(.33f, .7f, .33f), Pine);
                Block(new(20 + x, 1.42f, -136.31f), new(.3f, 2.84f, .3f), true);
                m.Box(new(x, .79f, 1.69f), new(.4f, .13f, .4f), Sage);
                m.Box(new(x - s * .27f, 2.43f, 1.69f), new(.13f, .88f, .16f), Cream, .025f, new(0, 0, s * 45));
            }
            m.Box(new(2.5f, 2.81f, 1.72f), new(4.02f, .22f, .22f), Ivory);
            m.Box(new(2.5f, 3.1f, 1), new(4.25f, .19f, 2.28f), Pine, .055f, new(12, 0, 0));
            for (int i = 0; i < 10; i++)
                m.Box(new(.55f + i * .43f, 3.2f, 1), new(.06f, .055f, 2.26f), Sage, .02f, new(12, 0, 0));
            // The working leaf replaces this open-door placeholder in the playable town.
            if (!Application.isPlaying || !FindAnyObjectByType<Base.FurnitureDirector>())
            {
                m.Box(new(1.75f, 1.27f, -1), new(.085f, 2.33f, 1.6f), Pine);
                foreach (float y in new[] { .72f, 1.8f })
                    m.Box(new(1.75f, y, -1), new(.13f, .9f, 1.29f), Sage);
                m.Oval(new(1.86f, 1.23f, -1.62f), Vector3.one * .079f, Gold);
            }
            Lantern(new(3.86f, 1.94f, .3f));
        }

        void Lantern(Vector3 p)
        {
            m.Box(p, new(.26f, .4f, .24f), 0xFFCE65, .065f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(p + Vector3.up * (.21f * s), new(.35f, .087f, .32f), Iron);
                m.Box(p + Vector3.right * (.124f * s), new(.04f, .4f, .26f), Iron);
            }
            m.Box(p + new Vector3(0,.24f,-.14f), new(.09f,.1f,.41f), Iron);
        }

        // Paired pitches. The barn has a second, steeper run down to the eaves.
        void Roof(float length, float halfDepth, float low, float high, int colour, bool tiled = false)
        {
            for (int s = -1; s <= 1; s += 2)
                Pitch(s, length, 0, high, halfDepth, low, colour, tiled);
            m.Box(new(0, high + .04f, 0), new(length * 2 + .18f, .24f, .35f), colour, .095f);
        }

        void Pitch(int side, float length, float start, float top, float end, float bottom, int colour, bool tiled)
        {
            float angle = side * Mathf.Atan2(top - bottom, end - start) * Mathf.Rad2Deg;
            var angles = new Vector3(angle, 0, 0);
            var rotation = Quaternion.Euler(angles);
            var run = new Vector2(end - start, top - bottom).magnitude;
            var center = new Vector3(0, (top + bottom) * .5f, side * (start + end) * .5f);
            m.Box(center, new(length * 2, .23f, run + .08f), colour, .05f, angles);
            m.Box(new(0, bottom - .09f, end * side), new(length * 2, .25f, .19f), Cream);
            foreach (int edge in new[] { -1, 1 })
                m.Box(center + Vector3.right * (edge * length), new(.19f, .34f, run + .28f), Ivory, .04f, angles);
            if (tiled)
            {
                for (int i = 0; i < 10; i++)
                for (int j = 0; j < 16; j++)
                {
                    var p = new Vector3((j - 7.5f) * length / 8, .132f, (i - 4.5f) * run / 10);
                    m.Box(center + rotation * p, new(length / 8, .101f, run / 10 + .055f),
                        random.Next(5) == 0 ? 0xC45637 : Red, .047f, new(angle - side * 5, 0, 0));
                }
            }
            else
            {
                int count = Mathf.CeilToInt(length * 2);
                for (int i = 1; i < count; i++)
                    m.Box(center + rotation * new Vector3(length * (2f * i / count - 1), .125f, 0),
                        new(.074f, .085f, run), 0x527386, .027f, angles);
            }
        }

        void Barn()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                m.Space(new(40, 0, -144 + s * 5), s > 0 ? 0 : 180);
                m.Box(new(0, 4, -.12f), new(14, 8, .24f), Brick);
                for (int j = -17; j <= 17; j++)
                {
                    float x = j * .4f;
                    float y = Mathf.Abs(x) < 5 ? 11.96f - .32f * Mathf.Abs(x) : 10.36f - (Mathf.Abs(x) - 5) * 1.08f;
                    m.Box(new(x, y / 2, -.034f), new(.403f, y, .19f), j % 3 == 0 ? 0xAF372D : 0xBA4030, .024f);
                    m.Box(new(x, y / 2, .073f), new(.055f, y, .05f), Red, .014f);
                }
                m.Box(new(0, 5.33f, .12f), new(14, .25f, .21f), Ivory);
                m.Box(new(0, .26f, .12f), new(14, .5f, .18f), Stone);
                BarnDoors(0, 2.56f, 5.2f, 5);
                Block(new(40, 2.6f, -144 + s * 5.22f), new(5.56f, 5.2f, .48f));
                BarnDoors(0, 7.2f, 3.14f, 2.78f);
                RoundWindow(0, 9.88f, .77f);
                foreach (int edge in new[] { -1, 1 })
                {
                    m.Box(new(edge * 6.95f, 4, .01f), new(.33f, 8.08f, .33f), Ivory);
                    Window(edge * 4.79f, 2.62f, false);
                    Window(edge * 4.79f, 6.79f, false);
                    Lantern(new(edge * 3.13f, 3.44f, .37f));
                }
                m.Space(new(40 + 7 * s, 0, -144), 90 * s);
                m.Box(new(0, 4, -.1f), new(10, 8, .2f), Brick);
                for (int j = -12; j <= 12; j++)
                    m.Box(new(j * .4f, 4, .047f), new(.055f, 8, .11f), Red);
                foreach (float x in new[] { -3.3f, 0, 3.3f })
                {
                    Window(x, 6.67f, false);
                    Window(x, 2.32f, false);
                }
                foreach (float y in new[] { .34f, 5.31f, 7.86f })
                    m.Box(new(0, y, .085f), new(10, .26f, .2f), Cream);
            }
            m.Space(new(40, 0, -144), 90);
            Roof(5.59f, 5, 10.41f, 12.01f, Slate);
            foreach (int s in new[] { -1, 1 })
                Pitch(s, 5.59f, 5, 10.41f, 7.52f, 7.68f, Slate, false);
            // Louvered cupola and brass weather vane.
            m.Space(new(40, 11.64f, -144));
            m.Box(new(0, .91f, 0), new(2.12f, 1.85f, 2.12f), Ivory);
            foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 5; i++)
            {
                m.Box(new(0, .68f + i * .22f, s * 1.07f), new(1.54f, .14f, .12f), Pine);
                m.Box(new(s * 1.07f, .68f + i * .22f, 0), new(.12f, .14f, 1.54f), Pine);
            }
            for (int i = 0; i < 4; i++)
            {
                m.Space(new(40, 11.64f, -144), i * 90);
                m.Panel(new(-1.45f, 1.84f, 1.45f), new(1.45f, 1.84f, 1.45f), new(0, 3.13f, 0), new(0, 3.13f, 0), Slate);
                m.Box(new(0, 1.84f, 1.41f), new(2.91f, .15f, .14f), Iron);
            }
            m.Space(new(40, 14.71f, -144));
            m.Box(new(0, .57f, 0), new(.075f, 1.28f, .075f), Iron);
            m.Box(new(0, .84f, 0), new(1.9f, .078f, .09f), Gold);
            foreach (int s in new[] { -1, 1 })
                m.Box(new(.79f, .84f + .13f * s, 0), new(.48f, .09f, .1f), Gold, .03f, new(0, 0, -s * 35));
            m.Oval(new(0, 1.23f, 0), Vector3.one * .14f, Gold);
            m.Batch("Red barn · gambrel, loft and cupola");
        }

        void BarnDoors(float x, float y, float width, float height)
        {
            m.Box(new(x, y, .13f), new(width + .36f, height + .28f, .2f), Ivory);
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = x + s * width * .25f;
                m.Box(new(cx, y, .25f), new(width / 2 - .04f, height, .12f), 0x812D2B);
                for (int i = -2; i <= 2; i++)
                    m.Box(new(cx + i * width * .098f, y, .31f), new(width * .091f, height, .045f), Brick, .014f);
                float angle = Mathf.Atan2(height, width / 2) * Mathf.Rad2Deg;
                foreach (int d in new[] { -1, 1 })
                    m.Box(new(cx, y, .39f), new(new Vector2(width / 2, height).magnitude - .13f, .138f, .09f), Cream, .025f, new(0, 0, d * angle));
                m.Box(new(x + s * .065f, y, .4f), new(.11f, height, .14f), Ivory);
                m.Box(new(x + s * .21f, y - .12f, .51f), new(.09f, .38f, .12f), Iron);
            }
        }

        void Kitchen()
        {
            m.Space(new(20, 0, -142));
            m.Box(new(0, 3.4f, 0), new(10, .2f, 8), Ivory, 0);
            for (int j = 0; j < 23; j++)
                m.Box(new(0, .051f, -3.63f + j * .33f), new(9.6f, .1f, .333f), j % 3 == 0 ? Oak : 0xAD7043, .009f);
            for (int j = -2; j <= 2; j++)
                m.Box(new(j * 2.1f, 3.19f, 0), new(.19f, .22f, 7.6f), Wood);
            // A woven runner, pendant and painted beadboard.
            m.Box(new(0, .108f, .45f), new(3.3f, .012f, 4.6f), Pine, 0);
            for (int i = 0; i < 17; i++)
                m.Box(new(0, .118f, -1.64f + i * .26f), new(3.12f, .01f, i % 4 == 0 ? .14f : .053f), i % 4 == 0 ? Cream : Sage, 0);
            m.Oval(new(0, 2.96f, 0), new(.41f, .16f, .41f), Pine, 20);
            m.Oval(new(0, 2.85f, 0), new(.31f, .14f, .31f), 0xFFE8A0, 20);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(4.77f * s, .64f, 0), new(.05f, 1.09f, 7.6f), Sage);
                m.Box(new(4.73f * s, 1.2f, 0), new(.11f, .085f, 7.6f), Pine);
            }
            m.Space(new(20, 0, -145.8f));
            m.Box(new(0, .64f, .03f), new(9.5f, 1.09f, .07f), Sage);
            m.Box(new(0, 1.2f, .06f), new(9.5f, .085f, .11f), Pine);
            for (int i = -4; i <= 4; i++)
                m.Box(new(i, .65f, .08f), new(.05f, 1.06f, .048f), Mint);
            Window(0, 2.1f, false);
            foreach (int s in new[] { -1, 1 })
            {
                float x = 2.59f * s;
                m.Box(new(x, 1.67f, .22f), new(2.37f, .13f, .45f), Wood);
                for (int j = -2; j <= 2; j++)
                {
                    var jar = new Vector3(x + j * .393f, 1.93f, .22f);
                    m.Box(jar, new(.28f, .4f, .25f), j % 2 == 0 ? Brick : Honey, .08f);
                    m.Box(jar + Vector3.up * .21f, new(.26f, .07f, .26f), Cream);
                    m.Box(jar + Vector3.forward * .128f, new(.18f, .14f, .014f), Ivory);
                }
            }
            // Painted two-door pantry and enamel range on the east wall.
            m.Space(new(24.8f, .1f, -141.6f), -90);
            m.Box(new(0, 1, .25f), new(1.6f, 2, .5f), Pine);
            m.Box(new(0, 2, .27f), new(1.75f, .13f, .63f), Cream);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(s * .39f, 1, .527f), new(.75f, 1.86f, .075f), Sage);
                m.Box(new(s * .39f, 1, .569f), new(.54f, 1.64f, .03f), Mint);
                m.Oval(new(s * .12f, .97f, .635f), Vector3.one * .056f, Gold);
            }
            m.Box(new(-2, .46f, .4f), new(.8f, .92f, .8f), Red, .063f);
            m.Box(new(-2, .4f, .802f), new(.65f, .52f, .045f), Iron);
            m.Box(new(-2, .63f, .86f), new(.62f, .05f, .076f), Cream);
            m.Box(new(-2, .94f, .4f), new(.88f, .08f, .83f), Iron);
            for (int j = -1; j <= 1; j++)
                m.Oval(new(-2 + .21f * j, .797f, .83f), Vector3.one * .061f, Ivory);
            m.Oval(new(-2, 1.12f, .4f), new(.23f, .19f, .23f), Gold, 16);
            m.Box(new(-2, 1.3f, .4f), new(.18f, .08f, .1f), Iron);
            m.Space(new(21.8f, .1f, -143.8f));
            m.Box(new(0, .75f, 0), new(1.5f, .13f, 1.09f), Oak);
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                m.Box(new(.56f * x, .36f, .36f * z), new(.13f, .72f, .13f), Wood);
            m.Box(new(0, .824f, 0), new(.67f, .02f, 1.1f), Ivory);
            m.Oval(new(0, .91f, 0), new(.34f, .13f, .32f), Sage, 16);
            for (int i = 0; i < 5; i++)
                m.Oval(new(Mathf.Sin(i * 1.257f) * .18f, 1.04f, Mathf.Cos(i * 1.257f) * .18f), Vector3.one * .103f, i % 2 == 0 ? Red : Gold, 14);
            // Dress the existing workstation colliders. Leave both packing surfaces clear.
            m.Space(new(15.7f, 0, -142.5f), 90);
            m.Box(new(0, 1.06f, 0), new(3.55f, .11f, 1.13f), Oak);
            m.Box(new(0, .56f, .505f), new(3.41f, .91f, .06f), Pine);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * .84f;
                m.Box(new(x, .58f, .55f), new(.79f, .76f, .053f), Sage);
                m.Box(new(x, .58f, .58f), new(.65f, .62f, .036f), Mint);
                m.Box(new(x, .77f, .63f), new(.26f, .045f, .074f), Gold);
            }
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(s * 1.71f, .56f, 0), new(.06f, .93f, 1.06f), Pine);
                m.Box(new(s * .8f, 1.12f, 0), new(1.24f, .013f, .82f), Cream, 0);
            }
            m.Space(new(24.45f, .1f, -139.4f), -90);
            m.Box(new(0, .42f, 0), new(.94f, .85f, .59f), Pine);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(.225f * s, .43f, .31f), new(.42f, .75f, .052f), Sage);
                m.Oval(new(.082f * s, .65f, .36f), Vector3.one * .04f, Gold);
            }
            m.Box(new(0, .91f, 0), new(.97f, .16f, .65f), Ivory, .06f);
            m.Box(new(0, .99f, .053f), new(.74f, .026f, .39f), 0x467488);
            m.Box(new(0, 1.22f, -.085f), new(.06f, .06f, .29f), Iron);
            m.Box(new(0, 1.19f, .04f), new(.062f, .105f, .062f), Iron);
            m.Batch("Kitchen · enamel stove, pantry and preserves");
        }

        void Coop()
        {
            m.Space(new(38, 0, -160));
            m.Box(new(0, 1.29f, 0), new(4, 2.46f, 3), Sage, .09f);
            for (int j = -6; j <= 6; j++)
                m.Box(new(j * .303f, 1.29f, 1.51f), new(.27f, 2.45f, .06f), Mint);
            for (int i = 0; i < 6; i++)
                m.Box(new(0, 2.59f + .14f * i, 0), new(4.18f - i * .69f, .17f, 3), Sage);
            m.Box(new(.94f, .75f, 1.59f), new(1.13f, 1.41f, .12f), Cream);
            m.Box(new(.94f, .68f, 1.68f), new(.88f, 1.25f, .09f), Dark);
            m.Space(new(38, 0, -158.47f));
            Window(-.93f, 1.35f, false);
            m.Space(new(38, 0, -160), 90);
            Roof(1.88f, 2.33f, 2.43f, 3.48f, Brick);
            foreach (var bale in new[] { "HayBale_A", "HayBale_B", "HayBale_C" })
            {
                var old = transform.Find(bale);
                if (old == null) continue;
                m.Space(old.localPosition);
                m.Box(Vector3.zero, new(1.61f, 1.21f, 1.22f), 0xE3AB43, .21f);
                foreach (int s in new[] { -1, 1 })
                    m.Box(new(.46f * s, 0, 0), new(.082f, 1.24f, 1.26f), Wood);
                for (int i = 0; i < 12; i++)
                    m.Box(new(Range(-.6f,.6f),Range(-.43f,.43f),.612f), new(.24f,.035f,.02f), Gold, 0, new(0,0,Range(-9,9)));
            }
            Hen(new(38.96f,.02f,-157.97f), -35);
            Hen(new(37.21f,.02f,-157.33f), 54);
            Hen(new(38.53f,.02f,-156.62f), 155);
            m.Batch("Henhouse · hens and bound straw");
        }

        void Hen(Vector3 p, float yaw)
        {
            m.Space(p, yaw);
            m.Oval(new(0,.36f,0), new(.235f,.26f,.34f), Ivory, 14);
            m.Oval(new(0,.59f,.19f), new(.155f,.21f,.17f), Ivory, 12);
            m.Oval(new(0,.57f,.36f), new(.075f,.05f,.103f), Gold);
            m.Oval(new(0,.8f,.17f), new(.054f,.083f,.11f), Red);
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(.11f*s,.629f,.3f), Vector3.one * .026f, Iron);
                m.Oval(new(.196f*s,.39f,-.035f), new(.085f,.16f,.22f), Cream);
                m.Box(new(.092f*s,.12f,0), new(.042f,.23f,.039f), Honey);
                m.Box(new(.092f*s,.043f,.042f), new(.08f,.036f,.163f), Gold);
                m.Oval(new(.072f*s,.51f,-.27f), new(.069f,.19f,.079f), Pine, 10, new(-38,0,0));
            }
        }

        void Yard()
        {
            m.Space(new(30, 0, -150));
            m.Box(new(0, .009f, 0), new(40, .02f, 40), Lawn, 0);
            // Shallow dirt tracks fork at the gate. Keep the terrain under the kitchen floor.
            Track(new(0, 20), new(-1, 7), 1.78f, .024f);
            Track(new(-1, 7), new(0, -4), 2, .026f);
            Track(new(0, -4), new(8, -7), 1.32f, .028f);
            Track(new(-.6f, 16.4f), new(-7.45f, 14.12f), 1.13f, .03f);
            Track(new(-.82f, 14.1f), new(10, 13.5f), 1.46f, .032f);
            Track(new(10, 13.5f), new(10, 11), 2.55f, .034f);
            for (int i = 0; i < 7; i++)
                m.Oval(new(-1.74f - i * .91f, .043f, 16.08f - i * .325f), new(.44f, .018f, Range(.44f,.69f)), i % 2 == 0 ? 0xDBBA8A : 0xE7C999);
            for (int i = 0; i < 65; i++)
                m.Oval(new(Range(-1.25f,.5f), .04f, Range(-3,19)), new(Range(.04f,.16f),.012f,.069f), 0xAE8053, 6);
            m.Space(Vector3.zero);
            foreach (Transform piece in transform.Find("FarmFence"))
            {
                var p = piece.localPosition;
                if (piece.name == "Post")
                {
                    m.Box(p, new(.205f, 1.25f, .205f), Cream);
                    m.Box(p + Vector3.up * .641f, new(.26f, .123f, .26f), Ivory);
                }
                else m.Box(p, piece.localScale, Ivory, .028f, piece.localEulerAngles);
            }

            m.Space(new(30, 2.6f, -129));
            m.Box(new(0, 0, -.19f), new(6.67f, 1.29f, .28f), Oak, .1f);
            m.Box(new(0, 0, -.062f), new(6.39f, 1.08f, .09f), Pine);
            m.Box(new(0, .67f, -.16f), new(6.94f, .14f, .66f), Red, .048f);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 3.05f;
                m.Box(new(x, -1.05f, -.35f), new(.29f, 3.15f, .32f), Wood, .047f);
                m.Box(new(x, -2.34f, -.35f), new(.48f, .64f, .52f), Stone, .075f);
                Block(new(30 + x, 1.56f, -129.35f), new(.36f, 3.12f, .38f), true);
                m.Box(new(x - .36f * side, -.99f, -.34f), new(.16f, 1.2f, .21f), Oak, .03f, new(0, 0, side * 45));
                Lantern(new(x, -1, -.02f));
                m.Oval(new(side * 2.69f, 0, -.004f), new(.145f, .21f, .045f), Ivory, 14);
            }
            m.Batch("Gate · painted rail fence and footpaths");

            // Orchard beyond the fence keeps the main yard open for movement.
            foreach (var tree in new Vector3[] {
                new(13,0,-127), new(7,0,-135), new(6,0,-148), new(8,0,-161),
                new(15,0,-172), new(26,0,-174), new(43,0,-173), new(52,0,-164),
                new(53,0,-153), new(53,0,-139), new(47,0,-127) })
                Tree(tree, Range(.77f, 1.28f));
            m.Batch("Apple orchard");

            m.Space(Vector3.zero);
            foreach (var point in new Vector3[] { new(16,0,-137.36f), new(17.4f,0,-137.4f),
                new(19.5f,0,-137.45f), new(25.1f,0,-137.6f), new(33.2f,0,-138.1f),
                new(46.3f,0,-138.3f), new(26.4f,0,-130.6f), new(33.82f,0,-130.7f),
                new(11.1f,0,-144), new(49,0,-163), new(21,0,-169) })
            {
                m.Oval(point + Vector3.up * .23f, new(.93f,.52f,.66f), Leaf, 12);
                for (int i = 0; i < 6; i++)
                    Bloom(point + new Vector3(Range(-.65f,.65f), Range(.46f,.78f), .44f), i % 2 == 0 ? Ivory : Gold);
            }
            for (int i = 0; i < 140; i++)
            {
                var x = Range(10.5f,49.5f);
                var z = Range(-169,-130.6f);
                if (x > 14 && x < 48 && z > -149 && z < -136 || Mathf.Abs(x-30) < 2.6f || z > -136 && x > 20 && x < 43) continue;
                for (int j = -1; j <= 1; j++)
                    m.Oval(new(x + j * .1f,.104f,z), new(.055f,Range(.1f,.23f),.064f), j == 1 ? Lime : Leaf, 6, new(0,0,-j*27));
            }
            m.Batch("Wildflowers and meadow");

            // Rows of cabbages and pumpkins behind the cottage.
            for (int row = 0; row < 5; row++)
            {
                m.Space(new(18, 0, -151 - row * 2.34f));
                m.Box(new(0, .06f, 0), new(10, .105f, 1.61f), Soil, .05f);
                foreach (int s in new[] { -1, 1 })
                    m.Box(new(0, .13f, .79f*s), new(10.15f, .22f, .092f), Oak);
                for (int i = 0; i < 10; i++)
                {
                    var p = new Vector3(-4.49f + i, .36f, Range(-.19f,.19f));
                    if (row % 2 == 0)
                    {
                        for (int j = 0; j < 6; j++)
                            m.Oval(p + Quaternion.Euler(0, j * 60, 0) * Vector3.forward * .167f, new(.22f,.29f,.22f), j % 2 == 0 ? Clay : 0xF79534);
                        m.Box(p + Vector3.up * .33f, new(.08f,.19f,.085f), Moss, .023f, new(0,0,-16));
                    }
                    else
                    {
                        m.Oval(p, Vector3.one * .32f, Lime);
                        for (int j = 0; j < 5; j++)
                            m.Oval(p + Quaternion.Euler(0, j * 72, 0) * Vector3.forward * .26f, new(.24f,.25f,.115f),
                                j % 2 == 0 ? Leaf : Moss, 8, new(32,j * 72,0));
                    }
                }
            }
            m.Batch("Vegetable patch");
        }

        void Track(Vector2 a, Vector2 b, float width, float y)
        {
            var n = Vector2.Perpendicular((b-a).normalized) * width;
            Vector3 At(Vector2 p) => new(p.x, y, p.y);
            m.Panel(At(a+n), At(b+n), At(b-n), At(a-n), Path);
            // Flat end caps share the track normal so the join stays invisible in raking light.
            Vector3 Rim(int i) => At(b + new Vector2(Mathf.Sin(i * Mathf.PI / 8), Mathf.Cos(i * Mathf.PI / 8)) * width);
            for (int i = 0; i < 16; i += 2)
                m.Panel(At(b), Rim(i), Rim(i + 1), Rim(i + 2), Path);
        }

        void Tree(Vector3 p, float size)
        {
            m.Space(p, Range(0, 360));
            Block(p + Vector3.up * (2 * size), new Vector3(.69f, 4, .69f) * size, true);
            m.Box(new(0, 1.89f * size, 0), new Vector3(.69f, 4.2f, .69f) * size, Wood, .26f, new(0,0,5));
            foreach (int s in new[] { -1, 1 })
                m.Box(new Vector3(s * .67f, 3.01f, 0) * size, new Vector3(.39f, 2.38f, .41f) * size, Wood, .12f, new(0, 0, -42 * s));
            for (int i = 0; i < 6; i++)
            {
                var dir = new Vector3(Mathf.Sin(i * 1.257f), 0, Mathf.Cos(i * 1.257f));
                var center = i == 5 ? new Vector3(0,6.1f,0) : dir * 1.49f + Vector3.up * Range(3.8f, 4.8f);
                m.Oval(center * size, new Vector3(1.94f,1.83f,1.93f)*size, i == 5 ? 0x86AC43 : i % 2 == 0 ? Leaf : Moss, 14);
                for (int j = 0; j < 3; j++)
                    m.Oval((center + dir * 1.73f + Vector3.down * .69f + Vector3.Cross(dir, Vector3.up) * (j - 1) * .62f) * size,
                        Vector3.one * .16f * size, 0xE85232);
            }
        }
    }
}
