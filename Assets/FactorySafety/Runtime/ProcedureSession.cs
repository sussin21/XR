using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FactorySafety
{
    public class ProcedureSession : MonoBehaviour
    {
        public static ProcedureSession Instance { get; private set; }
        public static bool NextGuided = true, NextPneumatic = true;
        public SafetyProcedure Model { get; private set; }
        public FactoryPlayer player;
        public Transform guard, oldSensor;
        public GameObject barriers;
        public Renderer machineLamp;
        public Transform[] rollers;
        public GameObject pneumaticEquipment;
        public float Elapsed => Time.timeSinceLevelLoad;
        public readonly List<string> Log = new List<string>();
        public bool Briefing { get; private set; } = true;
        WorkerSafetyPanel workerSafety;
        public bool InputBlocked => Briefing || workerSafety == null || !workerSafety.Ready;
        ActionTarget[] targets; PickupItem[] items;
        bool details;
        float orderConfirmationUntil;
        float endedAt;
        GUIStyle body, title;
        void Awake() { Initialize(); }
        void OnEnable() { Initialize(); }
        void Initialize() { workerSafety = GetComponent<WorkerSafetyPanel>(); if (workerSafety == null) workerSafety = gameObject.AddComponent<WorkerSafetyPanel>(); Instance = this; if (Model == null) { Model = new SafetyProcedure(NextPneumatic, NextGuided); Briefing = true; } targets = FindObjectsByType<ActionTarget>(); items = FindObjectsByType<PickupItem>(); }
        void Start()
        {
            if (pneumaticEquipment != null) pneumaticEquipment.SetActive(Model.HasPneumatics);
            barriers.SetActive(false);
            targets = FindObjectsByType<ActionTarget>();
            items = FindObjectsByType<PickupItem>();
            Log.Add("Debut du cas C-07 : " + (Model.HasPneumatics ? "electrique + pneumatique" : "electrique"));
        }
        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (Briefing && k.enterKey.wasPressedThisFrame) Begin();
                if (k.f10Key.wasPressedThisFrame) SceneManager.LoadScene("FactoryCampus");
                if (k.rKey.wasPressedThisFrame) Restart();
                if (k.f1Key.wasPressedThisFrame) { NextGuided = true; Restart(); }
                if (k.f2Key.wasPressedThisFrame) { NextGuided = false; Restart(); }
                if (k.cKey.wasPressedThisFrame) { NextPneumatic = !NextPneumatic; Restart(); }
                if (k.hKey.wasPressedThisFrame) Model.Hint();
                if (k.tabKey.wasPressedThisFrame) details = !details;
            }
            if (Model.Running) foreach (var roller in rollers) roller.Rotate(0, -140 * Time.deltaTime, 0, Space.Self);
            guard.localRotation = Quaternion.Slerp(guard.localRotation, Quaternion.Euler(Model.GuardOpen ? -80 : 0, 0, 0), Time.deltaTime * 5);
        }
        public void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void Act(TrainingAction action, FactoryPlayer actor, ActionTarget target)
        {
            if (InputBlocked) return;
            var kind = actor.Held == null ? ToolKind.None : actor.Held.kind;
            bool accepted = Model.Try(action, kind);
            Log.Add((accepted ? "OK | " : "REFUS | ") + Model.Feedback);
            if (Log.Count > 30) Log.RemoveAt(0);
            if (!accepted) return;
            if (action == TrainingAction.ReadOrder) orderConfirmationUntil = Time.time + 7;
            if (action == TrainingAction.LockElectrical || action == TrainingAction.LockAir || action == TrainingAction.FitSensor)
            {
                actor.Held.Mount(target.socket != null ? target.socket : target.transform);
                actor.Held = null;
            }
            if (action == TrainingAction.Stop) machineLamp.material.color = new Color(1, .6f, .05f);
            if (action == TrainingAction.Verify) machineLamp.material.color = Color.green;
            if (action == TrainingAction.MarkArea) barriers.SetActive(true);
            if (action == TrainingAction.RemoveSensor) oldSensor.gameObject.SetActive(false);
            if (Model.Finished)
            {
                endedAt = Elapsed; actor.Frozen = true;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            }
        }
        void Panel(Rect r, string text, bool heading = false)
        {
            var previous = GUI.color; GUI.color = new Color(.025f, .045f, .065f, .94f);
            GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = previous;
            GUI.Label(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20), text, heading ? title : body);
        }
        void Begin()
        {
            Briefing = false;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        Transform Destination(out string instruction)
        {
            instruction = "Mission terminee";
            var next = Model.Next();
            if (!next.HasValue) return null;
            var tool = SafetyProcedure.RequiredTool(next.Value);
            if (tool != ToolKind.None && (player.Held == null || player.Held.kind != tool))
                foreach (var item in items)
                    if (item != null && item.enabled && !item.IsHeld && item.kind == tool)
                    { instruction = "Prenez : " + SafetyProcedure.ToolTitle(tool); return item.transform; }
            instruction = SafetyProcedure.Title(next.Value);
            foreach (var target in targets) if (target != null && target.action == next.Value) return target.transform;
            return null;
        }
        public ITrainingTarget NearbyObjective()
        {
            if (InputBlocked || Model == null || !Model.Guided || Model.Finished) return null;
            string instruction;
            var destination = Destination(out instruction);
            if (destination == null) return null;
            // Guided mode uses proximity, independent of camera direction or the tiny control collider.
            var offset = destination.position - player.transform.position;
            offset.y = 0;
            return offset.sqrMagnitude <= 3.5f * 3.5f ? destination.GetComponent<ITrainingTarget>() : null;
        }
        void OnGUI()
        {
            // Fixed logical canvas, scaled to fit; margins also survive a slightly zoomed Game view.
            float scale = Mathf.Min(Screen.width / 1100f, Screen.height / 620f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1100 * scale)/2, (Screen.height - 620 * scale)/2, 0), Quaternion.identity, Vector3.one * scale);
            if (body == null)
            {
                body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = true };
                body.normal.textColor = new Color(.9f, .95f, 1);
                title = new GUIStyle(body) { fontSize = 22, fontStyle = FontStyle.Bold };
            }
            if (Briefing)
            {
                Panel(new Rect(235, 65, 630, 480), "", true);
                GUI.Label(new Rect(265, 90, 570, 55), "C-07  /  MISSION MAINTENANCE", title);
                GUI.Label(new Rect(265, 150, 570, 310),
                    "<b>Le capteur du convoyeur est defectueux.</b>\n\nVotre mission : preparer et securiser l'intervention, puis remplacer le capteur et remplir le compte rendu.\n\n1. Validez les 6 situations de securite du travailleur.\nPuis consultez l'ordre sur le pupitre devant vous.\n2. Suivez le repere turquoise et les etapes affichees.\n3. Approchez du repere puis appuyez sur E. Pas besoin de viser.\n\nDeplacement : ZQSD / WASD / fleches. Souris : regarder.\nE : agir ou prendre | G : poser | Echap : liberer la souris.", body);
                if (GUI.Button(new Rect(265, 480, 570, 45), "COMMENCER LA MISSION   [ ENTREE ]")) Begin();
                return;
            }
            if (workerSafety != null && !workerSafety.Ready) { workerSafety.Draw(body, title); return; }
            var steps = Model.Steps(); int done = 0;
            foreach (var a in steps) if (Model.Done(a)) done++;
            string instruction; var destination = Destination(out instruction);
            Panel(new Rect(65, 45, 970, 78), "<b>C-07  |  " + (Model.Guided ? "GUIDE" : "EVALUATION") + "</b>    " + done + "/" + steps.Count + " etapes    |    Erreurs : " + Model.Mistakes +
                "\n" + (Model.Guided ? "OBJECTIF  >  " + instruction : "Consultez l'ordre et appliquez la procedure."));
            if (Model.Guided && destination != null && !Model.Finished)
            {
                var point = player.view.WorldToViewportPoint(destination.position);
                float distance = Vector3.Distance(player.transform.position, destination.position);
                float x = point.z > 0 ? Mathf.Clamp(point.x * 1100, 120, 980) : (Vector3.Dot(player.view.transform.right, destination.position-player.transform.position)>0 ? 970 : 130);
                float y = point.z > 0 ? Mathf.Clamp((1-point.y)*620, 155, 380) : 280;
                GUI.color = new Color(.15f, 1, .82f);
                GUI.Label(new Rect(x-12,y-22,32,32), "▼", title); GUI.color = Color.white;
                Panel(new Rect(x-110,y+10,220,55), (NearbyObjective() != null ? "[ E ]  INTERAGIR" : "APPROCHEZ  /  " + distance.ToString("0.0") + " m"));
            }
            if (!Model.Guided) GUI.Label(new Rect(543, 295, 28, 30), "+", title);
            if (!Model.Finished)
                Panel(new Rect(235, 437, 630, 82), "<b>" + player.TargetPrompt + "</b>\n" + Model.Feedback);
            Panel(new Rect(65, 535, 970, 42), "F10 campus    E agir / prendre    G poser    Souris regarder    Tab etapes    H indice    R refaire    F1/F2 mode    C cas");
            if (Time.time < orderConfirmationUntil)
                Panel(new Rect(270, 145, 560, 135), "<b>ORDRE DE TRAVAIL LU  -  ETAPE 1 VALIDEE</b>\nConvoyeur C-07 : capteur de presence defectueux.\nSuite : reperez le risque mecanique sur le convoyeur.\nLe repere turquoise indique maintenant cette commande.");
            if (details && Model.Guided)
            {
                string list = "<b>PROCEDURE</b>";
                foreach(var action in steps) list += "\n" + (Model.Done(action) ? "✓ " : "· ") + SafetyProcedure.Title(action);
                Panel(new Rect(620, 125, 415, 400), list);
            }
            if (Model.Finished)
                Panel(new Rect(245, 170, 610, 250), "MISSION TERMINEE\n\nScore : " + Model.Score + "/100  |  Erreurs : " + Model.Mistakes + "\nSecurite travailleur : 6/6 | A revoir : " + workerSafety.Lesson.Errors + "\nDuree : " + Mathf.RoundToInt(endedAt) + " s\n\nCapteur remplace, carter ferme. Machine toujours consignee.\nR : recommencer | F2 : evaluation", true);
        }
    }
}


