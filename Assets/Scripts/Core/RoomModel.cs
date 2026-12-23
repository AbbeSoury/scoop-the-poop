using System;
using System.Collections.Generic;
using System.Numerics;

namespace ScoopThePoop.Core
{
    /// <summary>Rectangle sur lequel une trace ou une croûte peut se poser.</summary>
    public sealed class Surface
    {
        public Vector3 Origin, Right, Up, Normal; // Origin = coin bas gauche, vu de face
        public float Width, Height, Weight;
        /// <summary>De combien une trace peut dépasser en haut : 0 pour une cloison.</summary>
        public float Headroom;
        public bool Vertical => Math.Abs(Normal.Y) < .5f;
        public Vector3 Point(float x, float y, float lift = 0) => Origin + Right * x + Up * y + Normal * lift;
    }

    public enum RoomKind { Nook, Cafe, Station, Gym, Festival }
    public enum Side { Back, Left, Right, Front }

    /// <summary>Une salle : décor, obstacles, lumière et surfaces salissables. Mètres, repère de Unity.</summary>
    public sealed class RoomModel
    {
        public const float PlayerRadius = .22f;
        const float Thick = .06f; // épaisseur des cloisons

        public readonly RoomKind Kind;
        static readonly string[] names = { "Le petit coin", "Le café du coin", "La station-service", "La salle de sport", "Le festival" };
        public static string NameOf(int toilet) => names[toilet % names.Length];
        public string Name => names[(int)Kind];
        public string Idea;
        public readonly float HalfWidth, Back, Front, Height;
        public Vector3 Start;
        public float StartYaw;
        public readonly List<MeshData> Meshes;
        public readonly List<Surface> Surfaces = new List<Surface>();
        /// <summary>Obstacles au sol : x min, z min, x max, z max.</summary>
        public readonly List<Vector4> Obstacles = new List<Vector4>();
        /// <summary>Endroits où une crotte tient sur le mobilier : position et rayon.</summary>
        public readonly List<Vector4> Perches = new List<Vector4>();
        /// <summary>Fonds de cuvette et d'urinoir qui peuvent se boucher : position et rayon.</summary>
        public readonly List<Vector4> Bowls = new List<Vector4>();
        /// <summary>Boutons de chasse d'eau, un par cuvette. N'importe lequel termine le chantier.</summary>
        public readonly List<Vector3> FlushButtons = new List<Vector3>();
        /// <summary>Cabines dont la propreté s'affiche à part : x min, z min, x max, z max.</summary>
        public readonly List<(string name, Vector4 area)> Zones = new List<(string, Vector4)>();
        readonly List<(Vector3 min, Vector3 max)> tanks = new List<(Vector3, Vector3)>();

        // lumière
        public Vector3 LampA, LampB;
        public int LampColor = Look.Lamp;
        public float LampPower = 9f, LampPowerB = 5.4f, LampRange = 7.5f, Ambient = 2.3f, FogStart = 3.2f, FogEnd = 9f;
        public bool Flicker;

        readonly Shapes s = new Shapes();
        const float Pi2 = MathF.PI / 2;

        public static RoomModel For(int toilet) => new RoomModel((RoomKind)(toilet % names.Length));

        public RoomModel(RoomKind kind)
        {
            Kind = kind;
            switch (kind)
            {
                case RoomKind.Cafe: (HalfWidth, Back, Front, Height) = (1.5f, 3.25f, -3.25f, 2.6f); Cafe(); break;
                case RoomKind.Station: (HalfWidth, Back, Front, Height) = (2.5f, 2.5f, -2.5f, 3f); Station(); break;
                case RoomKind.Gym: (HalfWidth, Back, Front, Height) = (3.5f, 2.5f, -2.5f, 2.8f); Gym(); break;
                case RoomKind.Festival: (HalfWidth, Back, Front, Height) = (4.5f, 2.5f, -2.5f, 4.2f); Festival(); break;
                default: (HalfWidth, Back, Front, Height) = (2f, 1.6f, -3f, 2.75f); Nook(); break;
            }
            Meshes = s.Meshes;
        }

