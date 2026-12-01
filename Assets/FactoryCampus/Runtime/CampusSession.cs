using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using PanelInputConfiguration = UnityEngine.UIElements.PanelInputConfiguration;

namespace FactorySafety.Campus
{
    public sealed class CampusSession:MonoBehaviour
    {
        public CampusPlayer player;
        public CampusHuman dressingHuman;
        public CampusDressingView dressingView;
        bool dressingStarted;
        public bool Dressed => dressingHuman!=null&&dressingHuman.Dressed;
        [HideInInspector] public bool DiagnosticsMode;
        public CampusStation[] stations;
        public CampusMachineRig[] machines;
        public CampusMission Mission {get;private set;}
        public string Notice="Bienvenue au centre de formation.";
        public bool Blocked => pointerKiosk != null && pointerKiosk.Panel.EditingText;
        internal bool UsingKioskPointer => pointerKiosk != null;
        bool preparation,guided=true,recorded;
        string modal="",reportPath="",technicianNote="";
        TaskAction pending;
        Hazard selectedRisks;
        FactorySafety.WorkerSafetyPanel worker;
        CampusWorldPanel world;
        CampusWorldPanel feedback;
        CampusKiosk reception, training, locker, activeKiosk, pointerKiosk;
        CampusKiosk[] kiosks;
        Material[] kioskFinishes;
        LineRenderer guideMarker;
        float started,ended,criticalFlashUntil;
        int[] scores={-1,-1,-1};
        [Serializable] public sealed class Progress { public int[] scores; }
        void Start()
        {
            worker=gameObject.AddComponent<FactorySafety.WorkerSafetyPanel>();worker.ContextLabel="FACTORY CAMPUS";worker.RequireQuestionnaire=false;worker.PreviewTemplate=dressingHuman;
            CampusAudio.Install(player.view);
            player.IndustrialVisuals = CampusIndustrialVisuals.Install(this);
            foreach(var rig in machines)rig.session=this;
            InstallKiosks();
            Open(reception, "missions");
            try {var path=Path.Combine(Application.persistentDataPath,"campus-progress.json");if(File.Exists(path)){var data=JsonUtility.FromJson<Progress>(File.ReadAllText(path));if(data!=null&&data.scores!=null&&data.scores.Length==3)scores=data.scores;}}
            catch(Exception e){Debug.LogWarning("Progression non chargee : "+e.Message);}
        }
        void Update()
        {
            if (pointerKiosk != null && !pointerKiosk.InReach(player.Position)) SetPointer(null);
            if(preparation&&worker.OutfitReady)
            {
                if(!dressingStarted)
                {
                    dressingStarted=true;
                    SetPointer(null);
                    if (!player.IsXR) dressingView.StandAtMirror();
                    dressingHuman.BeginDressing(worker.SelectedOutfit);
                    Notice = "Habillage en cours. Regardez votre reflet dans le miroir.";
                }
                if(Dressed)
                {
                    preparation=false;dressingStarted=false;
                    if (activeKiosk == locker && modal == "outfit") CloseModal();
                    Notice="Tenue equipee. Rejoignez maintenant "+Mission.Case.Room+". Questionnaire facultatif a la borne de l'accueil.";
                }
            }
            var k=Keyboard.current;if(k==null)return;
            if (!player.IsXR && k.escapeKey.wasPressedThisFrame)
            {
                if (activeKiosk != null) CloseModal();
                else if (pointerKiosk != null) SetPointer(null);
                else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            }
            if (Blocked || Mission == null) return;
            if (player.IsXR) return;
            if(k.tabKey.wasPressedThisFrame)OpenReference("journal");
            if(k.mKey.wasPressedThisFrame)OpenReference("map");
            if(k.hKey.wasPressedThisFrame&&Mission!=null)Notice=Mission.Hint();
            if(k.f10Key.wasPressedThisFrame)
            {
                if (reception.InReach(player.Position)) Open(reception, "missions");
                else Notice = "Sélection des missions à la borne de l'accueil.";
            }
        }

        void SetPointer(CampusKiosk kiosk)
        {
            if (pointerKiosk != null && pointerKiosk != kiosk) pointerKiosk.Panel.ClearFocus();
            pointerKiosk = kiosk;
            if (player.IsXR) return;
            Cursor.lockState = kiosk != null ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = kiosk != null;
        }

