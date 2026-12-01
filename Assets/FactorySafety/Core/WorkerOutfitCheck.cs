namespace FactorySafety
{
    public sealed class WorkerOutfitCheck
    {
        public readonly bool[] Selected = new bool[7];
        public bool Validated { get; private set; }
        public int Attempts { get; private set; }
        public string Feedback { get; private set; } = "Equipez le travailleur puis cliquez sur VERIFIER LA TENUE.";
        public static readonly string[] Labels = {
            "Chaussures de securite", "Lunettes prescrites pour ce poste", "Vetements ajustes et fermes",
            "Cheveux longs attaches / contenus", "Bijoux retires", "Echarpe ou cordon pendant", "Bracelet ou collier pendant"
        };
        public void Toggle(int index)
        {
            if(index < 0 || index >= Selected.Length) return;
            Selected[index] = !Selected[index]; Validated = false;
            Feedback = "Tenue modifiee : verifiez votre selection.";
        }
        public bool Validate()
        {
            Attempts++; string missing = "";
            for(int i=0;i<5;i++) if(!Selected[i]) missing += (missing.Length==0 ? "" : ", ") + Labels[i];
            if(missing.Length>0) { Feedback = "A COMPLETER : " + missing + "."; Validated=false; return false; }
            if(Selected[5] || Selected[6]) { Feedback="A RETIRER : echarpe, cordons ou bijoux pendants. Risque de happement pres des pieces mobiles."; Validated=false; return false; }
            Validated=true;
            Feedback="TENUE VALIDEE POUR CET ATELIER. Les EPI ne permettent jamais de toucher une machine en mouvement. Poursuivez les situations de securite.";
            return true;
        }
    }
}

