using System;
using System.Numerics;

namespace ScoopThePoop.Core
{
    /// <summary>Petit robot volant qui frotte seul la trace la plus proche. Il ne touche ni aux crottes ni aux croûtes.</summary>
    public sealed class Robot
    {
        const float FlySpeed = .9f, ScrubSpeed = .3f, Hover = .1f;

        public Vector3 Position { get; private set; }
        /// <summary>Direction de la surface qu'il frotte, pour l'orienter.</summary>
        public Vector3 Up { get; private set; } = Vector3.UnitY;
        public bool Working { get; private set; }

        readonly CleaningRoom room;
        readonly float aisle; // allée devant les cabines, par où il contourne les cloisons
        Stain target;
        Vector3 spot;
        float stuck;

        public Robot(CleaningRoom room)
        {
            this.room = room;
            aisle = room.Model.Start.Z;
            Position = room.Model.Start + new Vector3(.45f, .9f, .5f);
        }

        public void Step(ToolLevel level, float dt)
        {
            Working = false;
            if (target == null || target.Gone) { target = Nearest(); stuck = 0; if (target == null) return; spot = Dirty(target, Position); }
            Vector3 goal = spot + target.Normal * Hover;
            Up = Vector3.Normalize(Up + (target.Normal - Up) * Math.Min(1, dt * 6) + new Vector3(1e-4f, 0, 0));
            float far = (goal - Position).Length();
            if (far > .3f) { Fly(goal, FlySpeed * dt); return; }
            Position += (goal - Position) * Math.Min(1, ScrubSpeed * dt / Math.Max(far, 1e-4f));
            float before = target.Left;
            room.Scrub(spot, spot, level.Radius, level.Power * Balance.Pace * dt);
            Working = true;
            // la place est propre : il avance vers la saleté voisine
            stuck = target.Left < before ? 0 : stuck + dt;
            if (stuck > 0 && !target.Gone) spot = Dirty(target, spot);
            if (stuck > 1) target = null;
        }

        void Fly(Vector3 goal, float step)
        {
            // tout droit s'il voit le but, sinon par l'allée centrale
            if (!room.Model.CanSee(Position, goal, 20))
            {
                var here = new Vector3(Position.X, Position.Y, aisle);
                var there = new Vector3(goal.X, Math.Max(goal.Y, .5f), aisle);
                goal = Math.Abs(Position.X - goal.X) < .1f ? new Vector3(goal.X, Position.Y, goal.Z) : Math.Abs(Position.Z - aisle) > .05f ? here : there;
            }
            Vector3 d = goal - Position; float len = d.Length();
            if (len > 1e-4f) Position += d * Math.Min(1, step / len);
        }

        Stain Nearest()
        {
            Stain best = null; float close = 1e9f;
            foreach (var s in room.Stains)
            {
                if (s.Gone) continue;
                float d = (s.Center - Position).Length() + (s.Normal.Y > .5f ? 0 : 1); // le sol d'abord
                if (d < close) { close = d; best = s; }
            }
            return best;
        }

        static Vector3 Dirty(Stain s, Vector3 near)
        {
            Vector3 at = s.Center; float best = 1e9f;
            for (int y = 1; y < Stain.Cells; y += 2)
                for (int x = 1; x < Stain.Cells; x += 2)
                {
                    if (s.Amount[y * Stain.Cells + x] <= 0) continue;
                    Vector3 p = s.CellPoint(x + .5f, y + .5f); float d = (p - near).LengthSquared();
                    if (d < best) { best = d; at = p; }
                }
            return at;
        }
    }
}
