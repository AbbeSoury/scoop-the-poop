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

        readonly int seed; // propre à chaque partie, pour le tirage des contrats
        /// <summary>Contrat signé pour la toilette en cours.</summary>
        public Contract Contract { get; private set; }
        // contrats proposés pour cette toilette et pour la précédente ; Normal = pas encore tirés
        Contract[] offers = new Contract[Contracts.CardsDrawn], before = new Contract[Contracts.CardsDrawn];

        public Career(int seed = 1) { this.seed = Math.Max(1, seed); levels[0] = levels[1] = levels[2] = 1; }

        public bool Finished => Toilet >= Balance.Toilets.Length;
        /// <summary>Tournée en cours, à partir de 0.</summary>
        public int Tour => Balance.TourOf(Toilet);

        // ---------- équipement ----------
        /// <summary>1 pour le premier niveau, 0 si l'on n'a rien de cette famille.</summary>
        public int LevelOf(Gear g) => levels[(int)g];
        public int LevelOf(Tool t) => levels[(int)t];
        public bool Owns(Tool t) => levels[(int)t] > 0;
        public ToolLevel Current(Gear g) => Balance.Shop[(int)g][levels[(int)g] - 1];
        /// <summary>L'outil tel qu'on le tient avec ce contrat : au garage, les trois premiers perdent un niveau.</summary>
        public ToolLevel InHand(Tool t, Contract k = Contract.Normal) => Balance.Shop[(int)t][LevelInHand(t, k) - 1];
        public int LevelInHand(Tool t, Contract k) => k == Contract.Garage && t <= Tool.Scraper ? Math.Max(1, LevelOf(t) - 1) : LevelOf(t);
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

        // ---------- contrats ----------
        public bool HasContracts => !Finished && Toilet >= Contracts.FirstToilet;

        bool Allows(Contract k) => k != Contract.Garage || (levels[0] > 1 ? 1 : 0) + (levels[1] > 1 ? 1 : 0) + (levels[2] > 1 ? 1 : 0) >= 2;

        /// <summary>Contrats spéciaux proposés pour cette toilette. Tirés une fois, puis gardés dans la sauvegarde.</summary>
        public Contract[] Offers()
        {
            if (!HasContracts) return Array.Empty<Contract>();
            if (offers[0] == Contract.Normal)
            {
                var rng = new Rng(seed * 31 + Toilet * 7919);
                for (int i = 0; i < offers.Length; i++)
                {
                    Contract k;
                    do k = (Contract)(1 + rng.Int(Contracts.Count - 1));
                    while (!Allows(k) || Array.IndexOf(before, k) >= 0 || Array.IndexOf(offers, k) >= 0);
                    offers[i] = k;
                }
            }
            return (Contract[])offers.Clone();
        }

        /// <summary>Accepte un des contrats proposés, ou le contrat normal.</summary>
        public bool Sign(Contract k)
        {
            if (k != Contract.Normal && Array.IndexOf(Offers(), k) < 0) return false;
            Contract = k;
            return true;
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

        /// <summary>Le golem de cette tournée attend, à partir de 0 ; -1 sinon. La prime tombe quand il est nettoyé.</summary>
        public int Golem { get; private set; } = -1;

        /// <summary>Encaisse le golem : la prime de la tournée.</summary>
        public int BeatGolem(float seconds)
        {
            if (Golem < 0) return 0;
            int bonus = Balance.Tours[Golem].Bonus;
            Money += bonus;
            TotalSeconds += Math.Max(0, seconds);
            Golem = -1;
            return bonus;
        }

        /// <summary>Encaisse le reste de la paie et le bonus du contrat, puis passe à la toilette suivante. La dernière d'une tournée réveille le golem.</summary>
        public (int rest, int extra) CompleteToilet(float seconds)
        {
            if (Finished || Golem >= 0) return (0, 0);
            int rest = Balance.Toilets[Toilet].Pay - Advance;
            if ((Toilet + 1) % Balance.ToiletsPerTour == 0) Golem = Balance.TourOf(Toilet);
            int extra = Contracts.Extra(Contract, Toilet);
            Money += rest + extra;
            TotalSeconds += Math.Max(0, seconds);
            Advance = 0;
            Toilet++;
            before = offers;
            offers = new Contract[Contracts.CardsDrawn];
            Contract = Contract.Normal;
            return (rest, extra);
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
        public string Save() => string.Format(CultureInfo.InvariantCulture, "4;{0};{1};{2};{3};", Money, Toilet, (int)TotalSeconds, Advance) + string.Join(";", levels)
            + $";{seed};{(int)Contract};{(int)offers[0]};{(int)offers[1]};{(int)before[0]};{(int)before[1]};{(Golem >= 0 ? 1 : 0)}";

        /// <summary>Relit une sauvegarde. Une sauvegarde absente ou abîmée donne une partie neuve.</summary>
        public static Career Load(string text)
        {
            string[] p = (text ?? "").Split(';');
            var v = new int[p.Length];
            for (int i = 0; i < p.Length; i++)
                if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i]) || v[i] < 0) return new Career();
            if (v[0] == 1 && v.Length == 7) return LoadFirst(v);
            // version 2 : la même sans les contrats. Son tirage part de ce qu'elle contient, pour rester stable.
            bool old = v[0] == 2 && v.Length == 5 + Kinds;
            // version 3 : sans golem. La prime de la tournée y était déjà versée avec la chasse.
            if (!old && !(v[0] == 3 && v.Length == 11 + Kinds) && !(v[0] == 4 && v.Length == 12 + Kinds)) return new Career();
            var c = new Career(old ? 1 + (v[1] % 99991 * 31 + v[3] % 99991) % 99991 : v[5 + Kinds]);
            if ( v[2] > Balance.Toilets.Length) return c;
            if (v[4] > (v[2] < Balance.Toilets.Length ? Balance.Toilets[v[2]].Pay : 0)) return c;
            for (int i = 0; i < Kinds; i++) if (v[5 + i] > Balance.Shop[i].Length || v[5 + i] < c.levels[i]) return new Career();
            c.Money = v[1]; c.Toilet = v[2]; c.TotalSeconds = v[3]; c.Advance = v[4];
            Array.Copy(v, 5, c.levels, 0, Kinds);
            if (!old) c.LoadContracts(v, 6 + Kinds);
            if (v[0] == 4 && v[11 + Kinds] == 1 && c.Toilet > 0 && c.Toilet % Balance.ToiletsPerTour == 0) c.Golem = Balance.TourOf(c.Toilet - 1);
            return c;
        }

        void LoadContracts(int[] v, int at)
        {
            for (int i = 0; i < 5; i++) if (v[at + i] >= Contracts.Count) return; // abîmé : on tire à nouveau, sans toucher au reste
            offers = new[] { (Contract)v[at + 1], (Contract)v[at + 2] };
            before = new[] { (Contract)v[at + 3], (Contract)v[at + 4] };
            if (offers[0] == Contract.Normal || offers[1] == Contract.Normal || offers[0] == offers[1]) offers = new Contract[Contracts.CardsDrawn];
            if (HasContracts) Sign((Contract)v[at]);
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
