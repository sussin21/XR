using System;
using System.Collections.Generic;

namespace FactorySafety
{
    public enum TrainingAction
    {
        ReadOrder, InspectMechanical, InspectElectrical, InspectAir, Stop,
        IsolateElectrical, IsolateAir, LockElectrical, LockAir, ReleaseStored,
        Verify, MarkArea, Authorize, OpenGuard, RemoveSensor, FitSensor, CloseGuard, Finish
    }
    public enum ToolKind { None, Padlock, Tester, Wrench, ReplacementSensor }

    // Fictional training rules. This is not an equipment-specific work instruction.
    // Pure C#: independently testable, no rendering/input/physics dependencies.
    public sealed class SafetyProcedure
    {
        readonly HashSet<TrainingAction> completed = new HashSet<TrainingAction>();
        public bool HasPneumatics { get; private set; }
        public bool Guided { get; private set; }
        public int Mistakes { get; private set; }
        public int Hints { get; private set; }
        public string Feedback { get; private set; } = "Consultez l'ordre de travail sur le pupitre.";
        public bool Finished => Done(TrainingAction.Finish);
        public bool GuardOpen => Done(TrainingAction.OpenGuard) && !Done(TrainingAction.CloseGuard);
        public bool Secured => Done(TrainingAction.Verify) && Done(TrainingAction.MarkArea);
        public bool Running => !Done(TrainingAction.Stop);
        public int Score => Math.Max(0, 100 - Mistakes * 8 - Hints * 3);
        public SafetyProcedure(bool pneumatic, bool guided) { HasPneumatics = pneumatic; Guided = guided; }
        public bool Done(TrainingAction a) => completed.Contains(a);