        void Open(CampusKiosk kiosk, string page)
        {
            if (preparation && !dressingStarted && (kiosk != locker || page != "outfit")) preparation = false;
            activeKiosk = kiosk;
            modal = page;
            SetPointer(kiosk.InReach(player.Position) ? kiosk : null);
        }

        void CloseModal()
        {
            if (!dressingStarted) preparation = false;
            activeKiosk = null;
            modal = "";
            SetPointer(null);
        }

        void OpenReference(string page)
        {
            CampusKiosk nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var kiosk in kiosks)
            {
                if (!kiosk.InReach(player.Position)) continue;
                float candidate = (kiosk.Position - player.Position).sqrMagnitude;
                if (candidate >= distance) continue;
                nearest = kiosk;
                distance = candidate;
            }
            if (nearest != null) Open(nearest, page);
            else Notice = "Le carnet et le plan sont disponibles sur les bornes. Approchez-vous d'un écran.";
        }

        internal bool FocusKiosk(Ray aim)
        {
            if (kiosks == null) return false;
            foreach (var kiosk in kiosks)
            {
                if (!kiosk.InReach(player.Position) || !kiosk.Panel.Hit(aim)) continue;
                if (kiosk == reception && Mission == null) Open(reception, "missions");
                else if (activeKiosk != kiosk && Mission?.Guided == true && KioskFor(Goal()) == kiosk)
                    Use(Goal());
                else SetPointer(kiosk);
                return true;
            }
            return false;
        }

