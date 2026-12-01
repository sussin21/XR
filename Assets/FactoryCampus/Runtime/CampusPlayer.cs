using UnityEngine;
using UnityEngine.InputSystem;

namespace FactorySafety.Campus
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CampusPlayer : MonoBehaviour
    {
        public Camera view;
        public Transform hand;
        public CampusSession session;
        public CampusXRInput xr;
        public CampusStation Target {get;private set;}
        public Equipment Held {get;private set;}
        public bool IsXR => xr != null && xr.isActiveAndEnabled;
        public Vector3 Position => IsXR ? xr.FloorPosition : transform.position;
        public Vector3 Forward
        {
            get
            {
                Vector3 direction = IsXR ? Vector3.ProjectOnPlane(view.transform.forward, Vector3.up) : transform.forward;
                return direction.sqrMagnitude > .001f ? direction.normalized : transform.forward;
            }
        }
        CharacterController motor;
        float pitch,fall,stepDistance;
        bool alternateFoot;
        int cycle;
        GameObject heldVisual;
        internal CampusIndustrialVisuals IndustrialVisuals { get; set; }
        void OnEnable(){motor=GetComponent<CharacterController>();}
        void OnDisable(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        void Update()
        {
            if(session==null||session.Blocked)return;
            var k=Keyboard.current;var m=Mouse.current;
            if (IsXR)
            {
                Target = session.TargetNear(Position, 0);
                if (xr.StowPressed) Equip(Equipment.None);
                if (xr.TryUseRay(out var controllerAim))
                    Use(controllerAim, session.TargetAlong(controllerAim));
                else if (k != null && k.eKey.wasPressedThisFrame)
                    Use(view.ViewportPointToRay(new Vector3(.5f, .5f, 0)), Target);
                return;
            }
            if(m!=null&&m.leftButton.wasPressedThisFrame&&!session.UsingKioskPointer){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
            if(m!=null&&(Cursor.lockState==CursorLockMode.Locked||m.rightButton.isPressed))
            {
                var delta=m.delta.ReadValue()*.085f;transform.Rotate(0,delta.x,0);
                pitch=Mathf.Clamp(pitch-delta.y,-75,85);view.transform.localRotation=Quaternion.Euler(pitch,0,0);UpdateLookOffset();
            }
            Vector3 move=Vector3.zero;
            if(k!=null)
            {
                if(k.wKey.isPressed||k.upArrowKey.isPressed)move.z++;
                if(k.sKey.isPressed||k.downArrowKey.isPressed)move.z--;
                if(k.aKey.isPressed||k.leftArrowKey.isPressed)move.x--;
                if(k.dKey.isPressed||k.rightArrowKey.isPressed)move.x++;
                if(k.fKey.wasPressedThisFrame)cycle++;
                if(k.gKey.wasPressedThisFrame)Equip(Equipment.None);
            }
            if(move.sqrMagnitude>.01f)cycle=0;
            move=transform.TransformDirection(Vector3.ClampMagnitude(move,1))*(k!=null&&k.leftShiftKey.isPressed?4.2f:2.8f);
            if(session.dressingView!=null)move*=session.dressingView.DoorMotionScale;
            if(motor.isGrounded&&fall<0)fall=-2;fall+=Physics.gravity.y*Time.deltaTime;move.y=fall;
            Vector3 previous=transform.position;
            motor.Move(move*Time.deltaTime);
            Vector3 travel=transform.position-previous;
            travel.y=0;
            if(motor.isGrounded)stepDistance+=travel.magnitude;
            if(stepDistance>=.82f)
            {
                stepDistance-=.82f;alternateFoot=!alternateFoot;
                CampusAudio.Play(alternateFoot?"StepLeft":"StepRight",.34f);
            }
            Target=session.TargetNear(transform.position,cycle);
            if(k!=null&&k.eKey.wasPressedThisFrame)
                Use(view.ViewportPointToRay(new Vector3(.5f, .5f, 0)), Target);
        }

        void Use(Ray aim, CampusStation target)
        {
            if (session.FocusKiosk(aim)) return;
            if (target != null) session.Use(target);
            else session.Notice = "Aucun poste à portée. Approchez-vous et visez sa commande.";
        }

        public void SetLook(float angle)
        {
            if (IsXR) return;
            pitch=angle;view.transform.localRotation=Quaternion.Euler(pitch,0,0);UpdateLookOffset();
        }
        void UpdateLookOffset()
        {
            // A small forward lean exposes the length of the legs instead of their hip caps.
            var local=view.transform.localPosition;
            local.z=Mathf.SmoothStep(0,.22f,Mathf.InverseLerp(45,80,pitch));
            view.transform.localPosition=local;
        }
        public void Equip(Equipment tool)
        {
            Held=tool;
            if(heldVisual!=null)Destroy(heldVisual);
            if(tool==Equipment.None)return;
            heldVisual = IndustrialVisuals?.PlaceHeld(tool, hand);
            if(heldVisual!=null)return;
            heldVisual=new GameObject("Objet en main : "+CampusMission.ToolName(tool));heldVisual.transform.SetParent(hand,false);
            var color=tool==Equipment.Padlock?new Color(.9f,.2f,.1f):tool==Equipment.Tester?new Color(1,.65f,.07f):new Color(.1f,.65f,.65f);
            AddHeld(PrimitiveType.Cube,Vector3.zero,new Vector3(.13f,.17f,.08f),color);
            if(tool==Equipment.Padlock)
            {
                AddHeld(PrimitiveType.Cylinder,new Vector3(-.045f,.12f,0),new Vector3(.018f,.06f,.018f),Color.gray);
                AddHeld(PrimitiveType.Cylinder,new Vector3(.045f,.12f,0),new Vector3(.018f,.06f,.018f),Color.gray);
                AddHeld(PrimitiveType.Cube,new Vector3(0,.17f,0),new Vector3(.1f,.02f,.02f),Color.gray);
            }
            if(tool==Equipment.Spanner)heldVisual.transform.GetChild(0).localScale=new Vector3(.045f,.3f,.025f);
            if(tool==Equipment.Tester)AddHeld(PrimitiveType.Cube,new Vector3(0,.04f,-.045f),new Vector3(.09f,.055f,.01f),new Color(.1f,.18f,.2f));
        }
        void AddHeld(PrimitiveType kind,Vector3 pos,Vector3 scale,Color color)
        {
            var g=GameObject.CreatePrimitive(kind);Destroy(g.GetComponent<Collider>());g.transform.SetParent(heldVisual.transform,false);
            g.transform.localPosition=pos;g.transform.localScale=scale;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;g.GetComponent<Renderer>().material=m;
            var cleanup=g.AddComponent<CampusMaterialCleanup>();cleanup.material=m;
        }
    }
    public sealed class CampusMaterialCleanup:MonoBehaviour { public Material material;void OnDestroy(){if(material!=null)Destroy(material);} }
}


