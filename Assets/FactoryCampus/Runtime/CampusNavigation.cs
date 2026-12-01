using UnityEngine;
using UnityEngine.AI;

namespace FactorySafety.Campus
{
    [DefaultExecutionOrder(-300)]
    public sealed class CampusNavigation:MonoBehaviour
    {
        public NavMeshData data;
        NavMeshDataInstance instance;
        void OnEnable(){if(data!=null)instance=NavMesh.AddNavMeshData(data);}
        void OnDisable(){if(instance.valid)instance.Remove();}
    }
}

