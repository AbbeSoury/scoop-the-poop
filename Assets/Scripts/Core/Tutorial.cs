using System;

namespace ScoopThePoop.Core
{
    public enum Lesson { None, Look, Walk, Scoop, TakeBrush, Scrub, Help, Finish, Flush, Crust, Sticky, Baked, Clog, Fossil }

    /// <summary>Ce que le joueur vient de faire pendant une image.</summary>
    public struct PlayerInput
    {
        public float Turned;     // degrés
        public float Walked;     // mètres
        public Tool Tool;
        public bool Help;        // touche F tenue
        public float StainPoints; // points de traces enlevés
    }

    /// <summary>
    /// Tutoriel : une consigne à la fois, validée quand le joueur a fait le geste.
    /// Il ne bloque jamais : on peut nettoyer dans le désordre, ou le passer.
    /// </summary>
    public sealed class Tutorial
    {
        static readonly Lesson[] Basics = { Lesson.Look, Lesson.Walk, Lesson.Scoop, Lesson.TakeBrush, Lesson.Scrub, Lesson.Help, Lesson.Finish, Lesson.Flush };
        static readonly (Lesson lesson, DirtKind kind)[] News = { (Lesson.Crust, DirtKind.Crust), (Lesson.Sticky, DirtKind.Sticky), (Lesson.Baked, DirtKind.Baked), (Lesson.Clog, DirtKind.Clog), (Lesson.Fossil, DirtKind.Fossil) };
        Lesson[] plan = Array.Empty<Lesson>();
        int index;
        float amount;

        /// <summary>Leçons déjà apprises, un bit par leçon, à sauvegarder.</summary>
        public int Learned { get; private set; }
        public Tutorial(int learned) { Learned = learned; }

        public Lesson Current => index < plan.Length ? plan[index] : Lesson.None;
        public int Number => index + 1;
        public int Count => plan.Length;
        /// <summary>La consigne présente un nouveau caca.</summary>
        public bool IsNews => Current > Lesson.Flush;
        /// <summary>Avancement de la consigne en cours, de 0 à 1.</summary>
        public float Progress { get; private set; }

        bool Knows(Lesson l) => (Learned >> (int)l & 1) == 1;

        /// <summary>Prépare les consignes utiles pour cette toilette.</summary>
        public void Begin(ToiletSpec spec, bool first)
        {
            index = 0; amount = 0; Progress = 0;
            if (first && !Knows(Lesson.Flush)) { plan = Basics; return; }
            plan = Array.Empty<Lesson>();
            // un seul caca nouveau à la fois ; le suivant attendra la prochaine toilette
            foreach (var (lesson, kind) in News)
                if (spec.Count(kind) > 0 && !Knows(lesson)) { plan = new[] { lesson }; return; }
        }

        public void Skip()
        {
            foreach (var l in plan) Learned |= 1 << (int)l;
            index = plan.Length;
        }

        public void Forget() => Learned = 0;

        void Next()
        {
            Learned |= 1 << (int)Current;
            index++; amount = 0; Progress = 0;
        }

        void Tally(float add, float goal) { amount += add; Progress = Math.Min(1, amount / goal); if (amount >= goal) Next(); }

        public void Step(PlayerInput p)
        {
            switch (Current)
            {
                case Lesson.Look: Tally(p.Turned, 60); break;
                case Lesson.Walk: Tally(p.Walked, 1.2f); break;
                case Lesson.TakeBrush: if (p.Tool == Tool.Brush) Next(); break;
                case Lesson.Scrub: Tally(p.StainPoints, 15); break;
                case Lesson.Help: Tally(p.Help ? 1 : 0, 20); break;
            }
        }

        public void Cleaned(DirtKind kind)
        {
            if (Current == Lesson.Scoop && kind == DirtKind.Soft || IsNews && Target == kind) Next();
        }

        /// <summary>La pièce est propre : il ne reste qu'à tirer la chasse.</summary>
        public void RoomDone() { while (Current != Lesson.None && Current != Lesson.Flush) Next(); }
        public void Flushed() { if (Current == Lesson.Flush) Next(); }

        /// <summary>Saleté à montrer du doigt pendant cette consigne.</summary>
        public DirtKind? Target
        {
            get
            {
                switch (Current)
                {
                    case Lesson.Scoop: return DirtKind.Soft;
                    case Lesson.TakeBrush: case Lesson.Scrub: return DirtKind.Stain;
                    default:
                        foreach (var (lesson, kind) in News) if (lesson == Current) return kind;
                        return null;
                }
            }
        }

        public static string Text(Lesson l)
        {
            switch (l)
            {
                case Lesson.Look: return "Bouge la souris pour regarder autour de toi.";
                case Lesson.Walk: return "Marche avec ZQSD ou les flèches.";
                case Lesson.Scoop: return "Pelle : approche-toi de la crotte fléchée, vise-la et garde le clic gauche.";
                case Lesson.TakeBrush: return "Les traces se frottent. Prends la brosse : touche 1 ou molette.";
                case Lesson.Scrub: return "Garde le clic sur une trace et bouge la souris de gauche à droite.";
                case Lesson.Help: return "Tiens F pour voir tout ce qui reste à nettoyer.";
                case Lesson.Finish: return "À toi de jouer ! Remplis la jauge du haut jusqu'à 100 %.";
                case Lesson.Flush: return "Tout est propre. Vise le réservoir de la cuvette et clique pour tirer la chasse.";
                case Lesson.Crust: return "Nouveau : la croûte sèche. Prends le grattoir (3) et garde le clic, sans bouger.";
                case Lesson.Sticky: return "Nouveau : la crotte collante, trois fois plus longue. Une meilleure pelle aide beaucoup.";
                case Lesson.Baked: return "Nouveau : la trace incrustée, sombre et luisante. À la brosse, trois fois plus longue.";
                case Lesson.Clog: return "Nouveau : la cuvette est bouchée ! Prends la ventouse (4). Sans elle, la pelle y arrive très lentement.";
                case Lesson.Fossil: return "Nouveau : la crotte fossile, dure comme la pierre. Prends le burin (5), ou le grattoir si tu es patient.";
                default: return "";
            }
        }
    }
}