        // ---------- les cinq salles ----------
        void Nook()
        {
            Idea = "";
            LampA = new Vector3(.2f, 2.3f, .15f); LampB = new Vector3(0, 2.4f, -1.9f);
            Start = new Vector3(.2f, 0, -1.3f);
            Shell(5, 4, 3, 3, 1.5f);
            Toilet(Side.Back, -.5f);
            Sink(Side.Back, 1.02f, true);
            Poster(Side.Back, .27f, 1.72f);
            Paper(Side.Back, -1.13f);
            Bucket(-1.5f, .78f); Obstacles[Obstacles.Count - 1] = new Vector4(-HalfWidth, .60f, -1.32f, Back); // le coin derrière le seau est condamné
            WetSign(1.62f, .72f);
            Door(Side.Front, 0);
            CeilingLight(.2f, .2f); CeilingLight(0, -1.9f);
        }

        void Cafe()
        {
            Idea = "Un long couloir : regarde bien les murs";
            LampA = new Vector3(0, 2.2f, 1.5f); LampB = new Vector3(0, 2.2f, -1.6f); LampColor = 0xFFC070; LampPowerB = 8f;
            Start = new Vector3(0, 0, -2.6f);
            Shell(2, 1, 3.5f, 3.5f, 0);
            Toilet(Side.Back, -.35f);
            Paper(Side.Back, -1.05f);
            Sink(Side.Right, -.2f, true);
            // porte-manteau
            Place(Side.Left, .4f);
            s.Box(Skin.Wood, .9f, .1f, .03f, L(0, 1.78f, .02f));
            for (int i = 0; i < 4; i++) s.Cylinder(Skin.Metal, .012f, .012f, .1f, L(-.33f + i * .22f, 1.78f, .07f, 1.2f));
            s.Box(Skin.Blue, .3f, .62f, .1f, L(-.33f, 1.46f, .09f)); // un tablier oublié
            s.NewObject();
            // caisses de bouteilles, qui resserrent le couloir
            foreach (float z in new[] { -.9f, -.35f })
            {
                Place(Side.Left, z);
                s.Box(Skin.Wood, .5f, .3f, .36f, L(0, .15f, .22f));
                for (int i = 0; i < 6; i++) s.Lathe(Skin.Bottle, L(-.16f + i % 3 * .16f, .28f, .13f + i / 3 * .18f), .045f, 0, .045f, .16f, .016f, .24f, .016f, .32f, 0, .32f);
                Solid(-.27f, .27f, 0, .42f);
                s.NewObject();
            }
            Poster(Side.Left, -1.6f, 1.75f); Poster(Side.Right, 1.6f, 1.75f);
            Door(Side.Front, 0);
            CeilingLight(0, 1.5f); CeilingLight(0, -1.6f);
        }

        void Station()
        {
            Idea = "Un grand sol à parcourir, et trois urinoirs";
            LampA = new Vector3(-1f, 2.6f, 1f); LampB = new Vector3(1f, 2.6f, -1.2f); LampColor = 0xC8F0FF; LampPower = 10; LampPowerB = 9; LampRange = 8; FogStart = 4; FogEnd = 11; Flicker = true;
            Start = new Vector3(0, 0, -1.8f);
            Shell(12, 2, 2, 2, 2);
            Toilet(Side.Back, -1.85f);
            Paper(Side.Left, 1.75f);
            Partition(-1.15f, Back - 1.5f, Back, 1.2f, .5f);
            for (int i = 0; i < 3; i++) Urinal(Side.Right, 1.3f - i * .95f);
            Sink(Side.Back, .9f, true);
            // distributeur de papier
            Place(Side.Back, 1.75f);
            s.Box(Skin.Metal, .34f, .42f, .14f, L(0, 1.45f, .07f)); s.Box(Skin.Paper, .24f, .1f, .01f, L(0, 1.2f, .08f));
            s.NewObject();
            // bidons d'huile
            Place(Side.Left, -1.95f);
            s.Cylinder(Skin.Blue, .24f, .24f, .72f, L(0, .36f, .28f)); s.Cylinder(Skin.Metal, .25f, .25f, .03f, L(0, .5f, .28f)); s.Cylinder(Skin.Metal, .25f, .25f, .03f, L(0, .22f, .28f));
            Solid(-.55f, .3f, 0, .54f);
            s.NewObject();
            WetSign(.2f, .9f);
            Poster(Side.Left, .2f, 1.8f);
            Door(Side.Front, 0);
            CeilingLight(-1, 1); CeilingLight(1, -1.2f);
        }