        public List<TrainingAction> Steps()
        {
            var a = new List<TrainingAction> {
                TrainingAction.ReadOrder, TrainingAction.InspectMechanical, TrainingAction.InspectElectrical
            };
            if (HasPneumatics) a.Add(TrainingAction.InspectAir);
            a.AddRange(new[] { TrainingAction.Stop, TrainingAction.IsolateElectrical });
            if (HasPneumatics) a.Add(TrainingAction.IsolateAir);
            a.Add(TrainingAction.LockElectrical);
            if (HasPneumatics) a.Add(TrainingAction.LockAir);
            a.AddRange(new[] { TrainingAction.ReleaseStored, TrainingAction.Verify, TrainingAction.MarkArea,
                TrainingAction.Authorize, TrainingAction.OpenGuard, TrainingAction.RemoveSensor,
                TrainingAction.FitSensor, TrainingAction.CloseGuard, TrainingAction.Finish });
            return a;
        }
        public TrainingAction? Next()
        {
            foreach (var a in Steps()) if (!Done(a)) return a;
            return null;
        }
        public string Hint()
        {
            if (Finished) return Feedback;
            Hints++;
            Feedback = "Indice : " + Title(Next().Value) + ". " + Detail(Next().Value);
            return Feedback;
        }
        public static ToolKind RequiredTool(TrainingAction a)
        {
            switch (a) {
                case TrainingAction.LockElectrical: case TrainingAction.LockAir: return ToolKind.Padlock;
                case TrainingAction.Verify: return ToolKind.Tester;
                case TrainingAction.RemoveSensor: return ToolKind.Wrench;
                case TrainingAction.FitSensor: return ToolKind.ReplacementSensor;
                default: return ToolKind.None;
            }
        }
        bool Reject(string reason) { Mistakes++; Feedback = "ACTION BLOQUEE : " + reason; return false; }
        public bool Try(TrainingAction a, ToolKind held = ToolKind.None)
        {
            if (Finished) { Feedback = "Exercice termine. R pour recommencer."; return false; }
            if (Done(a)) { Feedback = "Etape deja validee : " + Title(a); return false; }
            if (!HasPneumatics && (a == TrainingAction.InspectAir || a == TrainingAction.IsolateAir || a == TrainingAction.LockAir))
            { Feedback = "Ce cas n'a pas de circuit pneumatique."; return false; }
            if (a != TrainingAction.ReadOrder && !Done(TrainingAction.ReadOrder)) return Reject("Consultez d'abord l'ordre de travail.");
            bool surveyed = Done(TrainingAction.InspectMechanical) && Done(TrainingAction.InspectElectrical)
                && (!HasPneumatics || Done(TrainingAction.InspectAir));
            if ((int)a >= (int)TrainingAction.Stop && !surveyed) return Reject("Identifiez toutes les energies et les zones dangereuses.");
            if ((int)a >= (int)TrainingAction.IsolateElectrical && !Done(TrainingAction.Stop)) return Reject("La machine n'est pas arretee.");
            if (a == TrainingAction.LockElectrical && !Done(TrainingAction.IsolateElectrical)) return Reject("La source electrique n'est pas separee.");
            if (a == TrainingAction.LockAir && !Done(TrainingAction.IsolateAir)) return Reject("La source pneumatique n'est pas separee.");
            bool isolated = Done(TrainingAction.IsolateElectrical) && (!HasPneumatics || Done(TrainingAction.IsolateAir));
            bool locked = Done(TrainingAction.LockElectrical) && (!HasPneumatics || Done(TrainingAction.LockAir));
            if ((int)a >= (int)TrainingAction.ReleaseStored && (!isolated || !locked)) return Reject("Les sources identifiees ne sont pas toutes separees et condamnees.");
            if ((int)a >= (int)TrainingAction.Verify && !Done(TrainingAction.ReleaseStored)) return Reject("Les energies residuelles du modele ne sont pas dissipees.");
            if ((int)a >= (int)TrainingAction.Authorize && !Secured) return Reject("Verification et balisage manquants.");
            if ((int)a >= (int)TrainingAction.OpenGuard && !Done(TrainingAction.Authorize)) return Reject("L'autorisation simulee n'est pas validee.");
            if ((a == TrainingAction.RemoveSensor || a == TrainingAction.FitSensor || a == TrainingAction.CloseGuard) && !GuardOpen)
                return Reject("Le carter n'est pas ouvert.");
            if (a == TrainingAction.FitSensor && !Done(TrainingAction.RemoveSensor)) return Reject("Retirez d'abord le capteur defectueux.");
            if (a == TrainingAction.CloseGuard && !Done(TrainingAction.FitSensor)) return Reject("Le capteur de remplacement n'est pas monte.");
            if (a == TrainingAction.Finish && !Done(TrainingAction.CloseGuard)) return Reject("Le carter doit etre referme avant le bilan.");
            ToolKind required = RequiredTool(a);
            if (required != ToolKind.None && held != required) return Reject("Objet requis en main : " + ToolTitle(required) + ".");
            completed.Add(a);
            Feedback = "VALIDE : " + Title(a) + ". " + Detail(a);
            return true;
        }
        public static string ToolTitle(ToolKind t)
        {
            switch (t) { case ToolKind.Padlock:return "cadenas";case ToolKind.Tester:return "controleur simule";
                case ToolKind.Wrench:return "cle";case ToolKind.ReplacementSensor:return "capteur neuf";default:return "aucun"; }
        }
        public static string Title(TrainingAction a)
        {
            switch (a) {
                case TrainingAction.ReadOrder:return "Lire l'ordre de travail";
                case TrainingAction.InspectMechanical:return "Reperer le risque mecanique";
                case TrainingAction.InspectElectrical:return "Identifier la source electrique";
                case TrainingAction.InspectAir:return "Identifier la source pneumatique";
                case TrainingAction.Stop:return "Arreter le convoyeur";
                case TrainingAction.IsolateElectrical:return "Separer la source electrique";
                case TrainingAction.IsolateAir:return "Separer la source pneumatique";
                case TrainingAction.LockElectrical:return "Poser le cadenas electrique";
                case TrainingAction.LockAir:return "Poser le cadenas pneumatique";
                case TrainingAction.ReleaseStored:return "Dissiper les energies residuelles (simulation)";
                case TrainingAction.Verify:return "Verifier l'etat sur le pupitre simule";
                case TrainingAction.MarkArea:return "Baliser l'intervention";
                case TrainingAction.Authorize:return "Valider la preparation de l'intervention";
                case TrainingAction.OpenGuard:return "Ouvrir le carter";
                case TrainingAction.RemoveSensor:return "Demonter le capteur defectueux";
                case TrainingAction.FitSensor:return "Emboiter le capteur neuf";
                case TrainingAction.CloseGuard:return "Refermer le carter";
                default:return "Finaliser le compte rendu";
            }
        }
        public static string Detail(TrainingAction a)
        {
            switch(a) {
                case TrainingAction.ReadOrder:return "Convoyeur C-07 : capteur de presence defectueux. Preparation puis remplacement guide.";
                case TrainingAction.Stop:return "Un arret de commande ne constitue pas une isolation des energies.";
                case TrainingAction.ReleaseStored:return "Etat fictif du simulateur : aucune operation reelle n'est enseignee ici.";
                case TrainingAction.Verify:return "Controle pedagogique global ; ne remplace pas une verification instrumentee sur machine reelle.";
                case TrainingAction.Authorize:return "Preparation validee : ouverture du carter autorisee dans le simulateur.";
                case TrainingAction.Finish:return "Machine maintenue consignée. Remise en service et deconsignation hors de ce module.";
                default:return "";
            }
        }
    }
}
