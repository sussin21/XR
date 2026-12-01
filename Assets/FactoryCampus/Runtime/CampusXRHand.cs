using UnityEngine;
using UnityEngine.InputSystem;

namespace FactorySafety.Campus
{
    [RequireComponent(typeof(Animator))]
    public sealed class CampusXRHand : MonoBehaviour
    {
        static readonly int Grip = Animator.StringToHash("Grip");
        public InputActionReference grip;
        Animator hand;

        void Awake() => hand = GetComponent<Animator>();

        void Update()
        {
            var action = grip == null ? null : grip.action;
            if (action != null) hand.SetFloat(Grip, Mathf.Clamp01(action.ReadValue<float>()), .08f, Time.deltaTime);
        }
    }
}