        void Gym()
        {
            Idea = "Trois cabines : n'en oublie aucune";
            LampA = new Vector3(-1.4f, 2.5f, .9f); LampB = new Vector3(1.9f, 2.5f, -.6f); LampColor = 0xF4F8FF; LampPower = 11; LampPowerB = 11; LampRange = 9; FogStart = 4.5f; FogEnd = 12;
            Start = new Vector3(2.4f, 0, -1.7f); StartYaw = -35;
            Shell(5, 2, .7f, .7f, .6f);
            for (int i = 0; i < 3; i++)
            {
                float x = -2.75f + i * 1.5f;
                Toilet(Side.Back, x);
                Paper(Side.Back, x + .5f);
                Partition(x + .75f, Back - 1.8f, Back, 2f, 1f);
                Zones.Add(("Cabine " + (i + 1), new Vector4(x - .75f, Back - 1.8f, x + .75f, Back)));
            }
            // casiers
            Place(Side.Back, 2.3f);
            for (int i = 0; i < 4; i++)
            {
                float x = -.75f + i * .5f;
                s.Box(i % 2 == 0 ? Skin.Blue : Skin.Door, .48f, 1.8f, .4f, L(x, .92f, .2f));
                s.Box(Skin.Dark, .3f, .02f, .01f, L(x, 1.6f, .405f)); s.Box(Skin.Dark, .3f, .02f, .01f, L(x, 1.54f, .405f)); s.Box(Skin.Metal, .03f, .1f, .03f, L(x + .17f, 1f, .41f));
            }
            Solid(-1.25f, 1.2f, 0, .4f);
            s.NewObject();
            for (int i = 0; i < 3; i++) Sink(Side.Front, -2.5f + i * 1.15f, false);
            Place(Side.Front, -1.35f);
            s.Box(Skin.Metal, 3.3f, .82f, .03f, L(0, 1.62f, .015f)); s.Box(Skin.Glass, 3.2f, .72f, .02f, L(0, 1.62f, .03f));
            s.NewObject();
            // banc et serviette
            Place(Side.Back, .1f);
            s.Box(Skin.Wood, 1.7f, .05f, .34f, L(0, .44f, 2.75f));
            s.Box(Skin.Metal, .05f, .42f, .3f, L(-.7f, .21f, 2.75f)); s.Box(Skin.Metal, .05f, .42f, .3f, L(.7f, .21f, 2.75f));
            s.Box(Skin.Paper, .32f, .02f, .36f, L(.35f, .476f, 2.75f)); s.Box(Skin.Paper, .32f, .2f, .015f, L(.35f, .38f, 2.93f));
            Solid(-.87f, .87f, 2.57f, 2.95f);
            Perch(-.4f, .467f, 2.75f, .11f);
            s.NewObject();
            Door(Side.Front, 2.4f);
            CeilingLight(-1.4f, .3f); CeilingLight(1.9f, -.6f);
        }

