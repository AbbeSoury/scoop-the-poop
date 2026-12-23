using System;
using System.Collections.Generic;
using System.Numerics;

namespace ScoopThePoop.Core
{
    /// <summary>Trace à frotter : une grille de cases qui se vident sous la brosse.</summary>
    public sealed class Stain
    {
        public const int Cells = 64;
        public readonly DirtKind Kind;
        public readonly PixelImage Image;
        public readonly float[] Amount = new float[Cells * Cells]; // 1 = sale, 0 = propre
        public readonly Vector3 Center, Right, Up, Normal;
        public readonly float Size;
        public float PointsPerCell;
        public float Total { get; private set; }
        public float Left { get; private set; }
        public bool Gone { get; private set; }
        /// <summary>Vrai quand la texture affichée n'est plus à jour.</summary>
        public bool Changed = true;

        public Stain(DirtKind kind, PixelImage image, Vector3 center, Surface s, float size)
        {
            Kind = kind; Image = image; Center = center; Right = s.Right; Up = s.Up; Normal = s.Normal; Size = size;
            for (int i = 0; i < Amount.Length; i++) Amount[i] = image.Rgba[i * 4 + 3] > 0 ? 1 : 0;
        }

        public float CellArea => Size * Size / (Cells * Cells);
        public Vector3 CellPoint(float x, float y) => Center + Right * ((x / Cells - .5f) * Size) + Up * ((y / Cells - .5f) * Size);

        public void Recount()
        {
            float n = 0;
            foreach (float a in Amount) n += a;
            Total = Left = n * PointsPerCell;
            Gone = n <= 0;
        }

        public bool ToLocal(Vector3 p, out Vector2 cell)
        {
            Vector3 d = p - Center;
            cell = new Vector2((Vector3.Dot(d, Right) / Size + .5f) * Cells, (Vector3.Dot(d, Up) / Size + .5f) * Cells);
            return Math.Abs(Vector3.Dot(d, Normal)) < .05f;
        }

        /// <summary>Appelle visit pour chaque case sale à moins de radius du segment a-b.</summary>
        public void Each(Vector3 a, Vector3 b, float radius, Action<int> visit)
        {
            if (Gone || !ToLocal(b, out var q)) return;
            if (!ToLocal(a, out var p)) p = q;
            float r = radius / Size * Cells;
            int x0 = Math.Max(0, (int)(Math.Min(p.X, q.X) - r)), x1 = Math.Min(Cells - 1, (int)(Math.Max(p.X, q.X) + r));
            int y0 = Math.Max(0, (int)(Math.Min(p.Y, q.Y) - r)), y1 = Math.Min(Cells - 1, (int)(Math.Max(p.Y, q.Y) + r));
            Vector2 d = q - p; float len = d.LengthSquared();
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * Cells + x;
                    if (Amount[i] <= 0) continue;
                    var c = new Vector2(x + .5f, y + .5f);
                    float t = len < 1e-6f ? 0 : Math.Clamp(Vector2.Dot(c - p, d) / len, 0, 1);
                    if ((c - p - d * t).LengthSquared() <= r * r) visit(i);
                }
        }

        public float Remove(int cell, float points)
        {
            float take = Math.Min(Amount[cell], points / PointsPerCell);
            Amount[cell] -= take;
            if (Amount[cell] < .01f) { take += Amount[cell]; Amount[cell] = 0; }
            Left = Math.Max(0, Left - take * PointsPerCell);
            Changed = true;
            return take * PointsPerCell;
        }

