using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ScoopThePoop.Core;

// Vérifie les règles du jeu sans ouvrir Unity : dotnet run -c Release --project Tests
static class Program
{
    static int failed;
    [ThreadStatic] static StringBuilder log; // parties en parallèle : chacune garde ses lignes ensemble
    static void Log(string line) { if (log != null) log.AppendLine(line); else Console.WriteLine(line); }
    static void Check(bool ok, string what) { Log((ok ? "ok     " : "ÉCHEC  ") + what); if (!ok) Interlocked.Increment(ref failed); }

    static int Main(string[] args)
    {
        // sans argument : tout. Sinon, les parties nommées seulement
        var parts = new Dictionary<string, Action>
        {
            ["achats"] = () => PlayAll(true, Balance.Toilets.Length),
            ["hasard"] = () => PlayAll(true, Balance.Toilets.Length, null),
            ["depart"] = StarterTools,
        };
        foreach (var k in new[] { Contract.Concrete, Contract.Garage, Contract.Backflow, Contract.Picky }) parts[k.ToString()] = () => PlayAll(true, Balance.Toilets.Length, k);
        parts["sans"] = () => PlayAll(false, Balance.ToiletsPerTour);
        parts["regles"] = () =>
        {
            CareerRules(); Lessons(); foreach (var k in Enum.GetValues<RoomKind>()) Geometry(new RoomModel(k)); View(); Sounds(); Tools(); Helper(); ContractRules(); GolemRules();
            for (int i = 0; i < Balance.Toilets.Length; i++) Dirt(i);
        };
        Parallel.ForEach(parts.Where(p => args.Length == 0 || args.Contains(p.Key)), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, p =>
        {
            log = new StringBuilder("\n== " + p.Key + "\n");
            p.Value();
            lock (parts) Console.Write(log);
            log = null;
        });
        Log(failed == 0 ? "\nTout est bon." : $"\n{failed} échec(s).");
        return failed == 0 ? 0 : 1;
    }

    static void CareerRules()
    {
        var c = new Career();
        Check(!c.CanBuy(Gear.Brush) && !c.Buy(Gear.Brush), "sans argent, pas d'achat");
        Check(c.PayProgress(.5f) == 12 && c.PayProgress(.5f) == 0 && c.PayProgress(1) == 12 && c.Money == 24, "40 % de la paie tombe pendant le nettoyage");
        Check(c.PayProgress(0) == 0 && c.PayProgress(1) == 0 && Career.Load(c.Save()).PayProgress(1) == 0, "recommencer ou recharger ne paie pas deux fois");
        Check(Finish(c, 100) == (36, 0, 0) && c.Money == 60 && c.Toilet == 1, "la première toilette paie 60 € en tout");
        Check(c.Buy(Gear.Brush) && c.Money == 0 && c.LevelOf(Gear.Brush) == 2, "la brosse neuve coûte 60 €");
        var d = Career.Load(c.Save());
        Check(d.Save() == c.Save() && d.LevelOf(Tool.Brush) == 2 && d.TotalSeconds == 100, "la sauvegarde se relit");
        Check(d.CanReplay(0) && !d.CanReplay(1) && d.CompleteReplay(0, 10) == 30 && d.Money == 30 && d.Toilet == 1, "refaire une toilette paie la moitié, sans avancer");
        string blank = new Career().Save();
        foreach (string bad in new[] { null, "", "x", "1;-5;0;0;0;0;0", "1;0;9;0;0;0;0", "1;0;0;7;0;0;0", "2;0;0;0;0;0;0", "2;0;21;0;0;1;1;1;0;0;0;0", "2;0;0;0;99;1;1;1;0;0;0;0", "2;0;0;0;0;0;1;1;0;0;0;0", "2;0;0;0;0;7;1;1;0;0;0;0", "3;0;0;0;0;1;1;1;0;0;0;0", "4;0;0;0;0;1;1;1;0;0;0;0;1;0;0;0;0;0", "5;0;0;0;0;1;1;1;0;0;0;0;1;0;0;0;0;0;0" })
            Check(Career.Load(bad).Save() == blank, $"sauvegarde abîmée « {bad} » : partie neuve");
        d = Career.Load("1;40;5;2;1;2;900");
        Check(d.Toilet == 5 && d.Money == 190 && d.LevelOf(Gear.Brush) == 3 && d.LevelOf(Gear.Shovel) == 2 && d.LevelOf(Gear.Robot) == 0 && d.TotalSeconds == 900, "une partie du premier POC continue à la toilette 6");

        // ce que la boutique vend, tournée par tournée
        c = new Career(); var shelves = new List<string>(); int earned = 0;
        while (true)
        {
            if (c.Toilet % 5 == 0) shelves.Add(string.Join(" ", Enum.GetValues<Gear>().Where(c.OnSale)));
            if (c.Finished) break;
            var (rest, extra, bonus) = Finish(c, 1); earned += rest + extra + bonus;
        }
        Check(shelves[0] == "Brush Shovel Scraper" && shelves[1] == "Brush Shovel Scraper Boots" && shelves[2] == "Brush Shovel Scraper Plunger Boots Robot" && shelves[3].Contains("Chisel"), "les nouveautés arrivent à la bonne tournée");
        Check(earned == 31890 && Balance.Shop.Sum(f => f.Sum(l => l.Price)) == 37560, $"{earned} € à gagner, catalogue de {Balance.Shop.Sum(f => f.Sum(l => l.Price))} €");
        c = new Career(); int waits = 0;
        while (true)
        {
            Finish(c, 1); if (c.Finished) break;
            if (c.Goal is Gear g && c.Buy(g)) continue;
            waits++; Log($"       pas d'achat possible avant la toilette {c.Toilet + 1}");
        }
        Check(waits <= 1, "un achat possible avant presque chaque toilette");
        for (int f = 0; f < Balance.Shop.Length; f++)
            for (int l = 1; l < Balance.Shop[f].Length; l++)
                if (Balance.Shop[f][l].Price <= Balance.Shop[f][l - 1].Price || (Balance.Shop[f][l].Power > Balance.Shop[f][l - 1].Power) == (f == (int)Gear.Boots)) Check(false, $"{Balance.Shop[f][l].Name} : prix ou force incohérents");
        var ends = new Career(); while (!ends.Finished) Finish(ends, 0);
        Check(Career.Load(ends.Save()).Finished && Finish(ends, 1) == (0, 0, 0) && ends.PayProgress(1) == 0 && ends.CanReplay(19), "partie finie : elle se recharge, et on peut encore refaire une toilette");
    }