        void Festival()
        {
            Idea = "Des cabines minuscules, des cacas partout";
            LampA = new Vector3(-2.2f, 2.9f, .2f); LampB = new Vector3(2.2f, 2.9f, .2f); LampColor = 0xFFC8E0; LampPower = 14; LampPowerB = 14; LampRange = 9; Ambient = 1.9f; FogStart = 4.5f; FogEnd = 14;
            Start = new Vector3(0, 0, -1.7f);
            Shell(6, .6f, .4f, .4f, .4f);
            for (int i = 0; i < 4; i++)
            {
                float x = -3.3f + i * 2.2f;
                Skin skin = i % 2 == 0 ? Skin.Cabin : Skin.Yellow;
                const float H = 2.15f, D = 1.36f, In = .62f;
                Partition(x - In - Thick / 2, Back - D, Back, H, .9f, skin, .35f); Partition(x + In + Thick / 2, Back - D, Back, H, .9f, skin, -.35f);
                Zones.Add(("Cabine " + (i + 1), new Vector4(x - In - Thick, Back - D, x + In + Thick, Back)));
                Place(Side.Back, x);
                s.Panel(skin, In * 2, H, L(0, H / 2, .012f), 2, 3, 3);
                s.Box(Skin.Paper, In * 2 + .24f, .08f, D + .12f, L(0, H + .04f, D / 2));
                s.Box(Skin.Dark, .4f, .16f, .02f, L(0, H - .12f, D + .01f));
                s.NewObject();
                Vector3 o = W(-In, 0, .012f);
                Surfaces.Add(new Surface { Origin = o, Right = Vector3.UnitX, Up = Vector3.UnitY, Normal = -Vector3.UnitZ, Width = In * 2, Height = H, Weight = .8f });
                Toilet(Side.Back, x);
            }
            Sink(Side.Left, -.9f, false); Sink(Side.Right, -.9f, false);
            // barrières
            foreach (float x in new[] { -2.4f, 2.4f })
            {
                Place(Side.Front, x);
                for (int k = 0; k < 2; k++) s.Box(Skin.Metal, 1.5f, .035f, .035f, L(0, .25f + k * .75f, .5f));
                for (int k = 0; k < 9; k++) s.Box(Skin.Metal, .022f, .75f, .022f, L(-.72f + k * .18f, .62f, .5f));
                s.Box(Skin.Metal, .05f, .03f, .4f, L(-.6f, .015f, .5f)); s.Box(Skin.Metal, .05f, .03f, .4f, L(.6f, .015f, .5f));
                Solid(-.78f, .78f, 0, .7f);
                s.NewObject();
            }
            // guirlandes
            Skin[] bulbs = { Skin.Yellow, Skin.Glove, Skin.Blue, Skin.Bristle };
            for (int line = 0; line < 2; line++)
            {
                float z = line == 0 ? 2.0f : 3.6f;
                Place(Side.Back, 0);
                s.Tube(Skin.Dark, t => new Vector4((t - .5f) * 8.9f, 3.1f - MathF.Abs(MathF.Sin(t * MathF.PI * 3)) * .3f, z, .008f), 24, 3, s.Group);
                for (int i = 0; i < 17; i++)
                {
                    float t = (i + .5f) / 17;
                    s.Sphere(bulbs[i % 4], .055f, L((t - .5f) * 8.9f, 3.04f - MathF.Abs(MathF.Sin(t * MathF.PI * 3)) * .3f, z), 3);
                }
                s.NewObject();
            }
            Poster(Side.Front, 1.2f, 1.5f);
            Door(Side.Front, 0);
        }

        // ---------- pose du mobilier ----------
        Matrix4x4 at = Matrix4x4.Identity;

        /// <summary>
        /// Les pièces suivantes sont posées contre ce mur. along : position le long du mur, en x ou en z de Unity.
        /// Dans ce repère local, z = 0 est le mur, z positif va vers la pièce.
        /// </summary>
        void Place(Side side, float along)
        {
            switch (side)
            {
                case Side.Back: at = Shapes.At(along, 0, -Back); break;
                case Side.Front: at = Shapes.At(along, 0, -Front, 0, MathF.PI); break;
                case Side.Left: at = Shapes.At(-HalfWidth, 0, -along, 0, Pi2); break;
                default: at = Shapes.At(HalfWidth, 0, -along, 0, -Pi2); break;
            }
            s.Group = at;
        }

        static Matrix4x4 L(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) => Shapes.At(x, y, z, rx, ry, rz);
        Vector3 W(float x, float y, float z) { var p = Vector3.Transform(new Vector3(x, y, z), at); p.Z = -p.Z; return p; }

        /// <summary>Le joueur ne traverse pas ce rectangle, donné dans le repère local.</summary>
        void Solid(float x0, float x1, float z0, float z1)
        {
            Vector3 a = W(x0, 0, z0), b = W(x1, 0, z1);
            Obstacles.Add(new Vector4(Math.Min(a.X, b.X), Math.Min(a.Z, b.Z), Math.Max(a.X, b.X), Math.Max(a.Z, b.Z)));
        }

        void Bowl(float x, float y, float z, float r) { var p = W(x, y, z); Bowls.Add(new Vector4(p.X, p.Y, p.Z, r)); }
        void Perch(float x, float y, float z, float r) { var p = W(x, y, z); Perches.Add(new Vector4(p.X, p.Y, p.Z, r)); }

