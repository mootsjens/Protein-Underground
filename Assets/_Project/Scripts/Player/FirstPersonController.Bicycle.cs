using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Player
{
    public partial class FirstPersonController
    {
        internal const int BasketSlots = 2;
        const int OrdersNeeded = 3;
        readonly NetworkVariable<Vector4> m_Parked = new();
        readonly NetworkVariable<bool> m_Riding = new();
        FarmBicycle bike;
        Economy.VendorNpc edda;
        Law.PlayerHeat riderHeat;
        Gains.PlayerMuscle riderMuscle;
        Vector3 lastBikePosition;
        float bikeSpeed, steer, oldYaw, checkAt, bellAt, hintUntil;
        bool announced, wasRiding, justEarned;
        string hint;
        AudioClip bell;
        public bool Riding => m_Riding.Value;
        bool HasBike => m_Parked.Value != Vector4.zero;
        Vector3 Rack => new(26.6f - (OwnerClientId%4)*.83f, .02f, -135);
        bool AtRack => Vector3.Distance(transform.position,Rack)<6;
        bool Nearby => Vector3.Distance(transform.position,(Vector3)m_Parked.Value)<2.6f;
        internal Vector4 SavedBike => Riding ? Here() : m_Parked.Value;
        Vector4 Here() => new(transform.position.x,transform.position.y,transform.position.z,transform.eulerAngles.y+360);
        internal void RestoreBike(Vector4 saved)
        {
            if (IsServer && saved!=Vector4.zero) m_Parked.Value=saved;
        }

        static int Deliveries()
        {
            var sales=Sales.SalesDirector.Instance;
            int count=0;
            if (sales && sales.IsSpawned)
                for(int i=0;i<sales.CustomerCount;i++) count+=sales.GetCustomerState(i).Deals;
            return count;
        }

        void RackBike()
        {
            var p=Rack;
            m_Parked.Value=new(p.x,p.y,p.z,30);
        }

        void CheckBike()
        {
            if (!IsServer || HasBike || Time.time<checkAt) return;
            checkAt=Time.time+1;
            if (!edda) edda=GameObject.Find("GrannyEdda")?.GetComponent<Economy.VendorNpc>();
            if (edda && edda.IsSpawned && edda.Trust>0 && Deliveries()>=OrdersNeeded)
            {
                RackBike();
                GiftRpc();
            }
        }

        [Rpc(SendTo.Owner)]
        void GiftRpc()
        {
            justEarned=true;
            announced=false;
        }

        internal string BikePrompt()
        {
            if (Riding)
            {
                var keys=Gamepad.current!=null && Gamepad.current.lastUpdateTime>(Keyboard.current?.lastUpdateTime ?? 0)
                    ? "Left stick Ride   A Brake   R3 Bell   ↓ Park"
                    : $"{KeyBinds.Label(GameKey.Forward)}/{KeyBinds.Label(GameKey.Back)} Pedal/brake   {KeyBinds.Label(GameKey.Left)}/{KeyBinds.Label(GameKey.Right)} Steer   {KeyBinds.Label(GameKey.Jump)} Brake   {KeyBinds.Label(GameKey.Bell)} Bell   {KeyBinds.Label(GameKey.Bike)} Park";
                return $"{Mathf.RoundToInt(bikeSpeed*3.6f)} km/h   •   {keys}   •   Basket +2";
            }
            if (Time.time<hintUntil) return hint;
            if (HasBike && Nearby) return $"[{KeyBinds.Label(GameKey.Bike)} / D-pad down] Ride your bicycle";
            if (AtRack) return HasBike ? $"[{KeyBinds.Label(GameKey.Bike)} / D-pad down] Bring your bicycle back to Edda's"
                : $"Edda's bicycle • Shop with Edda and complete {Mathf.Min(Deliveries(),OrdersNeeded)}/{OrdersNeeded} orders";
            return "";
        }

        void Hint(string text)
        {
            hint=text;
            hintUntil=Time.time+6;
        }

        void BikeInput(bool rooted)
        {
            if (SearchLocked || KnockedDown || TrainingLocked || (riderHeat && riderHeat.IsJailed))
            {
                if (Riding && !dismountPending) { dismountPending=true; DismountRpc(); }
                return;
            }
            dismountPending=false;
            if(rooted || UI.PanelState.IsOpen) return;
            if(HasBike && !announced)
            {
                announced=true;
                Hint(justEarned ? $"Edda: I left my old bicycle inside the farm gate for you!  {KeyBinds.Label(GameKey.Bike)} to ride" :
                    Nearby ? $"Edda's bicycle is yours!  {KeyBinds.Label(GameKey.Bike)} to ride" :
                    $"Edda's bicycle • {Mathf.RoundToInt(Vector3.Distance(transform.position,(Vector3)m_Parked.Value))} m away. Press {KeyBinds.Label(GameKey.Bike)} to locate.");
            }
            if(KeyBinds.Pressed(GameKey.Bike) || Gamepad.current?.dpad.down.wasPressedThisFrame==true)
            {
                hintUntil=0;
                if (!HasBike) Hint($"Edda's bicycle • Buy from Edda and complete {Mathf.Min(Deliveries(),OrdersNeeded)}/{OrdersNeeded} orders");
                else if (HandsFull) Hint("Not with a crate in your arms");
                else if (Riding || AtRack || Nearby)
                {
                    if(!Riding && (m_Crouching.Value || !m_Controller.isGrounded)) Hint("Stand on solid ground to ride");
                    else BikeRpc();
                }
                else
                {
                    var delta=(Vector3)m_Parked.Value-transform.position;
                    int index=Mathf.RoundToInt(Mathf.Atan2(delta.x,delta.z)*4/Mathf.PI);
                    string compass=new[]{"N","NE","E","SE","S","SW","W","NW"}[(index+8)%8];
                    Hint($"Bicycle • {delta.magnitude:0} m {compass}  /  {KeyBinds.Label(GameKey.Bike)} at Edda's gate to recover");
                }
            }
            if(Riding && (KeyBinds.Pressed(GameKey.Bell) || Gamepad.current?.rightStickButton.wasPressedThisFrame==true))
                BellRpc();
        }

        [Rpc(SendTo.Server)]
        void BikeRpc(RpcParams rpc=default)
        {
            if(rpc.Receive.SenderClientId!=OwnerClientId || !HasBike) return;
            if(Riding) { Park(); return; }
            if((riderHeat && riderHeat.IsBusy) || (riderMuscle && riderMuscle.IsTraining) || m_Crouching.Value || HandsFull) return;
            if(!Nearby) { if(AtRack) RackBike(); return; }
            m_Riding.Value=true;
            riderMuscle?.ServerApplyBackpackSlots();
        }

        bool dismountPending;

        [Rpc(SendTo.Server)]
        void DismountRpc(RpcParams rpc=default)
        {
            if (rpc.Receive.SenderClientId==OwnerClientId && Riding) Park();
        }

        void Park()
        {
            var spot=transform.position;
            foreach(int s in new[]{1,-1})
            {
                Vector3 beside=transform.position+transform.right*(s*.78f);
                if (Physics.Linecast(transform.position+Vector3.up,beside+Vector3.up,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    || Physics.CheckBox(beside+Vector3.up*.7f,new(.32f,.54f,.85f),transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    || !Physics.Raycast(beside+Vector3.up*.5f,Vector3.down,out var ground,.85f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                spot=ground.point;
                break;
            }
            m_Parked.Value=new(spot.x,spot.y,spot.z,transform.eulerAngles.y+360);
            m_Riding.Value=false;
            riderMuscle?.ServerApplyBackpackSlots();
        }

        [Rpc(SendTo.Server)]
        void BellRpc(RpcParams rpc=default)
        {
            if(rpc.Receive.SenderClientId!=OwnerClientId || !Riding || Time.time<bellAt) return;
            bellAt=Time.time+.55f;
            RingRpc();
        }

        [Rpc(SendTo.Everyone)]
        void RingRpc()
        {
            if(!bell)
            {
                const int rate=24000;
                var samples=new float[rate];
                for(int i=0;i<rate;i++)
                {
                    float t=i/(float)rate;
                    float Ding(float x) => x<0 ? 0 : Mathf.Exp(-7*x)*(Mathf.Sin(7600*x)+.42f*Mathf.Sin(12200*x));
                    samples[i]=.38f*(Ding(t)+Ding(t-.14f));
                }
                bell=AudioClip.Create("Edda's brass bell",rate,1,rate,false);
                bell.SetData(samples,0);
            }
            AudioSource.PlayClipAtPoint(bell,transform.position+Vector3.up);
        }

        void Ride(bool blocked)
        {
            float dt=Time.deltaTime;
            var input=blocked ? Vector2.zero : m_Move.ReadValue<Vector2>();
            var brake=blocked || m_Jump.IsPressed() || input.y<-.1f;
            float power=riderMuscle ? Mathf.Clamp01(riderMuscle.Muscle/100) : 0;
            float tired=riderMuscle ? riderMuscle.Fatigue : 0;
            float top=(10+3*power)*(1-.27f*tired);
            float pace=World.WillowPond.Pace(transform.position);
            if(pace<1) { top*=pace*.5f; bikeSpeed=Mathf.Min(bikeSpeed,Mathf.MoveTowards(bikeSpeed,top,dt*22)); }
            float target=brake ? 0 : Mathf.Max(0,input.y)*top;
            bikeSpeed=blocked ? 0 : Mathf.MoveTowards(bikeSpeed,target,dt*(brake ? 16 : target>bikeSpeed ? 5+power*2 : 2.5f));
            steer=Mathf.MoveTowards(steer,input.x,dt*4);
            m_Yaw+=steer*dt*Mathf.Lerp(138,72,bikeSpeed/13);
            transform.rotation=Quaternion.Euler(0,m_Yaw,0);
            if (m_Controller.isGrounded && m_VerticalVelocity<0) m_VerticalVelocity=-2;
            m_VerticalVelocity+=m_Gravity*dt;
            var flags=m_Controller.Move((transform.forward*bikeSpeed+Vector3.up*m_VerticalVelocity)*dt);
            if((flags & CollisionFlags.Sides)!=0) bikeSpeed*=Mathf.Exp(-8*dt);
            var pedalling=bikeSpeed>m_WalkSpeed; if(m_Hurrying.Value!=pedalling) m_Hurrying.Value=pedalling; // Walk, Don't Run Act
            Vector3 aim=transform.position+Vector3.up*1.18f;
            Vector3 back=Quaternion.Euler(Mathf.Clamp(m_Pitch+14,5,46),m_Yaw,0)*Vector3.back;
            float range=Physics.SphereCast(aim,.21f,back,out var hit,3.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ? Mathf.Max(.05f,hit.distance-.05f) : 3.45f;
            WatchSet(aim+back*range,aim+transform.forward*.67f);
        }

        void DrawBike()
        {
            if(!HasBike) return;
            if(!bike) bike=new GameObject("Rusty bicycle").AddComponent<FarmBicycle>();
            var frame=bike.transform;
            var p=transform.position;
            var d=p-lastBikePosition;
            d.y=0;
            float metres=Riding && wasRiding && d.magnitude<2 ? Vector3.Dot(d,transform.forward) : 0;
            if(!IsOwner) steer=Mathf.Lerp(steer,Mathf.Clamp(Mathf.DeltaAngle(oldYaw,transform.eulerAngles.y)/Mathf.Max(.01f,Time.deltaTime*100),-1,1),Time.deltaTime*10);
            float lean=-steer*Mathf.Clamp(metres/Mathf.Max(.001f,Time.deltaTime),0,12);
            var park=m_Parked.Value;
            frame.SetPositionAndRotation(Riding ? p : (Vector3)park,Riding ? transform.rotation*Quaternion.Euler(0,0,lean) : Quaternion.Euler(0,park.w,6));
            bike.Pose(metres,Riding ? steer : -.35f,Riding);
            if(m_Identity && m_Identity.Model) m_Identity.Model.Bicycle=Riding ? bike : null;
            if(!Riding) bikeSpeed=0;
            wasRiding=Riding;
            lastBikePosition=p;
            oldYaw=transform.eulerAngles.y;
        }

        void ReleaseBike()
        {
            if(bike) Destroy(bike.gameObject);
            if(bell) Destroy(bell);
        }
    }
}
