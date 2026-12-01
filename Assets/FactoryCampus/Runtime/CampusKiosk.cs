using UnityEngine;

namespace FactorySafety.Campus
{
    internal sealed class CampusKiosk
    {
        const float Reach = 2.65f;
        const float ScreenHeight = 1.38f;
        const float ScreenWidth = 1.20f;

        readonly Transform cabinet;
        public readonly CampusWorldPanel Panel;
        public readonly string Label;

        public CampusKiosk(Transform owner, string label, Vector3 position, float yaw, Material[] finishes)
        {
            Label = label;
            cabinet = new GameObject("Borne / " + label).transform;
            cabinet.SetParent(owner, false);
            cabinet.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));

            Box("Platine", new Vector3(0, .043f, .12f), new Vector3(.80f, .086f, .59f), finishes[1]);
            Box("Pied", new Vector3(0, .67f, .17f), new Vector3(.51f, 1.19f, .29f), finishes[0], true);
            Box("Carter", new Vector3(0, ScreenHeight, .065f), new Vector3(1.32f, .87f, .23f), finishes[0], true);
            Box("Cadre", new Vector3(0, ScreenHeight, -.059f), new Vector3(1.26f, .81f, .026f), finishes[1]);
            Box("Voyant", new Vector3(0, .973f, -.077f), new Vector3(.105f, .011f, .012f), finishes[2]);

            Panel = new CampusWorldPanel(cabinet, "Écran / " + label);
            Panel.Mount(cabinet.TransformPoint(0, ScreenHeight, -.079f), cabinet.rotation, ScreenWidth);
        }

        public bool InReach(Vector3 position)
        {
            Vector3 offset = position - cabinet.position;
            offset.y = 0;
            return offset.sqrMagnitude <= Reach * Reach && Vector3.Dot(offset, -cabinet.forward) > .12f;
        }

        public Vector3 Position => cabinet.position;

        void Box(string name, Vector3 position, Vector3 dimensions, Material material, bool solid = false)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(cabinet, false);
            part.transform.localPosition = position;
            part.transform.localScale = dimensions;
            part.GetComponent<Renderer>().sharedMaterial = material;
            part.GetComponent<Collider>().enabled = solid;
        }
    }
}
