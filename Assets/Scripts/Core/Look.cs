using System;
using System.Numerics;

namespace ScoopThePoop.Core
{
    /// <summary>Palette « rétro 1997 » et textures en gros pixels, reprises de la version validée.</summary>
    public static class Look
    {
        public const int Ink = 0xF0E6C8, Night = 0x1D1733, Sun = 0xF0C02C, Hot = 0xF08838;
        public const int PoopDark = 0x2C1204, Poop = 0x7A3A0C, PoopLight = 0xC47A24;
        public const int FogColor = 0x2A2248, Sky = 0xC8CCF0, Ground = 0x6C5068, Lamp = 0xFFE0A0, Mark = 0xFFF04C, Clean = 0xF0E8A0;
        public const float LampDecay = 1.3f, Exposure = 1.15f;

        public static int Color(Skin s)
        {
            switch (s)
            {
                case Skin.Floor: return 0x9A88AC;
                case Skin.Wall: return 0xB4CFBD;
                case Skin.Paint: return 0x7D8CA6;
                case Skin.Ceiling: return 0x9AA0B4;
                case Skin.Ceramic: return 0xF0F0E4;
                case Skin.Seat: return 0xD8CC98;
                case Skin.Metal: return 0xAAB2C4;
                case Skin.Water: return 0x4CB09C;
                case Skin.Glass: return 0xA4CCDC;
                case Skin.Paper: return 0xF0ECDC;
                case Skin.Yellow: return 0xF0C02C;
                case Skin.Blue: return 0x4C74D4;
                case Skin.Dark: return 0x28243C;
                case Skin.Door: return 0x6C5C98;
                case Skin.Glove: return 0xF08838;
                case Skin.Bristle: return 0xC4DC3C;
                case Skin.Rust: return 0xA8603C;
                case Skin.Wood: return 0xA06C3C;
                case Skin.Bottle: return 0x2C7C48;
                case Skin.Partition: return 0x8CA8C8;
                case Skin.Cabin: return 0x3C78C0;
                case Skin.Sticky: return 0x4C5410;
                case Skin.Crust: return 0xC0A070;
                case Skin.Clog: return 0x5C3C1C;
                case Skin.Fossil: return 0x9CA4AC;
                default: return Poop;
            }
        }

        /// <summary>Matière d'une saleté en volume.</summary>
        public static Skin SkinOf(DirtKind k)
        {
            switch (k)
            {
                case DirtKind.Sticky: return Skin.Sticky;
                case DirtKind.Crust: return Skin.Crust;
                case DirtKind.Clog: return Skin.Clog;
                case DirtKind.Fossil: return Skin.Fossil;
                default: return Skin.Soft;
            }
        }

        /// <summary>Vrai si cette matière change d'une salle à l'autre.</summary>
        public static bool Themed(Skin s) => s == Skin.Floor || s == Skin.Wall || s == Skin.Paint || s == Skin.Ceiling || s == Skin.Seat;

        static PixelImage Themed(Skin s, RoomKind room)
        {
            int[] specks = { 0x000000, 0xFFFFFF, 0x402008 };
            switch (room)
            {
                case RoomKind.Cafe:
                    if (s == Skin.Floor) return Tiles(0xC8A078, 0x7C4838, 4, 21);
                    if (s == Skin.Wall) return Tiles(0x3C8060, 0x347054, 6, 22);
                    if (s == Skin.Paint) return Worn(0xD8C090, 23, 160, specks);
                    if (s == Skin.Seat) return Worn(0x8C5430, 24, 120, specks);
                    return Worn(0xB8A078, 25, 120, specks);
                case RoomKind.Station:
                    if (s == Skin.Floor) return Tiles(0x8C94A0, 0x747C8C, 3, 31);
                    if (s == Skin.Wall) return Tiles(0xD0D4CC, 0xB8C0BC, 5, 32, 6);
                    if (s == Skin.Paint) return Worn(0xA85040, 33, 200, specks);
                    if (s == Skin.Seat) return Worn(0xE0DCC8, 34, 160, specks);
                    return Worn(0x8C949C, 35, 160, specks);
                case RoomKind.Gym:
                    if (s == Skin.Floor) return Tiles(0x6484B4, 0x5474A4, 4, 41);
                    if (s == Skin.Wall) return Tiles(0xECF0F4, 0xD4E0EC, 6, 42);
                    if (s == Skin.Paint) return Worn(0x5C90D0, 43, 120, specks);
                    if (s == Skin.Seat) return Worn(0xF0A030, 44, 80, specks);
                    return Worn(0xC0CCD8, 45, 100, specks);
                case RoomKind.Festival:
                    if (s == Skin.Floor) return Grass();
                    if (s == Skin.Wall) return Fence();
                    if (s == Skin.Ceiling || s == Skin.Paint) return NightSky();
                    return Worn(0xD8CC98, 54, 120, specks);
                default: return null;
            }
        }

