using UnityEngine;

namespace FactorySafety
{
    public class ActionTarget : MonoBehaviour, ITrainingTarget
    {
        public TrainingAction action;
        public Transform socket;
        public string Prompt => "[E] " + SafetyProcedure.Title(action);
        public void Use(FactoryPlayer player) { ProcedureSession.Instance.Act(action, player, this); }
    }
}