        /// <summary>Sol, plafond et quatre murs, avec le poids de chacun pour recevoir des traces.</summary>
        void Shell(float floor, float back, float left, float right, float front)
        {
            float w = HalfWidth * 2, d = Back - Front, mid = -(Back + Front) / 2;
            bool open = Kind == RoomKind.Festival;
            float wallTop = open ? 2.2f : Height, tiles = open ? 2.2f : 1.4f;
            int Cuts(float m) => Math.Max(4, (int)MathF.Ceiling(m / .6f));
            s.Panel(Skin.Floor, w, d, L(0, 0, mid, -Pi2), w * .75f, d * .75f, Cuts(Math.Max(w, d))); s.NewObject();
            s.Panel(Skin.Ceiling, w, d, L(0, Height, mid, Pi2), w, d, 4); s.NewObject();
            void Wall(Side side, float along, float len)
            {
                Place(side, along);
                s.Panel(Skin.Wall, len, tiles, L(0, tiles / 2, 0), len / 1.05f, tiles / 1.05f, Cuts(len));
                if (open) s.Panel(Skin.Ceiling, len, Height - wallTop, L(0, (Height + wallTop) / 2, 0), len, Height - wallTop, 4);
                else
                {
                    s.Panel(Skin.Paint, len, Height - tiles, L(0, (Height + tiles) / 2, 0), len, 1.5f, Cuts(len));
                    s.Box(Skin.Seat, len, .07f, .008f, L(0, 1.42f, 0));
                }
                s.NewObject();
            }
            Wall(Side.Back, 0, w); Wall(Side.Front, 0, w); Wall(Side.Left, -mid, d); Wall(Side.Right, -mid, d);
            s.Group = Matrix4x4.Identity;

            Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
            float h = open ? 2.1f : 2.2f, over = open ? 0 : .3f;
            Surfaces.Add(new Surface { Origin = new Vector3(-HalfWidth, 0, Front), Right = X, Up = Z, Normal = Y, Width = w, Height = d, Weight = floor });
            Surfaces.Add(new Surface { Origin = new Vector3(-HalfWidth, 0, Back), Right = X, Up = Y, Normal = -Z, Width = w, Height = h, Weight = back, Headroom = over });
            Surfaces.Add(new Surface { Origin = new Vector3(-HalfWidth, 0, Front), Right = Z, Up = Y, Normal = X, Width = d, Height = h, Weight = left, Headroom = over });
            Surfaces.Add(new Surface { Origin = new Vector3(HalfWidth, 0, Back), Right = -Z, Up = Y, Normal = -X, Width = d, Height = h, Weight = right, Headroom = over });
            Surfaces.Add(new Surface { Origin = new Vector3(HalfWidth, 0, Front), Right = -X, Up = Y, Normal = Z, Width = w, Height = h, Weight = front, Headroom = over });
        }

        /// <summary>Cloison perpendiculaire au mur du fond, salissable des deux côtés.</summary>
        void Partition(float x, float z0, float z1, float h, float weight, Skin skin = Skin.Partition, float outside = 1)
        {
            // outside : poids relatif du côté opposé à la cabine, négatif si ce côté est à droite
            float len = z1 - z0, mid = -(z0 + z1) / 2;
            s.Group = Matrix4x4.Identity;
            s.Panel(skin, len, h, L(x - Thick / 2, h / 2, mid, 0, -Pi2), len * 1.5f, h * 1.5f, 4);
            s.Panel(skin, len, h, L(x + Thick / 2, h / 2, mid, 0, Pi2), len * 1.5f, h * 1.5f, 4);
            s.Box(Skin.Metal, Thick + .01f, .03f, len, L(x, h, mid)); s.Box(Skin.Metal, Thick + .01f, h, .03f, L(x, h / 2, -z0));
            s.NewObject();
            Obstacles.Add(new Vector4(x - Thick / 2, z0 - .015f, x + Thick / 2, z1));
            Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
            Surfaces.Add(new Surface { Origin = new Vector3(x + Thick / 2, 0, z0), Right = Z, Up = Y, Normal = X, Width = len, Height = h, Weight = outside < 0 ? -outside * weight : weight });
            Surfaces.Add(new Surface { Origin = new Vector3(x - Thick / 2, 0, z1), Right = -Z, Up = Y, Normal = -X, Width = len, Height = h, Weight = outside > 0 ? outside * weight : weight });
        }

