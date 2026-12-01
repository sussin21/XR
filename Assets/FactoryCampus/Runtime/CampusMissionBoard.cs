using System;
using UnityEngine;

namespace FactorySafety.Campus
{
    internal sealed class CampusMissionBoard
    {
        public static void Present(CampusWorldPanel panel, bool guided, int[] scores, Action<bool> changeMode,
            Action<int> start, Action tutorial)
        {
            panel.Offset = new Vector2(80, 75);
            panel.Fill(new Rect(0, 0, 1120, 650), new Color(.025f, .06f, .085f));
            panel.Fill(new Rect(0, 0, 1120, 8), new Color(.04f, .75f, .65f));
            panel.Label(new Rect(36, 26, 1048, 53), "FACTORY CAMPUS", 42);
            panel.Label(new Rect(36, 82, 1048, 32), "MAINTENANCE ET SÉCURITÉ / SÉLECTION DE MISSION", 24);
            panel.Label(new Rect(36, 124, 1048, 44), "Enquêtez, choisissez, sécurisez et documentez votre intervention.", 23);
            if (panel.Toggle(new Rect(36, 184, 510, 56), guided, "FORMATION GUIDÉE") != guided)
                changeMode(true);
            if (panel.Toggle(new Rect(574, 184, 510, 56), !guided, "ÉVALUATION AUTONOME") == guided)
                changeMode(false);

            int completed = 0;
            foreach (int score in scores) if (score >= 0) completed++;
            panel.Label(new Rect(36, 255, 1048, 35), $"PARCOURS / {completed} sur 3 missions terminées", 23);
            for (int i = 0; i < scores.Length; i++)
            {
                var definition = CaseDefinition.Get(i);
                float x = 36 + i * 355;
                panel.Fill(new Rect(x, 302, 338, 222), new Color(.09f, .17f, .22f));
                panel.Label(new Rect(x + 16, 314, 306, 40), definition.Code, 34);
                panel.Label(new Rect(x + 16, 359, 306, 53), definition.Name, 26);
                panel.Label(new Rect(x + 16, 412, 306, 30), definition.Room, 21);
                panel.Label(new Rect(x + 16, 444, 306, 28),
                    scores[i] >= 0 ? $"Meilleur score : {scores[i]}/100" : "Non terminé", 20);
                if (panel.Button(new Rect(x + 16, 476, 306, 37), "OUVRIR LA MISSION"))
                {
                    start(i);
                    break;
                }
            }

            if (panel.Button(new Rect(36, 551, 510, 52), "TUTORIEL C-07 CLASSIQUE")) tutorial();
            panel.Label(new Rect(574, 551, 510, 52), "Parcours conseillé : C-07, P-12, puis H-04.", 23);
            panel.Label(new Rect(36, 610, 1048, 28), "Simulation de formation. Les consignes du poste réel restent prioritaires.", 19);
        }
    }
}
