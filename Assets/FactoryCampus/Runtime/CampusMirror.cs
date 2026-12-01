using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace FactorySafety.Campus
{
    // A planar reflection of the player's camera, including their own body.
    public sealed class CampusMirror:MonoBehaviour
    {
        public Renderer surface;
        public Camera viewer;
        Camera reflection; RenderTexture texture; Material material; bool rendering;
        public int RenderCount {get;private set;}
        public bool Ready => texture!=null&&texture.IsCreated();
        void OnEnable(){RenderPipelineManager.beginCameraRendering+=BeforeCamera;}
        void OnDisable(){RenderPipelineManager.beginCameraRendering-=BeforeCamera;Release();}
        void Ensure()
        {
            if(reflection!=null)return;
            texture=new RenderTexture(1024,1024,24){name="Miroir vestiaire temps reel",antiAliasing=2};texture.Create();
            var node=new GameObject("Camera reflet privee");node.hideFlags=HideFlags.HideAndDontSave;
            reflection=node.AddComponent<Camera>();reflection.enabled=false;
            var data=node.AddComponent<UniversalAdditionalCameraData>();data.renderShadows=false;
            material=new Material(Shader.Find("FactoryCampus/Mirror"));material.SetTexture("_MainTex",texture);surface.sharedMaterial=material;
        }
        void BeforeCamera(ScriptableRenderContext context,Camera camera)
        {
            if(rendering||camera!=viewer||surface==null||Vector3.Distance(viewer.transform.position,transform.position)>12)return;
            Ensure();var normal=transform.forward;var point=transform.position;
            float d=-Vector3.Dot(normal,point);
            var plane=new Vector4(normal.x,normal.y,normal.z,d);var matrix=Matrix4x4.identity;
            for(int i=0;i<3;i++)for(int j=0;j<4;j++)matrix[i,j]-=2*plane[i]*plane[j];
            reflection.CopyFrom(viewer);reflection.enabled=false;reflection.targetTexture=texture;
            reflection.stereoTargetEye=StereoTargetEyeMask.None;
            reflection.cameraType=CameraType.Reflection;reflection.cullingMask=viewer.cullingMask|(1<<30);reflection.cullingMask&=~((1<<29)|(1<<31));
            reflection.transform.position=matrix.MultiplyPoint(viewer.transform.position);
            reflection.transform.rotation=viewer.transform.rotation;
            reflection.worldToCameraMatrix=viewer.worldToCameraMatrix*matrix;
            Vector3 clipPoint=reflection.worldToCameraMatrix.MultiplyPoint(point+normal*.025f);
            Vector3 clipNormal=reflection.worldToCameraMatrix.MultiplyVector(normal).normalized;
            var clip=new Vector4(clipNormal.x,clipNormal.y,clipNormal.z,-Vector3.Dot(clipPoint,clipNormal));
            reflection.projectionMatrix=viewer.CalculateObliqueMatrix(clip);
            material.SetMatrix("_ReflectionVP",GL.GetGPUProjectionMatrix(reflection.projectionMatrix,true)*reflection.worldToCameraMatrix);
            bool previous=GL.invertCulling;rendering=true;
            try {GL.invertCulling=!previous;
#pragma warning disable 618
                UniversalRenderPipeline.RenderSingleCamera(context,reflection);
#pragma warning restore 618
                RenderCount++;
            }
            finally {GL.invertCulling=previous;rendering=false;}
        }
        void Release()
        {
            if(reflection!=null)Destroy(reflection.gameObject);
            if(texture!=null){texture.Release();Destroy(texture);}
            if(material!=null)Destroy(material);
        }
    }
}
