using System.Collections.Generic;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.World
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class EddaModel : MonoBehaviour
    {
        const int Skin = 0xF1B18A, Rose = 0xE89077, Lip = 0xAD514C, Ink = 0x402633;
        const int Snow = 0xFFF6DF, Silver = 0xE6E0D9, Ash = 0xA699A3, Gold = 0xECAF4B;
        const int Scarf = 0xC93742, Plum = 0x503455, Knit = 0x86559E, Rib = 0x653F79;
        const int Apron = 0xFFE6B7, Sage = 0x398177, Boot = 0x674039;
        readonly List<Object> assets = new();
        readonly List<Renderer> placeholders = new();
        Transform model, head, arm;
        readonly Transform[] eyes = new Transform[2];
        FarmMesh m;
        float glance, nod, greeting, blink;
        bool nearby;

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

        void Build()
        {
            if (!this || !isActiveAndEnabled || model || !gameObject.scene.isLoaded) return;
            // Older scenes have a primitive stand-in. Keep the vendor, label and physics on the original object.
            foreach (string part in new[] { "Body", "Apron", "Head", "Headscarf", "ScarfKnot", "Glasses" })
            {
                var child = transform.Find(part);
                if (!child || !child.TryGetComponent<MeshRenderer>(out var renderer) || renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                placeholders.Add(renderer);
            }
            model = new GameObject("Edda") { hideFlags = HideFlags.DontSave }.transform;
            model.SetParent(transform, false);
            model.localScale = Vector3.one * .01f; // Sculpt in centimetres.
            model.localPosition = Vector3.up * .03f;
            m = new FarmMesh(model, assets);
            Outfit();
            Face();
            m.Finish();
            m = null;
            greeting = 4;
            blink = 2;
            nearby = false;
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= Build;
#endif
            foreach (var r in placeholders) if (r) r.forceRenderingOff = false;
            placeholders.Clear();
            if (model) Release(model.gameObject);
            model = null;
            foreach (var asset in assets) Release(asset);
            assets.Clear();
        }

        static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        void Outfit()
        {
            foreach (int s in new[] { -1, 1 })
            {
                m.Space(new(s * 11, 0, s * 1.7f), 10 * s);
                m.Profile(Plum, 180, (6,4,4,0),(15,4,4,0),(28,5.5f,6,0),(46,6,6,0));
                m.Profile(Boot, 180, (1,5,10,3),(3,5.8f,11,3),(6,5.8f,11,3),(8,5,8,1),(12,4.7f,5,0),(13,4.3f,4.6f,0));
                m.Box(new(0,1.4f,3), new(11.5f,2.8f,22), Ink, 1.35f);
                m.Box(new(0,8,7), new(9,1,2), Ink, .45f);
                m.Box(new(0,8.6f,7), new(3,1,2.5f), Gold, .45f);
            }
            m.Space(Vector3.zero);
            m.Profile(Plum,180,(32,.01f,.01f,0),(32,29,23,0),(33,30,24,0),(40,29,23,0),
                (69,25,20,0),(83,23,18,0),(91,19,16,0));
            m.Profile(Rib,180,(34,30.1f,24.1f,0),(36,29.8f,23.9f,0));
            m.Profile(Knit,180,(75,20,17,0),(76,26,21,0),(80,26,21,0),(89,23,19,0),
                (99,22,19,1),(107,22,19,1),(114,21,16,0),(118,18,13,0),(121,10,10,0),(121,1,1,0));
            m.Profile(Skin,180,(119,8,8,1),(122,7,7,2),(126,6.4f,7,3),(132,7,7,3));
            for (int i=0;i<17;i++)
            {
                float a = i*Mathf.PI*2/17;
                m.Oval(new(9.7f*Mathf.Sin(a),122-2.5f*Mathf.Cos(a),1+11.7f*Mathf.Cos(a)),Vector3.one*1.56f,Snow,14);
            }
            m.Oval(new(0,117,14),new(2.25f,2.55f,1.4f),Gold,18);
            m.Oval(new(0,117,15),new(1.6f,1.9f,1),Sage,18);
            m.Profile(Rib,180,(118,11,10,1),(120,11,10,1),(122,8,8,1));
            m.Profile(Apron,61,(41,30,24,0),(66,27,22,0),(80,27,22,0),(89,24,20,0));
            m.Profile(Scarf,61,(43,30.1f,24.2f,0),(44,30,24.1f,0));
            m.Profile(Apron,33,(88,24,20,0),(99,23,20,1),(107,23,20,1),(112,22,18,0));
            m.Profile(Snow,180,(86,25,21,0),(90,24,20.5f,0));
            foreach (int s in new[] { -1, 1 })
            {
                m.Tube(Apron, 1.8f, new(s*10,110,16),new(s*12,116,11),new(s*13,119,4),new(s*13,119,-5),new(s*12,114,-11),new(s*10,89,-18));
                m.Oval(new(s*10,111,16.9f),Vector3.one * 1.14f,Gold,14);
                m.Oval(new(s*6,88,-21),new(6.5f,3.6f,2.4f),Apron,16,new(0,0,s*21));
                m.Oval(new(s*4,79,-22),new(2.4f,10,1.5f),Apron,16,new(0,0,s*20));
            }
            m.Profile(Snow,21,(58,28,23.4f,0),(60,28,23.6f,0),(72,28,23.1f,0));
            m.Profile(Scarf,21,(70,28.1f,23.3f,0),(71,28.1f,23.3f,0));
            // An embroidered apple on the pocket.
            foreach (int s in new[] { -1, 1 })
                m.Oval(new(1.3f*s,64,23.5f),new(2.2f,2.6f,.55f),Scarf,16,new(0,0,-s*14));
            m.Oval(new(1,67.3f,23.5f),new(1.65f,.74f,.45f),Sage,14,new(0,0,27));

            // Bent left sleeve and fingers resting on her waist.
            m.Oval(new(-25,103,1),new(8,17,8),Knit,24,new(0,0,-32));
            m.Oval(new(-33,92,3),new(7.1f,7.4f,7.3f),Knit,20);
            m.Tube(Knit,6.6f,new(-33,92,3),new(-31,90,8),new(-26,88,13));
            m.Oval(new(-27,88,12),new(6.7f,6.6f,4.7f),Rib,24,new(12,45,0));
            m.Oval(new(-22,87,15),new(6,4.5f,3.3f),Skin,18,new(0,31,12));
            for (int i=0;i<4;i++)
                m.Oval(new(-18+i*.57f,89-i*1.84f,17.3f),new(4.1f,1.09f,1.22f),Skin,12,new(0,-25,-8));
            m.Oval(new(-21,91,14.9f),new(3.8f,1.5f,1.5f),Skin,14,new(0,0,34));
            m.Oval(new(24,102,2),new(8,17,8),Knit,24,new(-12,0,21));
            m.Oval(new(29,90,5),Vector3.one*7.1f,Knit,20);
            m.Batch("Sunday best");

            m.Profile(Knit,180,(-5,1,1,0),(-3,6,6,0),(2,7,7,0),(10,6,6,0),(17,4.6f,4.6f,0));
            m.Profile(Rib,180,(15,5.3f,5.3f,0),(18,5,5,0),(19,3.4f,3.4f,0));
            m.Oval(new(0,22,0),new(4.1f,6,2.6f),Skin,22);
            for (int i=0;i<4;i++)
                m.Oval(new((i-1.5f)*2,28-(i==3?1:0),0),new(1.04f,4.7f-Mathf.Abs(i-1)*.55f,1.1f),Skin,14,new(0,0,(1.5f-i)*6));
            m.Oval(new(-4.4f,23,1.2f),new(1.5f,4,1.6f),Skin,16,new(0,0,32));
            arm = m.Batch("Greeting");
            arm.localPosition = new(29,90,5);
            arm.localRotation = Quaternion.Euler(0,0,-164) * Quaternion.Euler(24,55,0);
        }

        void Face()
        {
            m.Profile(Skin,180,(-15,.1f,.1f,3),(-14,5,6,3),(-12,8,8,2),(-9,11,10,1),
                (-6,12.6f,11.5f,.5f),(-3,12.7f,11.8f,0),(1,12,11.4f,0),
                (6,12.3f,11.8f,0),(11,11,10,0),(14,7,7,0),(15,.1f,.1f,0));
            // Rolled silver hair, a high bun and a knotted berry-red scarf.
            m.Oval(new(0,5,-4),new(14.4f,13.1f,13),Ash,32);
            m.Oval(new(0,15,-12),new(9.5f,9,9.5f),Silver,32);
            for (int i=-3;i<=3;i++)
                m.Oval(new(i*2.5f,15,-12),new(2.5f,9.4f-i*i*.36f,10-i*i*.34f),Silver,24,new(19,0,0));
            m.Oval(new(0,7,-3),new(15,13,13.8f),Scarf,40,new(-15,0,0));
            for (int i=-6;i<=6;i++)
            {
                float a = i*.235f;
                m.Oval(new(12.25f*Mathf.Sin(a),8.6f+3*Mathf.Cos(a),8.1f*Mathf.Cos(a)),new(3.85f,5.3f,4.4f),Silver,22,new(-10,0,32));
                m.Oval(new(10*Mathf.Sin(a),7+9.8f*Mathf.Cos(a),6.14f),Vector3.one*.55f,Snow,10);
            }
            for (int s=-1;s<=1;s+=2)
            {
                m.Oval(new(8+s*3.1f,17+s*.7f,4),new(4.2f,2.6f,1.8f),Scarf,22,new(0,0,s*22+14));
                m.Oval(new(8+s*4,17+s*1.4f,5.75f),Vector3.one*.56f,Snow);
                m.Oval(new(s*12,4,2),new(2.6f,6,4),Silver,22,new(-12,0,s*8));
                m.Oval(new(s*12.5f,-2,0),new(2.8f,4,2.2f),Skin,22);
                m.Oval(new(s*13.2f,-2,1.65f),new(1.4f,2.45f,.68f),Rose,16);
                m.Oval(new(s*13.4f,-5.2f,1.4f),Vector3.one*1.26f,Snow,18);
                m.Oval(new(s*7.4f,-5.2f,9.35f),new(3.1f,1.55f,.68f),Rose,20,new(0,s*33,0));
                m.Tube(Ash,.66f,new(2*s,5.6f,11.5f),new(4*s,6.3f,11.2f),new(6*s,6.4f,10.5f),new(8*s,5.5f,9));
                // Thin tortoiseshell frames tipped down her nose.
                var rim = new Vector3[41];
                for (int i=0;i<rim.Length;i++)
                {
                    float a = Mathf.PI*i/20;
                    rim[i] = new(s*(5.5f+4.35f*Mathf.Cos(a)), -.62f+4.1f*Mathf.Sin(a), 14.2f-1.5f*Mathf.Cos(a)-.48f*Mathf.Sin(a));
                }
                m.Tube(Ink,.32f,rim);
                m.Tube(Ink,.27f,new(s*9.8f,0,12.65f),new(s*12.7f,.51f,6),new(s*13.4f,.72f,0));
                m.Oval(new(s*9.81f,0,12.86f),Vector3.one*.48f,Gold,12);
                m.Oval(new(s*1.27f,-4.46f,14.52f),new(.58f,.29f,.29f),Lip,12);
            }
            m.Oval(new(8,17,5),Vector3.one*2.3f,Scarf,20);
            m.Oval(new(0,-1,11.5f),new(1.44f,3.9f,1.45f),Skin,24);
            m.Oval(new(0,-3.46f,13),new(2.68f,2,2.45f),0xF1A17C,24);
            m.Tube(Gold,.29f,new(-1.25f,0,15.62f),new(0,.42f,15.85f),new(1.25f,0,15.62f));
            m.Tube(Rose,.7f,new(-3,-8.3f,11.1f),new(0,-8.81f,11.47f),new(3,-8.3f,11.1f));
            var smile = new Vector3[17];
            for (int j=-8;j<=8;j++)
            {
                float t = j/8f;
                smile[j+8] = new(t*5.6f,-8.06f+1.68f*t*t+.37f*t,11.72f-1.04f*t*t);
            }
            m.Tube(0x77373A,.31f,smile);
            head = m.Batch("Edda · Sunday curls");
            head.localPosition = new(0,139,5);
            head.localRotation = Quaternion.Euler(-4,0,-4);
            for (int i=0;i<2;i++)
            {
                int s = i*2-1;
                m.Oval(new(0,.3f,0),new(3.17f,2.29f,1.38f),Ink,24);
                m.Oval(new(0,0,.21f),new(3.08f,2.25f,1.38f),Snow,24);
                m.Oval(new(-s*.34f,0,1.43f),new(1.58f,1.63f,.41f),Sage,22);
                m.Oval(new(-s*.36f,0,1.74f),new(1.05f,1.15f,.27f),Ink,20);
                m.Oval(new(-s*.36f+.43f,.53f,1.98f),Vector3.one*.35f,Snow,12);
                var eye = eyes[i] = m.Batch("Eye");
                eye.SetParent(head,false);
                eye.localPosition = new(s*4.85f,.51f,10.38f);
                eye.localRotation = Quaternion.Euler(0,s*20,0);
            }
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !model) return;
            var player = FirstPersonController.Local;
            var offset = player ? transform.InverseTransformPoint(player.transform.position) : Vector3.back;
            float angle = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
            bool visible = Mathf.Abs(angle) < 80 && offset.sqrMagnitude < (nearby ? 49 : 30);
            if (visible && !nearby) greeting = 0;
            nearby = visible;
            float dt = Time.deltaTime;
            greeting += dt;
            float wave = Mathf.SmoothStep(0,1,greeting/.48f) * Mathf.SmoothStep(1,0,(greeting-1.7f)/.54f);
            arm.localRotation = Quaternion.Euler(0,0,Mathf.Lerp(-164,-17+13*Mathf.Sin(12*greeting),wave))
                * Quaternion.Euler(Mathf.Lerp(24,9,wave)+32*Mathf.Sin(wave*Mathf.PI),55*(1-wave),0);
            glance = Mathf.MoveTowards(glance,visible ? Mathf.Clamp(angle,-48,48) : 0,dt*85);
            nod = Mathf.MoveTowards(nod,visible ? -6 : 0,dt*22);
            float breath = Mathf.Sin(Time.time*1.85f);
            head.localRotation = Quaternion.Euler(-3+nod+breath+wave*4,glance,-4+wave*7);
            model.localScale = new(.01f,.01f+breath*.000034f,.01f);
            blink -= dt;
            if (blink < 0) blink = 3.65f + Mathf.Sin(Time.time);
            float open = Mathf.SmoothStep(.06f,.94f-.15f*wave,Mathf.Abs(blink-.09f)/.09f);
            foreach (var eye in eyes) eye.localScale = new(1,open,1);
        }
    }
}
