using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace FactorySafety.Campus
{
    internal sealed partial class CampusIndustrialVisuals : MonoBehaviour
    {
        const string Folder = "CampusIndustry/";
        readonly Dictionary<string, Material> materials = new();

        [Serializable] sealed class MaterialTable { public MaterialData[] materials; }
        [Serializable] sealed class MaterialData
        {
            public int index;
            public float[] color;
            public float metal, rough, alphaCutoff;
            public string baseMap, normal, mr, alphaMode;
            public bool doubleSided;
        }

        public static CampusIndustrialVisuals Install(CampusSession session)
        {
            var visuals = session.gameObject.AddComponent<CampusIndustrialVisuals>();
            visuals.PlaceMachines(session.machines);
            visuals.PlaceStore(session.stations);
            visuals.FinishCampus(session);
            return visuals;
        }

        public GameObject PlaceHeld(Equipment tool, Transform parent)
        {
            string key = ToolKey(tool);
            if (key == null) return null;
            var model = Place(key, key, parent, Vector3.zero,
                tool == Equipment.Spanner ? Quaternion.Euler(0, 0, 24) : Quaternion.identity);
            if (model != null)
            {
                float scale = tool == Equipment.Spanner ? .44f :
                    tool == Equipment.Sensor || tool == Equipment.Coupling || tool == Equipment.LimitSwitch ? .85f : .58f;
                model.transform.localScale = Vector3.one * scale;
            }
            return model;
        }

        static string ToolKey(Equipment tool)
        {
            switch (tool)
            {
                case Equipment.Spanner: return "Wrench";
                case Equipment.Tester: return "Meter";
                case Equipment.Padlock: return "Padlock";
                case Equipment.Sensor: return "Photoeye";
                case Equipment.Coupling: return "Coupling";
                case Equipment.LimitSwitch: return "Switch";
                case Equipment.Motor: return "Motor";
                default: return null;
            }
        }

        GameObject Place(string name, string source, Transform parent, Vector3 position, Quaternion rotation)
        {
            var model = Resources.Load<GameObject>(Folder + name);
            var table = Resources.Load<TextAsset>(Folder + source + "_Materials");
            if (model == null || table == null) return null;
            var data = JsonUtility.FromJson<MaterialTable>(table.text);
            if (data == null || data.materials == null) return null;
            var lookup = data.materials.ToDictionary(m => m.index);
            // Apply scene placement separately from the model's imported units and axes.
            var instance = new GameObject(name + " / Sketchfab");
            instance.transform.SetParent(parent, false);
            instance.transform.SetLocalPositionAndRotation(position, rotation);
            Instantiate(model, instance.transform, false);
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string slot = slots[i] != null ? slots[i].name : "";
                    const string marker = "CampusMat_";
                    int start = slot.IndexOf(marker, StringComparison.Ordinal);
                    int index = -1;
                    if (start >= 0 && slot.Length >= start + marker.Length + 2)
                        int.TryParse(slot.Substring(start + marker.Length, 2), out index);
                    if (!lookup.TryGetValue(index, out var info) && lookup.Count == 1)
                        info = lookup.Values.First();
                    if (info != null) slots[i] = Surface(source, info);
                }
                renderer.sharedMaterials = slots;
            }
            foreach (var node in instance.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = parent.gameObject.layer;
            return instance;
        }

        Material Surface(string source, MaterialData data)
        {
            string key = source + data.index;
            if (materials.TryGetValue(key, out var material)) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = key };
            var rgba = data.color;
            material.SetColor("_BaseColor", new Color(rgba[0], rgba[1], rgba[2], rgba[3]));
            material.SetFloat("_Metallic", data.metal);
            material.SetFloat("_Smoothness", 1 - data.rough);
            if (!string.IsNullOrEmpty(data.baseMap))
                material.SetTexture("_BaseMap", Resources.Load<Texture2D>(Folder + data.baseMap));
            if (!string.IsNullOrEmpty(data.normal))
            {
                material.SetTexture("_BumpMap", Resources.Load<Texture2D>(Folder + data.normal));
                material.EnableKeyword("_NORMALMAP");
            }
            if (!string.IsNullOrEmpty(data.mr))
            {
                material.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(Folder + data.mr));
                material.SetFloat("_Smoothness", 1);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (data.doubleSided) material.SetFloat("_Cull", (float)CullMode.Off);
            if (data.alphaMode == "MASK")
            {
                material.SetFloat("_AlphaClip", 1);
                material.SetFloat("_Cutoff", data.alphaCutoff);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (data.alphaMode == "BLEND")
            {
                material.SetFloat("_Surface", 1);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            materials.Add(key, material);
            return material;
        }

        void PlaceMachines(IEnumerable<CampusMachineRig> rigs)
        {
            foreach (var rig in rigs)
            {
                if (rig == null) continue;
                Transform root = rig.transform;
                if (rig.caseId == 0 && Place("Conveyor", "Conveyor", root, Vector3.zero, Quaternion.identity) != null)
                {
                    foreach (Transform child in root)
                        if (Named(child, "Socle", "Chassis", "Palier", "Rouleau"))
                            HideMeshes(child);
                }
                if (rig.caseId == 1)
                {
                    if (Place("Compressor", "Compressor", root, new Vector3(3.58f, 0, 1.0f), Quaternion.Euler(0, 180, 0)) != null)
                        foreach (Transform child in root)
                            if (child.name.StartsWith("Reservoir", StringComparison.Ordinal)) HideMeshes(child);
                    // The cutaway sits beside the live gauge, which still shows the simulated pressure.
                    Place("Gauge", "Gauge", root, new Vector3(3.95f, 1.24f, -.16f), Quaternion.identity);
                }
                if (rig.caseId == 2)
                {
                    var press = Place("Press", "Press", root, new Vector3(0, 0, .27f), Quaternion.identity);
                    var rod = press != null ? press.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "PressRod") : null;
                    if (rod != null && rig.animatedParts != null && rig.animatedParts.Length > 0 && rig.animatedParts[0] != null)
                    {
                        rod.SetParent(rig.animatedParts[0], true);
                        foreach (Transform child in root)
                            if (Named(child, "Socle", "Chassis", "Montant presse", "Traverse presse", "Verin hydraulique"))
                                HideMeshes(child);
                    }
                }
                PlaceInstalledLock(rig.electricLock);
                PlaceInstalledLock(rig.fluidLock);
            }
        }

        void PlaceInstalledLock(GameObject original)
        {
            if (original == null) return;
            var model = Place("Padlock", "Padlock", original.transform, Vector3.zero, Quaternion.identity);
            if (model == null) return;
            Vector3 oldScale = original.transform.lossyScale;
            model.transform.localScale = new Vector3(.55f / oldScale.x, .55f / oldScale.y, .55f / oldScale.z);
            if (original.TryGetComponent<MeshRenderer>(out var renderer)) renderer.enabled = false;
        }

        void PlaceStore(IEnumerable<CampusStation> stations)
        {
            foreach (var station in stations)
            {
                if (station == null || station.kind != StationKind.Tool) continue;
                string key = ToolKey(station.tool);
                if (key == null) continue;
                var parent = station.transform.parent;
                Vector3 position = station.transform.localPosition + new Vector3(0, .02f, .45f);
                var visual = Place(key, key, parent, position,
                    station.tool == Equipment.Spanner ? Quaternion.identity : Quaternion.Euler(0, 0, -7));
                if (visual == null) continue;
                var visible = visual.GetComponentsInChildren<MeshRenderer>();
                if (visible.Length > 0)
                {
                    float bottom = visible.Min(renderer => renderer.bounds.min.y);
                    const float table = .93f;
                    var localSurface = parent.TransformPoint(new Vector3(position.x, table, position.z));
                    visual.transform.position += Vector3.up * (localSurface.y - bottom + .003f);
                }
                foreach (Transform child in parent)
                {
                    var delta = child.localPosition - position;
                    if (new Vector2(delta.x, delta.z).sqrMagnitude > .50f) continue;
                    if (station.tool == Equipment.Spanner && Named(child, "Manche cle", "Machoire cle", "Tete cle") ||
                        station.tool == Equipment.Tester && Named(child, "Controleur", "Ecran controleur", "Selecteur") ||
                        station.tool == Equipment.Padlock && Named(child, "Cadenas rouge", "Anse") ||
                        station.tool == Equipment.Coupling && Named(child, "Raccord", "Bague bleue") ||
                        station.tool == Equipment.Motor && Named(child, "Moteur") ||
                        (station.tool == Equipment.Sensor || station.tool == Equipment.LimitSwitch) &&
                            Named(child, "Capteur", "Lentille", "Levier detecteur"))
                        HideMeshes(child);
                }
            }
        }

        static bool Named(Transform target, params string[] names) =>
            names.Any(name => target.name == name || target.name.StartsWith(name + " (", StringComparison.Ordinal));

        static void HideMeshes(Transform target)
        {
            foreach (var renderer in target.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
        }

        void OnDestroy()
        {
            foreach (var material in materials.Values) Destroy(material);
        }
    }
}
