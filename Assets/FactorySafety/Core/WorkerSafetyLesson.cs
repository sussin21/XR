namespace FactorySafety
{
    // Separate from machine actions: worker preparation does not change the existing repair procedure.
    public sealed class WorkerSafetyLesson
    {
        public int Stage { get; private set; }
        public int Errors { get; private set; }
        public bool Answered { get; private set; }
        public bool Complete => Stage >= Questions.Length;
        public string Feedback { get; private set; } = "Choisissez la conduite adaptee a la situation.";
        public static readonly string[] Questions = {
            "Quelle tenue choisissez-vous pour cet atelier ?",
            "Avant d'approcher le convoyeur, que faites-vous ?",
            "Les gants permettent-ils de toucher les rouleaux en marche ?",
            "Un colis est coince dans le convoyeur. Que faites-vous ?",
            "Le protecteur gene votre intervention. Que faites-vous ?",
            "Comment circulez-vous autour de la machine ?"
        };
        public static readonly string[][] Choices = {
            new[]{"Tenue ajustee + chaussures de securite + lunettes prescrites", "Sandales et manches flottantes", "Casque seul : il remplace les autres protections"},
            new[]{"Garder mon bracelet et mes cheveux libres", "Attacher les cheveux longs, retirer bijoux et elements pendants", "Garder une echarpe pour proteger mon cou"},
            new[]{"Oui, tous les gants empechent le happement", "Oui, si je touche les rouleaux rapidement", "Non. Aucun contact avec les pieces mobiles ; gants selon la tache et les consignes"},
            new[]{"Arreter, signaler et appliquer la procedure de mise en securite avant intervention", "Retirer le colis a la main pendant que les rouleaux tournent", "Appuyer sur arret puis intervenir sans verifier la mise en securite"},
            new[]{"Le bloquer ouvert pour gagner du temps", "Respecter la mise en securite et l'autorisation avant ouverture", "Contourner son dispositif de securite"},
            new[]{"Passer sous la bande et deposer mes outils au sol", "Enjamber le convoyeur pour aller plus vite", "Utiliser les passages prevus, garder les acces libres et signaler les obstacles"}
        };
        static readonly int[] Correct = {0,1,2,0,1,2};
        static readonly string[] Reasons = {
            "Dans ce cas fictif, chaussures de securite et lunettes sont prescrites. La tenue doit etre ajustee. Les autres EPI dependent des risques et consignes du poste : aucun equipement n'est universel.",
            "Cheveux, bijoux, echarpes et vetements flottants peuvent etre entraines. Les retirer ou les maintenir selon les consignes ; rester hors des zones dangereuses.",
            "Les gants ne rendent pas les pieces mobiles accessibles et peuvent etre happes. Leur choix depend du risque et de la tache, avec la machine securisee selon la procedure.",
            "Un simple arret ne garantit pas la suppression de toutes les energies. Ne pas debourrer une machine en marche ; suivre la procedure et les autorisations du site.",
            "Les protecteurs et dispositifs de securite ne doivent pas etre neutralises. L'ouverture pour maintenance exige la procedure de mise en securite et l'autorisation prevues.",
            "Passages et acces de secours doivent rester libres. Ne pas grimper sur le convoyeur ni passer sous celui-ci ; ranger les outils et signaler les anomalies."
        };
        public bool Choose(int choice)
        {
            if (Complete || Answered) return false;
            if (choice != Correct[Stage]) { Errors++; Feedback = "A REVOIR : " + Reasons[Stage]; return false; }
            Answered = true; Feedback = "BON CHOIX : " + Reasons[Stage]; return true;
        }
        public void Next()
        {
            if (!Answered || Complete) return;
            Stage++; Answered = false;
            Feedback = "Choisissez la conduite adaptee a la situation.";
        }
    }
}
