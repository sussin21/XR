using UnityEngine;
namespace FactorySafety.Campus
{
    public sealed class CampusDoubleDoor:MonoBehaviour
    {
        public Transform left,right;
        public Collider[] leafColliders;
        public float clearWidth=3.6f;
        CampusPlayer player;CampusDressingView gestures;
        AudioSource mechanism;
        bool settled=true;
        float angle,velocity,side=1,hold,pushStarted=-10;
        bool waitingForPush;
        public bool IsOpen=>Mathf.Abs(angle)>75;
        public float OpeningAngle=>angle;
        public int PushCount {get;private set;}
        void Start()
        {
            mechanism=CampusAudio.Spatial(gameObject,11);
            player=FindAnyObjectByType<CampusPlayer>();gestures=FindAnyObjectByType<CampusDressingView>();
            if(leafColliders!=null)foreach(var collider in leafColliders)if(collider!=null)collider.enabled=true;
        }
        public bool Approaching(Vector3 point)
        {
            var local=transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x)<clearWidth*.5f+.15f&&Mathf.Abs(local.z)<1.15f;
        }
        public Vector3 PushPoint(Vector3 playerPosition)
        {
            var leaf=PushBar(playerPosition,out Vector3 grip);
            return leaf.TransformPoint(grip);
        }

        public Transform PushBar(Vector3 playerPosition,out Vector3 grip)
        {
            var local=transform.InverseTransformPoint(playerPosition);
            bool useLeft=local.x<0;
            var leaf=useLeft?left:right;
            float sign=useLeft?1:-1;
            float along=Mathf.Clamp(sign*leaf.InverseTransformPoint(playerPosition).x,.26f,1.54f);
            // Target the reachable part of the bar on the player's side of the leaf.
            grip=new Vector3(sign*along,1.12f,local.z<0?-.16f:.16f);
            return leaf;
        }
        void Update()
        {
            bool near=player!=null&&Approaching(player.transform.position);
            if(near)
            {
                if(hold<Time.time&&Mathf.Abs(angle)<14)
                {
                    side=transform.InverseTransformPoint(player.transform.position).z<0?1:-1;
                    CampusAudio.At(mechanism,"DoorOpen");settled=false;
                    pushStarted=Time.time;waitingForPush=true;PushCount++;
                    if(gestures!=null&&!player.session.Blocked)gestures.BeginDoorPush(this);
                }
                hold=Time.time+1.6f;
            }
            if(waitingForPush&&Time.time-pushStarted>=.16f)waitingForPush=false;
            float target=!waitingForPush&&hold>Time.time?96*side:0;
            // Damped spring: limited overshoot, then hydraulic settling.
            float remaining=Mathf.Min(Time.deltaTime,.08f);
            while(remaining>0)
            {
                float dt=Mathf.Min(remaining,1f/120);remaining-=dt;float omega=target==0?5.5f:11.5f;
                velocity+=(omega*omega*(target-angle)-2*.63f*omega*velocity)*dt;angle+=velocity*dt;
            }
            if(Mathf.Abs(target-angle)<.025f&&Mathf.Abs(velocity)<.04f){angle=target;velocity=0;}
            if(!settled&&target==0&&angle==0){settled=true;CampusAudio.At(mechanism,"DoorClose");}
            if(left!=null)left.localRotation=Quaternion.Euler(0,-angle,0);
            if(right!=null)right.localRotation=Quaternion.Euler(0,angle,0);
        }
    }
}
