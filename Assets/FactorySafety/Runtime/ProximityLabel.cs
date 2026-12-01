using UnityEngine;
namespace FactorySafety {
    public sealed class ProximityLabel : MonoBehaviour {
        Renderer display;
        void OnEnable() { display = GetComponent<Renderer>(); }
        void LateUpdate() {
            var camera = Camera.main;
            if (camera != null) display.enabled = Vector3.Distance(camera.transform.position, transform.position) < 3.1f;
        }
    }
}