        static PixelImage Grass()
        {
            var p = new PixelImage(64, 64);
            var r = new Rng(51);
            p.Fill(0x5C8C44);
            for (int i = 0; i < 7; i++) p.Ellipse(8 + r.Int(48), 8 + r.Int(48), 4 + r.Int(7), 3 + r.Int(5), 0x7C6444);
            p.Speckle(r, 900, new[] { 0x3C6C2C, 0x84B05C, 0x4C3C28 }, .7f);
            return p;
        }

        static PixelImage Fence()
        {
            var p = new PixelImage(64, 64);
            var r = new Rng(52);
            for (int i = 0; i < 6; i++)
            {
                int x = i * 64 / 6;
                p.Rect(x, 0, 64 / 6 + 1, 64, i % 2 == 0 ? 0xA87C4C : 0x986C40);
                p.Rect(x, 0, 1, 64, 0x3C2818);
            }
            p.Rect(0, 12, 64, 1, 0x6C4828); p.Rect(0, 44, 64, 1, 0x6C4828);
            p.Speckle(r, 400, new[] { 0x3C2818, 0xD0A870 }, .4f);
            return p;
        }

        static PixelImage NightSky()
        {
            var p = new PixelImage(64, 64);
            var r = new Rng(53);
            p.Fill(0x342C68);
            for (int i = 0; i < 26; i++) p.Set(r.Int(64), r.Int(64), i % 3 == 0 ? 0xFFF0B0 : 0xB0B0E8);
            return p;
        }

        public static PixelImage Texture(Skin s, RoomKind room = RoomKind.Nook)
        {
            if (Themed(s)) { var themed = Themed(s, room); if (themed != null) return themed; }
            switch (s)
            {
                case Skin.Floor: return Tiles(0x9A88AC, 0x7F6E96, 4, 11);
                case Skin.Wall: return Tiles(0xB4CFBD, 0xA1BFAD, 6, 12);
                case Skin.Poster: return Poster();
                case Skin.Slippery: return Slippery();
                case Skin.Sticky: return Worn(Color(s), 41, 220, new[] { 0x1C2004, 0x98A030, 0x7A3A0C });
                case Skin.Crust: return Worn(Color(s), 43, 420, new[] { 0x58381C, 0xF0E0B0, 0x7C5830 }, .7f);
                case Skin.Clog: return Soaked();
                case Skin.Fossil: return Cracked();
                default: return Worn(Color(s), 7 * (int)s + 3, 160, new[] { 0x000000, 0xFFFFFF, 0x402008 });
            }
        }

        static PixelImage Worn(int color, int seed, int n, int[] specks, float alpha = .22f)
        {
            var p = new PixelImage(32, 32);
            p.Fill(color);
            p.Speckle(new Rng(seed), n, specks, alpha);
            return p;
        }

        static PixelImage Soaked()
        {
            // des lambeaux de papier pris dans la masse
            var p = new PixelImage(32, 32);
            var r = new Rng(48);
            p.Fill(Color(Skin.Clog));
            for (int i = 0; i < 9; i++) { int x = r.Int(26), y = r.Int(26), w = 3 + r.Int(5), h = 2 + r.Int(4); p.Rect(x, y - 1, w, h, 0x2C1806); p.Rect(x, y, w, h, i % 3 == 0 ? 0xC8B890 : 0xE8E0CC); }
            p.Speckle(r, 220, new[] { 0x1C0C04, 0x8C6030, 0x5C6C28 }, .45f);
            return p;
        }