        public void Finish() { Array.Clear(Amount, 0, Amount.Length); Left = 0; Gone = true; Changed = true; }
    }

    /// <summary>Crotte ou croûte : des points de vie qui baissent tant qu'on garde l'outil dessus.</summary>
    public sealed class Lump
    {
        public readonly DirtKind Kind;
        public readonly Vector3 Base, Normal;
        public readonly float Radius;
        public readonly int Seed;
        public readonly float Total;
        /// <summary>Morceau du golem, ou None pour une saleté ordinaire. Base est alors le centre du morceau.</summary>
        public readonly GolemPart Part;
        public float Left;
        public bool Gone => Left <= 0;
        public Lump(DirtKind kind, Vector3 at, Vector3 normal, float radius, int seed, float points, GolemPart part = GolemPart.None)
        { Kind = kind; Base = at; Normal = normal; Radius = radius; Seed = seed; Total = Left = points; Part = part; }

        public Vector3 Center => Part != GolemPart.None ? Base : Base + Normal * (Radius * (Kind == DirtKind.Crust ? .15f : .75f));
        public float HitRadius => Part != GolemPart.None ? Radius : Radius * 1.1f + .025f;
        /// <summary>Échelle affichée : la crotte s'écrase et rétrécit, la croûte garde sa taille jusqu'à sauter.</summary>
        public Vector3 Scale
        {
            get
            {
                float l = Left / Total;
                if (Kind == DirtKind.Crust) { float c = .8f + .2f * l; return new Vector3(c, .5f + .5f * l, c); }
                if (Kind == DirtKind.Fossil) { float c = .55f + .45f * MathF.Ceiling(l * 5) / 5; return new Vector3(c, c, c); } // casse par morceaux
                if (Kind == DirtKind.Clog) return new Vector3(.75f + .25f * l, .25f + .75f * l, .75f + .25f * l);
                float k = .3f + .7f * l, w = k * (1.18f - .18f * l);
                return new Vector3(w, k * (.55f + .45f * l), w);
            }
        }
    }

    public struct AimHit
    {
        public bool Hit, InReach, Tank;
        public Vector3 Point;
        public float Distance;
        public Lump Lump;
        public Stain Stain;
        /// <summary>Morceau du golem qu'on ne peut pas encore nettoyer.</summary>
        public bool Asleep;
        public DirtKind Kind => Lump != null ? Lump.Kind : Stain != null ? Stain.Kind : DirtKind.Stain;
        public bool OnDirt => Lump != null || Stain != null;
        public float LeftRatio => Lump != null ? Lump.Left / Lump.Total : Stain != null ? Stain.Left / Stain.Total : 0;
    }

    public enum WorkResult { Nothing, WrongTool, Working }

    /// <summary>Une toilette à nettoyer : la saleté, le nettoyage et la jauge.</summary>
    public sealed class CleaningRoom
    {
        public readonly RoomModel Model;
        public readonly List<Stain> Stains = new List<Stain>();
        public readonly List<Lump> Lumps = new List<Lump>();
        public float TotalPoints { get; private set; }
        /// <summary>Une saleté vient de disparaître, à cet endroit.</summary>
        public event Action<Vector3, DirtKind> Cleaned;

        Vector3 last; bool hasLast; float speed;
        readonly float hardness, toughness;
        public readonly Contract Contract;
        /// <summary>Propreté qui termine la toilette.</summary>
        public readonly float DoneAt;
        /// <summary>Angle minimal sous lequel on doit voir une trace : 0 = même de profil. La première tournée, validée, reste telle quelle.</summary>
        readonly float facing;

        public CleaningRoom(RoomModel model, int toilet, Contract contract = Contract.Normal)
        {
            Model = model;
            Contract = contract;
            toughness = Contracts.Toughness(contract);
            DoneAt = Contracts.DoneAt(contract);
            hardness = Balance.Hardness(toilet);
            facing = Balance.TourOf(toilet) > 0 ? .15f : 0;
            var spec = Balance.Toilets[toilet];
            var rng = new Rng(97 * (toilet + 1));
            var eyes = model.Viewpoints();
            PlaceClogs(spec.Clogs, eyes);
            PlaceLumps(DirtKind.Soft, spec.Soft, rng, eyes, Balance.TourOf(toilet) > 0);
            PlaceLumps(DirtKind.Sticky, spec.Sticky, rng, eyes);
            PlaceLumps(DirtKind.Fossil, spec.Fossils, rng, eyes);
            PlaceCrusts(spec.Crusts, rng, eyes);
            PlaceStains(DirtKind.Stain, spec.StainPoints, Balance.StainPointsPerSquareMeter * hardness, rng, eyes);
            PlaceStains(DirtKind.Baked, spec.BakedPoints, Balance.BakedPointsPerSquareMeter * hardness, rng, eyes);
            foreach (var s in Stains) TotalPoints += s.Total;
            foreach (var l in Lumps) TotalPoints += l.Total;
            if (contract == Contract.Backflow) PrepareBackflow(toilet);
        }

        /// <summary>Le golem de fin de tournée, ou null dans une toilette ordinaire.</summary>
        public readonly Golem Golem;
        /// <summary>Le golem passe à une autre étape.</summary>
        public event Action GolemChanged;
        /// <summary>Une trace vient d'apparaître : la flaque du golem.</summary>
        public event Action<Stain> Appeared;

        /// <summary>Le festival propre, avec son golem. tour : tournée, à partir de 0.</summary>
        public CleaningRoom(RoomModel model, Golem golem)
        {
            Model = model;
            Golem = golem;
            hardness = toughness = DoneAt = 1;
            Lumps.AddRange(golem.Parts);
            TotalPoints = golem.Spec.TotalPoints;
            Vector3 p = Golem.Position;
            model.Block(new Vector4(p.X - Golem.HalfWidth, p.Z - Golem.HalfDepth, p.X + Golem.HalfWidth, p.Z + Golem.HalfDepth));
        }

        void StepGolem()
        {
            if (!Golem.Advance(Stains.Count > 0 && Stains[0].Gone)) return;
            if (Golem.Stage == GolemStage.Puddle)
            {
                Model.Unblock();
                var floor = Model.Surfaces[0];
                var puddle = new Stain(DirtKind.Stain, Look.Splat(900 + Golem.Tour, false, Golem.Tour > 0), Golem.Position + new Vector3(0, .008f, 0), floor, Golem.PuddleSize);
                float cells = 0; foreach (float a in puddle.Amount) cells += a;
                puddle.PointsPerCell = Golem.Spec.PuddlePoints / cells;
                puddle.Recount();
                Stains.Add(puddle);
                Appeared?.Invoke(puddle);
            }
            GolemChanged?.Invoke();
        }

        public float Remaining { get { float r = 0; foreach (var s in Stains) r += s.Left; foreach (var l in Lumps) r += l.Left; return r + waiting * waitingPoints + (Golem != null && Golem.Stage < GolemStage.Puddle ? Golem.Spec.PuddlePoints : 0); } }
        public float StainPointsLeft { get { float r = 0; foreach (var s in Stains) r += s.Left; return r; } }
        /// <summary>Part de la pièce déjà propre, de 0 à 1.</summary>
        public float Progress => 1 - Remaining / TotalPoints;
        /// <summary>Propreté d'une partie de la pièce, de 0 à 1.</summary>
        public float CleanIn(Vector4 area)
        {
            float left = 0, total = 0;
            void Add(Vector3 p, float l, float t) { if (p.X >= area.X && p.Z >= area.Y && p.X <= area.Z && p.Z <= area.W) { left += l; total += t; } }
            foreach (var s in Stains) Add(s.Center, s.Left, s.Total);
            foreach (var l in Lumps) Add(l.Base, l.Left, l.Total);
            return total > 0 ? 1 - left / total : 1;
        }

        public bool Highlight => Golem == null && Progress >= Balance.HighlightAt;
        public bool Done => Golem != null ? Golem.Stage == GolemStage.Done : Progress >= DoneAt;

        bool Reachable(RoomModel m, List<Vector3> eyes, Vector3 p, Vector3 normal)
        {
            // vu d'au moins trois places, sinon il faudrait chercher l'angle exact
            int seen = 0;
            foreach (var e in eyes)
                if (Vector3.Dot(e - p, normal) > facing * (e - p).Length() + .05f && m.CanSee(e, p, Balance.Reach - .1f) && ++seen == 3) return true;
            return false;
        }

        bool Crowded(Vector3 p, float r, float gap) { foreach (var l in Lumps) if ((l.Base - p).Length() < l.Radius + r + gap) return true; return false; }

        void Add(DirtKind kind, Vector3 at, Vector3 normal, float radius, int seed) => Lumps.Add(new Lump(kind, at, normal, radius, seed, Balance.PointsFor(kind, hardness) * toughness));

        /// <summary>Un bouchon par cuvette ou urinoir au plus.</summary>
        void PlaceClogs(int count, List<Vector3> eyes)
        {
            foreach (var p in Model.Bowls)
            {
                var at = new Vector3(p.X, p.Y, p.Z);
                if (Lumps.Count < count && Model.Exposure(eyes, at, Vector3.UnitY, p.W, false) >= Balance.MinExposure) Add(DirtKind.Clog, at, Vector3.UnitY, p.W, 300 + Lumps.Count);
            }
        }

        bool Clogged(Vector3 p) { foreach (var l in Lumps) if (l.Kind == DirtKind.Clog && (l.Base - p).Length() < l.Radius) return true; return false; }

        /// <summary>varied : laisse des places vides sur le mobilier, pour que la salle change d'une tournée à l'autre.</summary>
        void PlaceLumps(DirtKind kind, int count, Rng rng, List<Vector3> eyes, bool varied = false)
        {
            int placed = 0;
            if (kind == DirtKind.Soft)
                foreach (var p in Model.Perches)
                {
                    var at = new Vector3(p.X, p.Y, p.Z);
                    if (placed >= count || varied && rng.Next() < .4f || Clogged(at) || Model.Exposure(eyes, at, Vector3.UnitY, p.W, false) < Balance.MinExposure) continue;
                    Add(kind, at, Vector3.UnitY, p.W, 1 + placed++);
                }
            for (int tries = 0; placed < count && tries < 5000; tries++)
            {
                float r = kind == DirtKind.Sticky ? rng.Range(.13f, .165f) : kind == DirtKind.Fossil ? rng.Range(.12f, .15f) : rng.Range(.085f, .14f);
                // davantage de saleté près de la cuvette
                float edge = .2f, near = Model.Back - (Model.Back - Model.Front) * .5f;
                float z = rng.Range(rng.Next() < .6f ? near : Model.Front + edge, Model.Back - edge);
                var p = new Vector3(rng.Range(-Model.HalfWidth + edge, Model.HalfWidth - edge), 0, z);
                if (!Model.IsFree(p.X, p.Z, r + .03f) || Crowded(p, r, .03f) || Model.Exposure(eyes, p, Vector3.UnitY, r, false) < Balance.MinExposure) continue;
                Add(kind, p, Vector3.UnitY, r, 6 + placed + (int)kind * 40);
                placed++;
            }
        }

        Surface PickSurface(Rng rng)
        {
            float total = 0; foreach (var s in Model.Surfaces) total += s.Weight;
            float k = rng.Next() * total;
            foreach (var s in Model.Surfaces) if ((k -= s.Weight) <= 0) return s;
            return Model.Surfaces[0];
        }

        void PlaceCrusts(int count, Rng rng, List<Vector3> eyes)
        {
            for (int placed = 0, tries = 0; placed < count && tries < 8000; tries++)
            {
                var s = PickSurface(rng);
                float r = rng.Range(.075f, .11f);
                Vector3 p = s.Point(rng.Range(.2f, s.Width - .2f), rng.Range(.2f, s.Height - .15f));
                if (Crowded(p, r, .08f) || !s.Vertical && !Model.IsFree(p.X, p.Z, r + .02f)) continue;
                // ni cachée par un meuble, ni prise dans un cadre de porte ou de miroir
                if (Model.Exposure(eyes, p, s.Normal, r, true) < 1) continue;
                Add(DirtKind.Crust, p, s.Normal, r, 200 + placed);
                placed++;
            }
        }

        /// <summary>density : points par mètre carré. Des traces d'environ un tiers de mètre carré chacune.</summary>
        void PlaceStains(DirtKind kind, int points, float density, Rng rng, List<Vector3> eyes)
        {
            if (points <= 0) return;
            float target = points / density, sum = 0;
            int count = Math.Max(kind == DirtKind.Baked ? 3 : 6, (int)MathF.Round(target / .36f)), first = Stains.Count;
            float each = target / count;
            // quelques traces de plus si une partie est tombée hors d'atteinte
            for (int i = 0; i < count * 3 && sum < target * .95f; i++)
            {
                Stain best = null; float bestGap = -9;
                // on garde la place la plus dégagée parmi quelques essais
                var s = PickSurface(rng);
                var img = Look.Splat(1000 + i * 17 + points, s.Vertical, kind == DirtKind.Baked);
                int covered = 0; for (int c = 3; c < img.Rgba.Length; c += 4) if (img.Rgba[c] > 0) covered++;
                float size = MathF.Sqrt(each * rng.Range(.75f, 1.3f) * Stain.Cells * Stain.Cells / covered), half = Math.Min(size * .4f, Math.Min(s.Width, s.Height) * .5f);
                for (int k = 0; k < 14; k++)
                {
                    Vector3 p = s.Point(rng.Range(half, s.Width - half), rng.Range(half, s.Height - half), .006f + .0007f * ((first + i) % 24));
                    float gap = 9;
                    foreach (var o in Stains) if (o.Normal == s.Normal) gap = Math.Min(gap, (o.Center - p).Length() / (o.Size + size));
                    if (gap > bestGap) { bestGap = gap; best = new Stain(kind, img, p, s, size); }
                }
                Trim(best, s, eyes);
                float cells = 0; foreach (float a in best.Amount) cells += a;
                if (cells < 150) continue;
                Stains.Add(best);
                sum += cells * best.CellArea;
            }
            // la saleté inaccessible a été retirée : on répartit les points prévus sur ce qui reste
            for (int i = first; i < Stains.Count; i++) { Stains[i].PointsPerCell = points * toughness * Stains[i].CellArea / sum; Stains[i].Recount(); }
        }

        /// <summary>Retire ce qui dépasse de la surface ou qu'aucune position du joueur ne permet d'atteindre.</summary>
        void Trim(Stain st, Surface s, List<Vector3> eyes)
        {
            const int B = 4;
            for (int by = 0; by < Stain.Cells; by += B)
                for (int bx = 0; bx < Stain.Cells; bx += B)
                {
                    bool any = false;
                    for (int y = by; y < by + B; y++) for (int x = bx; x < bx + B; x++) any |= st.Amount[y * Stain.Cells + x] > 0;
                    if (!any) continue;
                    Vector3 p = st.CellPoint(bx + B / 2f, by + B / 2f), d = p - s.Origin;
                    float u = Vector3.Dot(d, s.Right), v = Vector3.Dot(d, s.Up), top = s.Height + s.Headroom;
                    bool ok = u > .01f && v > .01f && u < s.Width - .01f && v < top - .01f && Reachable(Model, eyes, s.Point(u, v, .008f), s.Normal);
                    if (ok) continue;
                    for (int y = by; y < by + B; y++) for (int x = bx; x < bx + B; x++) st.Amount[y * Stain.Cells + x] = 0;
                }
        }

        /// <summary>Rien entre le joueur et la crotte : ni cloison, ni meuble. Une crotte au fond de la cuvette reste prenable.</summary>
        bool Grabbable(Vector3 eye, Vector3 dir, float t, Lump l)
        {
            Vector3 top = l.Base + l.Normal * (l.Radius * (l.Kind == DirtKind.Crust ? .28f : 1.4f));
            if (Model.CanSee(eye, top, 12f)) return true;
            Vector3 from = eye + dir * t, d = top - from;
            return Model.Raycast(eye, dir, t) > t && Model.Raycast(from, Vector3.Normalize(d), d.Length()) >= d.Length();
        }

        /// <summary>Ce que vise le joueur. radius sert à repérer une trace juste à côté du point visé.</summary>
        public AimHit Aim(Vector3 eye, Vector3 dir, float radius)
        {
            var h = new AimHit();
            float wall = Model.Raycast(eye, dir, 12f), best = float.PositiveInfinity;
            foreach (var l in Lumps)
            {
                if (l.Gone || Golem != null && !Golem.Solid(l)) continue;
                Vector3 c = l.Center - eye;
                float along = Vector3.Dot(c, dir), off = c.LengthSquared() - along * along, r = l.HitRadius;
                if (along <= 0 || off > r * r) continue;
                float t = Math.Max(.05f, along - MathF.Sqrt(r * r - off));
                if (t < best && (Golem != null ? t < wall : t < wall + l.Radius * 2 && Grabbable(eye, dir, t, l))) { best = t; h.Lump = l; }
            }
            if (h.Lump != null) h.Distance = best;
            else if (!float.IsInfinity(wall)) h.Distance = wall;
            else return h;
            h.Hit = true;
            h.Asleep = Golem != null && h.Lump != null && !Golem.Sensitive(h.Lump);
            h.Point = eye + dir * h.Distance;
            h.InReach = h.Distance <= Balance.Reach;
            h.Tank = h.Lump == null && Model.IsTank(h.Point);
            if (h.Lump == null)
                foreach (var s in Stains)
                {
                    bool found = false;
                    s.Each(h.Point, h.Point, radius, _ => found = true);
                    if (found && (h.Stain == null || s.Kind == DirtKind.Baked)) h.Stain = s; // l'incrustée est dessus
                }
            return h;
        }

        /// <summary>Le joueur a relâché le clic : le prochain frottement repart d'un nouveau point.</summary>
        public void Release() { hasLast = false; speed = 0; }

        /// <summary>Un instant de travail, clic maintenu.</summary>
        public WorkResult Work(Tool tool, ToolLevel level, AimHit h, float dt)
        {
            if (!h.Hit || !h.InReach || dt <= 0) { Release(); return WorkResult.Nothing; }
            Vector3 from = hasLast && (h.Point - last).Length() < .6f ? last : h.Point;
            float v = hasLast ? (h.Point - from).Length() / dt : 0;
            speed += (v - speed) * Math.Min(1, dt * 8);
            last = h.Point; hasLast = true;
            if (!h.OnDirt || h.Asleep) return WorkResult.Nothing;

            bool right = Balance.ToolFor(h.Kind) == tool;
            float budget = level.Power * Balance.Pace * dt * (right ? 1 : Balance.WrongToolFactor);
            if (h.Lump != null)
            {
                h.Lump.Left = Math.Max(0, h.Lump.Left - budget);
                if (h.Lump.Gone) Cleaned?.Invoke(h.Lump.Center, h.Lump.Kind);
            }
            else
            {
                budget *= Balance.StillBrushFactor + (1 - Balance.StillBrushFactor) * Math.Min(1, speed / Balance.FullScrubSpeed);
                Scrub(from, h.Point, level.Radius, budget);
            }
            return right ? WorkResult.Working : WorkResult.WrongTool;
        }

        readonly List<(Stain s, int cell)> under = new List<(Stain, int)>();

        /// <summary>Frotte de a à b. Sert à la brosse du joueur et au robot.</summary>
        public void Scrub(Vector3 a, Vector3 b, float radius, float budget)
        {
            for (int pass = 0; pass < 3 && budget > 1e-5f; pass++)
            {
                under.Clear();
                foreach (var s in Stains) s.Each(a, b, radius, i => under.Add((s, i)));
                if (under.Count == 0) break;
                float share = budget / under.Count;
                foreach (var (s, i) in under) budget -= s.Remove(i, share);
            }
            foreach (var s in Stains)
                if (!s.Gone && s.Left <= s.Total * Balance.StainDoneAt) { s.Finish(); Cleaned?.Invoke(b, s.Kind); }
        }

        // ---------- la cuvette refoule ----------
        /// <summary>Un gargouillis annonce la prochaine vague, à cette cuvette.</summary>
        public event Action<Vector3> Gurgled;
        /// <summary>Une crotte vient de sortir de cette cuvette. Elle est déjà dans Lumps.</summary>
        public event Action<Lump, Vector3> Spat;
        int waiting; DirtKind spitKind; float waitingPoints, clock; bool warned; Rng luck; Vector3 bowl;

        void PrepareBackflow(int toilet)
        {
            luck = new Rng(31 * toilet + 7);
            float points = TotalPoints * Contracts.BackflowShare;
            spitKind = Balance.TourOf(toilet) > 0 ? DirtKind.Sticky : DirtKind.Soft; // plus grosses ensuite, pour ne pas en cracher cinquante
            waiting = Math.Max(2, (int)MathF.Round(points / Balance.PointsFor(spitKind, hardness)));
            waitingPoints = points / waiting;
            TotalPoints += points; // dès le départ, pour que la jauge ne recule jamais
            NextWave();
        }

        void NextWave()
        {
            clock = Contracts.BackflowEvery; warned = false;
            Vector4 b = Model.Bowls[luck.Int(Model.Bowls.Count)];
            bowl = new Vector3(b.X, b.Y, b.Z);
        }

        /// <summary>Le temps passe pendant le nettoyage.</summary>
        public void Step(float dt)
        {
            if (Golem != null) { StepGolem(); return; }
            if (waiting == 0) return;
            bool rush = Progress >= Contracts.BackflowRushAt;
            if (rush) clock = Math.Min(clock, Contracts.BackflowRushEvery);
            // plus rien d'autre à nettoyer : on ne fait pas attendre le joueur
            if (rush && Remaining <= waiting * waitingPoints + .5f) clock = Math.Min(clock, Contracts.BackflowWarning);
            clock -= dt;
            if (!warned && clock <= Contracts.BackflowWarning) { warned = true; Gurgled?.Invoke(bowl); }
            if (clock > 0) return;
            for (int n = Math.Min(waiting, rush ? 3 : 2 + luck.Int(2)); n > 0; n--) Spit();
            if (waiting > 0) NextWave();
        }

        void Spit()
        {
            float r = spitKind == DirtKind.Sticky ? luck.Range(.13f, .155f) : luck.Range(.085f, .12f);
            var l = new Lump(spitKind, Landing(r), Vector3.UnitY, r, 400 + waiting, waitingPoints);
            waiting--;
            Lumps.Add(l);
            Spat?.Invoke(l, bowl);
        }

        /// <summary>Une place au sol visible, à portée et libre, près de la cuvette si possible.</summary>
        Vector3 Landing(float r)
        {
            var eyes = Model.Viewpoints();
            for (int tries = 0; tries < 400; tries++)
            {
                float reach = tries < 150 ? 2f : 9f, gap = tries < 300 ? .03f : -r;
                var p = new Vector3(bowl.X + luck.Range(-reach, reach), 0, bowl.Z + luck.Range(-reach, reach));
                if (Model.IsFree(p.X, p.Z, r + .03f) && !Blocked(p, r, gap) && Model.Exposure(eyes, p, Vector3.UnitY, r, false) >= Balance.MinExposure) return p;
            }
            // salle pleine : à la place d'une autre, qui est sûrement accessible
            foreach (var l in Lumps) if (l.Kind != DirtKind.Clog && l.Kind != DirtKind.Crust && l.Base.Y == 0) return l.Base;
            return new Vector3(Model.Start.X, 0, Model.Start.Z);
        }

        bool Blocked(Vector3 p, float r, float gap) { foreach (var l in Lumps) if (!l.Gone && (l.Base - p).Length() < l.Radius + r + gap) return true; return false; }

        /// <summary>À 98 %, les dernières saletés s'effacent d'un coup.</summary>
        public void FinishAll()
        {
            foreach (var s in Stains) if (!s.Gone) { s.Finish(); Cleaned?.Invoke(s.Center, s.Kind); }
            foreach (var l in Lumps) if (!l.Gone) { l.Left = 0; Cleaned?.Invoke(l.Center, l.Kind); }
        }
    }
}