        internal CampusStation TargetAlong(Ray ray)
        {
            if (Mission == null) return null;
            const float reach = 2.7f;
            float maxDistance = Physics.Raycast(ray, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.distance + .28f : reach;
            float best = float.PositiveInfinity;
            CampusStation target = null;
            foreach (var station in stations)
            {
                if (station == null || !station.gameObject.activeInHierarchy || HorizontalDistance(player.Position, station.transform.position) > reach) continue;
                Vector3 offset = station.transform.position - ray.origin;
                float distance = Vector3.Dot(ray.direction, offset);
                if (distance < 0 || distance > maxDistance) continue;
                float separation = (offset - ray.direction * distance).sqrMagnitude;
                if (separation > .34f * .34f || separation + .02f * distance >= best) continue;
                best = separation + .02f * distance;
                target = station;
            }
            return target;
        }

        void StartCase(int id)
        {
            Mission=new CampusMission(id,guided);recorded=false;reportPath="";technicianNote="";started=Time.time;
            CloseModal();
            player.Equip(Equipment.None);
            Notice="Mission "+Mission.Case.Code+". Lisez l'ordre au bureau ACCUEIL.";
        }
        public CampusStation Goal()
        {
            if(Mission==null||Mission.Complete)return null;
            if(Mission.Done(TaskAction.Job)&&!Dressed)
                foreach(var station in stations)if(station.kind==StationKind.Dressing)return station;
            var action=Mission.Next();var tool=Mission.Required(action);
            foreach(var station in stations)
                if(tool!=Equipment.None&&player.Held!=tool&&station.kind==StationKind.Tool&&station.tool==tool)return station;
            foreach(var station in stations)
                if(station.kind==StationKind.Action&&station.action==action&&(station.caseId<0||station.caseId==Mission.Case.Id))return station;
            return null;
        }

        CampusKiosk KioskFor(CampusStation station)
        {
            if (station == null) return null;
            if (station.kind == StationKind.Dressing) return locker;
            if (station.kind == StationKind.Information || station.kind == StationKind.Questionnaire) return training;
            if (station.kind != StationKind.Action) return null;
            return station.action switch
            {
                TaskAction.Job or TaskAction.Report => reception,
                TaskAction.Diagnose or TaskAction.Hazards or TaskAction.Adjust when station.caseId >= 0 => kiosks[3 + station.caseId],
                _ => null
            };
        }
        public CampusStation TargetNear(Vector3 position,int cycle)
        {
            if(Mission==null)return null;
            var goal=Goal();
            if(Mission.Guided&&cycle==0&&goal!=null&&HorizontalDistance(position,goal.transform.position)<2.5f)return goal;
            var nearby=new List<CampusStation>();
            foreach(var station in stations)
                if(station!=null&&station.gameObject.activeInHierarchy&&HorizontalDistance(position,station.transform.position)<2.1f)nearby.Add(station);
            nearby.Sort((a,b)=>(a.transform.position-position).sqrMagnitude.CompareTo((b.transform.position-position).sqrMagnitude));
            return nearby.Count==0?null:nearby[cycle%nearby.Count];
        }
        static float HorizontalDistance(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
        public void Use(CampusStation station)
        {
            if(Blocked||Mission==null||station==null)return;
            if(station.kind==StationKind.Dressing)
            {
                if (Dressed || dressingStarted) return;
                preparation=true;Open(locker, "outfit");return;
            }
            if(station.kind==StationKind.Questionnaire){Open(training, "quiz");return;}
            if(station.kind==StationKind.Information){Open(training, "help");return;}
            if(Mission.Complete)return;
            if(station.kind==StationKind.Tool){player.Equip(station.tool);CampusAudio.Play("Tool");Notice="En main : "+CampusMission.ToolName(station.tool)+". Les autres objets restent au magasin.";return;}
            if(station.kind==StationKind.Action&&station.action!=TaskAction.Job&&!Dressed)
            {Notice="Equipez votre tenue au vestiaire avant d'intervenir. Suivez le repere ou consultez le plan.";return;}
            if(station.caseId>=0&&station.caseId!=Mission.Case.Id){Notice="Vous etes devant une autre machine. Ordre actif : "+Mission.Case.Code+" / "+Mission.Case.Room;return;}
            if(station.action==TaskAction.Diagnose||station.action==TaskAction.Hazards||station.action==TaskAction.Adjust||station.action==TaskAction.Report)
            {
                if (modal != "decision" || pending != station.action) selectedRisks=Hazard.None;
                pending=station.action;
                Open(station.action == TaskAction.Report ? reception : kiosks[3 + Mission.Case.Id], "decision");
                return;
            }
            Apply(station.action);
            if(station.action==TaskAction.Job&&Mission.Done(TaskAction.Job))Open(reception, "job");
        }
        void Apply(TaskAction action,int choice=-1,Hazard risks=Hazard.None)
        {
            int previousCritical=Mission.CriticalErrors;
            bool ok=Mission.Try(action,player.Held,choice,risks);Notice=Mission.Feedback;
            CampusAudio.Play(ok ? (Mission.Complete ? "Complete" : "Confirm") : "Reject");
            if(Mission.CriticalErrors>previousCritical)criticalFlashUntil=Time.time+2;
            if(ok&&(action==TaskAction.LockElectrical||action==TaskAction.LockFluid||action==TaskAction.Fit))player.Equip(Equipment.None);
            if(Mission.Complete&&!recorded)
            {
                recorded=true;ended=Time.time;scores[Mission.Case.Id]=Math.Max(scores[Mission.Case.Id],Mission.Score);
                try {if(!DiagnosticsMode)File.WriteAllText(Path.Combine(Application.persistentDataPath,"campus-progress.json"),JsonUtility.ToJson(new Progress{scores=scores},true));}
                catch(Exception e){Debug.LogWarning("Progression non sauvegardee : "+e.Message);}
                Open(reception, "debrief");
            }
        }
        string ReportText()
        {
            return "FACTORY CAMPUS / RAPPORT PEDAGOGIQUE\n"+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+"\n"+
                Mission.Case.Code+" / "+Mission.Case.Name+" / "+(Mission.Guided?"Guide":"Evaluation")+
                "\nScore machine : "+Mission.Score+"/100\nErreurs : "+Mission.Errors+" | Critiques : "+Mission.CriticalErrors+" | Indices : "+Mission.Hints+
                "\nTenue equipee : "+Dressed+" | Questionnaire facultatif : "+(worker.Lesson.Complete?"termine, "+worker.Lesson.Errors+" corrections":"non effectue")+"\nDuree : "+Mathf.RoundToInt((Mission.Complete?ended:Time.time)-started)+" s\n"+
                "Etat final : piece remplacee, reglage controle, protecteur ferme ; machine consignee. Remise en service hors de cet exercice.\nObservation du stagiaire : "+technicianNote+"\n\n"+
                string.Join("\n",Mission.Audit)+"\n\nMaquette fictive. Consignes fabricant, habilitations et evaluation des risques du site prioritaires.\n";
        }
        void Export()
        {
            try {var folder=Path.Combine(Application.persistentDataPath,"Reports");Directory.CreateDirectory(folder);reportPath=Path.Combine(folder,Mission.Case.Code+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt");File.WriteAllText(reportPath,ReportText());}
            catch(Exception e){reportPath="Export impossible : "+e.Message;}
        }
        void Fill(Rect bounds,Color color)=>world.Fill(bounds,color);
        void Panel(Rect r){Fill(r,new Color(.025f,.065f,.095f,.98f));Fill(new Rect(r.x,r.y,r.width,4),new Color(.05f,.75f,.65f));}
        bool Button(Rect bounds,string text)=>world.Button(bounds,text);
        void Text(Rect bounds,string text,bool heading=false)=>world.Label(bounds,text,heading?27:19);

        void InstallKiosks()
        {
            var input = gameObject.GetComponent<PanelInputConfiguration>();
            if (input == null) input = gameObject.AddComponent<PanelInputConfiguration>();
            input.interactionLayers = 1 << 31;
            input.maxInteractionDistance = 3.5f;
            if (player.IsXR) input.panelInputRedirection = PanelInputConfiguration.PanelInputRedirection.Never;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            kioskFinishes = new[]
            {
                new Material(shader) { color = new Color(.35f, .42f, .44f) },
                new Material(shader) { color = new Color(.055f, .075f, .085f) },
                new Material(shader) { color = new Color(.08f, .71f, .58f) }
            };
            kioskFinishes[0].SetFloat("_Metallic", .45f);
            reception = Mount("Accueil", 0, -5.22f);
            training = Mount("Formation", -8.2f, -8.4f, 180);
            locker = player.IsXR ? Mount("Vestiaire", 16.75f, -10.95f, 180) : Mount("Vestiaire", 11.1f, -8.34f, 180);
            kiosks = new[]
            {
                reception, training, locker,
                Mount("Atelier A / C-07", -11, 7.2f),
                Mount("Atelier B / P-12", 11, 7.2f),
                Mount("Atelier C / H-04", 11, 25.2f)
            };
            feedback = new CampusWorldPanel(transform, "Indications du campus", false);
            var marker = new GameObject("Repère / Formation guidée");
            marker.transform.SetParent(transform, false);
            guideMarker = marker.AddComponent<LineRenderer>();
            guideMarker.useWorldSpace = false;
            guideMarker.alignment = LineAlignment.View;
            guideMarker.numCapVertices = 3;
            guideMarker.numCornerVertices = 3;
            guideMarker.widthMultiplier = .045f;
            guideMarker.positionCount = 3;
            guideMarker.SetPositions(new[] { new Vector3(-.18f, .14f, 0), Vector3.zero, new Vector3(.18f, .14f, 0) });
            guideMarker.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(.2f, 1, .75f) };
            guideMarker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        CampusKiosk Mount(string label, float x, float z, float yaw = 0) =>
            new CampusKiosk(transform, label, new Vector3(x, 0, z), yaw, kioskFinishes);

        void LateUpdate()
        {
            if (player == null || player.view == null || kiosks == null) return;
            foreach (var kiosk in kiosks)
            {
                world = kiosk.Panel;
                world.SetInteractive(kiosk.InReach(player.Position));
                string page = kiosk == activeKiosk ? modal : "home";
                world.Begin(page == "decision" ? page + pending : page);
                DrawKiosk(kiosk, page);
                world.End();
            }
            world = feedback;
            world.Begin("feedback");
            world.FollowForFeedback(player.view);
            DrawFeedback();
            world.End();
        }

        void DrawKiosk(CampusKiosk kiosk, string page)
        {
            Panel(new Rect(0, 0, 1280, 800));
            if (page == "missions")
            {
                CampusMissionBoard.Present(world, guided, scores, value => guided = value, StartCase,
                    () => SceneManager.LoadScene("FactorySafety"));
                return;
            }
            world.Label(new Rect(74, 41, 1060, 62), kiosk.Label.ToUpperInvariant(), 46);
            if (Mission != null)
                world.Label(new Rect(76, 102, 1128, 44), $"{Mission.Case.Code}   |   {Mission.CompletedCount}/{Mission.Tasks().Count} étapes   |   " +
                    (Mission.Guided ? "Formation guidée" : "Évaluation autonome"), 25);

            if (page == "debrief") { Debrief(); return; }
            if (page == "outfit")
            {
                if (Button(new Rect(1040, 55, 165, 48), "RETOUR")) { CloseModal(); return; }
                if (dressingStarted)
                {
                    world.Label(new Rect(115, 220, 1050, 130), "HABILLAGE / " + dressingHuman.DressingStage + "\nRegardez votre reflet.", 30);
                    return;
                }
                world.Offset = new Vector2(140, 135);
                world.Scale = .86f;
                worker.DrawCampusOutfit(world);
                return;
            }
            if (page != "home") { Modal(); return; }

            if (kiosk == reception)
            {
                if (Button(new Rect(76, 194, 520, 78), "CHOISIR UNE MISSION")) Open(kiosk, "missions");
                if (Mission?.Complete == true && Button(new Rect(76, 292, 520, 78), "AFFICHER LE BILAN")) Open(kiosk, "debrief");
                if (Mission != null && !Mission.Complete)
                {
                    StationButton(new Rect(76, 292, 520, 78), TaskAction.Job);
                    StationButton(new Rect(76, 390, 520, 78), TaskAction.Report);
                }
            }
            else if (kiosk == training)
            {
                if (Button(new Rect(76, 194, 520, 78), "CONSIGNES DU CAMPUS")) Open(kiosk, "help");
                if (Mission != null && Button(new Rect(76, 292, 520, 78), "QUESTIONNAIRE FACULTATIF")) Open(kiosk, "quiz");
            }
            else if (kiosk == locker)
            {
                if (Mission != null && !Dressed && !dressingStarted && Button(new Rect(76, 194, 520, 78), "CHOISIR MA TENUE"))
                {
                    preparation = true;
                    Open(kiosk, "outfit");
                }
                if (Dressed) world.Label(new Rect(76, 194, 520, 78), "TENUE ÉQUIPÉE", 30);
            }
            else if (Mission != null && !Mission.Complete && kiosk == kiosks[3 + Mission.Case.Id])
            {
                StationButton(new Rect(76, 194, 520, 78), TaskAction.Diagnose);
                StationButton(new Rect(76, 292, 520, 78), TaskAction.Hazards);
                StationButton(new Rect(76, 390, 520, 78), TaskAction.Adjust);
            }

            if (Mission != null)
            {
                if (Button(new Rect(683, 194, 520, 78), "CARNET")) Open(kiosk, "journal");
                if (Button(new Rect(683, 292, 520, 78), "PLAN DU CAMPUS")) Open(kiosk, "map");
            }
            world.Label(new Rect(76, 524, 1128, 107), Notice, 28);
            world.Label(new Rect(76, 696, 1128, 46), player.IsXR ?
                "Pointez une commande et appuyez sur la gâchette." :
                "[E] Activer le pointeur  •  Clic droit maintenu pour regarder  •  [Esc] Reprendre la souris", 22);
        }

        void StationButton(Rect bounds, TaskAction action)
        {
            if (!Button(bounds, CampusMission.Title(action))) return;
            foreach (var station in stations)
            {
                if (station.kind != StationKind.Action || station.action != action ||
                    (station.caseId >= 0 && station.caseId != Mission.Case.Id)) continue;
                Use(station);
                return;
            }
        }

        void DrawFeedback()
        {
            Marker();
            var target = player.Target;
            string prompt = player.IsXR ? "Gâchette : borne  •  Bouton principal : poste  •  Poignée : saisie" :
                target != null ? "[E] " + target.label : "Visez une borne et appuyez sur [E]";
            if (player.Held != Equipment.None) prompt += "   |   " + CampusMission.ToolName(player.Held) + (player.IsXR ? " [Bouton secondaire]" : " [G]");
            world.Label(new Rect(35, 690, 1200, 32), prompt, 20);
            world.Label(new Rect(35, 727, 1200, 39), Time.time < criticalFlashUntil ? "ACCÈS DANGEREUX BLOQUÉ  •  " + Notice : Notice, 18);
        }

        void OnDestroy()
        {
            feedback?.Dispose();
            if (kiosks != null) foreach (var kiosk in kiosks) kiosk.Panel.Dispose();
            if (kioskFinishes != null) foreach (var finish in kioskFinishes) Destroy(finish);
            if (guideMarker != null) Destroy(guideMarker.sharedMaterial);
        }
        void Marker()
        {
            var goal = Mission?.Guided == true ? Goal() : null;
            guideMarker.enabled = goal != null;
            if (goal == null) return;
            var kiosk = KioskFor(goal);
            Vector3 position = kiosk != null ? kiosk.Position + Vector3.up * 2f : goal.transform.position + Vector3.up * .32f;
            guideMarker.transform.position = position + Vector3.up * (.04f * Mathf.Sin(Time.time * 3));
            guideMarker.transform.rotation = Quaternion.LookRotation(player.Forward);
            var p=player.view.WorldToViewportPoint(position);
            string direction=p.z<=0?"DERRIÈRE":p.x<.3f?"À GAUCHE":p.x>.7f?"À DROITE":"DEVANT";
            world.Label(new Rect(840,34,380,62),direction+"  /  "+
                HorizontalDistance(player.Position,position).ToString("0.0")+" m\n"+goal.label,20);
        }
        void Modal()
        {
            Panel(new Rect(100,150,1080,565));
            if(Button(new Rect(1000,165,155,38),"RETOUR [Esc]")){CloseModal();return;}
            if(modal=="quiz")
            {
                world.Offset=new Vector2(110,170);world.Scale=.95f;
                worker.DrawCampusQuiz(world);return;
            }
            if(modal=="map"){Map();return;}
            if(modal=="journal"){Journal();return;}
            if(modal=="decision"){Decision();return;}
            Text(new Rect(135,175,800,45),modal=="job"?"ORDRE DE TRAVAIL / "+Mission.Case.Code:"CENTRE DE FORMATION",true);
            Text(new Rect(135,245,990,240),modal=="job"?Mission.Case.Job+"\n\nDestination : "+Mission.Case.Room+"\nMission : "+Mission.Case.Repair+"\n\nPassez au vestiaire pour choisir votre tenue. Le questionnaire est facultatif a la borne de l'accueil. Ensuite, collectez les indices et formulez votre diagnostic. Les outils et pieces sont au magasin, au fond de la galerie.":
                "Accueil : ordres et comptes rendus.\nVestiaire : tenue et sensibilisation.\nAtelier A : convoyeur C-07.\nAtelier B : poussoir P-12.\nAtelier C : presse H-04.\nMagasin : outils et pieces.\n\nE interagit avec le poste proche. F change la selection si plusieurs postes sont proches. Tab ouvre le carnet. M affiche le plan.");
            Text(new Rect(135,525,990,100),"Toutes les operations sont simulees. Le controle final se fait hors energie. La deconsignation et la remise en service reelles ne sont pas couvertes par cet exercice.");
        }
        void Decision()
        {
            Text(new Rect(135,175,800,45),CampusMission.Title(pending),true);
            Text(new Rect(135,230,980,55),pending==TaskAction.Hazards?"Selectionnez tous les risques justifies par les indices ; evitez les risques non observes.":"Appuyez-vous sur les indices et la fiche du carnet [Tab]. Choisissez votre conclusion.");
            if(pending==TaskAction.Hazards)
            {
                Hazard[] values={Hazard.Electrical,Hazard.Movement,Hazard.Pressure,Hazard.Gravity,Hazard.Chemicals};
                string[] labels={"Electricite","Mouvement / entrainement","Energie sous pression","Chute d'un element / gravite","Produits chimiques (si observes)"};
                for(int i=0;i<values.Length;i++)
                {
                    bool old=(selectedRisks&values[i])!=0;
                    bool value=world.Toggle(new Rect(150,300+i*45,900,40),old,labels[i]);
                    if(value)selectedRisks|=values[i];else selectedRisks&=~values[i];
                }
                if(Button(new Rect(690,550,420,45),"VALIDER L'ANALYSE")){Apply(pending,-1,selectedRisks);if(Mission.Done(pending))CloseModal();}
            }
            else
            {
                string[] options=pending==TaskAction.Diagnose?Mission.Case.Faults:pending==TaskAction.Adjust?Mission.Case.Settings:
                    new[]{"Piece remplacee, controle effectue, machine consignee ; transmettre pour remise en service autorisee","Redemarrer immediatement sans autorisation","Declarer la mission finie sans consigner le controle"};
                if(pending==TaskAction.Report)
                {
                    technicianNote=world.TextArea(new Rect(140,550,990,58),technicianNote,"Ecrivez votre observation (piece, controle et etat final), puis choisissez l'etat ci-dessus.");
                }
                for(int i=0;i<options.Length;i++)if(Button(new Rect(140,310+i*78,990,65),options[i]))
                {
                    if(pending==TaskAction.Report&&technicianNote.Trim().Length<12)Notice="Ajoutez une observation de maintenance (au moins 12 caracteres) dans le champ sous les choix.";
                    else {Apply(pending,i);if(!Mission.Complete&&Mission.Done(pending))CloseModal();}
                }
            }
            Text(new Rect(140,615,990,80),Notice);
        }
        void Journal()
        {
            Text(new Rect(135,175,800,45),"CARNET / OBSERVATIONS ET DECISIONS",true);
            var lines=new List<string>{Mission.Case.Code+" : "+Mission.Case.Job,""};
            for(int i=0;i<3;i++)lines.Add(Mission.Done(TaskAction.Clue0+i)?Mission.Case.Clues[i]:"Indice "+(i+1)+" : pas encore recueilli");
            lines.Add("\nFiche du modele : "+(Mission.Done(TaskAction.Clue2)?"Apres remplacement, aligner / verifier la piece au repere du modele et refermer le protecteur. Controle statique uniquement.":"Lire la plaque de la machine."));
            lines.Add("\nPROGRESSION");
            foreach(var task in Mission.Tasks())lines.Add((Mission.Done(task)?"[OK] ":"[  ] ")+CampusMission.Title(task));
            lines.Add("\nTRACE DES DECISIONS");lines.AddRange(Mission.Audit);
            world.BeginScroll(new Rect(130,240,1010,435),lines.Count*65);
            for(int i=0;i<lines.Count;i++)world.Label(new Rect(10,i*65,945,62),lines[i],19);
            world.EndScroll();
        }
        void Map()
        {
            Text(new Rect(135,175,800,45),"PLAN / CAMPUS INDUSTRIEL",true);
            Vector2 Pos(Vector3 world)=>new Vector2(630+world.x*14,570-world.z*8);
            void Room(float x,float z,float w,float h,string label)
            {
                var p=Pos(new Vector3(x,0,z));Fill(new Rect(p.x-w*7,p.y-h*4f,w*14,h*8),new Color(.12f,.23f,.3f));
                world.Label(new Rect(p.x-w*7+8,p.y-18,w*14-16,55),label,16);
            }
            Room(0,10,7,32,"GALERIE");Room(-10,10,12,16,"A / C-07");Room(10,10,12,16,"B / P-12");
            Room(-10,28,12,12,"MAGASIN");Room(10,28,12,12,"C / H-04");Room(-4,-6,20,8,"ACCUEIL / BORNE QUIZ");Room(12,-6,10,8,"VESTIAIRE");
            var dot=Pos(player.Position);Fill(new Rect(dot.x-5,dot.y-5,10,10),Color.white);
            Text(new Rect(145,665,940,35),"Portes : avancez vers la barre de poussee. Pieces et outils au MAGASIN. La cible active figure uniquement en mode guide.");
            if(Mission.Guided&&Goal()!=null){var goal=Pos(Goal().transform.position);Fill(new Rect(goal.x-5,goal.y-5,10,10),Color.cyan);}
        }
        void Debrief()
        {
            Panel(new Rect(100,155,1080,580));
            Text(new Rect(135,180,1000,50),"MISSION DOCUMENTEE / "+Mission.Score+" / 100",true);
            Text(new Rect(135,245,1000,100),"Erreurs : "+Mission.Errors+" | Dont critiques : "+Mission.CriticalErrors+" | Indices : "+Mission.Hints+
                "\nPiece remplacee, reglage controle, protecteur referme.\nMachine toujours consignee. Remise en service hors de cet exercice.");
            var last=new List<string>();foreach(var line in Mission.Audit)if(line.StartsWith("REFUS"))last.Add(line);
            string feedback=last.Count==0?"Aucune decision incorrecte enregistree. Rejouez sans guide pour confirmer votre autonomie.":string.Join("\n",last.ToArray());
            world.BeginScroll(new Rect(135,365,1000,170),Mathf.Max(160,last.Count*70));
            Text(new Rect(5,5,940,Mathf.Max(150,last.Count*70)),feedback);world.EndScroll();
            if(Button(new Rect(135,560,310,45),"EXPORTER LE RAPPORT"))Export();
            if(Button(new Rect(465,560,310,45),"REJOUER SANS GUIDE")){guided=false;StartCase(Mission.Case.Id);}
            if(Button(new Rect(795,560,330,45),"CHOISIR UNE AUTRE MISSION"))Open(reception, "missions");
            if(Button(new Rect(1000,165,155,38),"RETOUR [Esc]"))CloseModal();
            world.Label(new Rect(135,625,1000,90),reportPath==""?"Le bilan reprend les erreurs et les indices. Le rapport detaille est exportable en fichier texte.":reportPath,16);
        }
    }
}




