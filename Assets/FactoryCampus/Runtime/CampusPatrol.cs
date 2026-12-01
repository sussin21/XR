using UnityEngine;
using UnityEngine.AI;
namespace FactorySafety.Campus
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CampusPatrol:MonoBehaviour
    {
        public Vector3[] points;
        NavMeshAgent agent;int index;float waiting;
        void Start()
        {
            agent=GetComponent<NavMeshAgent>();
            agent.enabled=false;
            if(!NavMesh.SamplePosition(transform.position,out var hit,3,NavMesh.AllAreas)){Debug.LogWarning("Patrouille : aucun point de depart valide.");return;}
            transform.position=hit.position;agent.enabled=true;
            Go();
        }
        void Go(){if(agent!=null&&agent.isOnNavMesh&&points!=null&&points.Length>0)agent.SetDestination(points[index]);}
        void Update()
        {
            if(agent==null||!agent.isOnNavMesh||points==null||points.Length==0||agent.pathPending)return;
            if(agent.remainingDistance<.4f)
            {
                waiting+=Time.deltaTime;if(waiting<2)return;
                waiting=0;index=(index+1)%points.Length;Go();
            }
        }
    }
}

