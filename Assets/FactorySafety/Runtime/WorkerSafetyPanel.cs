using UnityEngine;
namespace FactorySafety
{
    public sealed class WorkerSafetyPanel : MonoBehaviour
    {
        public string ContextLabel="C-07";
        WorkerArtPreview preview;
        WorkerOutfitCheck outfit;
        bool outfitFinished;
        public WorkerSafetyLesson Lesson { get; private set; }
        void OnEnable() { if (Lesson == null) Lesson = new WorkerSafetyLesson(); if (outfit == null) outfit = new WorkerOutfitCheck(); }
        public bool RequireQuestionnaire=true;
        public FactorySafety.Campus.CampusHuman PreviewTemplate;
        public bool OutfitReady => outfitFinished;
        public bool[] SelectedOutfit => (bool[])outfit.Selected.Clone();
        public bool Ready => outfitFinished && (!RequireQuestionnaire || Lesson != null && Lesson.Complete);
        void Block(Rect rect, Color color)
        {
            var previous=GUI.color; GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=previous;
        }
        void DrawOutfit(GUIStyle body, GUIStyle title)
        {
            Block(new Rect(115,40,870,540),new Color(.025f,.045f,.065f,.98f));
            GUI.Label(new Rect(145,60,810,38),"CONTROLE DE TENUE DU TRAVAILLEUR / BETA",title);
            GUI.Label(new Rect(145,105,810,55),ContextLabel + " : choisissez la tenue pour entrer dans cet atelier.\nChaussures de securite et lunettes prescrites pour ce cas fictif.",body);
            var toggle=new GUIStyle(GUI.skin.toggle) { fontSize=17,wordWrap=true };
            for(int i=0;i<WorkerOutfitCheck.Labels.Length;i++)
            {
                bool value=GUI.Toggle(new Rect(420,170+i*35,520,32),outfit.Selected[i],WorkerOutfitCheck.Labels[i],toggle);
                if(value!=outfit.Selected[i]) outfit.Toggle(i);
            }
            if (preview == null) preview = gameObject.AddComponent<WorkerArtPreview>();
            preview.Template=PreviewTemplate;
            GUI.DrawTexture(new Rect(165,165,235,320),preview.Image(outfit.Selected),ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(420,425,520,80),outfit.Feedback,body);
            if(GUI.Button(new Rect(420,520,250,40),"VERIFIER LA TENUE")) outfit.Validate();
            GUI.enabled=outfit.Validated;
            if(GUI.Button(new Rect(690,520,250,40),"CONTINUER")) outfitFinished=true;
            GUI.enabled=true;
        }
        public void Draw(GUIStyle body, GUIStyle title)
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (!outfitFinished) { DrawOutfit(body,title); return; }
            if (!RequireQuestionnaire) return;
            DrawQuestionnaire(body,title);
        }
        public void DrawQuestionnaire(GUIStyle body,GUIStyle title)
        {
            if(Lesson.Complete)
            {
                Block(new Rect(150,45,800,530),new Color(.025f,.045f,.065f,.98f));
                GUI.Label(new Rect(180,100,740,60),"QUESTIONNAIRE TERMINE",title);
                GUI.Label(new Rect(180,190,740,120),"6 situations revisees. Reponses corrigees : "+Lesson.Errors+".\nCette revision est facultative. Fermez la fenetre pour revenir au campus.",body);
                if(GUI.Button(new Rect(180,400,740,50),"REFAIRE LES QUESTIONS"))Lesson=new WorkerSafetyLesson();
                return;
            }
            var box = new Rect(150, 45, 800, 530);
            var color = GUI.color; GUI.color = new Color(.025f,.045f,.065f,.98f);
            GUI.DrawTexture(box,Texture2D.whiteTexture); GUI.color = color;
            GUI.Label(new Rect(180,65,740,40), "AVANT L'ATELIER / SECURITE DU TRAVAILLEUR",title);
            GUI.Label(new Rect(180,108,740,44), "Situation " + (Lesson.Stage+1) + "/6  |  Reponses a revoir : " + Lesson.Errors +
                "\n"+ContextLabel+" : chaussures de securite et lunettes prescrites pour ce cas.", body);
            GUI.Label(new Rect(180,163,740,45),WorkerSafetyLesson.Questions[Lesson.Stage],title);
            var button = new GUIStyle(GUI.skin.button) { fontSize=16,wordWrap=true,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(14,14,5,5) };
            GUI.enabled = !Lesson.Answered;
            for(int i=0;i<3;i++)
                if(GUI.Button(new Rect(180,215+i*58,740,50),WorkerSafetyLesson.Choices[Lesson.Stage][i],button)) Lesson.Choose(i);
            GUI.enabled = true;
            GUI.Label(new Rect(180,395,740,100),Lesson.Feedback,body);
            GUI.enabled=Lesson.Answered;
            if(GUI.Button(new Rect(540,510,380,42),Lesson.Stage==5 ? "TERMINER LA REVISION" : "SITUATION SUIVANTE"))
            {
                Lesson.Next();
                if(Lesson.Complete) { Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
            }
            GUI.enabled=true;
            GUI.Label(new Rect(180,513,345,42),"Sensibilisation fictive. Consignes du poste prioritaires.",body);
        }
        internal void DrawCampusOutfit(FactorySafety.Campus.CampusWorldPanel panel)
        {
            panel.Fill(new Rect(115,40,870,540),new Color(.025f,.06f,.09f));
            panel.Label(new Rect(145,60,810,38),"VESTIAIRE / CHOIX DE LA TENUE",25);
            panel.Label(new Rect(145,105,810,55),"Choisissez la tenue avant d'entrer dans l'atelier.");
            for(int i=0;i<WorkerOutfitCheck.Labels.Length;i++)
                if(panel.Toggle(new Rect(420,170+i*35,520,32),outfit.Selected[i],WorkerOutfitCheck.Labels[i])!=outfit.Selected[i])
                    outfit.Toggle(i);
            if(preview==null)preview=gameObject.AddComponent<WorkerArtPreview>();
            preview.Template=PreviewTemplate;
            panel.Preview(new Rect(165,165,235,320),preview.Image(outfit.Selected));
            panel.Label(new Rect(420,425,520,80),outfit.Feedback);
            if(panel.Button(new Rect(420,520,250,40),"VERIFIER LA TENUE"))outfit.Validate();
            if(panel.Button(new Rect(690,520,250,40),"CONTINUER",outfit.Validated))outfitFinished=true;
        }

        internal void DrawCampusQuiz(FactorySafety.Campus.CampusWorldPanel panel)
        {
            if(Lesson.Complete)
            {
                panel.Label(new Rect(180,100,740,60),"QUESTIONNAIRE TERMINE",25);
                panel.Label(new Rect(180,190,740,100),"Six situations revisees. Reponses corrigees : "+Lesson.Errors+".");
                if(panel.Button(new Rect(180,385,740,50),"REFAIRE LES QUESTIONS"))Lesson=new WorkerSafetyLesson();
                return;
            }
            panel.Label(new Rect(180,65,740,40),"AVANT L'ATELIER / SECURITE DU TRAVAILLEUR",25);
            panel.Label(new Rect(180,108,740,44),"Situation "+(Lesson.Stage+1)+"/6  |  Reponses a revoir : "+Lesson.Errors);
            panel.Label(new Rect(180,163,740,45),WorkerSafetyLesson.Questions[Lesson.Stage],22);
            for(int i=0;i<3;i++)
                if(panel.Button(new Rect(180,215+i*58,740,50),WorkerSafetyLesson.Choices[Lesson.Stage][i],!Lesson.Answered))
                    Lesson.Choose(i);
            panel.Label(new Rect(180,395,740,85),Lesson.Feedback);
            if(panel.Button(new Rect(540,490,380,42),Lesson.Stage==5?"TERMINER LA REVISION":"SITUATION SUIVANTE",Lesson.Answered))
                Lesson.Next();
        }
    }
}

