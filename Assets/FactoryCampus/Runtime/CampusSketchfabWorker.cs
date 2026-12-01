using System;
using UnityEngine;

namespace FactorySafety.Campus
{
    [DefaultExecutionOrder(120)]
    public sealed class CampusSketchfabWorker : MonoBehaviour
    {
        [Serializable] public struct Joint
        {
            public Transform source, target;
            public Quaternion neutral;
        }

        public CampusHuman human;
        public Transform visual;
        public Joint[] joints;
        public bool equipmentFitted;
        public Animator locomotion;
        public CampusDressingView dressingView;
        public SkinnedMeshRenderer firstPersonArms, firstPersonRightArm;
        public bool UsesImportedGestures => firstPersonArms != null && firstPersonRightArm != null && locomotion != null;
        static readonly int Moving = Animator.StringToHash("Moving");
        static readonly int GestureTime = Animator.StringToHash("GestureTime");
        static readonly int WalkRate = Animator.StringToHash("WalkRate");
        Vector3 previousPosition;
        bool positionKnown;
        string gesture;
        int lastDressingStage = -1;

        void Awake()
        {
            if (!UsesImportedGestures) return;
            firstPersonArms.enabled = firstPersonRightArm.enabled = false;
            var hands = locomotion.GetComponent<CampusWorkerHands>();
            if (hands == null) hands = locomotion.gameObject.AddComponent<CampusWorkerHands>();
            hands.animator = locomotion;
            hands.view = dressingView;
        }

        void Update()
        {
            if (locomotion == null) return;
            var player = dressingView != null ? dressingView.player : null;
            Vector3 position = player != null ? player.Position : human.transform.position;
            Vector3 delta = position - previousPosition;
            previousPosition = position;
            delta.y = 0;
            float dt = Time.deltaTime;
            float speed = positionKnown && dt > 0 && delta.sqrMagnitude < 1 ? delta.magnitude / dt : 0;
            positionKnown = true;
            bool moving = speed > .16f && !human.Dressing;
            locomotion.SetBool(Moving, moving);
            if (moving) locomotion.SetFloat(WalkRate, Mathf.Clamp(speed / 1.65f, .35f, 2.6f), .08f, dt);
            if (!UsesImportedGestures || dressingView == null) return;

            string next = null;
            float phase = 0;
            if (human.Dressing)
            {
                float progress = human.DressingProgress;
                int stage = progress < .22f ? 0 : progress < .43f ? 1 : progress < .68f ? 2 : progress < .93f ? 3 : 4;
                if (stage != lastDressingStage && stage < 4) CampusAudio.Play(stage < 2 ? "Cloth" : "Fasten");
                lastDressingStage = stage;
                next = stage == 0 ? "Fit Boots" : stage < 4 ? "Fit Equipment" : null;
                float stageProgress = stage == 0 ? progress / .22f : stage == 1 ? Mathf.InverseLerp(.22f, .43f, progress) :
                    stage == 2 ? Mathf.InverseLerp(.43f, .68f, progress) : Mathf.InverseLerp(.68f, .93f, progress);
                // Each fitting returns to its starting pose before the next prop appears.
                float peak = stage == 0 ? 1 : stage == 1 ? .65f : .92f;
                phase = peak * PoseCycle(stageProgress, stage == 0 ? .40f : .57f, stage == 0 ? .72f : .76f);
            }
            else
            {
                lastDressingStage = -1;
                if (dressingView.PushingDoor)
                {
                    next = "Door Push";
                    phase = PoseCycle(dressingView.DoorProgress, .23f, .34f);
                }
            }

            if (next != null) locomotion.SetFloat(GestureTime, phase);
            if (next != gesture)
            {
                if (next == null) locomotion.CrossFadeInFixedTime(moving ? "Walking" : "Standing Idle", .16f);
                else locomotion.CrossFadeInFixedTime(next, .055f);
                gesture = next;
            }
            bool fitting = human.Dressing && human.DressingProgress >= .43f && human.DressingProgress < .93f;
            bool pushing = dressingView.PushingDoor && !human.Dressing;
            bool showDesktopArms = player == null || !player.IsXR;
            firstPersonArms.enabled = showDesktopArms && (fitting || pushing && dressingView.PushWithLeftHand);
            firstPersonRightArm.enabled = showDesktopArms && (fitting || pushing && !dressingView.PushWithLeftHand);
        }

        static float PoseCycle(float progress, float reachEnd, float releaseStart)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, reachEnd, progress)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(releaseStart, 1, progress)));
        }

        void LateUpdate()
        {
            if (locomotion == null) ApplyPose();
        }

        public void ApplyPose()
        {
            foreach (var joint in joints)
                if (joint.source != null && joint.target != null)
                    joint.target.rotation = joint.source.rotation * joint.neutral;
        }
    }
}
