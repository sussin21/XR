using UnityEngine;
using UnityEngine.AI;

namespace FactorySafety.Campus
{
    public sealed class CampusHuman:MonoBehaviour
    {
        public Transform upperBody,leftArm,rightArm,leftForearm,rightForearm,leftLeg,rightLeg;
        public Renderer[] jacket,boots;
        public GameObject goggles,helmet,longHair,hairBun,scarf,jewelry;
        public bool uniformByDefault=true;
        public bool Dressing {get;private set;}
        public bool Dressed {get;private set;}
        public float DressingProgress {get;private set;}
        public bool[] Outfit {get;private set;}
        CampusSketchfabWorker imported;
        NavMeshAgent agent;float clock,started;
        bool[] requested;
        float pushUntil,pushAmount;
        bool pushLeft;
        float playerMotion,walkPhase;
        bool playerDriven;
        public void SetLocomotion(Vector3 displacement,float dt)
        {
            playerDriven=true;
            displacement.y=0;
            if(displacement.magnitude>1f){playerMotion=0;return;}
            float speed=dt>0?displacement.magnitude/dt:0;
            playerMotion=Mathf.MoveTowards(playerMotion,Mathf.Clamp01(speed/2.8f),dt*7f);
            walkPhase+=displacement.magnitude*6f;
        }
        public void SetPushPose(bool left,float amount){pushUntil=Time.time+.06f;pushLeft=left;pushAmount=amount;}
        public const float DressingDuration=14f;
        public string DressingStage => DressingProgress<.22f?"CHAUSSURES DE SECURITE":DressingProgress<.43f?"VESTE DE TRAVAIL":DressingProgress<.68f?"LUNETTES DE PROTECTION":DressingProgress<.93f?"CASQUE JAUNE":"VERIFICATION DANS LE MIROIR";
        void Start()
        {
            imported=GetComponent<CampusSketchfabWorker>();
            agent=GetComponentInParent<NavMeshAgent>();
            if(Outfit==null)ApplyOutfit(uniformByDefault?new[]{true,true,true,true,true,false,false}:new bool[7]);
        }
        static void Colorize(Renderer[] renderers,Color color)
        {
            if(renderers==null)return;
            var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",color);
            foreach(var renderer in renderers)if(renderer!=null)renderer.SetPropertyBlock(block);
        }
        public void ApplyOutfit(bool[] selected)
        {
            Outfit=(bool[])selected.Clone();
            Colorize(jacket,selected[2]?new Color(.055f,.38f,.46f):new Color(.32f,.34f,.39f));
            Colorize(boots,selected[0]?new Color(.27f,.19f,.11f):new Color(.55f,.58f,.62f));
            if(goggles!=null)goggles.SetActive(selected[1]);
            if(helmet!=null)helmet.SetActive(selected[2]);
            if(longHair!=null)longHair.SetActive(!selected[3]);
            if(hairBun!=null)hairBun.SetActive(selected[3]);
            if(scarf!=null)scarf.SetActive(selected[5]);
            if(jewelry!=null)jewelry.SetActive(!selected[4]||selected[6]);
        }
        public void BeginDressing(bool[] selected)
        {
            requested=(bool[])selected.Clone();started=Time.time;Dressing=true;Dressed=false;DressingProgress=0;
        }
        void Update()
        {
            clock+=Time.deltaTime;
            if(Dressing)
            {
                SetDressingPose(Mathf.Clamp01((Time.time-started)/DressingDuration));
                if(DressingProgress>=1){ApplyOutfit(requested);Dressing=false;Dressed=true;ResetPose();}
                return;
            }
            if(imported!=null&&imported.UsesImportedGestures)return;
            float motion=playerDriven?playerMotion:agent!=null&&agent.enabled?Mathf.Clamp01(agent.velocity.magnitude):0;
            float stride=Mathf.Sin(playerDriven?walkPhase:clock*6)*22*motion;
            if(leftLeg!=null)leftLeg.localRotation=Quaternion.Euler(stride,0,0);
            if(rightLeg!=null)rightLeg.localRotation=Quaternion.Euler(-stride,0,0);
            if(leftArm!=null)leftArm.localRotation=Quaternion.Euler(-stride*.65f,0,-7);
            if(rightArm!=null)rightArm.localRotation=Quaternion.Euler(stride*.65f,0,7);
            if(leftForearm!=null)leftForearm.localRotation=Quaternion.identity;
            if(rightForearm!=null)rightForearm.localRotation=Quaternion.identity;
            if(Time.time<pushUntil)
            {
                var arm=pushLeft?leftArm:rightArm;var forearm=pushLeft?leftForearm:rightForearm;
                arm.localRotation=Quaternion.Euler(75*pushAmount,0,pushLeft?-8:8);
                forearm.localRotation=Quaternion.Euler(15*pushAmount,0,0);
            }
        }
        public void SetDressingPose(float progress)
        {
            DressingProgress=Mathf.Clamp01(progress);float t=DressingProgress;
            if(imported==null||!imported.UsesImportedGestures)
            {
                float lift=t<.22f?15:t<.43f?Mathf.Sin((t-.22f)/.21f*Mathf.PI)*55:t<.68f?100:145;
                if(t>.93f)lift=0;
                if(leftArm!=null)leftArm.localRotation=Quaternion.Euler(lift,0,-12);
                if(rightArm!=null)rightArm.localRotation=Quaternion.Euler(lift,0,12);
                float bend=t>.43f&&t<.93f?70:20;
                if(leftForearm!=null)leftForearm.localRotation=Quaternion.Euler(bend,0,0);
                if(rightForearm!=null)rightForearm.localRotation=Quaternion.Euler(bend,0,0);
                if(upperBody!=null)upperBody.localRotation=Quaternion.Euler(t<.22f?-Mathf.Sin(t/.22f*Mathf.PI)*40:0,0,0);
            }
            var state=new bool[7];state[4]=true;state[3]=true;
            state[0]=t>.19f;state[2]=t>.40f;state[1]=t>.65f;ApplyOutfit(state);
            if(helmet!=null)helmet.SetActive(t>.90f);
        }
        void ResetPose()
        {
            if(upperBody!=null)upperBody.localRotation=Quaternion.identity;
            if(leftForearm!=null)leftForearm.localRotation=Quaternion.identity;
            if(rightForearm!=null)rightForearm.localRotation=Quaternion.identity;
        }
    }
}

