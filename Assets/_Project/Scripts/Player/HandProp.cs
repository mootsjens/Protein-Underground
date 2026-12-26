using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.Player
{
    // Presentation only. Neither equipping a slot nor displaying a sale changes inventory.
    internal sealed partial class HandProp : MonoBehaviour
    {
        readonly List<Object> owned = new();
        readonly Dictionary<string, Transform> models = new();
        Transform current;
        string showing;

        internal const string Phone = "phone", Photo = "photo", Notebook = "notebook";
        /// <summary>Followed by the colour of each rolled-up mat, such as "yoga_mat:4E957F,EDA739".</summary>
        internal const string YogaMat = "yoga_mat:";

        internal void Display(string id)
        {
            if (showing == id) return;
            if (current) current.gameObject.SetActive(false);
            showing = id;
            if (id == null) return;
            if (!models.TryGetValue(id, out current))
            {
                var m = new FarmMesh(transform, owned);
                Build(m, id);
                current = m.Batch(id);
                current.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                m.Space(default, 180);
                if (Wares.Glow(m, id))
                {
                    var light = m.Batch(id + " glow", true);
                    light.SetParent(current, false);
                    var shine = light.GetComponent<MeshRenderer>();
                    shine.shadowCastingMode = ShadowCastingMode.Off;
                    shine.sharedMaterial.SetColor("_EmissionColor", new Color(.02f, .17f, .05f));
                }
                m.Finish();
                models.Add(id, current);
            }
            current.gameObject.SetActive(true);
        }

        void OnDestroy()
        {
            foreach (var asset in owned) if (asset) Destroy(asset);
        }

        const int Cream = 0xFFF0C7, Ink = 0x203441, Gold = 0xFFBA32, Pine = 0x24654D;
        static void Build(FarmMesh m, string id)
        {
            if (id == Phone) { DrawPhone(m); return; }
            if (id == Photo) { DrawPhoto(m); return; }
            if (id == Notebook) { DrawNotebook(m); return; }
            if (id.StartsWith(YogaMat, System.StringComparison.Ordinal))
            {
                // Standing on the palm and leaning over the shoulder, clear of the face. More of them side by side.
                var colours = id.Substring(YogaMat.Length).Split(',');
                var up = new Vector3(.26f,.87f,-.41f).normalized;
                var tilt = Quaternion.FromToRotation(Vector3.up,up).eulerAngles;
                for (int i = 0; i < colours.Length; i++)
                {
                    var at = colours.Length == 1 ? new Vector3(.01f,0,0) : new Vector3((i%2-.5f)*.108f+.05f,0,(i/2-.5f)*.108f);
                    int mat = System.Convert.ToInt32(colours[i],16);
                    m.Tube(mat,.052f,at+up*.015f,at+up*.57f);
                    foreach (float y in new[] { .13f, .43f })
                        m.Tube(Cream,.055f,at+up*y,at+up*(y+.022f));
                    foreach (float y in new[] { .015f, .57f })
                        m.Oval(at+up*y,new(.052f,.008f,.052f),Ink,12,tilt);
                }
                return;
            }
            if (id == "eggs")
            {
                m.Box(new(0,.014f,0),new(.213f,.035f,.124f),0x81ADA4,.014f);
                for (int i=-1;i<=1;i++)
                    for (int j=-1;j<=1;j+=2)
                    {
                        var p = new Vector3(i*.065f,.027f,j*.029f);
                        m.Oval(p,new(.035f,.026f,.033f),0x96C0AE,14);
                        m.Oval(p+Vector3.up*.023f,new(.025f,.036f,.025f),i==j?0xEDB581:Cream,16);
                    }
                return;
            }
            if (id == "fish") { DrawFish(m); return; }
            if (id == "steak") { DrawSteak(m); return; }
            if (id == "cash")
            {
                for (int i=0;i<5;i++)
                    m.Box(new(0,.003f+i*.003f,0),new(.164f,.003f,.078f),i%2==0?0x87B26E:0x487653,.001f,new(0,i-2,0));
                m.Box(new(0,.016f,0),new(.151f,.002f,.067f),0x366458,.001f);
                m.Oval(new(0,.018f,0),new(.029f,.002f,.028f),0xB2D889,16);
                m.Box(new(-.048f,.01f,0),new(.021f,.022f,.081f),Cream,.001f);
                return;
            }
            // The label faces its owner.
            m.Space(default, 180);
            if (Wares.Draw(m, id)) return;
            // Something new that nobody has modelled yet.
            m.Box(new(0,.0825f,0),new(.135f,.165f,.079f),Pine,.009f);
            m.Box(new(0,.0925f,.04f),new(.11f,.094f,.004f),Cream,.002f);
        }
    }
}
