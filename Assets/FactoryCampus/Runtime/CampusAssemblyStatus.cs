using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace FactorySafety.Campus
{
    public sealed class CampusAssemblyStatus : MonoBehaviour
    {
        public XRSocketInteractor[] sockets;
        public GameObject successIndicator;

        void OnEnable()
        {
            foreach (var socket in sockets)
            {
                socket.selectEntered.AddListener(OnEntered);
                socket.selectExited.AddListener(OnExited);
            }
            Refresh();
        }

        void OnDisable()
        {
            foreach (var socket in sockets)
            {
                socket.selectEntered.RemoveListener(OnEntered);
                socket.selectExited.RemoveListener(OnExited);
            }
        }

        void OnEntered(SelectEnterEventArgs args) => Refresh();
        void OnExited(SelectExitEventArgs args) => Refresh();

        void Refresh()
        {
            foreach (var socket in sockets)
            {
                if (socket.hasSelection) continue;
                successIndicator.SetActive(false);
                return;
            }
            successIndicator.SetActive(sockets.Length != 0);
        }
    }
}
