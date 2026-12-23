using System;
using System.Globalization;

namespace ScoopThePoop.Core
{
    /// <summary>Argent, équipement acheté et toilette en cours. Se sauvegarde en une ligne de texte.</summary>
    public sealed class Career
    {
        static readonly int Kinds = Balance.Shop.Length;

        public int Money { get; private set; }
        /// <summary>Numéro de la toilette à faire, à partir de 0. Vaut Toilets.Length quand tout est fini.</summary>
        public int Toilet { get; private set; }
        public float TotalSeconds { get; private set; }
        /// <summary>Part de la paie de la toilette en cours déjà versée. Recommencer la toilette ne la verse pas deux fois.</summary>
        public int Advance { get; private set; }
        readonly int[] levels = new int[Kinds]; // nombre de niveaux possédés, 0 = pas encore acheté

        public Career() { levels[0] = levels[1] = levels[2] = 1; }

        public bool Finished => Toilet >= Balance.Toilets.Length;
        /// <summary>Tournée en cours, à partir de 0.</summary>
        public int Tour => Balance.TourOf(Toilet);

        // ---------- équipement ----------
        /// <summary>1 pour le premier niveau, 0 si l'on n'a rien de cette famille.</summary>
        public int LevelOf(Gear g) => levels[(int)g];
        public int LevelOf(Tool t) => levels[(int)t];
        public bool Owns(Tool t) => levels[(int)t] > 0;
        public ToolLevel Current(Gear g) => Balance.Shop[(int)g][levels[(int)g] - 1];
        public ToolLevel Current(Tool t) => Current((Gear)t);
        public bool IsMaxed(Gear g) => levels[(int)g] >= Balance.Shop[(int)g].Length;
        public ToolLevel Next(Gear g) => Balance.Shop[(int)g][levels[(int)g]];
        /// <summary>La boutique vend-elle déjà le niveau suivant ?</summary>
        public bool OnSale(Gear g) => !IsMaxed(g) && Tour >= Balance.UnlockTour(g, levels[(int)g] + 1);
        public bool CanBuy(Gear g) => OnSale(g) && Money >= Next(g).Price;
        /// <summary>L'outil à prendre pour cette saleté, parmi ceux qu'on possède.</summary>
        public Tool BestFor(DirtKind k) { Tool t = Balance.ToolFor(k); return Owns(t) ? t : Balance.FallbackFor(t); }
        /// <summary>Vitesse de marche, bottes comprises.</summary>
        public float WalkSpeed => Balance.WalkSpeed / (LevelOf(Gear.Boots) > 0 ? Current(Gear.Boots).Power : 1);

        public bool Buy(Gear g)
        {
            if (!CanBuy(g)) return false;
            Money -= Next(g).Price;
            levels[(int)g]++;
            return true;
        }

        /// <summary>L'achat le moins cher en boutique, montré pendant le nettoyage. Null quand il n'y a plus rien à vendre.</summary>
        public Gear? Goal
        {
            get
            {
                Gear? best = null;
                for (int i = 0; i < Kinds; i++) if (OnSale((Gear)i) && (best == null || Next((Gear)i).Price < Next(best.Value).Price)) best = (Gear)i;
                return best;
            }
        }

        // ---------- paie ----------
        /// <summary>Verse la paie au fil du nettoyage. progress : jauge de 0 à 1. Rend la somme ajoutée.</summary>
        public int PayProgress(float progress)
        {
            if (Finished) return 0;
            int due = (int)(Balance.Toilets[Toilet].Pay * Balance.PaidWhileCleaning * Math.Clamp(progress, 0, 1) + .001f), add = Math.Max(0, due - Advance);
            Advance += add;
            Money += add;
            return add;
        }

        /// <summary>Encaisse le reste de la paie, la prime si la tournée est finie, et passe à la toilette suivante.</summary>
        public (int rest, int bonus) CompleteToilet(float seconds)
        {
            if (Finished) return (0, 0);
            int rest = Balance.Toilets[Toilet].Pay - Advance;
            int bonus = (Toilet + 1) % Balance.ToiletsPerTour == 0 ? Balance.Tours[Balance.TourOf(Toilet)].Bonus : 0;
            Money += rest + bonus;
            TotalSeconds += Math.Max(0, seconds);
            Advance = 0;
            Toilet++;
            return (rest, bonus);
        }

        public bool CanReplay(int toilet) => toilet >= 0 && toilet < Toilet;
        public static int ReplayPay(int toilet) => (int)(Balance.Toilets[toilet].Pay * Balance.ReplayPay);

        /// <summary>Encaisse une toilette refaite : demi-paie, sans prime.</summary>
        public int CompleteReplay(int toilet, float seconds)
        {
            if (!CanReplay(toilet)) return 0;
            Money += ReplayPay(toilet);
            TotalSeconds += Math.Max(0, seconds);
            return ReplayPay(toilet);
        }

        // ---------- sauvegarde ----------
        public string Save() => string.Format(CultureInfo.InvariantCulture, "2;{0};{1};{2};{3};", Money, Toilet, (int)TotalSeconds, Advance) + string.Join(";", levels);

        /// <summary>Relit une sauvegarde. Une sauvegarde absente ou abîmée donne une partie neuve.</summary>
        public static Career Load(string text)
        {
            string[] p = (text ?? "").Split(';');
            var v = new int[p.Length];
            for (int i = 0; i < p.Length; i++)
                if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i]) || v[i] < 0) return new Career();
            if (v[0] == 1 && v.Length == 7) return LoadFirst(v);
            var c = new Career();
            if (v[0] != 2 || v.Length != 5 + Kinds || v[2] > Balance.Toilets.Length) return c;
            if (v[4] > (v[2] < Balance.Toilets.Length ? Balance.Toilets[v[2]].Pay : 0)) return c;
            for (int i = 0; i < Kinds; i++) if (v[5 + i] > Balance.Shop[i].Length || v[5 + i] < c.levels[i]) return new Career();
            c.Money = v[1]; c.Toilet = v[2]; c.TotalSeconds = v[3]; c.Advance = v[4];
            Array.Copy(v, 5, c.levels, 0, Kinds);
            return c;
        }

        /// <summary>Partie du premier POC, qui s'arrêtait à cinq toilettes et trois niveaux : elle continue ici.</summary>
        static Career LoadFirst(int[] v)
        {
            var c = new Career();
            if (v[2] > 5 || v[3] > 2 || v[4] > 2 || v[5] > 2) return c;
            c.Money = v[1]; c.Toilet = v[2]; c.TotalSeconds = v[6];
            for (int i = 0; i < 3; i++) c.levels[i] = v[3 + i] + 1;
            if (c.Toilet == 5) c.Money += Balance.Tours[0].Bonus; // la prime n'existait pas encore
            return c;
        }
    }
}