    static void Lessons()
    {
        var t = new Tutorial(0);
        t.Begin(Balance.Toilets[0], true);
        var seen = new List<Lesson>();
        void Do(PlayerInput p, int times) { for (int i = 0; i < times; i++) t.Step(p); }
        seen.Add(t.Current); Do(new PlayerInput { Turned = 5 }, 12);
        seen.Add(t.Current); Do(new PlayerInput { Walked = .05f }, 26);
        seen.Add(t.Current); t.Cleaned(DirtKind.Stain); seen.Add(t.Current); t.Cleaned(DirtKind.Soft);
        seen.Add(t.Current); Do(new PlayerInput { Tool = Tool.Brush }, 1);
        seen.Add(t.Current); Do(new PlayerInput { StainPoints = 1 }, 15);
        seen.Add(t.Current); Do(new PlayerInput { Help = true }, 20);
        seen.Add(t.Current); t.RoomDone();
        seen.Add(t.Current); t.Flushed();
        Check(t.Current == Lesson.None && string.Join(" ", seen) == "Look Walk Scoop Scoop TakeBrush Scrub Help Finish Flush", "tutoriel : les gestes s'enchaînent");
        t = new Tutorial(t.Learned); t.Begin(Balance.Toilets[0], true);
        Check(t.Current == Lesson.None, "tutoriel : il ne revient pas une fois appris");
        t = new Tutorial(0); t.Begin(Balance.Toilets[0], true); t.RoomDone();
        Check(t.Current == Lesson.Flush, "tutoriel : tout nettoyer d'un coup mène à la chasse");
        t = new Tutorial(0); t.Begin(Balance.Toilets[0], true); t.Skip(); t.Begin(Balance.Toilets[0], true);
        Check(t.Current == Lesson.None, "tutoriel : on peut le passer");
        var news = new List<Lesson>();
        for (int i = 1; i < Balance.Toilets.Length; i++) { t.Begin(Balance.Toilets[i], false); if (t.Current == Lesson.None) continue; news.Add(t.Current); t.Cleaned(t.Target.Value); if (t.Current != Lesson.None) news.Add(Lesson.None); }
        Check(string.Join(" ", news) == "Crust Sticky Baked Clog Fossil", "chaque nouveau caca est présenté une fois");
    }