        static PixelImage Cracked()
        {
            var p = Worn(Color(Skin.Fossil), 61, 260, new[] { 0x5C646C, 0xD0D8DC, 0x7C7060 }, .5f);
            var r = new Rng(62);
            for (int i = 0; i < 7; i++)
                for (int x = r.Int(32), y = r.Int(32), side = r.Int(2) * 2 - 1, k = 0; k < 14; k++) { p.Set(x & 31, y & 31, 0x2C3038); if (r.Next() < .6f) x += side; else y++; }
            return p;
        }

        static PixelImage Tiles(int a, int b, int n, int seed, int broken = 0)
        {
            const int S = 64;
            var p = new PixelImage(S, S);
            p.Fill(0x2C2838);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int x0 = x * S / n, y0 = y * S / n;
                    p.Rect(x0, y0, (x + 1) * S / n - x0 - 1, (y + 1) * S / n - y0 - 1, (x + y) % 2 == 0 ? a : b);
                }
            var r = new Rng(seed);
            p.Speckle(r, 500, new[] { 0x000000, 0xFFFFFF, 0x503018 }, .25f);
            for (int i = 0; i < broken; i++) // fêlures
                for (int x = r.Int(S), y = r.Int(S), k = 0; k < 9; k++) { p.Set(x, y, 0x3C4048); x += r.Int(3) - 1; y--; }
            return p;
        }

        static PixelImage Poster()
        {
            var p = new PixelImage(48, 64);
            p.Fill(0xC8B878);
            string[] lines = { "MERCI DE", "LAISSER", "CET ENDROIT", "PROPRE" };
            for (int i = 0; i < 4; i++) p.Text(lines[i], 24, 60 - i * 8, Night);
            p.Ellipse(24, 14, 10, 10, Night);
            p.Rect(20, 16, 2, 3, 0xC8B878); p.Rect(26, 16, 2, 3, 0xC8B878);
            p.Rect(19, 10, 10, 2, 0xC8B878); p.Rect(18, 11, 2, 2, 0xC8B878); p.Rect(28, 11, 2, 2, 0xC8B878);
            return p;
        }

        static PixelImage Slippery()
        {
            var p = new PixelImage(40, 80);
            p.Fill(0xF0C02C);
            p.Text("SOL", 20, 76, 0x28243C, 2);
            p.Text("GLISSANT", 20, 62, 0x28243C);
            for (int y = 0; y < 32; y++) p.Rect(20 - (32 - y) / 2, 12 + y, 32 - y, 1, 0x28243C);
            p.Rect(19, 22, 3, 12, 0xF0C02C); p.Rect(19, 17, 3, 3, 0xF0C02C);
            return p;
        }

