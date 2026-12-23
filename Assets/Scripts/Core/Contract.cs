using System;
using System.Numerics;

namespace ScoopThePoop.Core
{
    /// <summary>Contrainte acceptée pour une toilette, contre une meilleure paie. L'ordre compte : il est sauvegardé.</summary>
    public enum Contract { Normal, Blackout, Concrete, Garage, Backflow, Soap, Picky }

    public readonly struct ContractSpec
    {
        public readonly string Name, Rule;
        public readonly int Bonus; // en % de la paie de la toilette, versé avec la chasse
        public ContractSpec(string name, string rule, int bonus) { Name = name; Rule = rule; Bonus = bonus; }
    }

    /// <summary>Réglages des contrats. Les pourcentages sont des propositions à régler en jeu.</summary>
    public static class Contracts
    {
        /// <summary>Les contrats commencent à cette toilette, comptée à partir de 0.</summary>
        public const int FirstToilet = 2;
        public const int CardsDrawn = 2;

        static readonly ContractSpec[] all =
        {
            new ContractSpec("Contrat normal", "Rien de spécial. Fais ton travail, comme d'habitude.", 0),
            new ContractSpec("Panne de courant", "La salle est presque noire. Ta lampe torche suit la souris.", 40),
            new ContractSpec("Caca béton", "Tous les cacas sont 40 % plus résistants.", 50),
            new ContractSpec("Outils au garage", "Brosse, pelle et grattoir perdent un niveau pour cette toilette.", 50),
            new ContractSpec("La cuvette refoule", "Une cuvette recrache des crottes pendant que tu travailles.", 25),
            new ContractSpec("Sol savonné", "Le sol glisse : tu mets du temps à t'arrêter et à tourner.", 20),
            new ContractSpec("Client maniaque", "Il veut 100 % de propreté, pas 98 %.", 15),
        };
        public static readonly int Count = all.Length;
        public static ContractSpec Of(Contract c) => all[(int)c];
        /// <summary>Euros en plus de la paie normale de cette toilette.</summary>
        public static int Extra(Contract c, int toilet) => (Balance.Toilets[toilet].Pay * Of(c).Bonus + 50) / 100;

        // panne de courant
        public const float DarkLight = .07f, TorchRange = 4f, TorchPower = 4.6f;
        // caca béton
        public const float ConcreteFactor = 1.4f;
        // cuvette qui refoule : part des points ajoutée, secondes entre deux vagues, avertissement,
        // puis propreté à partir de laquelle les vagues se rapprochent, et leur nouvel écart
        public const float BackflowShare = .15f, BackflowEvery = 30f, BackflowWarning = 1.5f, BackflowRushAt = .8f, BackflowRushEvery = 8f;
        // sol savonné : temps pour s'arrêter, en secondes, et ce qu'il en reste à chaque niveau de bottes
        public const float SoapTime = .35f, SoapPerBoots = .75f;

        public static float Toughness(Contract c) => c == Contract.Concrete ? ConcreteFactor : 1;
        public static float DoneAt(Contract c) => c == Contract.Picky ? 1 : Balance.DoneAt;
    }

    /// <summary>Marche sur un sol savonné : la vitesse suit la volonté du joueur avec du retard.</summary>
    public sealed class SoapWalk
    {
        Vector3 speed;

        /// <summary>wish : vitesse voulue en m/s. Rend la nouvelle position.</summary>
        public Vector3 Step(RoomModel room, Vector3 from, Vector3 wish, int boots, float dt)
        {
            if (dt <= 0) return from;
            float slide = Contracts.SoapTime * MathF.Pow(Contracts.SoapPerBoots, boots);
            speed += (wish - speed) * (1 - MathF.Exp(-dt / slide));
            if (wish == Vector3.Zero && speed.LengthSquared() < .0025f) speed = Vector3.Zero;
            Vector3 to = room.Walk(from, speed * dt);
            speed = (to - from) / dt; // un mur arrête la glissade
            return to;
        }
    }
}
