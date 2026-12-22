using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Base
{
    public enum DoorStyle { Shutter, Sliding, Automatic, Hinged }

    // Built on each peer. The host supplies the target state, including occupancy and raid overrides.
    public sealed class WorkingDoor : MonoBehaviour, IUsableWithFullHands
    {
        const int Ink = 0x243846, Cream = 0xFFF0C9, Brass = 0xF3AE40;
        static readonly Collider[] Nearby = new Collider[48];
        readonly List<Object> assets = new();
        FurnitureDirector owner;
        DoorStyle style;
        Transform[] moving;
        BoxCollider shutter;
        int slot;
        float width, height, amount, holdUntil, nextCarry;
        bool ready, target;

        internal bool Automatic => style == DoorStyle.Automatic;
        internal bool Moving => amount > 0 && amount < 1;
        public bool CanInteract => owner && owner.IsSpawned && !Automatic && !FurnitureDirector.SquadEntering(slot);
        public string InteractionText => (target ? "Close " : "Open ") + name.ToLowerInvariant();

        public void Interact()
        {
            if (CanInteract) owner.RequestDoor(slot,!target);
        }

        internal bool Near(Vector3 position, float radius) =>
            DoorRules.Near(transform.InverseTransformPoint(position),width,radius);

        // NPCs use the same opening as players. Keep the leaf clear of the entire swing arc.
        internal bool Sensor(out bool occupied)
        {
            occupied = false;
            bool trigger = false;
            foreach (var player in PlayerHeat.All)
            {
                if (!player || !player.IsSpawned) continue;
                var local = transform.InverseTransformPoint(player.transform.position);
                if (Automatic && DoorRules.Near(local,width,2.85f)) trigger = true;
                if (DoorRules.Near(local,width,.73f)) occupied = true;
                if (style == DoorStyle.Hinged && DoorRules.InSweep(local,width,owner.SwingOutside)) occupied = true;
            }
            var centre = transform.TransformPoint(0,1,0);
            int count = Physics.OverlapBoxNonAlloc(centre,new Vector3(width*.5f+.2f,1,1.9f),Nearby,
                transform.rotation,~0,QueryTriggerInteraction.Collide);
            for (int i=0;i<count;i++)
            {
                var agent = Nearby[i].GetComponentInParent<NavMeshAgent>();
                if (agent && agent.isActiveAndEnabled) { trigger = true; break; }
            }
            // Gym members and the inspector walk in without a NavMesh agent.
            foreach (var member in Sales.CustomerNpc.All)
                if (member && member.GymClub != 0 && Near(member.transform.position,1.9f)) trigger = true;
            var inspector = WellnessInspector.Current;
            if (inspector && inspector.OnRound && Near(inspector.Position,1.9f)) trigger = true;
            if (trigger) holdUntil = Time.unscaledTime + 1.15f;
            return Time.unscaledTime < holdUntil;
        }

        internal void Animate(bool open)
        {
            // The mover consumes E. A player carrying a flat-pack can still walk into an owned room.
            if (!open && !Automatic && FurnitureMover.Active && Time.unscaledTime >= nextCarry &&
                PlayerHeat.Local && Near(PlayerHeat.Local.transform.position,2.3f))
            {
                owner.RequestDoor(slot,true);
                nextCarry = Time.unscaledTime + 1f;
            }
            if (!ready)
            {
                ready = true;
                target = open;
                amount = open ? 1 : 0;
            }
            else
            {
                if (target != open)
                {
                    target = open;
                    GameAudio.Instance?.DoorMotion(style,transform.position+Vector3.up,open);
                }
                if (amount == (open ? 1 : 0)) return;
                float seconds = style == DoorStyle.Shutter ? .62f+height*.16f : style == DoorStyle.Hinged ? .53f : .42f;
                amount = Mathf.MoveTowards(amount,open ? 1 : 0,Time.deltaTime/seconds);
            }

            float t = Mathf.SmoothStep(0,1,amount);
            if (style == DoorStyle.Hinged)
            {
                moving[0].localRotation = Quaternion.Euler(0,(owner.SwingOutside ? -90 : 90)*t,0);
            }
            else if (style == DoorStyle.Shutter)
            {
                float exposed = DoorRules.Exposed(height,t);
                shutter.enabled = exposed > .008f;
                shutter.size = new Vector3(width,Mathf.Max(.008f,exposed),.105f);
                shutter.center = new Vector3(0,height-exposed*.5f,0);
                float pitch = height/moving.Length;
                for (int i=0;i<moving.Length;i++)
                {
                    var row = moving[i];
                    float y = height-exposed+(i+.5f)*pitch;
                    bool visible = y < height+pitch*.5f;
                    if (visible != row.gameObject.activeSelf) row.gameObject.SetActive(visible);
                    if (visible) row.localPosition = Vector3.up*y;
                }
            }
            else
            {
                for(int i=0;i<2;i++)
                    moving[i].localPosition = Vector3.right*((i==0 ? -1 : 1)*width*(.25f+.5f*t));
            }
        }

        void OnDisable()
        {
            ready = false;
            holdUntil = nextCarry = 0;
        }

        internal void Build(FurnitureDirector director, int id, float span, float rise, DoorStyle kind, int paint, int accent)
        {
            owner = director;
            slot = id;
            width = span;
            height = rise;
            style = kind;
            var art = new FarmMesh(transform,assets);
            if (kind == DoorStyle.Hinged) Kitchen(art,paint,accent);
            else
            {
                if (kind == DoorStyle.Shutter) Roller(art,paint,accent);
                else Sliding(art,paint,accent);
                if (!Automatic) Controls(art);
            }
            art.Finish();
        }

        void Controls(FarmMesh art)
        {
            // Separate jamb switches work on either side even with the moving panel fully retracted.
            for(int s=-1;s<=1;s+=2)
            {
                float x = s*(width*.5f+.145f);
                var hit = gameObject.AddComponent<BoxCollider>();
                hit.center = new Vector3(x,1.28f,0);
                hit.size = new Vector3(.24f,.41f,.66f);
                hit.isTrigger = true;
                for(int face=-1;face<=1;face+=2)
                {
                    art.Space(new Vector3(x,1.28f,face*.22f),face>0 ? 0 : 180);
                    art.Box(Vector3.zero,new(.205f,.382f,.13f),Ink,.027f);
                    art.Box(new(0,0,.066f),new(.165f,.322f,.023f),Brass,.011f);
                    art.Oval(new(0,.066f,.083f),new(.057f,.057f,.029f),0x74DC93,16);
                    art.Oval(new(0,-.066f,.083f),new(.057f,.057f,.029f),0xCB4836,16);
                }
            }
            art.Batch("Door switches");
        }

        void Roller(FarmMesh art,int paint,int accent)
        {
            shutter = gameObject.AddComponent<BoxCollider>();
            int rows = Mathf.CeilToInt(height/.225f);
            moving = new Transform[rows];
            float pitch = height/rows;
            for(int i=0;i<rows;i++)
            {
                art.Box(Vector3.zero,new(width-.014f,pitch,.094f),i==0 ? Ink : paint,.013f);
                for(int face=-1;face<=1;face+=2)
                {
                    art.Box(new(0,pitch*.34f,face*.049f),new(width-.04f,.025f,.016f),
                        i==2 || i==rows-2 ? accent : Ink,.006f);
                    if (i==0) art.Box(new(0,0,face*.066f),new(.46f,.054f,.06f),accent,.01f);
                    if (i==rows/2)
                        for(int j=-1;j<=1;j++)
                        {
                            float x = j*width*.255f;
                            art.Box(new(x,0,face*.053f),new(width*.2f,.152f,.025f),Ink,.012f);
                            art.Box(new(x,0,face*.069f),new(width*.2f-.05f,.11f,.018f),0x72A1AD,.008f);
                        }
                }
                moving[i] = art.Batch("Roller slat");
            }
            art.Box(new(0,height+.09f,0),new(width+.14f,.22f,.48f),Ink,.035f);
            art.Batch("Roller housing");
        }

        void Sliding(FarmMesh art,int paint,int accent)
        {
            moving = new Transform[2];
            float span = width*.5f;
            for(int i=0;i<2;i++)
            {
                int s=i==0 ? -1 : 1;
                float x = -s*(span*.5f-.155f);
                art.Box(new(0,.41f,0),new(span,.82f,.091f),paint);
                art.Box(new(0,height-.136f,0),new(span,.27f,.099f),paint);
                for(int j=-1;j<=1;j+=2)
                {
                    art.Box(new(j*(span*.5f-.055f),height*.5f,0),new(.109f,height,.103f),paint,.015f);
                    art.Box(new(0,.696f,j*.05f),new(span-.13f,.051f,.018f),accent,.007f);
                    art.Tube(Brass,.024f,new(x,.98f,0),new(x,.98f,j*.088f),new(x,1.47f,j*.088f),new(x,1.47f,0));
                }
                art.Box(new(0,1.17f,0),new(span,.12f,.085f),paint,.014f);
                art.Box(new(0,2.06f,0),new(span,.05f,.05f),accent,.01f);
                art.Box(new(0,height-.147f,0),new(span-.22f,.053f,.108f),Cream,.014f);
                var leaf = moving[i] = art.Batch("Sliding frame");
                var hit = leaf.gameObject.AddComponent<BoxCollider>();
                hit.size = new Vector3(span,height,.105f);
                hit.center = Vector3.up*(height*.5f);
                Glass(leaf,span-.105f,height-1.02f);
            }
        }

        void Glass(Transform parent,float span,float rise)
        {
            var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var collider = pane.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            pane.name = "Tinted glass";
            pane.transform.SetParent(parent,false);
            pane.transform.localScale = new Vector3(span,rise,.018f);
            pane.transform.localPosition = Vector3.up*(.78f+rise*.5f);
            var glass = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            assets.Add(glass);
            glass.SetFloat("_Surface",1);
            glass.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite",0);
            glass.SetColor("_BaseColor",new Color(.5f,.84f,.87f,.22f));
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = 3000;
            var render = pane.GetComponent<MeshRenderer>();
            render.sharedMaterial = glass;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Kitchen(FarmMesh art,int paint,int accent)
        {
            float x = width*.5f;
            art.Box(new(x,height*.5f,0),new(width,height,.084f),paint,.019f);
            foreach(int face in new[] {-1,1})
            {
                foreach (float y in new[] {.535f,1.704f})
                {
                    art.Box(new(x,y,face*.044f),new(width-.29f,.853f,.022f),Cream,.01f);
                    art.Box(new(x,y,face*.059f),new(width-.35f,.795f,.027f),accent,.012f);
                }
                art.Oval(new(width-.152f,1.1f,face*.06f),new(.076f,.115f,.022f),Ink);
                art.Oval(new(width-.152f,1.1f,face*.124f),Vector3.one*.072f,Brass,16);
            }
            var leaf = art.Batch("Edda's painted door");
            moving = new[] { leaf };
            leaf.localPosition = Vector3.left*x;
            var hit = leaf.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(x,height*.5f,0);
            hit.size = new Vector3(width,height,.102f);
        }

        void OnDestroy()
        {
            foreach (var asset in assets) if (asset) Destroy(asset);
        }
    }
}
