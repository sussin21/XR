using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FactorySafety.Campus
{
    public sealed class CampusXRInput : MonoBehaviour
    {
        public XROrigin origin;
        public Transform leftController, rightController;
        [SerializeField] InputAction leftUse = new("Utiliser (gauche)", InputActionType.Button, "<XRController>{LeftHand}/primaryButton");
        [SerializeField] InputAction rightUse = new("Utiliser (droite)", InputActionType.Button, "<XRController>{RightHand}/primaryButton");
        [SerializeField] InputAction stow = new("Ranger l'outil", InputActionType.Button, "<XRController>{RightHand}/secondaryButton");

        void OnEnable()
        {
            leftUse.Enable();
            rightUse.Enable();
            stow.Enable();
        }

        void OnDisable()
        {
            leftUse.Disable();
            rightUse.Disable();
            stow.Disable();
        }

        public Vector3 FloorPosition
        {
            get
            {
                var head = origin.Camera.transform.position;
                return new Vector3(head.x, origin.transform.position.y, head.z);
            }
        }

        public bool TryUseRay(out Ray aim)
        {
            if (rightController.gameObject.activeInHierarchy && rightUse.WasPressedThisFrame())
            {
                aim = new Ray(rightController.position, rightController.forward);
                return true;
            }
            if (leftController.gameObject.activeInHierarchy && leftUse.WasPressedThisFrame())
            {
                aim = new Ray(leftController.position, leftController.forward);
                return true;
            }
            aim = default;
            return false;
        }

        public bool StowPressed => stow.WasPressedThisFrame();
    }
}
