namespace ScoopThePoop.Core
{
    public enum Tool { Brush, Shovel, Scraper }
    public enum DirtKind { Stain, Soft, Sticky, Crust }

    public readonly struct ToolLevel
    {
        public readonly string Name;
        public readonly float Power;   // points de saleté enlevés par seconde
        public readonly float Radius;  // rayon de contact sur les traces, en mètres
        public readonly int Price;
        public ToolLevel(string name, float power, float radius, int price) { Name = name; Power = power; Radius = radius; Price = price; }
    }

    public readonly struct ToiletSpec
    {
        public readonly int StainPoints, Soft, Sticky, Crusts, Pay;
        public ToiletSpec(int stains, int soft, int sticky, int crusts, int pay) { StainPoints = stains; Soft = soft; Sticky = sticky; Crusts = crusts; Pay = pay; }
        public int TotalPoints => StainPoints + Soft * Balance.SoftPoints + Sticky * Balance.StickyPoints + Crusts * Balance.CrustPoints;
    }

    /// <summary>Tous les réglages du jeu. Pour changer le rythme, changer Pace et rien d'autre.</summary>
    public static class Balance
    {
        /// <summary>1 = rythme moyen validé. 0,6 = lent, 1,8 = rapide.</summary>
        public const float Pace = 1f;

        public const int SoftPoints = 20, StickyPoints = 60, CrustPoints = 20;
        public const float StainPointsPerSquareMeter = 100f;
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

        public static readonly ToolLevel[][] Tools =
        {
            new[] { new ToolLevel("Vieille brosse", 9f, .11f, 0), new ToolLevel("Brosse neuve", 14.5f, .15f, 60), new ToolLevel("Poils durs", 23.5f, .20f, 220) },
            new[] { new ToolLevel("Pelle en plastique", 7f, .09f, 0), new ToolLevel("Pelle large", 11.5f, .11f, 50), new ToolLevel("Pelle à ressort", 20f, .13f, 200) },
            new[] { new ToolLevel("Grattoir rouillé", 4.5f, .08f, 0), new ToolLevel("Grattoir neuf", 7f, .09f, 80), new ToolLevel("Pistolet à mousse", 12.5f, .10f, 300) },
        };

        public static readonly ToiletSpec[] Toilets =
        {
            new ToiletSpec(500, 16, 0, 0, 60),
            new ToiletSpec(600, 16, 0, 6, 90),
            new ToiletSpec(700, 16, 4, 12, 140),
            new ToiletSpec(900, 16, 9, 20, 210),
            new ToiletSpec(1200, 16, 16, 32, 300),
        };

        public static Tool ToolFor(DirtKind k) => k == DirtKind.Stain ? Tool.Brush : k == DirtKind.Crust ? Tool.Scraper : Tool.Shovel;
        public static string ToolFamily(Tool t) => t == Tool.Brush ? "Brosse" : t == Tool.Shovel ? "Pelle" : "Grattoir";
        public static string ToolUse(Tool t) => t == Tool.Brush ? "Frotte les traces" : t == Tool.Shovel ? "Ramasse les crottes" : "Décolle les croûtes";
        public static string DirtName(DirtKind k) => k == DirtKind.Stain ? "Trace" : k == DirtKind.Soft ? "Crotte molle" : k == DirtKind.Sticky ? "Crotte collante" : "Croûte sèche";
        public static int PointsFor(DirtKind k) => k == DirtKind.Sticky ? StickyPoints : k == DirtKind.Crust ? CrustPoints : SoftPoints;
    }
}
