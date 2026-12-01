using UnityEngine;

namespace FactorySafety.Campus
{
    [ExecuteAlways]
    [RequireComponent(typeof(TextMesh))]
    public sealed class CampusLabel:MonoBehaviour
    {
        public float maxDistance=3.2f;
        TextMesh text;
        Renderer display;
        Material material;
        void OnEnable()
        {
            text=GetComponent<TextMesh>();display=GetComponent<Renderer>();
            var shader=Shader.Find("FactoryCampus/WorldText");
            if(shader==null)return;
            material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            display.sharedMaterial=material;Font.textureRebuilt+=FontChanged;RefreshTexture();
        }
        void FontChanged(Font font){if(text!=null&&text.font==font)RefreshTexture();}
        void RefreshTexture(){if(material!=null&&text!=null&&text.font!=null)material.mainTexture=text.font.material.mainTexture;}
        public void Evaluate(Camera camera)
        {
            if(display==null)return;
            display.enabled=camera==null||Vector3.Distance(camera.transform.position,transform.position)<maxDistance;
            RefreshTexture();
        }
        void LateUpdate(){Evaluate(Camera.main);}
        void OnDisable()
        {
            Font.textureRebuilt-=FontChanged;
            if(material!=null){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
        }
    }
}
