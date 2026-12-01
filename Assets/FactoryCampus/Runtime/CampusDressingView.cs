using UnityEngine;
namespace FactorySafety.Campus
{
    // Body follows the player; only the reflection camera can see its head and torso.
    [DefaultExecutionOrder(80)]
    public sealed class CampusDressingView:MonoBehaviour
    {
        public CampusPlayer player;
        public CampusHuman body;
        public Transform glasses,helmet,leftHand,rightHand,leftSleeve,rightSleeve;
        public bool HandsVisible {get;private set;}
        public bool GlassesGestureSeen {get;private set;}
        public bool HelmetGestureSeen {get;private set;}
        public bool DoorGestureSeen {get;private set;}
        public bool PushingDoor=>pushedDoor!=null&&Time.time-pushStart<1.05f;
        public float DoorMotionScale=>PushingDoor&&Time.time-pushStart>=.16f&&Time.time-pushStart<.40f?.4f:1;
        CampusDoubleDoor pushedDoor;
        CampusSketchfabWorker worker;
        public bool PushWithLeftHand => pushLeft;
        public float DoorProgress => Mathf.Clamp01((Time.time-pushStart)/1.05f);
        bool Imported => worker!=null&&worker.UsesImportedGestures;
        float pushStart;
        Vector3 pushContact,barGrip;
        Transform pushedLeaf;
        bool pushLeft;Vector3 previousPosition;bool positionReady;
        public void BeginDoorPush(CampusDoubleDoor door)
        {
            if(body.Dressing||PushingDoor)return;
            pushedDoor=door;pushStart=Time.time;pushedLeaf=door.PushBar(player.transform.position,out barGrip);
            pushContact=pushedLeaf.TransformPoint(barGrip);
            pushLeft=player.view.transform.InverseTransformPoint(pushContact).x<-.055f;
        }
        public readonly Vector3 DressingPosition=new Vector3(15,.1f,-9.1f);
        void Start()
        {
            worker=body.GetComponent<CampusSketchfabWorker>();
            player.view.cullingMask&=~(1<<30);player.view.cullingMask|=1<<28;
        }
        public void StandAtMirror()
        {
            var motor=player.GetComponent<CharacterController>();motor.enabled=false;
            player.transform.SetPositionAndRotation(DressingPosition,Quaternion.Euler(0,180,0));motor.enabled=true;
            player.view.transform.localPosition=new Vector3(0,1.65f,0);
            player.SetLook(7);
        }
        void Update()
        {
            if(!Imported&&positionReady)body.SetLocomotion(player.transform.position-previousPosition,Time.deltaTime);
            previousPosition=player.transform.position;positionReady=true;
            body.transform.position=player.transform.position-new Vector3(0,.1f,0)-player.transform.forward*.09f;
            body.transform.rotation=player.transform.rotation*Quaternion.Euler(0,180,0);
        }
        void LateUpdate()
        {
            PoseHands(body.Dressing?body.DressingProgress:-1);
            if(!body.Dressing&&PushingDoor)
            {
                if(Imported){HandsVisible=true;DoorGestureSeen=true;}
                else PoseDoorPush();
            }
        }
        public bool TryHandContact(bool left,out Vector3 target,out float weight)
        {
            target=default;weight=0;
            if(PushingDoor&&!body.Dressing&&left==pushLeft)
            {
                target=pushedLeaf.TransformPoint(barGrip);
                float time=Time.time-pushStart;
                weight=Mathf.SmoothStep(0,1,Mathf.Clamp01(time/.115f)) *
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.165f,.29f,time)));
                return weight>0;
            }
            float t=body.DressingProgress;
            if(!body.Dressing||t<.43f||t>=.93f)return false;
            bool eyes=t<.68f;
            Vector3 item=EquipmentPosition(t,eyes);
            target=player.view.transform.TransformPoint(item+new Vector3((left?-1:1)*(eyes?.16f:.20f),-.03f,0));
            float phase=Mathf.InverseLerp(eyes?.43f:.68f,eyes?.68f:.93f,t);
            weight=Mathf.SmoothStep(0,1,Mathf.Clamp01(phase/.16f)) *
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,.97f,phase)));
            return weight>0;
        }

        static Vector3 EquipmentPosition(float t,bool eyes)
        {
            float phase=Mathf.InverseLerp(eyes?.43f:.68f,eyes?.68f:.93f,t);
            float lift=Mathf.SmoothStep(0,1,Mathf.Clamp01(phase/.75f));
            return eyes?Vector3.Lerp(new Vector3(0,-.40f,.45f),new Vector3(0,-.055f,.12f),lift):
                Vector3.Lerp(new Vector3(0,-.25f,.49f),new Vector3(0,.16f,.14f),lift);
        }

        void PositionEquipment(float progress,bool eyes)
        {
            var item=eyes?glasses:helmet;
            item.localPosition=EquipmentPosition(progress,eyes);
            item.localRotation=Quaternion.identity;
            if(eyes)GlassesGestureSeen=true;else HelmetGestureSeen=true;
        }

        void PoseDoorPush()
        {
            float elapsed=Time.time-pushStart;
            float amount=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.16f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-.30f)/.60f)));
            var palm=pushLeft?leftHand:rightHand;var sleeve=pushLeft?leftSleeve:rightSleeve;
            palm.gameObject.SetActive(true);sleeve.gameObject.SetActive(true);HandsVisible=true;DoorGestureSeen=true;
            if(elapsed<.42f)pushContact=pushedDoor.PushPoint(player.transform.position);
            Vector3 contact=player.view.transform.InverseTransformPoint(pushContact);
            contact.x=Mathf.Clamp(contact.x,-.60f,.60f);contact.y=Mathf.Clamp(contact.y,-.80f,.15f);contact.z=Mathf.Clamp(contact.z,.25f,1.40f);
            Vector3 rest=new Vector3(pushLeft?-.24f:.24f,-.63f,.18f);
            palm.localPosition=Vector3.Lerp(rest,contact,amount);palm.localRotation=Quaternion.Euler(-12,0,pushLeft?-8:8);
            Vector3 elbow=new Vector3(pushLeft?-.32f:.32f,-.64f,.03f);var delta=palm.localPosition-elbow;
            sleeve.localPosition=(elbow+palm.localPosition)*.5f;sleeve.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);
            sleeve.localScale=new Vector3(.095f,delta.magnitude*.5f,.095f);body.SetPushPose(!pushLeft,amount);
        }
        public void PoseHands(float t)
        {
            bool eyes=t>=.43f&&t<.68f,head=t>=.68f&&t<.93f;
            HandsVisible=eyes||head;glasses.gameObject.SetActive(eyes);helmet.gameObject.SetActive(head);
            if(Imported)
            {
                if(HandsVisible)PositionEquipment(t,eyes);
                return;
            }
            leftHand.gameObject.SetActive(HandsVisible);rightHand.gameObject.SetActive(HandsVisible);
            leftSleeve.gameObject.SetActive(HandsVisible);rightSleeve.gameObject.SetActive(HandsVisible);
            if(!HandsVisible)return;
            float phase=(t-(eyes?.43f:.68f))/.25f;
            float reach=Mathf.SmoothStep(0,1,Mathf.Clamp01(phase/.78f));
            Vector3 item=eyes?Vector3.Lerp(new Vector3(0,-.35f,.62f),new Vector3(0,-.01f,.075f),reach):Vector3.Lerp(new Vector3(0,-.12f,.68f),new Vector3(0,.18f,.025f),reach);
            var prop=eyes?glasses:helmet;prop.localPosition=item;prop.localRotation=Quaternion.Euler(eyes?Mathf.Lerp(20,0,reach):Mathf.Lerp(-25,0,reach),0,0);
            if(eyes)GlassesGestureSeen=true;else HelmetGestureSeen=true;
            foreach(float side in new[]{-1f,1f})
            {
                var hand=side<0?leftHand:rightHand;var sleeve=side<0?leftSleeve:rightSleeve;
                Vector3 grip=item+new Vector3(side*(eyes?.17f:.22f),eyes?-.035f:0,0);
                hand.localPosition=grip;hand.localRotation=Quaternion.Euler(15,side*10,side*20);
                Vector3 elbow=new Vector3(side*.34f,-.6f,.15f);Vector3 delta=grip-elbow;
                sleeve.localPosition=(elbow+grip)*.5f;sleeve.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);
                sleeve.localScale=new Vector3(.105f,delta.magnitude*.5f,.105f);
            }
        }
    }
}

