using System;
using System.Collections.Generic;
using System.Numerics;

namespace ScoopThePoop.Core
{
    public enum GolemStage { Shell, Limbs, Clog, Trunk, Heart, Puddle, Done }
    public enum GolemPart { None, Plate, ArmLeft, ArmRight, Head, Clog, LayerTop, LayerMiddle, LayerBottom, Heart }

    /// <summary>Points de chaque partie du golem. 0 : cette étape n'existe pas.</summary>
    public readonly struct GolemSpec
    {
        public readonly int Plates, PlatePoints, LimbPoints, ClogPoints, LayerPoints, HeartPoints, PuddlePoints;
        public GolemSpec(int plates, int plate, int limb, int clog, int layer, int heart, int puddle)
        { Plates = plates; PlatePoints = plate; LimbPoints = limb; ClogPoints = clog; LayerPoints = layer; HeartPoints = heart; PuddlePoints = puddle; }
        public int TotalPoints => Plates * PlatePoints + 3 * LimbPoints + ClogPoints + 3 * LayerPoints + HeartPoints + PuddlePoints;
    }

    /// <summary>
    /// Le golem de caca qui se lève à la fin d'une tournée. Il ne se bat pas : on le démonte,
    /// une étape à la fois, et chaque étape demande un outil. Ses parties sont des Lump de la pièce.
    /// </summary>
    public sealed class Golem
    {
        /// <summary>Les quatre golems, un par tournée. Leur prime est celle de la tournée.</summary>
        public static readonly GolemSpec[] Specs =
        {
            //           plaques points  bras/tête bouchon couche cœur flaque
            new GolemSpec(6,      20,     60,       0,     100,   0,    200),
            new GolemSpec(8,      45,    150,       0,     250,   0,    650),
            new GolemSpec(8,      75,    220,     600,     400,   0,   1100),
            new GolemSpec(10,    100,    320,     900,     550, 800,   1800),
        };

        /// <summary>Au milieu de l'herbe, devant les cabines du festival. Il regarde vers l'entrée.</summary>
        public static readonly Vector3 Position = new Vector3(0, 0, -.4f);
        public const float HalfWidth = .5f, HalfDepth = .48f, PuddleSize = 2f;
        /// <summary>Hauteur et rayon des trois couches du tronc, de haut en bas.</summary>
        public static readonly Vector2[] Layers = { new Vector2(1.2f, .36f), new Vector2(.88f, .42f), new Vector2(.52f, .46f) };

        public readonly int Tour;
        public readonly GolemSpec Spec;
        public readonly List<Lump> Parts = new List<Lump>();
        public GolemStage Stage { get; private set; }

        public Golem(int tour)
        {
            Tour = tour;
            Spec = Specs[tour];
            for (int i = 0; i < Spec.Plates; i++)
            {
                // une plaque en haut, une en bas, tout autour
                float a = (i + .5f) * 2 * MathF.PI / Spec.Plates;
                Vector2 layer = Layers[i % 2 == 0 ? 0 : 2];
                var n = new Vector3(MathF.Sin(a), 0, -MathF.Cos(a));
                Add(DirtKind.Crust, GolemPart.Plate, n * (layer.Y - .02f) + new Vector3(0, layer.X + (i % 2 == 0 ? .02f : -.04f), 0), n, .15f, Spec.PlatePoints);
            }
            Add(DirtKind.Sticky, GolemPart.ArmLeft, new Vector3(-.55f, .86f, 0), -Vector3.UnitX, .2f, Spec.LimbPoints);
            Add(DirtKind.Sticky, GolemPart.ArmRight, new Vector3(.55f, .86f, 0), Vector3.UnitX, .2f, Spec.LimbPoints);
            Add(DirtKind.Sticky, GolemPart.Head, new Vector3(0, 1.62f, 0), Vector3.UnitY, .26f, Spec.LimbPoints);
            if (Spec.ClogPoints > 0) Add(DirtKind.Clog, GolemPart.Clog, new Vector3(0, 1.14f, -Layers[0].Y), -Vector3.UnitZ, .15f, Spec.ClogPoints);
            for (int i = 0; i < 3; i++) Add(DirtKind.Soft, GolemPart.LayerTop + i, new Vector3(0, Layers[i].X, 0), Vector3.UnitY, Layers[i].Y, Spec.LayerPoints);
            if (Spec.HeartPoints > 0) Add(DirtKind.Fossil, GolemPart.Heart, new Vector3(0, .26f, 0), Vector3.UnitY, .26f, Spec.HeartPoints);
        }

        void Add(DirtKind kind, GolemPart part, Vector3 at, Vector3 normal, float radius, int points)
            => Parts.Add(new Lump(kind, Position + at, normal, radius, 500 + Parts.Count, points, part));

