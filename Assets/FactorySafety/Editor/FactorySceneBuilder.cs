using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FactorySafety.EditorTools
{
    [InitializeOnLoad]
    public static class FactorySceneBuilder
    {
        const string ScenePath = "Assets/Scenes/FactorySafety.unity";
        const string Generated = "Assets/FactorySafety/Generated";
        static FactorySceneBuilder() { EditorApplication.delayCall += FirstOpen; EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += FirstOpen; }; }
        static void FirstOpen()
        {
            if (File.Exists("Assets/FactoryCampus/Editor/CampusBuilder.cs")) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += FirstOpen; return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(Generated + "/WorkshopArtV4.txt")) BuildScene();
        }
        [MenuItem("Factory Safety/Construire la scene")]
        public static void Build()
        {
            if (File.Exists(ScenePath) && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Factory Safety", "Reconstruire la scene generee ? Les modifications manuelles de cette scene seront remplacees.", "Reconstruire", "Annuler")) return;
            BuildScene();
        }
        static void BuildScene()
        {
            Directory.CreateDirectory(Generated); Directory.CreateDirectory("Assets/Scenes"); AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var navy = Mat("Navy", new Color(.035f, .075f, .11f));
            var steel = Mat("Steel", new Color(.32f, .4f, .45f));
            var ivory = Mat("Ivory", new Color(.48f, .56f, .61f));
            var teal = Mat("Teal", new Color(.03f, .52f, .43f));
            var amber = Mat("Amber", new Color(1, .62f, .07f));
            var red = Mat("Red", new Color(.78f, .08f, .07f));
            var dark = Mat("Rubber", new Color(.075f, .09f, .105f));
            var blue = Mat("Blue", new Color(.12f, .36f, .7f));
            var environment = Group("01_ATELIER");
            var machine = Group("02_CONVOYEUR_C07");
            var stations = Group("03_COMMANDES_ET_SECURITE");
            var tools = Group("04_OUTILS_MANIPULABLES");
            var manager = Group("05_PROCEDURE").gameObject.AddComponent<ProcedureSession>();
            Box(environment, "Sol", new Vector3(0, -.12f, 1), new Vector3(16, .2f, 15), navy);
            Box(environment, "Mur fond", new Vector3(0, 2, 8), new Vector3(16, 4, .2f), ivory);
            Box(environment, "Mur gauche", new Vector3(-8, 2, 1), new Vector3(.2f, 4, 14), steel);
            Box(environment, "Mur droite", new Vector3(8, 2, 1), new Vector3(.2f, 4, 14), steel);
            for (int z = -5; z <= 7; z += 2) Box(environment, "Joint de sol", new Vector3(0, -.015f, z), new Vector3(16, .01f, .018f), steel);
            for (int x = -6; x <= 6; x += 2) Box(environment, "Joint de sol", new Vector3(x, -.015f, 1), new Vector3(.018f, .01f, 14), steel);
            Label(environment, "ATELIER C-07", new Vector3(-2.5f, 3.1f, 7.85f), 3.7f, Color.white);
            Label(environment, "PREPARER / SECURISER / INTERVENIR", new Vector3(-2.5f, 2.65f, 7.84f), 5.5f, Color.white);
            var sun = Group("Eclairage principal", environment).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = .8f; sun.transform.rotation = Quaternion.Euler(55, -25, 0); sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.32f, .37f, .43f);
            for (int x = -5; x <= 5; x += 5)
            {
                var light = Group("Luminaire", environment); light.position = new Vector3(x, 3.6f, 1);
                var l = light.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 10; l.intensity = .7f;
            }
            // Mechanical placeholder: frame, belt, rollers and an articulated guard.
            Box(machine, "Bande transporteuse", new Vector3(0, 1, 3), new Vector3(6, .15f, 1.5f), dark);
            Box(machine, "Chassis avant", new Vector3(0, .83f, 2.18f), new Vector3(6.3f, .3f, .12f), teal);
            Box(machine, "Chassis arriere", new Vector3(0, .83f, 3.82f), new Vector3(6.3f, .3f, .12f), teal);
            foreach (float x in new[] { -2.7f, 2.7f }) foreach (float z in new[] { 2.4f, 3.6f })
                Box(machine, "Pied", new Vector3(x, .4f, z), new Vector3(.16f, .8f, .16f), steel);
            manager.rollers = new Transform[7];
            for (int i = 0; i < manager.rollers.Length; i++)
            {
                var roller = Prim(PrimitiveType.Cylinder, machine, "Rouleau " + i, new Vector3(-2.7f + i * .9f, 1.08f, 3), new Vector3(.26f, .72f, .26f), steel);
                roller.rotation = Quaternion.Euler(90, 0, 0); manager.rollers[i] = roller;
                var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(stripe.GetComponent<Collider>());
                stripe.name = "Repere rotation"; stripe.transform.SetParent(roller, false); stripe.transform.localPosition = new Vector3(.5f, 0, 0);
                stripe.transform.localScale = new Vector3(.08f, 1.7f, .08f); stripe.GetComponent<Renderer>().sharedMaterial = teal;
            }
            var guard = Group("Carter articule", machine); guard.position = new Vector3(0, 1.65f, 2.1f); manager.guard = guard;
            var guardBar = Box(guard, "Traverse carter", new Vector3(0, 1.5f, 2.1f), new Vector3(2.1f, .13f, .1f), amber);
            for (int i = -4; i <= 4; i++) Box(guard, "Barreau carter", new Vector3(i * .22f, 1.3f, 2.1f), new Vector3(.045f, .5f, .045f), amber);
            manager.oldSensor = Box(machine, "Capteur defectueux", new Vector3(.55f, 1.17f, 2.4f), new Vector3(.22f, .22f, .2f), red);
            var lamp = Prim(PrimitiveType.Sphere, machine, "Voyant machine", new Vector3(2.8f, 1.85f, 3.4f), Vector3.one * .22f, red);
            manager.machineLamp = lamp.GetComponent<Renderer>();
            // Front console: four clear physical controls, not a screen covering the view.
            Box(stations, "Pupitre principal", new Vector3(0, .8f, -.3f), new Vector3(3.8f, .65f, .55f), steel);
            Target(stations, "ORDRE", TrainingAction.ReadOrder, new Vector3(-1.35f, 1.3f, -.62f), ivory);
            Target(stations, "ARRET", TrainingAction.Stop, new Vector3(-.45f, 1.3f, -.62f), red);
            Target(stations, "RESIDUEL", TrainingAction.ReleaseStored, new Vector3(.45f, 1.3f, -.62f), amber);
            Target(stations, "CONTROLE", TrainingAction.Verify, new Vector3(1.35f, 1.3f, -.62f), teal);
            Label(stations, "C-07 / PREPARATION", new Vector3(-1.3f, .85f, -.59f), 2.6f, Color.white);
            Target(stations, "RISQUE MECANIQUE", TrainingAction.InspectMechanical, new Vector3(-2.25f, 1.45f, 1.92f), amber);
            var electrical = Group("Source electrique", stations);
            Box(electrical, "Armoire", new Vector3(-4.5f, 1, 2.8f), new Vector3(1.7f, 2, .5f), navy);
            Target(electrical, "RISQUE ELECTRIQUE", TrainingAction.InspectElectrical, new Vector3(-4.5f, 1.85f, 2.48f), amber);
            Target(electrical, "SECTIONNEUR", TrainingAction.IsolateElectrical, new Vector3(-4.5f, 1.35f, 2.48f), red);
            var electricLock = Target(electrical, "CADENAS ELEC.", TrainingAction.LockElectrical, new Vector3(-4.5f, .8f, 2.48f), ivory);
            electricLock.socket = Group("Socket cadenas", electrical); electricLock.socket.position = new Vector3(-4.05f, 1.1f, 2.25f);
            var air = Group("Source pneumatique", stations); manager.pneumaticEquipment = air.gameObject;
            Box(air, "Armoire air", new Vector3(4.5f, 1, 2.8f), new Vector3(1.7f, 2, .5f), blue);
            Target(air, "RISQUE PNEUMATIQUE", TrainingAction.InspectAir, new Vector3(4.5f, 1.85f, 2.48f), amber);
            Target(air, "VANNE AIR", TrainingAction.IsolateAir, new Vector3(4.5f, 1.35f, 2.48f), red);
            var airLock = Target(air, "CADENAS AIR", TrainingAction.LockAir, new Vector3(4.5f, .8f, 2.48f), ivory);
            airLock.socket = Group("Socket cadenas air", air); airLock.socket.position = new Vector3(4.95f, 1.1f, 2.25f);
            Target(stations, "BALISAGE", TrainingAction.MarkArea, new Vector3(3, 1.1f, -.2f), amber);
            Target(stations, "AUTORISATION", TrainingAction.Authorize, new Vector3(-3, 1.1f, -.2f), teal);
            Target(stations, "OUVRIR CARTER", TrainingAction.OpenGuard, new Vector3(-1.3f, 1.1f, 1.94f), amber);
            Target(stations, "DEMONTER", TrainingAction.RemoveSensor, new Vector3(-.45f, 1.1f, 1.94f), red);
            var fit = Target(stations, "CAPTEUR NEUF", TrainingAction.FitSensor, new Vector3(.45f, 1.1f, 1.94f), teal);
            fit.socket = Group("Socket capteur neuf", machine); fit.socket.position = manager.oldSensor.position;
            Target(stations, "FERMER CARTER", TrainingAction.CloseGuard, new Vector3(1.3f, 1.1f, 1.94f), amber);
            Target(stations, "COMPTE RENDU", TrainingAction.Finish, new Vector3(3, 1.1f, -.95f), ivory);
            // Pickable objects use real rigid bodies and a hold point, not inventory shortcuts.
            Box(tools, "Etabli", new Vector3(-4.7f, .75f, -2.3f), new Vector3(4.4f, .12f, 1.1f), steel);
            foreach (float x in new[] { -6.6f, -2.8f }) Box(tools, "Pied etabli", new Vector3(x, .36f, -2.3f), new Vector3(.13f, .72f, .8f), steel);
            Item(tools, ToolKind.Padlock, new Vector3(-6.35f, 1, -2.5f), red, "CADENAS 1");
            Item(tools, ToolKind.Padlock, new Vector3(-5.55f, 1, -2.5f), red, "CADENAS 2");
            Item(tools, ToolKind.Tester, new Vector3(-4.7f, 1, -2.5f), amber, "CONTROLEUR");
            Item(tools, ToolKind.Wrench, new Vector3(-3.85f, 1, -2.5f), steel, "CLE");
            Item(tools, ToolKind.ReplacementSensor, new Vector3(-3, 1, -2.5f), teal, "CAPTEUR");
            var barrier = Group("Balisage pose", environment); manager.barriers = barrier.gameObject;
            foreach (float x in new[] { -3.4f, 3.4f })
            {
                Prim(PrimitiveType.Cylinder, barrier, "Poteau", new Vector3(x, .5f, 1.05f), new Vector3(.08f, .5f, .08f), amber);
                Prim(PrimitiveType.Cylinder, barrier, "Base", new Vector3(x, .05f, 1.05f), new Vector3(.4f, .05f, .4f), dark);
            }
            // Deliberately no collision across the work area: the completed marking must not trap the user.
            Prim(PrimitiveType.Cube, barrier, "Ruban balisage", new Vector3(0, .6f, 1.05f), new Vector3(6.8f, .08f, .025f), amber);
            var player = Group("06_JOUEUR"); player.position = new Vector3(-1.35f, .1f, -3.1f);
            var cc = player.gameObject.AddComponent<CharacterController>(); cc.height = 1.8f; cc.center = new Vector3(0, .9f, 0); cc.radius = .27f;
            var controller = player.gameObject.AddComponent<FactoryPlayer>(); manager.player = controller;
            var cameraObject = Group("Camera", player); cameraObject.localPosition = new Vector3(0, 1.65f, 0);
            var camera = cameraObject.gameObject.AddComponent<Camera>(); camera.tag = "MainCamera"; camera.nearClipPlane = .03f; camera.fieldOfView = 65; camera.allowMSAA = true;
            cameraObject.gameObject.AddComponent<AudioListener>(); controller.view = camera;
            controller.holdPoint = Group("HoldPoint", cameraObject); controller.holdPoint.localPosition = new Vector3(.32f, -.3f, .65f);
            WorkshopDetails(environment, machine, stations, tools, steel, dark, ivory, amber, teal, blue);
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowDistance = 35;
            EditorSceneManager.SaveScene(scene, ScenePath);
            File.WriteAllText(Generated + "/WorkshopArtV4.txt", "Workshop redesign 2");
            var builds = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };

            EditorBuildSettings.scenes = builds.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("FACTORY_SCENE_READY : FactorySafety.unity");
        }
        static void WorkshopDetails(Transform room, Transform machine, Transform stations, Transform tools,
            Material steel, Material dark, Material ivory, Material amber, Material teal, Material blue)
        {
            // Architecture: closed workshop, structural beams and practical fixtures.
            Box(room,"Plafond",new Vector3(0,4.1f,1),new Vector3(16,.18f,15),dark);
            for(int x=-6;x<=6;x+=4)
            {
                Box(room,"Poutre acier",new Vector3(x,3.85f,1),new Vector3(.18f,.3f,14),steel);
                Box(room,"Reglette LED",new Vector3(x,3.65f,2),new Vector3(.22f,.08f,3.5f),ivory);
                Box(room,"Poteau structure",new Vector3(x,2,7.7f),new Vector3(.2f,4,.2f),steel);
            }
            for(int i=0;i<11;i++)
            {
                var stripe=Prim(PrimitiveType.Cube,room,"Marquage securite",new Vector3(-3.3f+i*.66f,.003f,.7f),new Vector3(.35f,.012f,.12f),amber);
                stripe.rotation=Quaternion.Euler(0,-30,0);
            }
            foreach(float x in new[]{-3.6f,3.6f}) Box(room,"Limite maintenance",new Vector3(x,0,3),new Vector3(.05f,.012f,4.5f),amber);
            // Cabinet door seams, handles, ventilation, conduits and pneumatic pressure gauge.
            foreach(float x in new[]{-4.5f,4.5f})
            {
                Transform group = x<0 ? GameObject.Find("Source electrique").transform : GameObject.Find("Source pneumatique").transform;
                Box(group,"Socle armoire",new Vector3(x,.1f,2.8f),new Vector3(1.85f,.2f,.65f),dark);
                Box(group,"Porte panneau",new Vector3(x,1.12f,2.53f),new Vector3(1.56f,1.75f,.035f),x<0?steel:blue);
                Box(group,"Poignee porte",new Vector3(x+.65f,1.3f,2.47f),new Vector3(.04f,.28f,.05f),dark);
                for(int i=0;i<5;i++) Box(group,"Grille ventilation",new Vector3(x,.28f+i*.055f,2.5f),new Vector3(.85f,.018f,.025f),dark);
                var conduit=Prim(PrimitiveType.Cylinder,group,"Conduite energie",new Vector3(x,.12f,3.7f),new Vector3(.07f,.9f,.07f),x<0?dark:blue); conduit.rotation=Quaternion.Euler(90,0,0);
            }
            var air=GameObject.Find("Source pneumatique").transform;
            var gauge=Prim(PrimitiveType.Cylinder,air,"Manometre",new Vector3(5.05f,2.25f,2.5f),new Vector3(.32f,.05f,.32f),ivory); gauge.rotation=Quaternion.Euler(90,0,0);
            var needle=Prim(PrimitiveType.Cube,air,"Aiguille manometre",new Vector3(5.05f,2.26f,2.435f),new Vector3(.015f,.11f,.015f),dark); needle.rotation=Quaternion.Euler(0,0,-40);
            // Conveyor motor, gearbox, bearing housings, bolts and transported boxes.
            var motor=Prim(PrimitiveType.Cylinder,machine,"Moteur electrique",new Vector3(-2.7f,.65f,4.15f),new Vector3(.5f,.45f,.5f),blue); motor.rotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<8;i++) Prim(PrimitiveType.Cylinder,machine,"Ailette moteur",new Vector3(-2.7f,.65f,3.85f+i*.09f),new Vector3(.56f,.018f,.56f),steel).rotation=Quaternion.Euler(90,0,0);
            foreach(float x in new[]{-2.7f,2.7f}) foreach(float z in new[]{2.18f,3.82f})
            {
                Box(machine,"Palier rouleau",new Vector3(x,1.03f,z),new Vector3(.33f,.26f,.16f),steel);
                Prim(PrimitiveType.Sphere,machine,"Boulon",new Vector3(x,1.03f,z-.09f),Vector3.one*.07f,dark);
            }
            var cardboard=Mat("Carton",new Color(.49f,.31f,.15f));
            foreach(float x in new[]{-2f,2f})
            {
                Box(machine,"Colis",new Vector3(x,1.48f,3.1f),new Vector3(.6f,.6f,.65f),cardboard);
                Prim(PrimitiveType.Cube,machine,"Ruban colis",new Vector3(x,1.785f,3.1f),new Vector3(.09f,.012f,.65f),ivory);
            }
            Label(room,"MAINTENANCE / C-07",new Vector3(-2.7f,3.3f,7.75f),5.4f,Color.white);
            // Rear storage remains outside the interaction route.
            for(int i=0;i<3;i++)
            {
                float x=-5+i*5;
                Box(room,"Rayonnage",new Vector3(x,1.15f,6.8f),new Vector3(2.2f,2.3f,.8f),dark);
                foreach(float y in new[]{.4f,1.2f,2f})
                {
                    Box(room,"Tablette",new Vector3(x,y,6.3f),new Vector3(2.15f,.08f,1),steel);
                    for(int j=0;j<3;j++) Box(room,"Bac pieces",new Vector3(x-.65f+j*.65f,y+.22f,6.35f),new Vector3(.5f,.35f,.55f),j==1?teal:blue);
                }
            }
            var copper=Mat("PipeCopper",new Color(.34f,.21f,.12f));
            for(int i=0;i<3;i++) {
                var pipe=Prim(PrimitiveType.Cylinder,room,"Reseau technique",new Vector3(0,3.1f+i*.17f,7.6f),new Vector3(.075f,7.5f,.075f),i==0?blue:copper);
                pipe.rotation=Quaternion.Euler(0,0,90);
                foreach(float x in new[]{-6f,-2f,2f,6f}) Prim(PrimitiveType.Cube,room,"Collier conduite",new Vector3(x,3.1f+i*.17f,7.57f),new Vector3(.05f,.12f,.1f),steel);
            }
            // Safety signs, cabinet hinges and machine fasteners give each station a recognizable silhouette.
            foreach(float x in new[]{-4.5f,4.5f}) {
                var source=GameObject.Find(x<0?"Source electrique":"Source pneumatique").transform;
                foreach(float y in new[]{.4f,1.65f}) Prim(PrimitiveType.Cylinder,source,"Charniere",new Vector3(x-.8f,y,2.5f),new Vector3(.06f,.1f,.06f),steel);
                Box(source,"Plaque identification",new Vector3(x,2.15f,2.5f),new Vector3(1.6f,.22f,.035f),dark);
                Label(source,x<0?"01 / ELECTRICITE":"02 / AIR COMPRIME",new Vector3(x-.72f,2.15f,2.47f),1.4f,Color.white);
            }
            for(int i=0;i<10;i++) foreach(float z in new[]{2.1f,3.9f})
                Prim(PrimitiveType.Sphere,machine,"Vis chassis",new Vector3(-2.7f+i*.6f,.85f,z),Vector3.one*.055f,steel);
            Box(room,"Panneau securite",new Vector3(-6.5f,2.2f,7.6f),new Vector3(2f,1f,.06f),ivory);
            Label(room,"ATELIER / EPI",new Vector3(-7.35f,2.4f,7.55f),1.7f,Color.black);
            Label(room,"ACCES AUTORISE",new Vector3(-7.35f,2.05f,7.55f),1.7f,Color.black);
            Box(tools,"Tiroirs outils",new Vector3(-4.7f,.4f,-2.3f),new Vector3(2.4f,.65f,.9f),teal);
            for(int i=0;i<3;i++) Box(tools,"Poignee tiroir",new Vector3(-4.7f,.2f+i*.19f,-2.78f),new Vector3(1.6f,.035f,.04f),steel);
        }
        static Mesh BeveledBox()
        {
            const string path = Generated + "/BeveledEquipment.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path); if(mesh!=null) return mesh;
            var vertices=new List<Vector3>(); var triangles=new List<int>();
            System.Action<Vector3[]> face = points => {
                int start=vertices.Count; Vector3 center=Vector3.zero;
                foreach(var point in points) center+=point;
                if(Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),center)<0) System.Array.Reverse(points);
                vertices.AddRange(points);
                for(int i=1;i<points.Length-1;i++) { triangles.Add(start);triangles.Add(start+i);triangles.Add(start+i+1); }
            };
            float a=.5f,b=.43f;
            for(int axis=0;axis<3;axis++) foreach(float sign in new[]{-1f,1f}) {
                var points=new Vector3[4]; int u=(axis+1)%3,v=(axis+2)%3;
                for(int i=0;i<4;i++) { var p=Vector3.zero;p[axis]=a*sign;p[u]=(i==0||i==3?-b:b);p[v]=(i<2?-b:b);points[i]=p; } face(points);
            }
            for(int axis=0;axis<3;axis++) foreach(float su in new[]{-1f,1f}) foreach(float sv in new[]{-1f,1f}) {
                int u=(axis+1)%3,v=(axis+2)%3; var points=new Vector3[4];
                for(int i=0;i<4;i++) { var p=Vector3.zero;p[axis]=i<2?-b:b;p[u]=(i==0||i==3?a:b)*su;p[v]=(i==0||i==3?b:a)*sv;points[i]=p; } face(points);
            }
            foreach(float x in new[]{-1f,1f}) foreach(float y in new[]{-1f,1f}) foreach(float z in new[]{-1f,1f})
                face(new[]{new Vector3(x*a,y*b,z*b),new Vector3(x*b,y*a,z*b),new Vector3(x*b,y*b,z*a)});
            mesh=new Mesh { name="Beveled equipment housing" }; mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static Transform Group(string name, Transform parent = null)
        { var g = new GameObject(name); g.transform.SetParent(parent, false); return g.transform; }
        static Material Mat(string name, Color color)
        {
            string path = Generated + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.color = color; m.SetFloat("_Smoothness", name.Contains("Metal") || name == "Steel" ? .55f : .3f); m.SetFloat("_Metallic", name.Contains("Metal") || name == "Steel" ? .7f : .12f); EditorUtility.SetDirty(m); return m;
        }
        static Transform Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        { return Shape(PrimitiveType.Cube, parent, name, pos, scale, material); }
        static Transform Shape(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        {
            var g = GameObject.CreatePrimitive(type); g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = material; if (type == PrimitiveType.Cube) g.GetComponent<MeshFilter>().sharedMesh = BeveledBox(); return g.transform;
        }
        static Transform Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        { var t = Shape(type, parent, name, pos, scale, material); Object.DestroyImmediate(t.GetComponent<Collider>()); return t; }
        static void Label(Transform parent, string text, Vector3 pos, float width, Color color)
        {
            var t = Group("Etiquette " + text, parent); t.position = pos;
            var tm = t.gameObject.AddComponent<TextMesh>(); tm.text = text; tm.fontSize = 96; tm.characterSize = .012f;
            tm.anchor = TextAnchor.MiddleLeft; tm.color = color;
            if (width < 3) t.gameObject.AddComponent<ProximityLabel>();
            var renderer = t.GetComponent<MeshRenderer>(); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            float actual = renderer.bounds.size.x; if (actual > width) tm.characterSize *= width / actual;
        }
        static ActionTarget Target(Transform parent, string label, TrainingAction action, Vector3 pos, Material material)
        {
            var t = Group(label,parent); t.position = pos;
            var hit = t.gameObject.AddComponent<BoxCollider>(); hit.size = new Vector3(.58f,.32f,.18f);
            var backing = Mat("CommandBacking",new Color(.025f,.035f,.045f));
            Prim(PrimitiveType.Cube,t,"Platine",pos,new Vector3(.58f,.3f,.08f),backing);
            if(action == TrainingAction.ReadOrder || action == TrainingAction.Finish)
            {
                Prim(PrimitiveType.Cube,t,"Document",pos+new Vector3(0,0,-.05f),new Vector3(.45f,.25f,.02f),material);
                for(int i=0;i<4;i++) Prim(PrimitiveType.Cube,t,"Ligne document",pos+new Vector3(0,.07f-i*.045f,-.066f),new Vector3(.32f,.009f,.005f),backing);
            }
            else
            {
                var button=Prim(PrimitiveType.Cylinder,t,"Commande",pos+new Vector3(0,0,-.075f),new Vector3(.2f,.055f,.2f),material);
                button.rotation=Quaternion.Euler(90,0,0);
                if(action == TrainingAction.IsolateElectrical || action == TrainingAction.IsolateAir)
                    Prim(PrimitiveType.Cube,t,"Levier",pos+new Vector3(0,0,-.14f),new Vector3(.045f,.24f,.055f),material);
            }
            var target = t.gameObject.AddComponent<ActionTarget>(); target.action = action;
            // Labels use world-scale independent transforms, not the scaled control's local space.
            Label(parent, label, pos + new Vector3(-.32f, .22f, -.08f), .64f, Color.white);
            return target;
        }
        static void Item(Transform parent, ToolKind kind, Vector3 pos, Material material, string label)
        {
            var t = Group(label, parent); t.position = pos;
            var collider = t.gameObject.AddComponent<BoxCollider>(); collider.size = new Vector3(.25f,.28f,.18f);
            var metal = Mat("ToolMetal", new Color(.5f,.58f,.65f));
            var black = Mat("ToolBlack", new Color(.025f,.035f,.045f));
            if (kind == ToolKind.Padlock)
            {
                Prim(PrimitiveType.Cube,t,"Corps cadenas",pos,new Vector3(.19f,.16f,.1f),material);
                foreach(float x in new[]{-.065f,.065f}) Prim(PrimitiveType.Cylinder,t,"Anse",pos+new Vector3(x,.12f,0),new Vector3(.025f,.065f,.025f),metal);
                Prim(PrimitiveType.Cube,t,"Pont anse",pos+new Vector3(0,.18f,0),new Vector3(.15f,.025f,.025f),metal);
                Prim(PrimitiveType.Cube,t,"Serrure",pos+new Vector3(0,0,-.055f),new Vector3(.025f,.045f,.008f),black);
            }
            else if(kind == ToolKind.Wrench)
            {
                Prim(PrimitiveType.Cube,t,"Manche",pos,new Vector3(.055f,.035f,.3f),metal);
                foreach(float x in new[]{-.055f,.055f}) Prim(PrimitiveType.Cube,t,"Machoire",pos+new Vector3(x,0,.17f),new Vector3(.045f,.04f,.11f),metal);
                Prim(PrimitiveType.Cube,t,"Tete cle",pos+new Vector3(0,0,.12f),new Vector3(.15f,.04f,.05f),metal);
            }
            else if(kind == ToolKind.Tester)
            {
                Prim(PrimitiveType.Cube,t,"Boitier controleur",pos,new Vector3(.19f,.25f,.09f),material);
                Prim(PrimitiveType.Cube,t,"Ecran",pos+new Vector3(0,.055f,-.05f),new Vector3(.14f,.075f,.01f),black);
                var dial=Prim(PrimitiveType.Cylinder,t,"Selecteur",pos+new Vector3(0,-.055f,-.055f),new Vector3(.065f,.012f,.065f),black); dial.rotation=Quaternion.Euler(90,0,0);
            }
            else
            {
                Prim(PrimitiveType.Cube,t,"Capteur industriel",pos,new Vector3(.16f,.18f,.12f),material);
                Prim(PrimitiveType.Sphere,t,"Lentille",pos+new Vector3(0,0,-.07f),Vector3.one*.07f,black);
                Prim(PrimitiveType.Cylinder,t,"Connecteur",pos+new Vector3(0,.12f,0),new Vector3(.045f,.04f,.045f),metal);
            }
            var body = t.gameObject.AddComponent<Rigidbody>();
            body.mass = .6f; body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var item = t.gameObject.AddComponent<PickupItem>(); item.kind = kind;
            Label(parent, label, new Vector3(pos.x - .25f, .67f, -2.89f), .58f, Color.white);
        }
    }
}