        /// <summary>Éclaboussure : une grosse tache, des gouttes autour, des coulures si elle est au mur. baked : incrustée, plus sombre et luisante.</summary>
        public static PixelImage Splat(int seed, bool drips, bool baked = false)
        {
            const int S = Stain.Cells;
            var p = new PixelImage(S, S);
            var r = new Rng(seed);
            var blobs = new System.Collections.Generic.List<Vector4>();
            void B(float x, float y, float a, float b) => blobs.Add(new Vector4(x * S, (1 - y) * S, a * S, b * S));
            float cy = drips ? .36f : .5f;
            B(.5f, cy, .19f, .17f);
            int n = 9 + r.Int(5);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 6.28f + r.Next() * .5f, d = .15f + r.Next() * .11f, k = .055f + r.Next() * .065f;
                B(.5f + MathF.Cos(a) * d, cy + MathF.Sin(a) * d * .85f, k, k);
            }
            for (int i = 0; i < 13; i++)
            {
                float a = r.Next() * 6.28f, d = .28f + r.Next() * .1f, k = .012f + r.Next() * .022f;
                B(.5f + MathF.Cos(a) * d, cy + MathF.Sin(a) * d * .9f, k, k);
            }
            if (drips)
                for (int i = 0; i < 5; i++)
                {
                    float x = .32f + r.Next() * .36f, l = .14f + r.Next() * .3f;
                    for (int k = 0; k < 24; k++) B(x, cy + .08f + l * k / 24, .019f + (k > 20 ? .009f : 0), .019f);
                }
            foreach (var b in blobs) p.Ellipse(b.X, b.Y, b.Z + 1.4f, b.W + 1.4f, baked ? 0x080408 : PoopDark);
            foreach (var b in blobs) p.Ellipse(b.X, b.Y, b.Z, b.W, baked ? 0x34180C : Poop);
            foreach (var b in blobs) if (b.Z > 2.4f) p.Ellipse(b.X - 1.2f, b.Y + 1.2f, b.Z * .5f, b.W * .5f, baked ? 0x5C2C14 : PoopLight);
            if (baked) // reflets de vernis
                foreach (var b in blobs) if (b.Z > 3.2f) { p.Rect((int)(b.X - b.Z * .45f), (int)(b.Y + b.W * .4f), 3, 1, 0xF0E0D0); p.Rect((int)(b.X - b.Z * .45f), (int)(b.Y + b.W * .4f) - 1, 1, 1, 0xF0E0D0); }
            p.Rect((int)(S * .42f), (int)(S * (1 - cy + .07f)), 4, 2, 0xFFD890);
            return p;
        }

        /// <summary>Mesh d'une saleté en volume, posé à l'origine, le haut vers +Y.</summary>
        public static MeshData Lump(DirtKind kind, float r, int seed)
        {
            var s = new Shapes(kind == DirtKind.Crust ? 7 : 6);
            var rng = new Rng(seed);
            if (kind == DirtKind.Crust)
            {
                s.Lathe(Skin.Crust, Shapes.At(0, 0, 0, 0, rng.Next() * 6f, 0, 1, 1, .8f), r, 0, r * .92f, r * .16f, r * .5f, r * .26f, 0, r * .2f);
                for (int i = 0; i < 4; i++)
                {
                    float a = rng.Next() * 6.28f, k = r * rng.Range(.22f, .36f), d = r * rng.Range(.35f, .85f);
                    s.Lathe(Skin.Crust, Shapes.At(MathF.Cos(a) * d, r * .08f, MathF.Sin(a) * d, 0, a), k, 0, k * .7f, k * .7f, 0, k * .8f);
                }
                return s.Meshes[0];
            }
            if (kind == DirtKind.Clog)
            {
                // un gros paquet, du papier trempé qui dépasse
                s.Lathe(Skin.Clog, Shapes.At(0, 0, 0, 0, rng.Next() * 6f), r * 1.15f, 0, r * 1.25f, r * .45f, r * .8f, r * .95f, 0, r * 1.1f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.26f + rng.Next(), k = r * rng.Range(.3f, .45f), d = r * rng.Range(.35f, .7f);
                    s.Sphere(Skin.Clog, k, Shapes.At(MathF.Cos(a) * d, r * rng.Range(.75f, 1.05f), MathF.Sin(a) * d, 0, a), 3);
                }
                return s.Meshes[0];
            }
            Skin skin = SkinOf(kind);
            float squash = kind == DirtKind.Sticky ? .72f : 1f;
            s.Tube(skin, t =>
            {
                float k = MathF.Pow(1 - t, .8f), a = t * 6.283f * 3.1f + seed, q = r * .72f * k;
                float e = Math.Max(0, 1 - Math.Min(t, 1 - t) / .06f), cap = MathF.Sqrt(Math.Max(0, 1 - e * e));
                return new Vector4(MathF.Cos(a) * q, (r * .3f + t * r * 1.45f) * squash, MathF.Sin(a) * q, r * (.4f * k + .05f) * Math.Min(1, cap + .02f));
            }, kind == DirtKind.Fossil ? 15 : 26, kind == DirtKind.Fossil ? 4 : 6, Matrix4x4.Identity);
            if (kind == DirtKind.Fossil) // éclats tombés autour
                for (int i = 0; i < 4; i++) { float a = i * 1.57f + rng.Next(), k = r * rng.Range(.14f, .24f); s.Box(skin, k, k * .7f, k, Shapes.At(MathF.Cos(a) * r * 1.05f, k * .3f, MathF.Sin(a) * r * 1.05f, 0, a)); }
            if (kind == DirtKind.Sticky) // flaque gluante autour du tas
                s.Lathe(skin, Shapes.At(0, 0, 0, 0, rng.Next() * 6f, 0, 1, 1, .85f), r * 1.35f, 0, r * 1.2f, r * .12f, 0, r * .16f);
            return s.Meshes[0];
        }

        // ---------- le golem ----------
        public const float GolemLayerHalf = .2f, GolemEyeGap = .1f;

        /// <summary>Un morceau du golem, centré à l'origine, le haut vers +Y. À chaque tournée il change de mine.</summary>
        public static Shapes GolemPiece(GolemPart part, int tour, float r, int seed)
        {
            var s = new Shapes(10);
            var rng = new Rng(seed + tour * 13);
            Skin skin = tour == 3 ? Skin.Fossil : Skin.Soft, other = tour == 0 ? Skin.Soft : tour == 1 ? Skin.Sticky : tour == 2 ? Skin.Clog : Skin.Crust;
            // un boudin qui fait le tour, comme une crotte bien roulée
            void Coil(float y, float ring, float thick, float turn) => s.Tube(skin, t =>
            {
                float a = t * 6.283f + turn;
                return new Vector4(MathF.Cos(a) * ring, y + (t - .5f) * thick * .7f, MathF.Sin(a) * ring, thick * (t < .02f || t > .98f ? .5f : 1));
            }, 16, 6, Matrix4x4.Identity);
            void Bump(Skin k, float a, float y, float d, float size) => s.Sphere(k, size, Shapes.At(MathF.Cos(a) * d, y, MathF.Sin(a) * d, 0, a), 3);
            switch (part)
            {
                case GolemPart.Plate: s.Meshes.Add(Lump(DirtKind.Crust, r, seed)); return s;
                case GolemPart.Clog: s.Meshes.Add(Lump(DirtKind.Clog, r, seed)); return s;
                case GolemPart.Heart: s.Lathe(Skin.Fossil, Matrix4x4.Identity, 0, -r, r * .8f, -r * .75f, r, 0, r * .75f, r * .7f, 0, r * .95f); for (int i = 0; i < 5; i++) Bump(Skin.Fossil, i * 1.26f, r * (.2f - i % 2 * .5f), r * .8f, r * .3f); return s;
                case GolemPart.Head:
                    s.Sphere(skin, r * .96f, Matrix4x4.Identity, 5);
                    s.Tube(skin, t => new Vector4(MathF.Cos(t * 11) * r * .55f * (1 - t), r * (.6f + t * .75f), MathF.Sin(t * 11) * r * .55f * (1 - t), r * (.34f * (1 - t) + .04f)), 16, 6, Matrix4x4.Identity); // la mèche
                    if (tour > 0) for (int i = 0; i < 3; i++) Bump(other, .3f + i * 1.25f, -r * .3f + i * r * .3f, r * .78f, r * .26f);
                    return s;
                case GolemPart.ArmLeft: case GolemPart.ArmRight:
                    {
                        float side = part == GolemPart.ArmLeft ? -1 : 1;
                        s.Tube(skin, t => new Vector4(side * (-.2f + MathF.Sin(t * 2.6f) * .24f), .3f - t * .52f, 0, .095f + t * .035f), 7, 7, Matrix4x4.Identity);
                        s.Sphere(skin, .15f, Shapes.At(-side * .03f, -.24f, 0));
                        for (int i = 0; i < 3; i++) s.Sphere(other, .055f, Shapes.At(side * (-.12f + i * .09f), -.36f, 0), 3); // doigts
                        return s;
                    }
                default:
                    {
                        const float H = GolemLayerHalf;
                        s.Lathe(skin, Matrix4x4.Identity, 0, -H, r * .72f, -H, r * .9f, -H * .3f, r * .86f, H * .5f, r * .62f, H, 0, H);
                        Coil(-H * .35f, r * .8f, r * .2f, seed); Coil(H * .45f, r * .72f, r * .2f, seed + 2);
                        if (tour > 0) for (int i = 0; i < 5; i++) Bump(other, i * 1.26f + rng.Next(), rng.Range(-.12f, .14f), r * .86f, r * rng.Range(.16f, .26f));
                        if (part == GolemPart.LayerBottom) // jambes courtes et gros pieds
                            for (int i = -1; i < 2; i += 2)
                            {
                                s.Cylinder(skin, .17f, .15f, .34f, Shapes.At(i * .2f, -.32f, 0));
                                s.Lathe(skin, Shapes.At(i * .22f, -.52f, .06f, 0, 0, 0, 1, 1, 1.35f), 0, 0, .18f, 0, .18f, .06f, .1f, .13f, 0, .14f);
                            }
                        return s;
                    }
            }
        }

        // le visage regarde vers +Z dans Unity ; les formes se posent en Z négatif ici
        public static Shapes GolemFace() { var s = new Shapes(8); for (int i = -1; i < 2; i += 2) s.Sphere(Skin.Paper, .075f, Shapes.At(i * GolemEyeGap, .05f, .015f, 0, 0, 0, 1, 1.15f, .8f)); return s; }
        public static Shapes GolemPupil() { var s = new Shapes(6); s.Sphere(Skin.Dark, .034f, Shapes.At(0, 0, -.015f, 0, 0, 0, 1, 1.2f, .7f), 3); return s; }
        public static Shapes GolemBrow() { var s = new Shapes(4); s.Box(Skin.Dark, .14f, .035f, .04f, Matrix4x4.Identity); return s; }
        public static Shapes GolemMouth() { var s = new Shapes(8); s.Sphere(Skin.Dark, .05f, Shapes.At(0, -.1f, .01f, 0, 0, 0, 1.6f, .6f, .7f)); return s; }

        /// <summary>Le robot : une soucoupe à brosses, posée à l'origine, le haut vers +Y.</summary>
        public static Shapes RobotModel(int level)
        {
            var s = new Shapes(8);
            Skin body = level == 0 ? Skin.Blue : level == 1 ? Skin.Yellow : Skin.Glove;
            float r = .1f + level * .015f;
            s.Lathe(body, Matrix4x4.Identity, 0, 0, r * .8f, 0, r, .03f, r * .75f, .07f, 0, .085f);
            s.Sphere(Skin.Glass, .035f, Shapes.At(0, .085f, 0));
            s.Sphere(Skin.Dark, .012f, Shapes.At(0, .1f, .03f), 3);
            for (int i = 0; i < 6; i++) { float a = i * 1.047f; s.Box(Skin.Bristle, .03f, .05f, .03f, Shapes.At(MathF.Cos(a) * r * .6f, -.025f, MathF.Sin(a) * r * .6f)); }
            for (int i = 0; i <= level; i++) { float x = (i - level / 2f) * .05f; s.Cylinder(Skin.Metal, .004f, .004f, .07f, Shapes.At(x, .11f, -.03f)); s.Sphere(Skin.Glove, .01f, Shapes.At(x, .15f, -.03f), 3); }
            return s;
        }

        /// <summary>Outil tenu par la main gantée. L'origine est le point de contact, le joueur est du côté -Z.</summary>
        public static Shapes ToolModel(Tool tool, int level)
        {
            var s = new Shapes(6);
            Matrix4x4 At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) => Shapes.At(x, y, z, rx, ry, rz);
            float w = level < 3 ? 1f + level * .3f : 1.6f + (level - 2) * .12f; // plus gros à chaque niveau, sans boucher la vue
            Skin[] paints = { Skin.Rust, Skin.Blue, Skin.Yellow, Skin.Metal, Skin.Glove, Skin.Paper };
            Skin body = paints[level];
            s.Group = Matrix4x4.CreateScale(1.55f, 1.55f, 1.1f);
            if (tool == Tool.Brush)
            {
                s.Box(body, .13f * w, .045f * w, .03f, At(0, .04f, .06f));
                Skin[] hair = { Skin.Bristle, Skin.Bristle, Skin.Dark, Skin.Blue, Skin.Dark, Skin.Glass };
                for (int i = 0; i < 5; i++) s.Box(hair[level], .022f * w, .085f * w, .05f, At((-.056f + i * .028f) * w, .04f, .022f));
                s.Box(body, .03f, .04f, .1f, At(0, .02f, .1f));
                if (level > 3) for (int i = -1; i < 2; i += 2) s.Cylinder(level == 4 ? Skin.Metal : Skin.Glove, .02f, .02f, .06f, At(i * .05f, .085f, .085f, 1.57f)); // moteurs
            }
            else if (tool == Tool.Shovel)
            {
                if (level > 2) w = 1.3f + (level - 3) * .06f; // au-delà, la pelle cacherait la crotte
                s.Box(body, .16f * w, .13f * w, .012f, At(0, .0f, .02f, .35f));
                s.Box(body, .012f, .13f * w, .045f, At(-.08f * w, .0f, .04f, .35f)); s.Box(body, .012f, .13f * w, .045f, At(.08f * w, .0f, .04f, .35f));
                s.Cylinder(Skin.Metal, .012f, .012f, .14f, At(0, 0, .09f, 1.2f));
                if (level == 2) for (int i = 0; i < 4; i++) s.Cylinder(Skin.Metal, .024f, .024f, .008f, At(0, 0, .055f + i * .016f, 1.57f));
                if (level == 4) for (int i = 0; i < 3; i++) s.Box(Skin.Yellow, .2f, .01f, .006f, At(0, -.06f + i * .055f, .032f - i * .018f, .35f)); // résistances
                if (level == 5) for (int i = -1; i < 2; i += 2) s.Cylinder(Skin.Glove, .018f, .03f, .09f, At(i * .075f, .02f, .09f, -1.57f)); // réacteurs
            }
            else if (tool == Tool.Plunger)
            {
                s.Lathe(level == 0 ? Skin.Rust : Skin.Blue, At(0, 0, 0, 1.57f), 0, .015f, .07f, 0, .066f, .035f, .03f, .06f, 0, .066f);
                s.Cylinder(level == 0 ? Skin.Wood : Skin.Metal, .012f, .012f, .2f, At(0, 0, .15f, 1.57f));
                if (level > 0) { s.Cylinder(Skin.Yellow, .03f, .03f, .07f, At(0, 0, .11f, 1.57f)); s.Box(Skin.Dark, .1f, .018f, .018f, At(0, 0, .2f)); }
            }
            else if (tool == Tool.Chisel)
            {
                if (level == 0)
                {
                    // penché vers le haut pour dépasser du gant
                    s.Cylinder(Skin.Metal, .013f, .006f, .1f, At(0, .041f, .028f, .6f)); s.Cylinder(Skin.Wood, .022f, .018f, .07f, At(0, .11f, .075f, .6f)); s.Cylinder(Skin.Metal, .026f, .026f, .012f, At(0, .144f, .098f, .6f));
                }
                else { s.Cylinder(Skin.Metal, .016f, .004f, .1f, At(0, 0, .05f, 1.57f)); s.Box(Skin.Yellow, .075f, .08f, .1f, At(0, .005f, .14f)); s.Box(Skin.Dark, .16f, .02f, .02f, At(0, .03f, .17f)); s.Cylinder(Skin.Dark, .024f, .024f, .02f, At(0, 0, .085f, 1.57f)); }
            }
            else if (level != 2)
            {
                s.Box(level == 0 ? Skin.Rust : Skin.Metal, .11f * w, .1f, .008f, At(0, .06f, .03f, .35f));
                s.Box(level == 0 ? Skin.Dark : level == 1 ? Skin.Blue : body == Skin.Metal ? Skin.Wood : body, .035f, .035f, .11f, At(0, 0, .08f));
                if (level > 3)
                {
                    s.Box(body, .1f, .06f, .05f, At(0, .045f, .07f)); // moteur de la ponceuse
                    s.Cylinder(Skin.Dark, .024f, .024f, .02f, At(0, .045f, .1f, 1.57f));
                }
            }
            else
            {
                s.Cylinder(Skin.Metal, .016f, .022f, .13f, At(0, .03f, .05f, 1.57f));
                s.Box(Skin.Yellow, .055f, .07f, .1f, At(0, .03f, .13f));
                s.Cylinder(Skin.Blue, .035f, .035f, .1f, At(0, .1f, .13f));
                s.Sphere(Skin.Paper, .03f, At(0, .03f, 0));
            }
            // main et bras
            s.Group = Matrix4x4.Identity;
            s.Sphere(Skin.Glove, .05f, Shapes.At(.008f, -.015f, .1f, 0, 0, 0, 1.05f, .95f, .75f));
            for (int i = 0; i < 4; i++)
            {
                float x = -.042f + i * .028f, l = i == 0 || i == 3 ? .06f : .072f;
                s.Tube(Skin.Glove, t => new Vector4(x, -.02f + t * l, .1f + MathF.Sin(t * 2.6f) * .016f - t * .008f, t > .95f ? .004f : .0145f), 4, 5, Matrix4x4.Identity);
            }
            s.Tube(Skin.Glove, t => new Vector4(-.03f - t * .055f, -.03f + t * .04f, .1f - t * .01f, t > .95f ? .004f : .017f), 4, 5, Matrix4x4.Identity);
            s.Tube(Skin.Glove, t => new Vector4(.012f + t * .34f, -.03f - t, .115f + t * 1.25f, .032f + Math.Min(t, .4f) * .03f), 6, 6, Matrix4x4.Identity);
            return s;
        }
    }
}
