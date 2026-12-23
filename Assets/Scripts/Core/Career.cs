using System;
using System.Globalization;

namespace ScoopThePoop.Core
{
    /// <summary>Argent, outils achetés et toilette en cours. Se sauvegarde en une ligne de texte.</summary>
    public sealed class Career
    {
        public int Money { get; private set; }
        /// <summary>Numéro de la toilette à faire, à partir de 0. Vaut Toilets.Length quand tout est fini.</summary>
        public int Toilet { get; private set; }
        public float TotalSeconds { get; private set; }
        readonly int[] levels = new int[3];

        public bool Finished => Toilet >= Balance.Toilets.Length;
        public int LevelOf(Tool t) => levels[(int)t];
        public ToolLevel Current(Tool t) => Balance.Tools[(int)t][levels[(int)t]];
        public bool IsMaxed(Tool t) => levels[(int)t] >= Balance.Tools[(int)t].Length - 1;
        public ToolLevel Next(Tool t) => Balance.Tools[(int)t][levels[(int)t] + 1];
        public bool CanBuy(Tool t) => !IsMaxed(t) && Money >= Next(t).Price;

        public bool Buy(Tool t)
        {
            if (!CanBuy(t)) return false;
            Money -= Next(t).Price;
            levels[(int)t]++;
            return true;
        }

        /// <summary>Encaisse la paie de la toilette en cours et passe à la suivante.</summary>
        public int CompleteToilet(float seconds)
        {
            if (Finished) return 0;
            int pay = Balance.Toilets[Toilet].Pay;
            Money += pay;
            TotalSeconds += Math.Max(0, seconds);
            Toilet++;
            return pay;
        }

        public string Save() => string.Format(CultureInfo.InvariantCulture, "1;{0};{1};{2};{3};{4};{5}",
            Money, Toilet, levels[0], levels[1], levels[2], (int)TotalSeconds);

        /// <summary>Relit une sauvegarde. Une sauvegarde absente ou abîmée donne une partie neuve.</summary>
        public static Career Load(string text)
        {
            var c = new Career();
            string[] p = (text ?? "").Split(';');
            if (p.Length != 7 || p[0] != "1") return c;
            var v = new int[6];
            for (int i = 0; i < 6; i++)
                if (!int.TryParse(p[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i]) || v[i] < 0) return c;
            if (v[1] > Balance.Toilets.Length) return c;
            for (int i = 0; i < 3; i++) if (v[2 + i] >= Balance.Tools[i].Length) return c;
            c.Money = v[0]; c.Toilet = v[1]; c.TotalSeconds = v[5];
            for (int i = 0; i < 3; i++) c.levels[i] = v[2 + i];
            return c;
        }
    }
}
