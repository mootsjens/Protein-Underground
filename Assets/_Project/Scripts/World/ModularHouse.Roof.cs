using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularHouse
    {
        void BuildRoof()
        {
            float low = Height - .13f;
            float high = low + (roof switch
            {
                Roof.LowMetal => 1.58f, Roof.Gambrel => 3.52f, Roof.Hip => 2.62f, _ => 3.08f
            });
            float ridge = roof == Roof.Saltbox ? 1.48f : 0;
            bool barn = roof == Roof.Gambrel;
            int finish = roof switch
            {
                Roof.ClayGable => Clay, Roof.LowMetal => Slate, Roof.Gambrel => Brick,
                Roof.Hip => Pine, _ => 0x655176
            };
            if (roof == Roof.Hip) Hip(low, high);
            else
            {
                foreach (int s in Sides)
                {
                    m.Space(new(5*s,0,0), s*90);
                    float left = barn ? -3 : -4.55f, right = -left;
                    float shoulder = barn ? high-1.05f : low;
                    // Draw the gable facing out. The offset ridge mirrors on the far end.
                    if (barn)
                        m.Panel(new(-4.55f,low,0), new(4.55f,low,0), new(3,shoulder,0), new(-3,shoulder,0), light);
                    float tip = -ridge*s;
                    m.Panel(new(left,shoulder,0), new(right,shoulder,0), new(tip+.01f,high,0),
                        new(tip-.01f,high,0), light);
                    float vent = roof == Roof.LowMetal ? .31f : .51f;
                    Porthole(tip*.6f, low+(high-low)*.36f, vent, .05f);
                    m.Space(Vector3.zero);
                    if (barn)
                    {
                        Pitch(5.5f, 3*s, shoulder, 4.55f*s, low, finish);
                        Pitch(5.5f, 0, high, 3*s, shoulder, finish);
                    }
                    else Pitch(5.5f, ridge, high, 4.55f*s, low, finish, roof == Roof.ClayGable);
                }
                m.Box(new(0,high+.065f,ridge),new(11.23f,.26f,.36f),finish,.085f);
            }
            foreach (int s in Sides)
            {
                m.Box(new(0,low-.07f,4.55f*s),new(11.12f,.23f,.2f),Cream);
                if (gutters == Gutter.None) continue;
                int metal = gutters == Gutter.Copper ? 0xBD6841 : gutters == Gutter.White ? Ivory : Iron;
                m.Box(new(0,low-.13f,4.71f*s),new(11.17f,.17f,.21f),metal,.072f);
                float x = -Side*4.72f;
                m.Tube(metal,.069f,new(x,low-.14f,s*4.72f),new(x,low-.36f,s*4.72f),
                    new(x,low-.67f,s*4.18f),new(x,.34f,s*4.18f),new(x,.19f,s*4.42f));
                for (float y=.59f; y<low-.7f; y+=1.8f)
                    m.Box(new(x,y,s*4.15f), new(.19f,.08f,.23f),Iron);
            }
            if (chimney == Chimney.None) return;
            float cx = -Side*2.86f;
            if (chimney == Chimney.IronFlue)
            {
                m.Tube(Iron,.175f,new(cx,low,-.68f),new(cx,high+.73f,-.68f));
                m.Oval(new(cx,high+.72f,-.68f),new(.34f,.115f,.34f),Slate,16);
                return;
            }
            bool stone = chimney == Chimney.Stone;
            for (float y=low; y<high+.56f; y+=.23f)
                m.Box(new(cx,y,-.68f),new(.83f,.239f,.77f),stone ? Stone : Brick,.022f);
            m.Box(new(cx,high+.67f,-.68f),new(1.04f,.23f,.97f),stone ? Cream : Wood);
            foreach (int s in Sides)
                m.Box(new(cx+s*.205f,high+.86f,-.68f),new(.3f,.23f,.39f),Iron);
        }

        // A run in the current elevation's Y/Z plane. Also used on the porch and garage.
        void Pitch(float halfWidth, float start, float top, float end, float bottom, int finish, bool tiled=false)
        {
            float angle = Mathf.Atan((top-bottom)/(end-start))*Mathf.Rad2Deg;
            var tilt = new Vector3(angle,0,0);
            var q = Quaternion.Euler(tilt);
            float length = new Vector2(top-bottom,end-start).magnitude;
            var center = new Vector3(0,(top+bottom)/2,(start+end)/2);
            m.Box(center,new(2*halfWidth,.22f,length+.11f),finish,.04f,tilt);
            foreach (int s in Sides)
                m.Box(center+Vector3.right*(s*halfWidth),new(.18f,.32f,length+.2f),Ivory,.034f,tilt);
            if (tiled)
            {
                for (int i=0;i<9;i++)
                for (int j=0;j<15;j++)
                {
                    var pos = new Vector3((j-7)*2*halfWidth/15,.128f,(i-4)*length/9);
                    m.Box(center+q*pos, new(2*halfWidth/15,.1f,length/9+.05f),
                        (i*3+j)%5 == 0 ? Brick : Clay,.038f,new(angle-Mathf.Sign(angle)*5,0,0));
                }
            }
            else
            {
                for (float x = .36f; x < halfWidth-.12f; x+=.72f)
                foreach (int s in Sides)
                    m.Box(center+q*new Vector3(s*x,.12f,0),new(.065f,.073f,length),Tint(finish,22),.02f,tilt);
            }
        }

        void Hip(float low, float high)
        {
            // Draw each long slope with its adjoining triangular end, wound outwards.
            foreach (int s in Sides)
            {
                m.Space(Vector3.zero, s == 1 ? 0 : 180);
                var a = new Vector3(-5.5f,low,4.55f);
                var b = new Vector3(5.5f,low,4.55f);
                var c = new Vector3(1.55f,high,0);
                var d = new Vector3(-1.55f,high,0);
                var e = new Vector3(5.5f,low,-4.55f);
                m.Panel(a,b,c,d,Pine);
                m.Panel(b,e,c+Vector3.back*.01f,c,0x2F6862);
                m.Tube(Sage,.094f,a,d);
                m.Tube(Sage,.094f,b,c);
                for (int i=1;i<8;i++)
                {
                    float t=i/8f;
                    m.Tube(0x427E74,.038f,Vector3.Lerp(a,d,t),Vector3.Lerp(b,c,t),Vector3.Lerp(e,c,t));
                }
                m.Box(new(5.5f,low-.07f,0),new(.21f,.24f,9.23f),Ivory);
            }
            m.Space(Vector3.zero);
            m.Box(new(0,high,0),new(3.26f,.22f,.25f),Sage);
            m.Box(new(0,low-.045f,0),new(11,.08f,9.1f),Pine);
        }
    }
}