        void Toilet(Side side, float along)
        {
            Place(side, along);
            const float C = .62f; // centre de la cuvette, depuis le mur
            s.Lathe(Skin.Ceramic, Shapes.At(0, 0, C, 0, 0, 0, 1, 1, 1.34f), 0, 0, .15f, 0, .155f, .03f, .125f, .12f, .125f, .2f, .18f, .31f, .222f, .385f, .222f, .41f, .2f, .415f, .172f, .385f, .13f, .29f, .07f, .24f, 0, .235f);
            s.Lathe(Skin.Water, Shapes.At(0, 0, C, 0, 0, 0, 1, 1, 1.34f), .15f, .315f, 0, .315f);
            s.Ring(Skin.Seat, .227f, .302f, .145f, .21f, .022f, L(0, .418f, C));
            s.Lathe(Skin.Seat, Shapes.At(0, .72f, C - .335f, Pi2 - .13f, 0, 0, .227f, 1, .28f), 0, -.012f, 1, -.012f, 1, .012f, 0, .012f);
            s.NewObject();
            s.Box(Skin.Ceramic, .3f, .16f, .3f, L(0, .33f, C - .4f));
            s.Box(Skin.Ceramic, .48f, .38f, .2f, L(0, .62f, C - .5f));
            s.Box(Skin.Ceramic, .53f, .055f, .235f, L(0, .83f, C - .495f));
            s.Cylinder(Skin.Metal, .035f, .035f, .03f, L(0, .87f, C - .5f));
            s.NewObject();
            Solid(-.28f, .28f, 0, .94f);
            Vector3 a = W(-.3f, .4f, 0), b = W(.3f, .95f, .3f);
            tanks.Add((Vector3.Min(a, b), Vector3.Max(a, b)));
            FlushButtons.Add(W(0, .88f, .12f));
            Bowl(0, .31f, C + .03f, .14f); Perch(0, .31f, C + .03f, .13f); Perch(.14f, .857f, .13f, .075f); Perch(.14f, .445f, .86f, .06f);
        }

        void Sink(Side side, float along, bool mirror)
        {
            Place(side, along);
            const float C = .31f;
            s.Lathe(Skin.Ceramic, L(0, 0, C - .06f), 0, 0, .15f, 0, .14f, .05f, .08f, .2f, .075f, .5f, .1f, .72f);
            s.Lathe(Skin.Ceramic, Shapes.At(0, 0, C, 0, 0, 0, 1, 1, .85f), 0, .66f, .12f, .67f, .26f, .78f, .33f, .86f, .33f, .885f, .305f, .89f, .26f, .84f, .17f, .765f, 0, .75f);
            // Tube reçoit directement le repère du mur : la courbe est déjà en local
            s.Tube(Skin.Metal, t => t < .35f ? new Vector4(0, .87f + t / .35f * .17f, C - .23f, .018f)
                : new Vector4(0, 1.04f + MathF.Sin((t - .35f) / .65f * 2.6f) * .055f, C - .23f + (t - .35f) / .65f * .17f, .018f), 7, 5, Matrix4x4.Identity);
            s.Cylinder(Skin.Metal, .03f, .035f, .05f, L(-.11f, .915f, C - .215f)); s.Cylinder(Skin.Metal, .03f, .035f, .05f, L(.11f, .915f, C - .215f));
            s.NewObject();
            if (mirror) { s.Box(Skin.Metal, .72f, .86f, .05f, L(0, 1.68f, .02f)); s.Box(Skin.Glass, .6f, .74f, .03f, L(0, 1.68f, .042f)); s.NewObject(); }
            Solid(-.32f, .32f, 0, .6f);
            Perch(0, .755f, C + .02f, .12f); Perch(.25f, .888f, C + .04f, .05f);
        }

