using UnityEngine;
namespace FactorySafety.Campus
{
    public enum StationKind { Action, Tool, Information, Dressing, Questionnaire }
    public sealed class CampusStation:MonoBehaviour
    {
        public StationKind kind;
        public TaskAction action;
        public Equipment tool;
        public int caseId=-1;
        public string label;
    }
}
