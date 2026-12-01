using UnityEngine;

namespace FactorySafety
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class PickupItem : MonoBehaviour, ITrainingTarget
    {
        public ToolKind kind;
        public bool IsHeld { get; private set; }
        Rigidbody body;
        Collider[] shapes;
        public string Prompt => "[E] Prendre : " + SafetyProcedure.ToolTitle(kind);
        void Awake() { body = GetComponent<Rigidbody>(); shapes = GetComponentsInChildren<Collider>(); }
        public void Use(FactoryPlayer player)
        {
            if (IsHeld) return;
            player.Drop();
            IsHeld = true; player.Held = this;
            body.linearVelocity = Vector3.zero; body.isKinematic = true;
            foreach (var shape in shapes) shape.enabled = false;
            transform.SetParent(player.holdPoint, false);
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
        }
        public void Release(Vector3 forward)
        {
            IsHeld = false; transform.SetParent(null, true);
            foreach (var shape in shapes) shape.enabled = true;
            body.isKinematic = false; body.AddForce(forward, ForceMode.VelocityChange);
        }
        public void Mount(Transform socket)
        {
            IsHeld = false; transform.SetParent(socket, false);
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
            body.isKinematic = true;
            foreach (var shape in shapes) shape.enabled = false;
            enabled = false;
        }
    }
}