        void Urinal(Side side, float along)
        {
            Place(side, along);
            s.Box(Skin.Ceramic, .38f, .7f, .1f, L(0, .85f, .05f));
            s.Box(Skin.Ceramic, .05f, .55f, .26f, L(-.17f, .72f, .2f)); s.Box(Skin.Ceramic, .05f, .55f, .26f, L(.17f, .72f, .2f));
            s.Box(Skin.Ceramic, .38f, .06f, .3f, L(0, .46f, .2f)); s.Box(Skin.Ceramic, .38f, .14f, .05f, L(0, .52f, .34f));
            s.Box(Skin.Water, .29f, .01f, .22f, L(0, .495f, .2f));
            s.Cylinder(Skin.Metal, .018f, .018f, .3f, L(0, 1.3f, .04f)); s.Box(Skin.Metal, .06f, .06f, .05f, L(0, 1.24f, .08f));
            Solid(-.21f, .21f, 0, .38f);
            Bowl(0, .5f, .2f, .1f); Perch(0, .5f, .21f, .09f);
            s.NewObject();
        }

        void Poster(Side side, float along, float y) { Place(side, along); s.Panel(Skin.Poster, .36f, .48f, L(0, y, .005f)); s.NewObject(); }

        void Paper(Side side, float along)
        {
            Place(side, along);
            s.Cylinder(Skin.Paper, .065f, .065f, .12f, L(0, .78f, .1f, 0, 0, Pi2)); s.Box(Skin.Paper, .118f, .2f, .006f, L(0, .69f, .163f)); s.Box(Skin.Metal, .17f, .03f, .16f, L(0, .87f, .09f));
            s.NewObject();
        }

        void Bucket(float x, float z)
        {
            s.Group = Matrix4x4.Identity;
            s.Lathe(Skin.Blue, L(x, 0, -z), 0, 0, .13f, 0, .17f, .3f, .155f, .3f, .15f, .22f, 0, .22f);
            s.Cylinder(Skin.Yellow, .014f, .014f, 1.35f, L(x - .06f, .82f, -z - .12f, -.22f, 0, .08f));
            s.NewObject();
            Obstacles.Add(new Vector4(x - .18f, z - .18f, x + .18f, z + .18f));
        }

        void WetSign(float x, float z)
        {
            s.Group = Shapes.At(x, 0, -z, 0, -.5f);
            s.Box(Skin.Yellow, .32f, .62f, .02f, L(0, .3f, .1f, -.26f)); s.Box(Skin.Yellow, .32f, .62f, .02f, L(0, .3f, -.08f, .26f));
            s.Panel(Skin.Slippery, .28f, .56f, L(0, .3f, .1125f, -.26f));
            s.Group = Matrix4x4.Identity; s.NewObject();
            Obstacles.Add(new Vector4(x - .18f, z - .22f, HalfWidth - x < .5f ? HalfWidth : x + .2f, z + .22f));
        }

        void Door(Side side, float along)
        {
            Place(side, along);
            s.Box(Skin.Metal, 1.06f, 2.12f, .05f, L(0, 1.06f, .02f)); s.Box(Skin.Door, .92f, 2.03f, .04f, L(0, 1.02f, .04f));
            s.Sphere(Skin.Yellow, .035f, L(.37f, 1f, .09f)); s.Box(Skin.Metal, .5f, .22f, .01f, L(0, .3f, .062f));
            s.NewObject();
        }

        void CeilingLight(float x, float z) { s.Group = Matrix4x4.Identity; s.Box(Skin.Paper, 1.1f, .05f, .22f, L(x, Height - .03f, -z)); s.NewObject(); }

        public bool IsTank(Vector3 p)
        {
            foreach (var (a, b) in tanks) if (p.X > a.X && p.Y > a.Y && p.Z > a.Z - .02f && p.X < b.X && p.Y < b.Y && p.Z < b.Z + .02f) return true;
            return false;
        }

        /// <summary>Distance du décor dans cette direction, ou infini.</summary>
        public float Raycast(Vector3 o, Vector3 d, float max)
        {
            float best = float.PositiveInfinity;
            foreach (var m in Meshes) best = Math.Min(best, m.Raycast(o, d, Math.Min(max, best)));
            return best;
        }

        /// <summary>Un pas du joueur : il glisse le long de ce qui le bloque et ne traverse rien.</summary>
        public Vector3 Walk(Vector3 from, Vector3 step)
        {
            foreach (var d in new[] { step, new Vector3(step.X, 0, 0), new Vector3(0, 0, step.Z) })
                if (IsFree(from.X + d.X, from.Z + d.Z, PlayerRadius)) return from + d;
            return from;
        }

