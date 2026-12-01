using UnityEngine;
namespace FactorySafety.Campus
{
    public sealed class CampusLockerDoor:MonoBehaviour
    {
        public Transform hinge;
        public CampusHuman actor;
        public bool interactive;
        CampusPlayer player;
        void Start(){player=FindAnyObjectByType<CampusPlayer>();}
        void Update()
        {
            if(!interactive||hinge==null)return;
            bool open=actor!=null&&actor.Dressing||player!=null&&Vector3.Distance(player.transform.position,transform.position)<2;
            hinge.localRotation=Quaternion.Slerp(hinge.localRotation,Quaternion.Euler(0,open?-105:0,0),Time.deltaTime*4);
        }
    }
}