        static GolemStage StageOf(GolemPart p)
        {
            switch (p)
            {
                case GolemPart.Plate: return GolemStage.Shell;
                case GolemPart.ArmLeft: case GolemPart.ArmRight: case GolemPart.Head: return GolemStage.Limbs;
                case GolemPart.Clog: return GolemStage.Clog;
                case GolemPart.Heart: return GolemStage.Heart;
                default: return GolemStage.Trunk;
            }
        }

        bool Alive(GolemPart p) { foreach (var l in Parts) if (l.Part == p && !l.Gone) return true; return false; }

        /// <summary>Peut-on nettoyer cette partie maintenant ? Les bras partent avant la tête, le tronc couche par couche.</summary>
        public bool Sensitive(Lump l)
        {
            if (l.Gone || StageOf(l.Part) != Stage) return false;
            if (l.Part == GolemPart.Head) return !Alive(GolemPart.ArmLeft) && !Alive(GolemPart.ArmRight);
            if (l.Part == GolemPart.LayerMiddle) return !Alive(GolemPart.LayerTop);
            if (l.Part == GolemPart.LayerBottom) return !Alive(GolemPart.LayerMiddle) && !Alive(GolemPart.LayerTop);
            return true;
        }

        /// <summary>Présente à l'écran et donc touchée par le regard : le bouchon n'apparaît sur le tronc qu'une fois la tête partie.</summary>
        public bool Solid(Lump l)
        {
            if (l.Gone) return false;
            if (l.Part == GolemPart.Clog) return Stage >= GolemStage.Clog;
            if (l.Part == GolemPart.Heart) return Stage >= GolemStage.Heart;
            return true;
        }

        /// <summary>Passe à l'étape suivante si celle-ci est finie. Vrai si elle vient de changer.</summary>
        internal bool Advance(bool puddleGone)
        {
            if (Stage == GolemStage.Done) return false;
            if (Stage == GolemStage.Puddle) { if (puddleGone) Stage = GolemStage.Done; return puddleGone; }
            foreach (var l in Parts) if (!l.Gone && StageOf(l.Part) == Stage) return false;
            do Stage++; while (Stage < GolemStage.Puddle && !Parts.Exists(l => StageOf(l.Part) == Stage));
            return true;
        }

        /// <summary>Numéro de l'étape et nombre d'étapes de ce golem, pour l'affichage.</summary>
        public (int number, int count) Steps
        {
            get
            {
                int n = 0, all = 0;
                for (var s = GolemStage.Shell; s <= GolemStage.Puddle; s++)
                    if (s == GolemStage.Puddle || Parts.Exists(l => StageOf(l.Part) == s)) { all++; if (s <= Stage) n++; }
                return (n, all);
            }
        }

        /// <summary>Part de l'étape en cours déjà faite, hors flaque.</summary>
        public float StageProgress
        {
            get
            {
                float left = 0, total = 0;
                foreach (var l in Parts) if (StageOf(l.Part) == Stage) { left += l.Left; total += l.Total; }
                return total > 0 ? 1 - left / total : 0;
            }
        }

        public DirtKind Kind
        {
            get
            {
                switch (Stage)
                {
                    case GolemStage.Shell: return DirtKind.Crust;
                    case GolemStage.Limbs: return DirtKind.Sticky;
                    case GolemStage.Clog: return DirtKind.Clog;
                    case GolemStage.Trunk: return DirtKind.Soft;
                    case GolemStage.Heart: return DirtKind.Fossil;
                    default: return DirtKind.Stain;
                }
            }
        }

        /// <summary>Consigne de l'étape. Le jeu ajoute l'outil à prendre.</summary>
        public string Hint
        {
            get
            {
                switch (Stage)
                {
                    case GolemStage.Shell: return "Décolle ses plaques de croûte. Il y en a aussi dans son dos !";
                    case GolemStage.Limbs: return Alive(GolemPart.ArmLeft) || Alive(GolemPart.ArmRight) ? "Ramasse ses deux bras." : "Et maintenant, la tête !";
                    case GolemStage.Clog: return "Sa bouche est bouchée. Débouche-la.";
                    case GolemStage.Trunk: return "Ramasse le tronc, couche par couche.";
                    case GolemStage.Heart: return "Il reste son cœur, dur comme la pierre.";
                    default: return "Il s'est affaissé ! Frotte la flaque.";
                }
            }
        }

        public static string NameOf(GolemPart p)
        {
            switch (p)
            {
                case GolemPart.Plate: return "Plaque de croûte";
                case GolemPart.ArmLeft: case GolemPart.ArmRight: return "Bras du golem";
                case GolemPart.Head: return "Tête du golem";
                case GolemPart.Clog: return "Bouchon";
                case GolemPart.Heart: return "Cœur fossile";
                default: return "Tronc du golem";
            }
        }
    }
}
