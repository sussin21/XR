using UnityEngine;
using UnityEngine.InputSystem;

namespace FactorySafety
{
    [RequireComponent(typeof(CharacterController))]
    public class FactoryPlayer : MonoBehaviour
    {
        public Camera view;
        public Transform holdPoint;
        public PickupItem Held { get; set; }
        public string TargetPrompt { get; private set; } = "Approchez du repere turquoise puis appuyez sur E.";
        CharacterController controller;
        float pitch, vertical;
        public bool Frozen { get; set; }
        string interactionHelp; float helpUntil;
        void Awake() { controller = GetComponent<CharacterController>(); }
        void OnEnable() { controller = GetComponent<CharacterController>(); }
        void Start() { pitch = 10; view.transform.localRotation = Quaternion.Euler(pitch,0,0); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        void Update()
        {
            if (ProcedureSession.Instance != null && ProcedureSession.Instance.InputBlocked) return;
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (m != null && m.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (!Frozen)
            {
                if (m != null && (Cursor.lockState == CursorLockMode.Locked || m.rightButton.isPressed))
                {
                    var delta = m.delta.ReadValue() * .09f;
                    transform.Rotate(0, delta.x, 0);
                    pitch = Mathf.Clamp(pitch - delta.y, -75, 75);
                    view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                }
                Vector3 move = Vector3.zero;
                if (k != null)
                {
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) move.z++;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) move.z--;
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x--;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x++;
                }
                move = transform.TransformDirection(Vector3.ClampMagnitude(move, 1)) * (k != null && k.leftShiftKey.isPressed ? 4 : 2.5f);
                if (controller.isGrounded && vertical < 0) vertical = -2;
                vertical += Physics.gravity.y * Time.deltaTime; move.y = vertical;
                controller.Move(move * Time.deltaTime);
                var session = ProcedureSession.Instance;
                bool guided = session != null && session.Model != null && session.Model.Guided;
                ITrainingTarget target = guided ? session.NearbyObjective() : FindTarget();
                TargetPrompt = target == null ? (Held == null ? "Approchez du repere turquoise pour interagir avec E." : "En main : " + SafetyProcedure.ToolTitle(Held.kind) + " | G : poser") : target.Prompt;
                if (target == null && Time.time < helpUntil) TargetPrompt = interactionHelp;
                if (k != null && k.eKey.wasPressedThisFrame)
                {
                    if (target != null) target.Use(this);
                    else { interactionHelp = guided ? "Encore trop loin : approchez du repere turquoise, puis appuyez sur E." : "Rapprochez-vous et visez une commande pour interagir avec E."; helpUntil = Time.time + 4; }
                }
                if (k != null && k.gKey.wasPressedThisFrame) Drop();
            }
        }
        ITrainingTarget FindTarget()
        {
            const float reach = 3.4f;
            var origin = view.transform.position;
            var forward = view.transform.forward;
            // Precise aim always wins. The wider selection below helps with small controls and labels.
            if (Physics.Raycast(origin, forward, out var hit, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                var direct = hit.collider.GetComponentInParent<ITrainingTarget>();
                if (direct != null) return direct;
            }
            ITrainingTarget best = null;
            float bestAngle = 12f;
            foreach (var shape in Physics.OverlapSphere(origin, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                var candidate = shape.GetComponentInParent<ITrainingTarget>();
                if (candidate == null) continue;
                var offset = shape.bounds.center - origin;
                float distance = offset.magnitude;
                if (distance > reach || distance < .01f) continue;
                float angle = Vector3.Angle(forward, offset);
                if (angle >= bestAngle) continue;
                // Aim assistance must never select through cabinets, the console or walls.
                if (Physics.Raycast(origin, offset / distance, out var obstruction, distance + .02f, ~0, QueryTriggerInteraction.Ignore)
                    && obstruction.collider.GetComponentInParent<ITrainingTarget>() != candidate) continue;
                best = candidate; bestAngle = angle;
            }
            return best;
        }
        public void Drop()
        {
            if (Held == null) return;
            Held.Release(view.transform.forward * .5f); Held = null;
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var b = hit.collider.attachedRigidbody;
            if (b != null && !b.isKinematic && hit.moveDirection.y > -.3f) b.AddForceAtPosition(hit.moveDirection, hit.point, ForceMode.Impulse);
        }
    }
}

