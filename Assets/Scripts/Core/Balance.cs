namespace ScoopThePoop.Core
{
    /// <summary>Outils tenus en main, dans l'ordre des touches 1 à 5.</summary>
    public enum Tool { Brush, Shovel, Scraper, Plunger, Chisel }
    /// <summary>Tout ce que vend la boutique. Les cinq premiers sont les outils, dans le même ordre.</summary>
    public enum Gear { Brush, Shovel, Scraper, Plunger, Chisel, Boots, Robot }
    public enum DirtKind { Stain, Soft, Sticky, Crust, Baked, Clog, Fossil }

    public readonly struct ToolLevel
    {
        public readonly string Name;
        public readonly float Power;   // points de saleté enlevés par seconde ; pour les bottes, part du temps de marche qui reste
        public readonly float Radius;  // rayon de contact sur les traces, en mètres
        public readonly int Price;
        public ToolLevel(string name, float power, float radius, int price) { Name = name; Power = power; Radius = radius; Price = price; }
    }

    /// <summary>Contenu d'une toilette. Traces et incrustées en points, dureté comprise ; le reste en nombre d'objets.</summary>
    public readonly struct ToiletSpec
    {
        public readonly int StainPoints, BakedPoints, Soft, Sticky, Crusts, Clogs, Fossils, Pay;
        public ToiletSpec(int stains, int baked, int soft, int sticky, int crusts, int clogs, int fossils, int pay)
        { StainPoints = stains; BakedPoints = baked; Soft = soft; Sticky = sticky; Crusts = crusts; Clogs = clogs; Fossils = fossils; Pay = pay; }

        public int Count(DirtKind k)
        {
            switch (k)
            {
                case DirtKind.Stain: return StainPoints;
                case DirtKind.Baked: return BakedPoints;
                case DirtKind.Soft: return Soft;
                case DirtKind.Sticky: return Sticky;
                case DirtKind.Crust: return Crusts;
                case DirtKind.Clog: return Clogs;
                default: return Fossils;
            }
        }
    }

    /// <summary>Cinq salles à la suite, avec une prime à la fin.</summary>
    public readonly struct Tour
    {
        public readonly float Hardness;
        public readonly int Bonus;
        public Tour(float hardness, int bonus) { Hardness = hardness; Bonus = bonus; }
    }

    /// <summary>Tous les réglages du jeu. Pour changer le rythme, changer Pace et rien d'autre.</summary>
    public static class Balance
    {
        /// <summary>1 = rythme moyen validé. 0,6 = lent, 1,8 = rapide.</summary>
        public const float Pace = 1f;

        public const int SoftPoints = 20, StickyPoints = 60, CrustPoints = 20, ClogPoints = 300, FossilPoints = 200;
        public const float StainPointsPerSquareMeter = 100f, BakedPointsPerSquareMeter = 300f;
        public const float WrongToolFactor = .2f;

        /// <summary>La brosse doit bouger : immobile, elle garde cette part de sa force.</summary>
        public const float StillBrushFactor = .25f;
        /// <summary>Vitesse de frottement (m/s) à partir de laquelle la brosse donne toute sa force.</summary>
        public const float FullScrubSpeed = .5f;

        /// <summary>Part d'une crotte ou d'une croûte qui doit rester visible pour qu'on la pose là.</summary>
        public const float MinExposure = .75f;

        public const float Reach = 2.4f;
        public const float WalkSpeed = 2.3f;
        public const float EyeHeight = 1.55f;

        /// <summary>Une trace presque propre s'efface seule.</summary>
        public const float StainDoneAt = .06f;
        public const float HighlightAt = .90f;
        public const float DoneAt = .98f;

        // ---------- paie ----------
        /// <summary>Part de la paie versée pendant le nettoyage. Le reste tombe quand on tire la chasse.</summary>
        public const float PaidWhileCleaning = .4f;
        /// <summary>Part de la paie quand on refait une toilette déjà finie.</summary>
        public const float ReplayPay = .5f;

        public const int ToiletsPerTour = 5;
        public static readonly Tour[] Tours = { new Tour(1f, 150), new Tour(1.5f, 600), new Tour(2f, 1500), new Tour(3f, 4000) };
        public static int TourOf(int toilet) => System.Math.Min(toilet / ToiletsPerTour, Tours.Length - 1);
        public static float Hardness(int toilet) => Tours[TourOf(toilet)].Hardness;

        // ---------- boutique ----------
        public static readonly ToolLevel[][] Shop =
        {
            new[] { new ToolLevel("Vieille brosse", 9f, .11f, 0), new ToolLevel("Brosse neuve", 14.5f, .15f, 60), new ToolLevel("Poils durs", 23.5f, .20f, 220),
                new ToolLevel("Brosse XXL", 36f, .25f, 600), new ToolLevel("Brosse électrique", 54f, .30f, 1500), new ToolLevel("Brosse de l'espace", 80f, .36f, 3600) },
            new[] { new ToolLevel("Pelle en plastique", 7f, .09f, 0), new ToolLevel("Pelle large", 11.5f, .11f, 50), new ToolLevel("Pelle à ressort", 20f, .13f, 200),
                new ToolLevel("Pelle de chantier", 31f, .15f, 550), new ToolLevel("Pelle chauffante", 47f, .17f, 1400), new ToolLevel("Pelle à réaction", 70f, .20f, 3400) },
            new[] { new ToolLevel("Grattoir rouillé", 4.5f, .08f, 0), new ToolLevel("Grattoir neuf", 7f, .09f, 80), new ToolLevel("Pistolet à mousse", 12.5f, .10f, 300),
                new ToolLevel("Lame d'acier", 20f, .11f, 750), new ToolLevel("Ponceuse", 31f, .12f, 1800), new ToolLevel("Ponceuse turbo", 47f, .14f, 4200) },
            new[] { new ToolLevel("Ventouse", 30f, .10f, 600), new ToolLevel("Ventouse à pompe", 60f, .10f, 1800) },
            new[] { new ToolLevel("Burin", 14f, .08f, 1500), new ToolLevel("Marteau-piqueur", 28f, .08f, 3800) },
            new[] { new ToolLevel("Bottes en caoutchouc", .8f, 0, 150), new ToolLevel("Bottes à crampons", .65f, 0, 500), new ToolLevel("Bottes à ressort", .5f, 0, 1400) },
            new[] { new ToolLevel("Petit robot", 4f, .14f, 1300), new ToolLevel("Robot costaud", 9f, .16f, 2800), new ToolLevel("Robot de course", 16f, .18f, 5000) },
        };

        /// <summary>Tournée à partir de laquelle la boutique vend ce niveau. Les tournées se comptent à partir de 0.</summary>
        public static int UnlockTour(Gear g, int level)
        {
            switch (g)
            {
                case Gear.Boots: return 1;
                case Gear.Plunger: case Gear.Robot: return 2;
                case Gear.Chisel: return 3;
                default: return level > 3 ? 1 : 0;
            }
        }

        // ---------- les quatre tournées ----------
        public static readonly ToiletSpec[] Toilets =
        {
            //             traces incrust. molles collantes croûtes bouchons fossiles paie
            new ToiletSpec(  500,     0,     16,     0,       0,      0,      0,      60),
            new ToiletSpec(  600,     0,     16,     0,       6,      0,      0,      90),
            new ToiletSpec(  700,     0,     16,     4,      12,      0,      0,     140),
            new ToiletSpec(  900,     0,     16,     9,      20,      0,      0,     210),
            new ToiletSpec( 1200,     0,     16,    16,      32,      0,      0,     300),

            new ToiletSpec( 1100,   300,     11,    12,      24,      0,      0,     360),
            new ToiletSpec( 1200,   500,     11,    14,      28,      0,      0,     430),
            new ToiletSpec( 1400,   700,     12,    17,      32,      0,      0,     520),
            new ToiletSpec( 1600,  1000,     12,    20,      37,      0,      0,     630),
            new ToiletSpec( 1900,  1300,     13,    24,      43,      0,      0,     760),

            new ToiletSpec( 1700,  1800,     10,    18,      32,      1,      0,     900),
            new ToiletSpec( 1900,  2200,     10,    20,      35,      1,      0,    1070),
            new ToiletSpec( 2100,  2600,     11,    22,      38,      2,      0,    1270),
            new ToiletSpec( 2300,  3100,     11,    25,      42,      3,      0,    1500),
            new ToiletSpec( 2600,  3700,     12,    28,      46,      4,      0,    1800),

            new ToiletSpec( 2400,  3800,      9,    19,      29,      1,      5,    2150),
            new ToiletSpec( 2700,  4200,      9,    20,      31,      1,      8,    2550),
            new ToiletSpec( 3000,  4600,     10,    22,      33,      3,     11,    3000),
            new ToiletSpec( 3300,  5100,     11,    24,      35,      3,     14,    3600),
            new ToiletSpec( 3700,  5700,     12,    27,      38,      4,     18,    4300),
        };

        /// <summary>Points de vie d'un tas. Le bouchon et la crotte fossile ne durcissent pas d'une tournée à l'autre.</summary>
        public static float PointsFor(DirtKind k, float hardness)
        {
            switch (k)
            {
                case DirtKind.Clog: return ClogPoints;
                case DirtKind.Fossil: return FossilPoints;
                case DirtKind.Sticky: return StickyPoints * hardness;
                case DirtKind.Crust: return CrustPoints * hardness;
                default: return SoftPoints * hardness;
            }
        }

        public static float TotalPoints(int toilet)
        {
            var t = Toilets[toilet];
            float sum = t.StainPoints + t.BakedPoints;
            foreach (var k in new[] { DirtKind.Soft, DirtKind.Sticky, DirtKind.Crust, DirtKind.Clog, DirtKind.Fossil }) sum += t.Count(k) * PointsFor(k, Hardness(toilet));
            return sum;
        }

        // ---------- qui nettoie quoi ----------
        public static bool IsStain(DirtKind k) => k == DirtKind.Stain || k == DirtKind.Baked;

        public static Tool ToolFor(DirtKind k)
        {
            switch (k)
            {
                case DirtKind.Stain: case DirtKind.Baked: return Tool.Brush;
                case DirtKind.Crust: return Tool.Scraper;
                case DirtKind.Clog: return Tool.Plunger;
                case DirtKind.Fossil: return Tool.Chisel;
                default: return Tool.Shovel;
            }
        }

        /// <summary>Outil de départ à prendre tant qu'on n'a pas acheté le bon.</summary>
        public static Tool FallbackFor(Tool t) => t == Tool.Plunger ? Tool.Shovel : t == Tool.Chisel ? Tool.Scraper : t;

        static readonly string[] families = { "Brosse", "Pelle", "Grattoir", "Ventouse", "Burin", "Bottes", "Robot" };
        static readonly string[] uses = { "Frotte les traces", "Ramasse les crottes", "Décolle les croûtes", "Débouche les cuvettes", "Casse les fossiles", "Marche plus vite", "Frotte les traces seul" };
        static readonly string[] dirts = { "Trace", "Crotte molle", "Crotte collante", "Croûte sèche", "Trace incrustée", "Bouchon", "Crotte fossile" };
        public static string Family(Gear g) => families[(int)g];
        public static string Use(Gear g) => uses[(int)g];
        public static string DirtName(DirtKind k) => dirts[(int)k];
    }
}
