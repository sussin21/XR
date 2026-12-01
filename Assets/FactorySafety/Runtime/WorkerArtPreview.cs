using System.Collections.Generic;
using UnityEngine;

namespace FactorySafety
{
    // A dedicated off-screen dressing preview; it has no colliders or gameplay role.
    public sealed class WorkerArtPreview : MonoBehaviour
    {
        public FactorySafety.Campus.CampusHuman Template;
        GameObject studio, person;
        RenderTexture image;
        readonly List<Material> materials = new List<Material>();
        int signature = -1;
        Material skin, hair, cloth, trousers, boot, sole, lens, silver, red;
        Material Material(string name, Color color, float metal = 0)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = name; m.color = color; m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",.35f);
            materials.Add(m); return m;
        }
        Transform Part(PrimitiveType kind, string name, Vector3 pos, Vector3 scale, Material material)
        {
            var g=GameObject.CreatePrimitive(kind); g.name=name; g.layer=31;
            Destroy(g.GetComponent<Collider>()); g.transform.SetParent(person.transform,false);
            g.transform.localPosition=pos; g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=material;
            return g.transform;
        }
        public Texture Image(bool[] selected)
        {
            if(studio == null) InitializeStudio();
            int next=0; for(int i=0;i<selected.Length;i++) if(selected[i]) next|=1<<i;
            if(next!=signature) { signature=next; Dress(selected); }
            return image;
        }
        void InitializeStudio()
        {
            studio=new GameObject("Worker preview studio"); studio.hideFlags=HideFlags.DontSave;
            studio.transform.position=new Vector3(0,-100,0);
            image=new RenderTexture(384,512,24) { name="Worker dressing preview" }; image.Create();
            var cameraObject=new GameObject("Preview camera"); cameraObject.transform.SetParent(studio.transform,false);
            cameraObject.transform.localPosition=new Vector3(0,1,-4);
            var camera=cameraObject.AddComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=1.07f;
            camera.cullingMask=1<<31; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.055f,.09f,.13f,1);
            camera.nearClipPlane=.1f; camera.farClipPlane=10; camera.targetTexture=image;
            for(int i=0;i<2;i++)
            {
                var lamp=new GameObject("Preview soft light"); lamp.transform.SetParent(studio.transform,false);
                lamp.transform.localPosition=new Vector3(i==0?-1.5f:1.5f,2.4f,-2);
                var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=7;light.intensity=i==0?3:1.5f;light.cullingMask=1<<31;
            }
            skin=Material("Skin",new Color(.62f,.37f,.23f)); hair=Material("Hair",new Color(.065f,.035f,.025f));
            cloth=Material("Work jacket",new Color(.04f,.38f,.45f)); trousers=Material("Work trousers",new Color(.045f,.09f,.14f));
            boot=Material("Safety boots",new Color(.27f,.19f,.1f));sole=Material("Rubber",new Color(.025f,.03f,.035f));
            lens=Material("Safety glasses",new Color(.16f,.68f,.8f),.2f);silver=Material("Reflective trim",new Color(.7f,.78f,.8f),.6f);
            red=Material("Loose accessories",new Color(.75f,.12f,.09f));
        }
        void Dress(bool[] selected)
        {
            if(person!=null) { person.SetActive(false);Destroy(person); }
            if(Template!=null)
            {
                person=Instantiate(Template.gameObject,studio.transform,false);person.name="Apercu tenue / modele articule";
                person.transform.localPosition=Vector3.zero;person.transform.localRotation=Quaternion.Euler(0,-12,0);
                foreach(var node in person.GetComponentsInChildren<Transform>(true))node.gameObject.layer=31;
                var human=person.GetComponent<FactorySafety.Campus.CampusHuman>();human.enabled=false;human.ApplyOutfit(selected);
                return;
            }
            person=new GameObject("Worker outfit");person.transform.SetParent(studio.transform,false);
            person.transform.localRotation=Quaternion.Euler(0,-12,0);
            Part(PrimitiveType.Capsule,"Head",new Vector3(0,1.66f,0),new Vector3(.25f,.17f,.24f),skin);
            Part(PrimitiveType.Sphere,"Hair",new Vector3(0,1.79f,.015f),new Vector3(.27f,.13f,.25f),hair);
            Part(PrimitiveType.Sphere,"Nose",new Vector3(0,1.66f,-.125f),new Vector3(.055f,.07f,.05f),skin);
            if(selected[3]) Part(PrimitiveType.Sphere,"Tied hair",new Vector3(0,1.75f,.13f),Vector3.one*.12f,hair);
            else Part(PrimitiveType.Capsule,"Loose hair",new Vector3(.14f,1.53f,.07f),new Vector3(.1f,.25f,.1f),hair);
            var jacket=Part(PrimitiveType.Capsule,"Jacket",new Vector3(0,1.23f,0),new Vector3(selected[2]?.42f:.56f,.28f,.28f),cloth);
            Part(PrimitiveType.Cube,"Jacket zipper",new Vector3(0,1.24f,-.142f),new Vector3(.012f,.39f,.012f),silver);
            foreach(float side in new[]{-1f,1f})
            {
                Part(PrimitiveType.Capsule,"Sleeve",new Vector3(side*.29f,1.25f,0),new Vector3(.14f,.2f,.15f),cloth).localRotation=Quaternion.Euler(0,0,side*12);
                Part(PrimitiveType.Capsule,"Forearm",new Vector3(side*.33f,.99f,-.03f),new Vector3(.12f,.14f,.13f),cloth);
                Part(PrimitiveType.Sphere,"Hand",new Vector3(side*.34f,.83f,-.04f),new Vector3(.11f,.15f,.1f),skin);
                Part(PrimitiveType.Cube,"Chest pocket",new Vector3(side*.11f,1.31f,-.14f),new Vector3(.12f,.12f,.025f),trousers);
                Part(PrimitiveType.Capsule,"Trouser leg",new Vector3(side*.115f,.57f,0),new Vector3(.19f,.28f,.21f),trousers);
                Part(PrimitiveType.Cube,"Knee reinforcement",new Vector3(side*.115f,.5f,-.105f),new Vector3(.15f,.17f,.025f),sole);
                Part(PrimitiveType.Capsule,"Shoe",new Vector3(side*.12f,.15f,-.05f),new Vector3(.2f,.095f,.34f),selected[0]?boot:cloth).localRotation=Quaternion.Euler(90,0,0);
                Part(PrimitiveType.Cube,"Shoe sole",new Vector3(side*.12f,.065f,-.05f),new Vector3(.21f,.045f,.34f),sole);
                if(selected[0]) Part(PrimitiveType.Sphere,"Toe cap",new Vector3(side*.12f,.14f,-.19f),new Vector3(.2f,.1f,.1f),sole);
                Part(PrimitiveType.Sphere,"Eye",new Vector3(side*.055f,1.69f,-.116f),Vector3.one*.023f,sole);
                if(selected[1]) Part(PrimitiveType.Cube,"Protective lens",new Vector3(side*.065f,1.69f,-.14f),new Vector3(.11f,.065f,.035f),lens);
            }
            if(selected[1]) Part(PrimitiveType.Cube,"Glasses bridge",new Vector3(0,1.69f,-.15f),new Vector3(.045f,.02f,.02f),sole);
            if(selected[5]) Part(PrimitiveType.Capsule,"Hanging scarf",new Vector3(.08f,1.25f,-.19f),new Vector3(.1f,.28f,.045f),red);
            if(!selected[4] || selected[6]) Part(PrimitiveType.Sphere,"Wrist jewelry",new Vector3(.34f,.9f,-.04f),new Vector3(.15f,.045f,.13f),silver);
        }
        void OnDestroy()
        {
            if(studio!=null) Destroy(studio);
            if(image!=null) { image.Release();Destroy(image); }
            foreach(var material in materials) if(material!=null) Destroy(material);
        }
    }
}