        public bool IsFree(float x, float z, float margin)
        {
            if (Math.Abs(x) > HalfWidth - margin || z < Front + margin || z > Back - margin) return false;
            foreach (var o in Obstacles) if (x > o.X - margin && x < o.Z + margin && z > o.Y - margin && z < o.W + margin) return false;
            return true;
        }

        List<Vector3> eyes;
        bool blocked;

        /// <summary>Un gros obstacle provisoire : le golem.</summary>
        public void Block(Vector4 area) { Unblock(); Obstacles.Add(area); blocked = true; eyes = null; }
        public void Unblock() { if (blocked) Obstacles.RemoveAt(Obstacles.Count - 1); blocked = false; eyes = null; }

        /// <summary>Place libre la plus proche, pour un joueur pris dans un obstacle qui vient d'apparaître.</summary>
        public Vector3 Free(Vector3 from)
        {
            if (IsFree(from.X, from.Z, PlayerRadius)) return from;
            Vector3 best = Start; float close = 1e9f;
            foreach (var e in Viewpoints())
            {
                var p = new Vector3(e.X, 0, e.Z); float d = (p - from).LengthSquared();
                if (d < close) { close = d; best = p; }
            }
            return best;
        }

        /// <summary>Positions d'yeux où le joueur peut vraiment aller en marchant depuis l'entrée.</summary>
        public List<Vector3> Viewpoints()
        {
            if (eyes != null) return eyes;
            eyes = new List<Vector3>();
            const float Step = .1f;
            int w = (int)(HalfWidth * 2 / Step) + 1, d = (int)((Back - Front) / Step) + 1;
            var seen = new bool[w * d];
            var todo = new Queue<int>();
            void Visit(int x, int z)
            {
                if (x < 0 || z < 0 || x >= w || z >= d || seen[z * w + x] || !IsFree(-HalfWidth + x * Step, Front + z * Step, PlayerRadius + .01f)) return;
                seen[z * w + x] = true;
                todo.Enqueue(z * w + x);
            }
            Visit((int)MathF.Round((Start.X + HalfWidth) / Step), (int)MathF.Round((Start.Z - Front) / Step));
            while (todo.Count > 0)
            {
                int i = todo.Dequeue(), x = i % w, z = i / w;
                if (x % 4 == 0 && z % 4 == 0) eyes.Add(new Vector3(-HalfWidth + x * Step, Balance.EyeHeight, Front + z * Step));
                Visit(x + 1, z); Visit(x - 1, z); Visit(x, z + 1); Visit(x, z - 1);
            }
            return eyes;
        }

        public bool CanSee(Vector3 eye, Vector3 p, float reach)
        {
            Vector3 d = p - eye; float len = d.Length();
            return len < reach && Raycast(eye, d / len, len - .003f) > len;
        }

        /// <summary>
        /// Part visible d'une crotte ou d'une croûte depuis la meilleure place du joueur, de 0 à 1.
        /// Teste son sommet et huit points de son bord, à portée d'outil : 1 = rien ne la cache.
        /// </summary>
        public float Exposure(List<Vector3> eyes, Vector3 at, Vector3 normal, float radius, bool flat)
        {
            Vector3 side = Math.Abs(normal.Y) > .5f ? Vector3.UnitX : Vector3.UnitY, other = Vector3.Cross(normal, side);
            float rim = flat ? .12f : .35f, top = flat ? .28f : 1.4f, best = 0;
            foreach (var e in eyes)
            {
                if (Vector3.Dot(e - at, normal) < .05f || (e - at).Length() > Balance.Reach - .1f) continue;
                int seen = CanSee(e, at + normal * (radius * top), Balance.Reach) ? 1 : 0;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathF.PI / 4;
                    if (CanSee(e, at + (side * MathF.Cos(a) + other * MathF.Sin(a)) * (radius * .85f) + normal * (radius * rim), Balance.Reach)) seen++;
                }
                best = Math.Max(best, seen / 9f);
                if (seen == 9) break;
            }
            return best;
        }
    }
}
