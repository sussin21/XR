using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace FactorySafety.Campus
{
    internal sealed partial class CampusIndustrialVisuals
    {
        void FinishCampus(CampusSession session)
        {
            var architecture = GameObject.Find("01_CAMPUS / architecture");
            if (architecture != null)
            {
                Material wall = Concrete("Factory walls", new Color(.92f, .93f, .93f), new Vector2(.66f, .66f), .34f);
                Material floor = Concrete("Factory floor", new Color(.54f, .56f, .56f), new Vector2(.39f, .39f), .29f);
                Material door = NeutralPaint("Industrial door enamel", new Color(.18f, .21f, .22f));
                foreach (var item in architecture.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string name = item.name;
                    if (name == "Dalle" && floor != null) item.sharedMaterial = floor;
                    else if (wall != null && (name.StartsWith("Mur ", StringComparison.Ordinal) ||
                        name.StartsWith("Separation ", StringComparison.Ordinal) ||
                        name.StartsWith("Cloison ", StringComparison.Ordinal) || name == "Facade"))
                        item.sharedMaterial = wall;
                    else if (name.StartsWith("Vantail ", StringComparison.Ordinal) && item.enabled) item.sharedMaterial = door;
                    else if (Named(item.transform, "Joint dalle", "Etagere", "Tablette", "Bac rangement", "Banquette", "Dossier banquette"))
                        item.gameObject.SetActive(false);
                }
                foreach (var light in architecture.GetComponentsInChildren<Light>())
                {
                    if (light.name == "Eclairage atelier")
                    {
                        light.color = new Color(1, .97f, .92f);
                        light.range = 9.5f;
                    }
                    else if (light.name == "Lumiere globale") light.shadowStrength = .65f;
                }
                RenderSettings.ambientLight = new Color(.47f, .48f, .48f);
            }

            var reception = GameObject.Find("02_ACCUEIL");
            if (reception != null)
            {
                var desk = Place("Workbench", "Workbench", reception.transform, new Vector3(0, 0, -4), Quaternion.identity);
                if (desk != null)
                {
                    desk.transform.localScale = new Vector3(1.62f, 1.03f, 1.15f);
                    foreach (Transform child in reception.transform)
                        if (Named(child, "Bureau", "Pied bureau")) HideMeshes(child);
                }
            }

            var store = GameObject.Find("03_MAGASIN");
            if (store != null)
            {
                foreach (var top in store.transform.Cast<Transform>().Where(t => Named(t, "Etabli magasin")).ToArray())
                {
                    Vector3 p = top.localPosition;
                    if (Place("Workbench", "Workbench", store.transform, new Vector3(p.x, 0, p.z), Quaternion.identity) == null) continue;
                    HideMeshes(top);
                    foreach (Transform child in store.transform)
                        if (Named(child, "Pied etabli") && Mathf.Abs(child.localPosition.z - p.z) < .06f &&
                            Mathf.Abs(child.localPosition.x - p.x) < 1) HideMeshes(child);
                }
                var rack = Place("Rack", "Rack", store.transform, new Vector3(-8.7f, 0, 34.1f), Quaternion.identity);
                var shelfMesh = rack != null ? rack.GetComponentInChildren<MeshRenderer>() : null;
                if (shelfMesh != null)
                {
                    var blocker = shelfMesh.gameObject.AddComponent<BoxCollider>();
                    var bounds = shelfMesh.localBounds;
                    blocker.center = bounds.center;
                    blocker.size = bounds.size;
                }
            }

            foreach (var rig in session.machines)
            {
                if (rig == null) continue;
                var motor = Place("Motor", "Motor", rig.transform, new Vector3(-2.1f, .64f, 1.4f), Quaternion.identity);
                if (motor != null)
                {
                    motor.transform.localScale = Vector3.one * 1.3f;
                    foreach (Transform child in rig.transform)
                        if (Named(child, "Moteur electrique", "Ailette moteur")) HideMeshes(child);
                }
                if (rig.healthyPart == null) continue;
                string part = rig.caseId == 0 ? "Photoeye" : rig.caseId == 1 ? "Coupling" : "Switch";
                var old = rig.healthyPart.GetComponentsInChildren<MeshRenderer>(true);
                var replacement = Place(part, part, rig.healthyPart, Vector3.zero, Quaternion.identity);
                if (replacement != null)
                {
                    replacement.transform.localScale = Vector3.one * 1.35f;
                    foreach (var renderer in old) renderer.enabled = false;
                }
            }
        }

        Material NeutralPaint(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            material.SetFloat("_Metallic", .12f);
            material.SetFloat("_Smoothness", .31f);
            materials.Add(name, material);
            return material;
        }

        Material Concrete(string name, Color color, Vector2 tiling, float bump)
        {
            var texture = Resources.Load<Texture2D>(Folder + "Concrete_base");
            if (texture == null) return null;
            var material = NeutralPaint(name, color);
            material.SetFloat("_Metallic", 0);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTexture("_BumpMap", Resources.Load<Texture2D>(Folder + "Concrete_normal"));
            material.SetTextureScale("_BumpMap", tiling);
            material.SetFloat("_BumpScale", bump);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(Folder + "Concrete_metallic"));
            material.SetTextureScale("_MetallicGlossMap", tiling);
            material.SetFloat("_Smoothness", 1);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            return material;
        }
    }
}
