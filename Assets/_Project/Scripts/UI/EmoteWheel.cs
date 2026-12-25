using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    internal sealed class EmoteWheel : VisualElement
    {
        static readonly (FlexPose pose, string title)[] Choices =
        {
            (FlexPose.DoubleBiceps, "Double biceps"),
            (FlexPose.Archer, "Archer"),
            (FlexPose.Wave, "Wave"),
            (FlexPose.FlipOff, "Flip off"),
            (FlexPose.LatSpread, "Lat spread")
        };
        static readonly Color Ink = new Color32(24, 30, 38, 255);
        static readonly Color Paper = new Color32(255, 244, 212, 255);
        static readonly Color Gold = new Color32(255, 190, 66, 255);
        const float Inner = .36f, Step = 360f / 5;
        readonly Label[] labels = new Label[Choices.Length];
        readonly Label action, title;
        int selected = -1;
        FirstPersonController player;

        internal static string PoseName(FlexPose pose)
        {
            foreach (var choice in Choices)
                if (choice.pose == pose) return choice.title;
            return "Emotes";
        }

        public EmoteWheel()
        {
            name = "emoteWheel";
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0;
            style.backgroundColor = new Color(0, .025f, .055f, .39f);
            style.display = DisplayStyle.None;
            generateVisualContent += Draw;
            for (int i=0; i<Choices.Length; i++) labels[i] = AddText(Choices[i].title, Paper);
            title = AddText("EMOTES", Gold);
            action = AddText("", Paper);
            RegisterCallback<GeometryChangedEvent>(_ => LayoutText());
        }

        Label AddText(string text, Color color)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.color = color;
            Add(label);
            return label;
        }

        float Radius => Mathf.Min(340, Mathf.Min(contentRect.width,contentRect.height)*.43f);
        static Vector2 Direction(float degrees)
        {
            float r = degrees*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r),-Mathf.Cos(r));
        }

        void LayoutText()
        {
            float r = Radius;
            void Place(Label text, Vector2 offset, float size)
            {
                var p = contentRect.center + offset*r;
                text.style.left = p.x-r*.34f;
                text.style.top = p.y-r*.063f;
                text.style.width = r*.68f;
                text.style.height = r*.126f;
                text.style.fontSize = r*size;
            }
            for(int i=0;i<labels.Length;i++)
                Place(labels[i], Direction(i*Step)*.68f+Vector2.up*.139f,.068f);
            Place(title,new(0,-.045f),.083f);
            Place(action,new(0,.055f),.053f);
        }

        // Screen space in UI Toolkit points down. Sector zero straddles twelve o'clock.
        public static int Hit(Vector2 normalized)
        {
            if (normalized.sqrMagnitude < Inner*Inner || normalized.sqrMagnitude > 1) return -1;
            float angle = Mathf.Atan2(normalized.x,-normalized.y)*Mathf.Rad2Deg;
            return Mathf.FloorToInt(Mathf.Repeat(angle+Step*.5f,360)/Step)%Choices.Length;
        }

        void Select(int index)
        {
            if (selected == index) return;
            selected = index;
            for(int i=0;i<labels.Length;i++) labels[i].style.color = i==index ? Ink : Paper;
            action.text = $"Release {KeyBinds.Label(GameKey.Emotes)} to {(index<0 ? "cancel" : "play")}";
            MarkDirtyRepaint();
        }

        public void Tick(FirstPersonController local)
        {
            var keys = Keyboard.current;
            if (!local || !local.CanEmote || keys == null || Mouse.current == null || !Application.isFocused)
            {
                Close();
                return;
            }
            if (!PanelState.IsOpenBy(this))
            {
                if (!KeyBinds.Pressed(GameKey.Emotes) || FirstPersonController.InputBlocked || PanelState.BlocksPause
                    || !PanelState.TryOpen(this)) return;
                player = local;
                player.EndEmote();
                selected = -2; // writes the label again: the key may have changed
                Select(-1);
                style.display = DisplayStyle.Flex;
                return;
            }
            if (player != local || keys.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            var raid = Raids.RaidDirector.Instance;
            int stage = Raids.RaidDirector.IsSearching ? raid.Stage : Raids.InspectionRules.Count;
            title.text = stage < Raids.InspectionRules.Count && Raids.RaidDirector.InPlace(local.transform.position, raid.Place)
                && Raids.InspectionRules.Result(raid.Answers,stage) == Raids.InspectionRules.Pending
                ? PoseName(raid.RequestedPose(stage)) : "EMOTES";
            Vector2 mouse = Mouse.current.position.ReadValue();
            mouse.y = Screen.height-mouse.y;
            var point = this.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel,mouse));
            Select(Radius>0 ? Hit((point-contentRect.center)/Radius) : -1);
            if (KeyBinds.Held(GameKey.Emotes)) return;
            int choice = selected;
            Close();
            if (choice>=0 && KeyBinds.Released(GameKey.Emotes)) local.PlayEmote(Choices[choice].pose);
        }

        public void Close()
        {
            if (!PanelState.IsOpenBy(this)) return;
            PanelState.Close(this);
            player = null;
            style.display = DisplayStyle.None;
        }

        void Draw(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var center = contentRect.center;
            float r = Radius;
            if (r<=0) return;
            void Disc(Vector2 at,float radius,Color color)
            {
                p.fillColor = color;
                p.BeginPath();
                p.Arc(at,radius,Angle.Degrees(0),Angle.Degrees(360));
                p.Fill();
            }
            Disc(center,r*1.02f,Ink);
            Disc(center,r*1.003f,Gold);
            Disc(center,r,Ink);
            for(int i=0;i<Choices.Length;i++)
            {
                bool hot=i==selected;
                float mid=i*Step;
                p.fillColor = hot ? Gold : new Color32(46,63,72,255);
                p.BeginPath();
                p.MoveTo(center);
                for(int j=-35;j<=35;j++) p.LineTo(center+Direction(mid+j)*r*.987f);
                p.ClosePath();
                p.Fill();
                Icon(p,Choices[i].pose,center+(Direction(mid)*.68f-Vector2.up*.048f)*r,r*.0033f,hot ? Ink : Paper);
            }
            Disc(center,r*Inner,Ink);
        }

        static void Icon(Painter2D p, FlexPose pose, Vector2 at, float scale, Color color)
        {
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.strokeColor = color;
            void Line(float thickness,params Vector2[] points)
            {
                p.lineWidth = scale*thickness;
                p.BeginPath();
                p.MoveTo(at+points[0]*scale);
                for(int i=1;i<points.Length;i++) p.LineTo(at+points[i]*scale);
                p.Stroke();
            }
            if (pose is FlexPose.Wave or FlexPose.FlipOff)
            {
                bool wave = pose==FlexPose.Wave;
                Line(32,new(0,12),new(0,18));
                Line(16,new(0,19),new(0,29));
                Line(8,new(-10,14),new(-21,wave ? 0 : 6));
                for(int j=0;j<4;j++)
                {
                    float x=j*9-13;
                    float y=wave ? -26+Mathf.Abs(1-j)*4 : j==1 ? -30 : -4;
                    Line(7,new(x,9),new(wave ? x*1.35f : x,y));
                }
                if(wave) Line(3,new(23,-22),new(28,-16),new(30,-9));
                return;
            }
            Line(18,new(0,-12),new(0,-11));
            Line(21,new(0,9),new(0,21));
            Line(10,new(-13,4),new(13,4));
            for(int s=-1;s<=1;s+=2)
            {
                if(pose==FlexPose.LatSpread) Line(7,new(12*s,4),new(24*s,14),new(11*s,21));
                else if(pose==FlexPose.Archer) Line(8,new(12*s,4),new(24*s,4-8*s),s>0 ? new(39,-15) : new(-8,-2));
                else Line(8,new(12*s,4),new(29*s,1),new(24*s,-16));
            }
        }
    }
}