    static void Geometry(RoomModel m)
    {
        Log($"-- {m.Name}");
        int bad = 0, tris = 0;
        foreach (var d in m.Meshes)
            for (int i = 0; i < d.Positions.Count; i += 3)
            {
                tris++;
                var n = Vector3.Cross(d.Positions[i + 1] - d.Positions[i], d.Positions[i + 2] - d.Positions[i]);
                if (Vector3.Dot(n, d.Normals[i]) <= 0 || float.IsNaN(n.X)) bad++;
            }
        Check(bad == 0, $"décor : {tris} triangles, tous du bon côté");
        var c = m.Start + new Vector3(0, 1.2f, 0);
        Check(new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ }.All(d => m.Raycast(c, d, 20) < 9), "la pièce est fermée");
        bool placed = true;
        foreach (var s in m.Surfaces)
        {
            // le décor passe bien juste derrière la surface, au moins quelque part, et elle regarde vers la pièce
            bool any = false;
            for (int i = 1; i < 8; i++) for (int k = 1; k < 8; k++)
                { float t = m.Raycast(s.Point(s.Width * i / 8, s.Height * k / 8, .02f), -s.Normal, 1); any |= Math.Abs(t - .02f) < .004f; }
            placed &= any && (Vector3.Cross(s.Up, s.Right) - s.Normal).Length() < 1e-3f;
        }
        Check(placed, $"{m.Surfaces.Count} surfaces posées sur le décor");
        var rng = new Rng(4); bool stuck = false; var at = m.Start; var dir = Vector3.UnitZ; float far = 0;
        Check(m.IsFree(at.X, at.Z, RoomModel.PlayerRadius), "le départ est libre");
        for (int i = 0; i < 60000; i++)
        {
            if (rng.Next() < .03f) { float a = rng.Next() * 6.28f; dir = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); }
            at = m.Walk(at, dir * .1f);
            stuck |= !m.IsFree(at.X, at.Z, RoomModel.PlayerRadius - .02f);
            far = Math.Max(far, (at - m.Start).Length());
        }
        Check(!stuck, "marche au hasard : le joueur ne traverse aucun meuble");
        // chaque chasse d'eau se laisse viser
        var room = new CleaningRoom(m, 0);
        foreach (var l in room.Lumps) l.Left = 0;
        Check(m.FlushButtons.All(b => m.Viewpoints().Any(e => { var h = room.Aim(e, Vector3.Normalize(b - e), .1f); return h.Tank && h.InReach; })), $"{m.FlushButtons.Count} chasse(s) à portée");
    }

    static void View()
    {
        var v = new FreeHandView { Pitch = 20 };
        for (int i = 0; i < 40; i++) v.Step(.4f, .2f, true, 1 / 60f, 60, 1.6f);
        Check(v.Yaw == 0 && v.Hand.X > .2f, "clic maintenu : la main bouge, pas la tête");
        for (int i = 0; i < 200; i++) v.Step(.5f, 0, true, 1 / 60f, 60, 1.6f);
        Check(v.Yaw > 20 && Math.Abs(v.Hand.X - FreeHandView.Zone) < 1e-4f, "au bord de la zone, la tête tourne");
        var aim = v.HandDirection(60, 1.6f);
        for (int i = 0; i < 120; i++) v.Step(0, 0, false, 1 / 60f, 60, 1.6f);
        Check(v.Hand == Vector2.Zero && Vector3.Dot(aim, v.Forward) > .99f, "au relâchement, la vue se recentre sur le point visé");
    }

    static void Sounds()
    {
        foreach (var s in Enum.GetValues<Sfx>()) { var d = SoundBank.Make(s); float p = d.Max(Math.Abs); Check(p > .05f && p <= 1, $"son {s} : crête {p:0.00}"); }
        var m = SoundBank.Music(); Check(m.All(x => !float.IsNaN(x)) && m.Max(Math.Abs) > .1f, $"musique : {m.Length / (float)SoundBank.Rate:0.0} s");
    }

    static void Tools()
    {
        // une crotte molle prend 3 s à la pelle de départ, et cinq fois plus avec le mauvais outil
        float Time(Tool t, int level)
        {
            var r = new CleaningRoom(RoomModel.For(0), 0); var l = r.Lumps[^1]; float s = 0;
            var h = new AimHit { Hit = true, InReach = true, Lump = l, Point = l.Center };
            while (!l.Gone) { r.Work(t, Balance.Shop[(int)t][level], h, .01f); s += .01f; }
            return s;
        }
        Check(Math.Abs(Time(Tool.Shovel, 0) - 20 / 7f) < .1f, "crotte molle : 3 s à la pelle de départ");
        Check(Math.Abs(Time(Tool.Shovel, 2) - 1f) < .1f, "crotte molle : 1 s à la pelle de niveau 3");
        Check(Math.Abs(Time(Tool.Brush, 0) - 100 / 9f) < .2f, "mauvais outil : 20 % de sa vitesse");
    }

    static void Helper()
    {
        // le robot finit seul les traces d'une salle à cloisons, sans toucher aux tas
        var room = new CleaningRoom(RoomModel.For(8), 8); float lumps = room.Lumps.Sum(l => l.Left), dirt = room.StainPointsLeft, s = 0;
        var level = Balance.Shop[(int)Gear.Robot][2]; var bot = new Robot(room);
        while (room.StainPointsLeft > 0 && s < 1200) { bot.Step(level, 1 / 30f); s += 1 / 30f; }
        Check(room.StainPointsLeft == 0 && room.Lumps.Sum(l => l.Left) == lumps, $"robot : {dirt:0} points de traces en {s:0} s, soit {dirt / s:0.0} par seconde");
        var c = new Career(); Check(c.BestFor(DirtKind.Clog) == Tool.Shovel && c.BestFor(DirtKind.Fossil) == Tool.Scraper && c.BestFor(DirtKind.Baked) == Tool.Brush, "sans l'outil, un outil de départ le remplace");
    }

    static void Dirt(int i)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = new CleaningRoom(RoomModel.For(i), i); var spec = Balance.Toilets[i];
        Check(Math.Abs(r.TotalPoints - Balance.TotalPoints(i)) < 3, $"toilette {i + 1} : {r.TotalPoints:0} points prévus, {r.Stains.Count} traces, {r.Lumps.Count} tas et croûtes ({sw.ElapsedMilliseconds} ms)");
        Check(Enum.GetValues<DirtKind>().Where(k => !Balance.IsStain(k)).All(k => r.Lumps.Count(l => l.Kind == k) == spec.Count(k)), "  nombre de tas conforme");
        // sans déplacer les tas : part de chaque trace qu'aucune position ne laisse approcher à moins d'un rayon de brosse
        var eyes = r.Model.Viewpoints(); float worst = 0;
        foreach (var l in r.Lumps)
        {
            float seen = r.Model.Exposure(eyes, l.Base, l.Normal, l.Radius, l.Kind == DirtKind.Crust);
            if (seen < Balance.MinExposure) Check(false, $"  {l.Kind} caché en {l.Base}, visible à {seen:P0}");
        }
        foreach (var s in r.Stains)
        {
            int all = 0, hidden = 0;
            for (int k = 0; k < s.Amount.Length; k += 5)
            {
                if (s.Amount[k] <= 0) continue;
                all++;
                var p = s.CellPoint(k % Stain.Cells + .5f, k / Stain.Cells + .5f);
                if (!eyes.Any(e => { var d = Vector3.Normalize(p - e); float t = r.Model.Raycast(e, d, 9); return t <= Balance.Reach && (e + d * t - p).Length() < Balance.Shop[0][0].Radius; })) hidden++;
            }
            worst = Math.Max(worst, hidden / (float)all);
        }
        Check(worst < Balance.StainDoneAt, $"  traces toutes nettoyables (au pire {worst:P1} hors d'atteinte)");
    }

    /// <summary>Finit la toilette, et le golem s'il y en a un.</summary>
    static (int rest, int extra, int bonus) Finish(Career c, float seconds) { var (rest, extra) = c.CompleteToilet(seconds); return (rest, extra, c.BeatGolem(0)); }

    static void GolemRules()
    {
        var c = Career.Load("3;100;4;10;0;2;2;2;0;0;0;0;7;0;0;0;0;0");
        Check(c.Money == 100 && c.CompleteToilet(5) == (300, 0) && c.Golem == 0 && c.Money == 400 && c.Toilet == 5, "golem : la cinquième toilette est payée sans la prime, et le golem se lève");
        c = Career.Load(c.Save());
        Check(c.Golem == 0 && c.Money == 400 && c.CompleteToilet(5) == (0, 0) && c.Toilet == 5, "golem : quitter pendant le golem le garde pour la reprise");
        Check(c.BeatGolem(60) == 150 && c.Money == 550 && c.Golem < 0 && c.BeatGolem(1) == 0 && Career.Load(c.Save()).Golem < 0, "golem : la prime tombe une seule fois");
        Check(Career.Load("3;700;5;10;0;2;2;2;0;0;0;0;7;0;0;0;0;0").Golem < 0, "golem : une ancienne partie qui a déjà sa prime ne le revoit pas");

        for (int t = 0; t < 4; t++)
        {
            var m = RoomModel.For(4); var room = new CleaningRoom(m, new Golem(t)); var g = room.Golem; var eyes = m.Viewpoints();
            bool Aimed(Lump l) => eyes.Any(e => { var h = room.Aim(e, Vector3.Normalize(l.Center - e), .1f); return h.Lump == l && h.InReach && !h.Asleep; });
            var order = new List<GolemStage>(); bool ok = true, asleep = false; float gauge = 0; bool back = false;
            Check(Math.Abs(room.Remaining - g.Spec.TotalPoints) < 1 && m.Free(Golem.Position) is var f && m.IsFree(f.X, f.Z, RoomModel.PlayerRadius) && m.Free(m.Start) == m.Start, $"golem {t + 1} : {g.Spec.TotalPoints} points, le joueur est poussé dehors s'il est dessous");
            while (g.Stage < GolemStage.Puddle)
            {
                if (order.Count == 0 || order[^1] != g.Stage) order.Add(g.Stage);
                var now = g.Parts.Where(g.Sensitive).ToList(); ok &= now.Count > 0 && now.All(Aimed);
                var other = g.Parts.FirstOrDefault(l => g.Solid(l) && !g.Sensitive(l));
                if (other != null) { float left = other.Left; room.Work(Tool.Shovel, Balance.Shop[1][5], new AimHit { Hit = true, InReach = true, Lump = other, Asleep = true, Point = other.Center }, 1); asleep |= other.Left < left; }
                now[0].Left = 0; room.Step(.1f); back |= room.Progress < gauge; gauge = room.Progress;
                if (order.Count > 9) break;
            }
            string want = "Shell Limbs " + (t > 1 ? "Clog " : "") + "Trunk" + (t > 2 ? " Heart" : "");
            Check(ok && string.Join(" ", order) == want, $"  étapes : {string.Join(", ", order)}, chaque partie visible et à portée, dos compris");
            Check(!asleep && !back && room.Stains.Count == 1 && Math.Abs(room.Stains[0].Left - g.Spec.PuddlePoints) < 1 && !room.Done && m.IsFree(0, -.4f, .2f), "  une seule partie sensible à la fois, puis la flaque");
            room.Stains[0].Finish(); room.Step(.1f); Check(room.Done && room.Progress == 1, "  la flaque frottée, c'est fini");
        }
        string[] kits = { "2;3;2;0;0;0;0", "4;4;3;0;0;2;0", "5;5;4;1;0;2;0", "6;5;5;2;2;3;1" }; // ce que le joueur simulé possède à ce moment;
        for (int t = 0; t < 4; t++)
        {
            float bought = PlayRoom(new CleaningRoom(RoomModel.For(4), new Golem(t)), Career.Load($"2;0;{t * 5 + 4};0;0;{kits[t]}"), Contract.Normal), bare = PlayRoom(new CleaningRoom(RoomModel.For(4), new Golem(t)), new Career(), Contract.Normal);
            Check(bought > 45 && bought < 210 && bare < 3600, $"golem {t + 1} : {(int)bought / 60}:{(int)bought % 60:00} avec achats, {(int)bare / 60}:{(int)bare % 60:00} avec les outils de départ");
        }
    }

    static void ContractRules()
    {
        // une partie qui avait déjà un équipement avant les contrats
        var c = Career.Load("2;500;2;600;30;2;2;1;0;0;0;0");
        Check(c.Money == 500 && c.Toilet == 2 && c.Advance == 30 && c.LevelOf(Gear.Shovel) == 2 && c.Contract == Contract.Normal && Career.Load(c.Save()).Save() == c.Save(), "contrats : une ancienne sauvegarde continue sans rien perdre");
        Check(new Career().Offers().Length == 0, "contrats : pas avant la toilette 3");
        var o = c.Offers();
        Check(o.Length == 2 && o[0] != o[1] && o.All(k => k != Contract.Normal) && Career.Load(c.Save()).Offers().SequenceEqual(o), "contrats : deux cartes différentes, les mêmes après rechargement");
        Check(!c.Sign(Enum.GetValues<Contract>().First(k => k != Contract.Normal && !o.Contains(k))) && c.Sign(o[1]) && Career.Load(c.Save()).Contract == o[1], "contrats : on ne signe que ce qui est proposé, et la signature est gardée");
        int money = c.Money, extra = (int)MathF.Round(140 * Contracts.Of(o[1]).Bonus / 100f);
        Check(Finish(c, 1) == (110, extra, 0) && c.Money == money + 110 + extra && c.Contract == Contract.Normal, "contrats : le bonus tombe avec la chasse, puis le contrat s'arrête");
        Check(Career.Load(c.Save().Substring(0, c.Save().Length - 2) + "9;0").Toilet == 3, "contrats : un tirage abîmé ne perd pas la partie");

        var seen = new Dictionary<Contract, int>(); bool repeat = false, garage = false;
        for (int seed = 1; seed <= 60; seed++)
        {
            c = new Career(seed); var last = Array.Empty<Contract>();
            while (!c.Finished)
            {
                if (c.HasContracts)
                {
                    o = c.Offers(); repeat |= o.Intersect(last).Any(); garage |= o.Contains(Contract.Garage) && !CanLoseTools(c);
                    foreach (var k in o) seen[k] = seen.GetValueOrDefault(k) + 1;
                    last = o;
                }
                Finish(c, 1); if (seed % 2 == 0) while (c.Goal is Gear g && c.Buy(g)) { }
            }
        }
        Check(!repeat && !garage && seen.Count == 6, "contrats : aucun ne revient deux fois de suite, le garage attend deux outils améliorés, les six sortent (" + string.Join(", ", seen.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}")) + ")");

        c = Career.Load("2;0;12;0;0;3;1;2;1;0;0;0");
        Check(c.InHand(Tool.Brush, Contract.Garage).Power == 14.5f && c.LevelInHand(Tool.Shovel, Contract.Garage) == 1 && c.LevelInHand(Tool.Scraper, Contract.Garage) == 1 && c.LevelInHand(Tool.Plunger, Contract.Garage) == 1, "au garage : un niveau de moins, jamais sous le premier");

        CleaningRoom a = new CleaningRoom(RoomModel.For(17), 17), b = new CleaningRoom(RoomModel.For(17), 17, Contract.Concrete);
        Check(Math.Abs(b.TotalPoints / a.TotalPoints - 1.4f) < .001f && a.Lumps.Zip(b.Lumps).All(p => p.First.Base == p.Second.Base) && a.Stains.Zip(b.Stains).All(p => p.First.Center == p.Second.Center), "caca béton : 40 % plus dur, aux mêmes places");

        b = new CleaningRoom(RoomModel.For(3), 3, Contract.Picky);
        foreach (var l in b.Lumps) l.Left = 0;
        var small = b.Stains.OrderBy(x => x.Total).First();
        foreach (var s in b.Stains) if (s != small) s.Finish();
        Check(b.Progress > .98f && !b.Done, "client maniaque : 98 % ne suffit pas"); small.Finish(); Check(b.Done, "client maniaque : 100 % suffit");

        for (int i = 2; i < 20; i++) Backflow(i);

        // sol savonné : on glisse, moins avec des bottes, sans traverser les meubles
        float Slide(int boots)
        {
            var m = RoomModel.For(4); var walk = new SoapWalk(); var p = new Vector3(-3.5f, 0, -.4f);
            for (int i = 0; i < 90; i++) p = walk.Step(m, p, new Vector3(2.3f, 0, 0), boots, 1 / 60f);
            var stop = p; for (int i = 0; i < 240; i++) p = walk.Step(m, p, Vector3.Zero, boots, 1 / 60f);
            return p.X - stop.X;
        }
        float bare = Slide(0), best = Slide(3);
        Check(bare > .4f && bare < 1.2f && best < bare * .5f, $"sol savonné : {bare:0.00} m de glissade, {best:0.00} m avec les meilleures bottes");
        var room = RoomModel.For(3); var soap = new SoapWalk(); var at = room.Start; var rng = new Rng(8); var dir = Vector3.UnitZ; bool stuck = false;
        for (int i = 0; i < 30000; i++) { if (rng.Next() < .03f) { float t = rng.Next() * 6.28f; dir = new Vector3(MathF.Sin(t), 0, MathF.Cos(t)) * 4.6f; } at = soap.Step(room, at, dir, 0, 1 / 60f); stuck |= !room.IsFree(at.X, at.Z, RoomModel.PlayerRadius - .02f); }
        Check(!stuck, "sol savonné : le joueur ne traverse aucun meuble");
    }

    static bool CanLoseTools(Career c) => new[] { Gear.Brush, Gear.Shovel, Gear.Scraper }.Count(g => c.LevelOf(g) > 1) >= 2;

    static void Backflow(int i)
    {
        var r = new CleaningRoom(RoomModel.For(i), i, Contract.Backflow); var eyes = r.Model.Viewpoints();
        int first = r.Lumps.Count, spat = 0, most = 0, warnings = 0; float gauge = 0; bool back = false, hidden = false; var sw = new System.Diagnostics.Stopwatch(); long slow = 0;
        Check(Math.Abs(r.TotalPoints / Balance.TotalPoints(i) - 1.15f) < .002f, $"toilette {i + 1}, la cuvette refoule : 15 % de points en plus");
        r.Gurgled += _ => warnings++;
        r.Spat += (l, _) => { spat++; hidden |= r.Model.Exposure(eyes, l.Base, l.Normal, l.Radius, false) < Balance.MinExposure || !r.Model.IsFree(l.Base.X, l.Base.Z, l.Radius); };
        void Tick(float s) { for (; s > 0; s -= .1f) { int had = spat; sw.Restart(); r.Step(.1f); most = Math.Max(most, spat - had); slow = Math.Max(slow, sw.ElapsedMilliseconds); back |= r.Progress < gauge - 1e-4f; gauge = r.Progress; } }
        Tick(65); int early = spat;
        foreach (var s in r.Stains) s.Finish(); Tick(5);
        foreach (var l in r.Lumps.Take(r.Lumps.Count - 1).ToArray()) l.Left = 0;
        int rush = spat; Tick(17); rush = spat - rush; // il reste une crotte : deux vagues en 17 s, pas plus
        Tick(120); bool notYet = !r.Done; int total = r.Lumps.Count - first;
        foreach (var l in r.Lumps) l.Left = 0;
        r.Step(.1f);
        Check(early >= 4 && early <= 6 && most <= 3 && rush <= 9 && total <= 25 && warnings >= 3 && notYet && r.Done && !back && !hidden, $"  {total} crottes, {early} après une minute, jamais plus de {most} à la fois, la jauge ne recule pas ({slow} ms au pire)");
    }

    /// <summary>Chaque contrat se finit aussi avec les outils de départ.</summary>
    static void StarterTools()
    {
        foreach (var k in new[] { Contract.Normal, Contract.Concrete, Contract.Backflow, Contract.Picky })
            foreach (int i in new[] { 2, 10 }) { float t = Play(i, new Career(), k); Log($"       toilette {i + 1}, {Contracts.Of(k).Name}, outils de départ : {t / 60:0} min"); }
    }

    /// <summary>Un joueur simulé nettoie les toilettes : il marche, vise et frotte par les mêmes fonctions que le jeu.</summary>
    static void PlayAll(bool buys, int count, Contract? always = Contract.Normal)
    {
        // always : ce contrat à chaque toilette, ou null pour une carte spéciale au hasard
        var pick = new Rng(5);
        float[] design = buys ? new[] { 140f, 155, 190, 235, 280 } : new[] { 140f, 180, 250, 350, 500 };
        var c = new Career(); float total = 0;
        for (int i = 0; i < count; i++)
        {
            Contract k = always ?? (c.HasContracts ? c.Offers()[pick.Int(2)] : Contract.Normal);
            if (!c.HasContracts || k == Contract.Garage && !CanLoseTools(c)) k = Contract.Normal;
            if (!c.Sign(k))
            {
                // carte non tirée ici : on l'écrit dans la sauvegarde, pour jouer ce contrat à chaque fois
                var p = c.Save().Split(';'); p[13] = p[14] = ((int)k).ToString(); p[15] = (1 + (int)k % 6).ToString();
                c = Career.Load(string.Join(";", p));
            }
            if (c.Contract != k) Check(false, "contrat mal signé");
            float t = Play(i, c, k); total += t;
            Finish(c, t);
            var bought = new List<string>();
            // achète ce qui fait gagner le plus de temps sur la toilette suivante
            while (buys && !c.Finished)
            {
                var best = Enum.GetValues<Gear>().Where(c.CanBuy).OrderByDescending(g => Saving(c, g)).Cast<Gear?>().FirstOrDefault();
                if (best == null) break;
                bought.Add(c.Next(best.Value).Name); c.Buy(best.Value);
            }
            string line = $"toilette {i + 1} {(buys ? "avec" : "sans")} achats : {(int)t / 60}:{(int)t % 60:00}", then = bought.Count > 0 ? "  puis achète " + string.Join(", ", bought) : "";
            if (k != Contract.Normal) line += $" [{Contracts.Of(k).Name}]";
            if (i < 5 && always == Contract.Normal) Check(t > design[i] * .7f && t < design[i] * 1.5f, $"{line} (prévu {(int)design[i] / 60}:{(int)design[i] % 60:00}){then}");
            else Check(t > 120 && t < 720, line + then);
        }
        Log($"       total : {total / 60:0.0} min, {c.Money} € en poche");
    }

    /// <summary>Secondes gagnées sur la prochaine toilette avec ce niveau de plus.</summary>
    static float Saving(Career c, Gear g)
    {
        int at = c.Toilet; var n = Balance.Toilets[at]; float stains = n.StainPoints + n.BakedPoints, brush = c.InHand(Tool.Brush).Power;
        if (g == Gear.Boots) return 60 * (Balance.WalkSpeed / c.WalkSpeed - c.Next(g).Power);
        if (g == Gear.Robot) { float now = c.LevelOf(g) > 0 ? c.Current(g).Power : 0; return stains / (brush + now) - stains / (brush + c.Next(g).Power); }
        var t = (Tool)g;
        float work = Enum.GetValues<DirtKind>().Where(k => Balance.ToolFor(k) == t).Sum(k => Balance.IsStain(k) ? n.Count(k) : n.Count(k) * Balance.PointsFor(k, Balance.Hardness(at)));
        float before = c.Owns(t) ? c.InHand(t).Power : c.InHand(Balance.FallbackFor(t)).Power * Balance.WrongToolFactor;
        return work / before - work / c.Next(g).Power;
    }

    static float Play(int toilet, Career c, Contract k = Contract.Normal)
    {
        return PlayRoom(new CleaningRoom(RoomModel.For(toilet), toilet, k), c, k, toilet + 1);
    }

    static float PlayRoom(CleaningRoom room, Career c, Contract k, int number = 0)
    {
        const float Dt = 1 / 30f;
        var pos = room.Model.Start + new Vector3(0, Balance.EyeHeight, 0);
        var eyes = room.Model.Viewpoints();
        float time = 0; int guard = 0;
        var robot = c.LevelOf(Gear.Robot) > 0 ? new Robot(room) : null;
        void Pass(float s) { time += s; for (float u = s; u > 0; u -= Dt) room.Step(Math.Min(u, Dt)); if (robot != null) for (; s > 0; s -= Dt) robot.Step(c.Current(Gear.Robot), Dt); }
        while (!room.Done && guard++ < 3000)
        {
            if (room.Lumps.All(l => l.Gone || room.Golem != null && !room.Golem.Sensitive(l)) && room.Stains.All(s => s.Gone)) { Pass(room.Golem != null ? Dt : 1); continue; } // attend la vague ou l'étape suivante
            // cible la plus proche
            Lump lump = room.Lumps.Where(l => !l.Gone && (room.Golem == null || room.Golem.Sensitive(l))).OrderBy(l => (l.Center - pos).Length()).FirstOrDefault();
            Stain stain = room.Stains.Where(s => !s.Gone).OrderBy(s => (s.Center - pos).Length()).FirstOrDefault();
            bool isLump = lump != null && (stain == null || (lump.Center - pos).Length() < (stain.Center - pos).Length());
            Vector3 target = isLump ? lump.Center : Dirtiest(stain, stain.Center);
            Vector3 normal = isLump ? lump.Normal : stain.Normal;
            // place d'où on l'atteint
            bool Sees(Vector3 e) { var h = room.Aim(e, Vector3.Normalize(target - e), .02f); return h.InReach && (isLump ? h.Lump == lump : (h.Point - target).Length() < .06f || h.Lump != null); }
            var spots = eyes.Prepend(pos).Where(Sees).OrderBy(e => (e - pos).Length()).ToList();
            if ((spots.Count == 0 || guard % 4 == 3) && !isLump)
            {
                // ce coin est caché d'ici : on vise une autre case de la même trace
                foreach (int cell in Enumerable.Range(0, stain.Amount.Length).Where(cell => stain.Amount[cell] > 0 && cell % 7 == guard % 7))
                {
                    target = stain.CellPoint(cell % Stain.Cells + .5f, cell / Stain.Cells + .5f);
                    spots = eyes.Where(Sees).OrderBy(e => (e - pos).Length()).ToList();
                    if (spots.Count > 0) break;
                }
            }
            if (spots.Count == 0) { if (isLump) { lump.Left = 0; Check(false, $"  {lump.Kind} inaccessible en {lump.Base}"); } else { stain.Finish(); Check(false, "  trace inaccessible"); } continue; }
            Pass((spots[0] - pos).Length() / c.WalkSpeed + .6f); // marcher, viser, changer d'outil
            pos = spots[0];
            var point = target; float worked = 0, mark = room.Remaining, idle = 0; room.Release();
            while (worked < (isLump ? 60 : 12) && (isLump ? !lump.Gone : !stain.Gone) && !room.Done)
            {
                if (!isLump)
                {
                    var goal = Dirtiest(stain, point);
                    var step = goal - point; float len = step.Length();
                    if (len > .8f * Dt) step *= .8f * Dt / len;
                    point += step;
                }
                Tool tool = isLump ? c.BestFor(lump.Kind) : Tool.Brush;
                var hit = room.Aim(pos, Vector3.Normalize(point + (isLump ? Vector3.Zero : stain.Right * (MathF.Sin(worked * 18) * .06f)) - pos), c.InHand(Tool.Brush, k).Radius);
                if (hit.Lump != null) tool = c.BestFor(hit.Kind); // un tas cache la trace : on l'enlève d'abord
                room.Work(tool, c.InHand(tool, k), hit, Dt);
                worked += Dt; Pass(Dt);
                if (!hit.InReach) break;
                idle += Dt;
                if (mark - room.Remaining > 1) { mark = room.Remaining; idle = 0; }
                if (idle > 1) break; // rien ne part : ce coin est caché d'ici, on en vise un autre
            }
            if (Environment.GetEnvironmentVariable("SCOOP_LOG") != null) Log($"{number} {(isLump ? lump.Kind.ToString() : "trace")} {target:0.00} {worked:0.0} s, reste {(isLump ? lump.Left : stain.Left):0.0}");
        }
        Check(room.Done, number > 0 ? $"  toilette {number} terminée" : "  golem démonté");
        return time;
    }

    static Vector3 Dirtiest(Stain s, Vector3 near)
    {
        float best = 1e9f; Vector3 at = s.Center;
        for (int y = 0; y < Stain.Cells; y += 2) for (int x = 0; x < Stain.Cells; x += 2)
                if (s.Amount[y * Stain.Cells + x] > 0) { var p = s.CellPoint(x + .5f, y + .5f); float d = (p - near).LengthSquared(); if (d < best) { best = d; at = p; } }
        return at;
    }
}
