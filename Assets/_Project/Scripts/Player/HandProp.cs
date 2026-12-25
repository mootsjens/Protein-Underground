using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.Player
{
    // Presentation only. Neither equipping a slot nor displaying a sale changes inventory.
    internal sealed class HandProp : MonoBehaviour
    {
        readonly List<Object> owned = new();
        readonly Dictionary<string, Transform> models = new();
        Transform current;
        string showing;

        internal const string Phone = "phone", Photo = "photo";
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
            if (id == Phone)
            {
                // Held upright: the screen faces its owner, the lens everybody else.
                m.Box(new(0,.075f,0),new(.078f,.152f,.011f),Ink,.005f);
                m.Box(new(0,.075f,-.006f),new(.068f,.136f,.002f),0x9FE3F2,.001f);
                m.Box(new(-.02f,.128f,.007f),new(.026f,.032f,.005f),0x46586A,.003f);
                m.Oval(new(-.02f,.134f,.011f),new(.008f,.008f,.003f),0x0B1016,12);
                m.Oval(new(-.02f,.12f,.011f),new(.004f,.004f,.003f),Cream,10);
                return;
            }
            if (id == Photo)
            {
                m.Box(new(0,.062f,0),new(.1f,.122f,.003f),0xFFFFFF,.001f);
                foreach (int side in new[] { -1, 1 })
                {
                    m.Box(new(0,.071f,side*.0022f),new(.084f,.084f,.001f),0x6F8FA0,.0005f);
                    m.Oval(new(0,.088f,side*.0028f),new(.012f,.014f,.001f),0xE8B78E,12);
                    m.Oval(new(0,.055f,side*.0028f),new(.022f,.024f,.001f),0xC7523B,12);
                }
                return;
            }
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
            if (id == "fish")
            {
                m.Oval(new(0,.045f,.01f),new(.04f,.05f,.13f),0x6E9BB5,16);
                m.Oval(new(0,.033f,.012f),new(.035f,.037f,.119f),Cream,16);
                foreach (int s in new[] { -1, 1 })
                {
                    m.Oval(new(s*.031f,.06f,.098f),new(.008f,.011f,.011f),Cream,10);
                    m.Oval(new(s*.036f,.06f,.1f),Vector3.one*.006f,Ink,8);
                    m.Box(new(0,.045f+s*.027f,-.14f),new(.01f,.05f,.055f),0x3D6E8A,.004f,new(s*38,0,0));
                }
                m.Box(new(0,.095f,0),new(.008f,.03f,.075f),0x3D6E8A,.003f);
                return;
            }
            if (id == "steak")
            {
                m.Oval(new(0,.02f,0),new(.1f,.022f,.07f),0xF2DCC2,20);
                m.Oval(new(0,.024f,0),new(.09f,.021f,.061f),0xB8332F,20);
                m.Oval(new(-.03f,.043f,.012f),new(.034f,.003f,.02f),0xD4574B,12);
                m.Box(new(.03f,.04f,0),new(.018f,.012f,.075f),0xFBF2DC,.005f);
                m.Box(new(.015f,.04f,.018f),new(.05f,.012f,.016f),0xFBF2DC,.005f);
                return;
            }
            if (id == "cash")
            {
                for (int i=0;i<5;i++)
                    m.Box(new(0,.003f+i*.003f,0),new(.164f,.003f,.078f),i%2==0?0x87B26E:0x487653,.001f,new(0,i-2,0));
                m.Box(new(0,.016f,0),new(.151f,.002f,.067f),0x366458,.001f);
                m.Oval(new(0,.018f,0),new(.029f,.002f,.028f),0xB2D889,16);
                m.Box(new(-.048f,.01f,0),new(.021f,.022f,.081f),Cream,.001f);
                return;
            }
            if (id is "whey" or "protein_shake" or "milk" or "peptides" or "steroids")
            {
                bool tub = id == "whey";
                float r = tub ? .074f : id is "peptides" or "steroids" ? .029f : .043f;
                float h = r < .03f ? .1f : .17f;
                float lip = tub ? r*.9f : r*.64f;
                int accent = id switch { "whey" => Gold, "milk" => 0x53A6C5, "protein_shake" => 0xE56A43, _ => 0xB15977 };
                m.Profile(tub?Ink:Cream,180,(0,0,0,0),(0,r*.85f,r*.85f,0),(.009f,r,r,0),
                    (h*.78f,r,r,0),(h*.85f,lip,lip,0),(h,lip,lip,0));
                m.Profile(accent,180,(h*.12f,r+.001f,r+.001f,0),(h*.65f,r+.001f,r+.001f,0));
                m.Profile(Ink,180,(h*.88f,lip+.005f,lip+.005f,0),(h,lip+.005f,lip+.005f,0),(h+.003f,0,0,0));
                m.Oval(new(0,h*.39f,-r),new(r*.51f,h*.2f,.005f),Ink,16);
                for (int j=-1;j<=1;j++)
                    m.Box(new(j*r*.24f,h*.39f,-r-.006f),new(r*.13f,h*(j==0?.08f:.23f),.005f),Cream,.002f);
                return;
            }
            bool carton = id.Contains("milk") || id.Contains("carton");
            bool flat = id.Contains("tofu") || id.Contains("bar") || id == "kale_krunch" || id == "syringes";
            int colour = id switch
            {
                "protein_bars" => 0x814331, "pump_dust" => 0xD9529A, "beetroot_powder" => 0xAB345D,
                "cinnamon" => 0xAE5526, "bee_pollen" or "oat_fibre" => Gold, "homemade_powder" => 0x835C9E,
                "syringes" or "ancient_creatine" => 0x468AB6, _ => Pine
            };
            float w = flat ? .173f : carton ? .086f : .135f;
            float height = flat ? .059f : .165f;
            m.Box(new(0,height/2,0),new(w,height,.079f),colour,.009f);
            m.Box(new(0,height*.56f,-.04f),new(w*.82f,height*.57f,.004f),Cream,.002f);
            m.Oval(new(0,height*.57f,-.044f),new(w*.21f,height*.19f,.004f),colour,14);
            m.Box(new(0,height,0),new(w+.003f,.009f,flat?.08f:.028f),Gold,.003f);
            if (carton) m.Oval(new(.021f,height+.007f,-.023f),new(.016f,.009f,.016f),Cream);
        }
    }
}
