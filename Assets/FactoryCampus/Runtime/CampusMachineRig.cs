using UnityEngine;
namespace FactorySafety.Campus
{
    public sealed class CampusMachineRig:MonoBehaviour
    {
        public int caseId;
        public Transform guard,part,healthyPart,needle,restraint;
        public Transform[] animatedParts;
        public GameObject cordon,electricLock,fluidLock;
        public Renderer lamp;
        public CampusSession session;
        float elapsed;
        void Update()
        {
            var m=session!=null?session.Mission:null;
            bool current=m!=null&&m.Case.Id==caseId;
            bool stopped=current&&m.Stopped;
            elapsed+=Time.deltaTime;
            if(animatedParts!=null&&!stopped)foreach(var t in animatedParts)
            {
                if(caseId==0)t.Rotate(0,100*Time.deltaTime,0,Space.Self);
                else {var pos=t.localPosition;pos.y=.16f*Mathf.Sin(elapsed*2);t.localPosition=pos;}
            }
            if(guard!=null)guard.localRotation=Quaternion.Slerp(guard.localRotation,Quaternion.Euler(0,current&&m.GuardOpen?-100:0,0),Time.deltaTime*5);
            if(part!=null)part.gameObject.SetActive(!current||!m.Done(TaskAction.Remove));
            if(healthyPart!=null)healthyPart.gameObject.SetActive(current&&m.Done(TaskAction.Fit));
            if(cordon!=null)cordon.SetActive(current&&m.Done(TaskAction.Cordon));
            if(electricLock!=null)electricLock.SetActive(current&&m.Done(TaskAction.LockElectrical));
            if(fluidLock!=null)fluidLock.SetActive(current&&m.Done(TaskAction.LockFluid));
            if(restraint!=null)restraint.gameObject.SetActive(current&&m.Done(TaskAction.Restrain));
            if(needle!=null)needle.localRotation=Quaternion.Euler(0,0,current&&m.Done(TaskAction.Release)?70:-45);
            if(lamp!=null)
            {
                var color=current&&m.Done(TaskAction.Verify)?new Color(.1f,.9f,.6f):stopped?new Color(1,.6f,.05f):new Color(.95f,.12f,.08f);
                var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",color);lamp.SetPropertyBlock(block);
            }
        }
    }
}

