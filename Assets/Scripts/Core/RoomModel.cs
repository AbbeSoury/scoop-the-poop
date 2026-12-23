using System;
using System.Collections.Generic;
using System.Numerics;

namespace ScoopThePoop.Core
{
    /// <summary>Rectangle vertical sur lequel une trace ou une croûte peut se poser.</summary>
    public sealed class Surface
    {
        public Vector3 Origin, Right, Up, Normal; // Origin = coin bas gauche, vu de face
        public float Width, Height, Weight;
        public bool Vertical => Math.Abs(Normal.Y) < .5f;
        public Vector3 Point(float x, float y, float lift = 0) => Origin + Right * x + Up * y + Normal * lift;
    }

    /// <summary>La pièce : décor, obstacles et surfaces salissables. Mètres, repère de Unity.</summary>
    public sealed class RoomModel
    {
        public const float HalfWidth = 2f, Back = 1.6f, Front = -3f, Height = 2.75f, PlayerRadius = .22f;
        public readonly List<MeshData> Meshes;
        public readonly List<Surface> Surfaces = new List<Surface>();
        /// <summary>Obstacles au sol : x min, z min, x max, z max.</summary>
        public readonly Vector4[] Obstacles =
        {
            new Vector4(-.78f, .66f, -.22f, Back),   // cuvette et réservoir
            new Vector4(.70f, 1.0f, 1.34f, Back),    // lavabo
            new Vector4(-HalfWidth, .60f, -1.32f, Back), // seau et son coin
            new Vector4(1.44f, .50f, HalfWidth, .94f), // panneau
        };
        /// <summary>Endroits où une crotte tient sur le mobilier : position et rayon.</summary>
        public static readonly Vector4[] Perches =
        {
            new Vector4(-.5f, .31f, .95f, .13f), new Vector4(1.02f, .755f, 1.27f, .12f), new Vector4(-.36f, .857f, 1.47f, .075f),
            new Vector4(-.36f, .445f, .74f, .06f), new Vector4(1.27f, .888f, 1.25f, .05f),
        };
        static readonly Vector3 TankMin = new Vector3(-.8f, .4f, 1.3f), TankMax = new Vector3(-.2f, .95f, 1.6f);
        public static bool IsTank(Vector3 p) => p.X > TankMin.X && p.Y > TankMin.Y && p.Z > TankMin.Z && p.X < TankMax.X && p.Y < TankMax.Y;
        public static readonly Vector3 FlushButton = new Vector3(-.5f, .88f, 1.48f);

        public RoomModel()
        {
            var s = new Shapes();
            Matrix4x4 At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) => Shapes.At(x, y, z, rx, ry, rz);
            const float Pi2 = MathF.PI / 2;
            const float D = Back - Front, W = HalfWidth * 2, Mid = -(Back + Front) / 2; // cotes du prototype : Z vers le joueur
            s.Panel(Skin.Floor, W, D, At(0, 0, Mid, -Pi2), 3, 3.4f, 8); s.NewObject();
            s.Panel(Skin.Ceiling, W, D, At(0, Height, Mid, Pi2), 4, 4, 4); s.NewObject();
            void Wall(float w, float x, float z, float ry)
            {
                s.Group = Shapes.At(x, 0, z, 0, ry);
                s.Panel(Skin.Wall, w, 1.4f, At(0, .7f, 0), w / 1.05f, 1.4f / 1.05f, 6);
                s.Panel(Skin.Paint, w, Height - 1.4f, At(0, (Height + 1.4f) / 2, 0), 4, 1.5f, 4);
                s.Box(Skin.Seat, w, .07f, .008f, At(0, 1.42f, 0));
                s.Group = Matrix4x4.Identity;
                s.NewObject();
            }
            Wall(W, 0, -Back, 0); Wall(D, -HalfWidth, Mid, Pi2); Wall(D, HalfWidth, Mid, -Pi2); Wall(W, 0, -Front, MathF.PI);

            // cuvette et réservoir
            s.Group = Shapes.At(-.5f, 0, -.98f);
            s.Lathe(Skin.Ceramic, Shapes.At(0, 0, 0, 0, 0, 0, 1, 1, 1.34f), 0, 0, .15f, 0, .155f, .03f, .125f, .12f, .125f, .2f, .18f, .31f, .222f, .385f, .222f, .41f, .2f, .415f, .172f, .385f, .13f, .29f, .07f, .24f, 0, .235f);
            s.Lathe(Skin.Water, Shapes.At(0, 0, 0, 0, 0, 0, 1, 1, 1.34f), .15f, .315f, 0, .315f);
            s.Ring(Skin.Seat, .227f, .302f, .145f, .21f, .022f, At(0, .418f, 0));
            s.Lathe(Skin.Seat, Shapes.At(0, .72f, -.335f, Pi2 - .13f, 0, 0, .227f, 1, .28f), 0, -.012f, 1, -.012f, 1, .012f, 0, .012f);
            s.NewObject();
            s.Box(Skin.Ceramic, .3f, .16f, .3f, At(0, .33f, -.4f));
            s.Box(Skin.Ceramic, .48f, .38f, .2f, At(0, .62f, -.5f));
            s.Box(Skin.Ceramic, .53f, .055f, .235f, At(0, .83f, -.495f));
            s.Cylinder(Skin.Metal, .035f, .035f, .03f, At(0, .87f, -.5f));
            s.NewObject();

            // lavabo, robinet, miroir
            s.Group = Shapes.At(1.02f, 0, -1.29f);
            s.Lathe(Skin.Ceramic, At(0, 0, -.06f), 0, 0, .15f, 0, .14f, .05f, .08f, .2f, .075f, .5f, .1f, .72f);
            s.Lathe(Skin.Ceramic, Shapes.At(0, 0, 0, 0, 0, 0, 1, 1, .85f), 0, .66f, .12f, .67f, .26f, .78f, .33f, .86f, .33f, .885f, .305f, .89f, .26f, .84f, .17f, .765f, 0, .75f);
            s.Tube(Skin.Metal, t => t < .35f ? new Vector4(0, .87f + t / .35f * .17f, -.23f, .018f)
                : new Vector4(0, 1.04f + MathF.Sin((t - .35f) / .65f * 2.6f) * .055f, -.23f + (t - .35f) / .65f * .17f, .018f), 7, 5, Matrix4x4.Identity);
            s.Cylinder(Skin.Metal, .03f, .035f, .05f, At(-.11f, .915f, -.215f)); s.Cylinder(Skin.Metal, .03f, .035f, .05f, At(.11f, .915f, -.215f));
            s.NewObject();
            s.Box(Skin.Metal, .72f, .86f, .05f, At(0, 1.68f, -.29f)); s.Box(Skin.Glass, .6f, .74f, .03f, At(0, 1.68f, -.268f));
            s.Group = Matrix4x4.Identity; s.NewObject();

            // accessoires
            s.Panel(Skin.Poster, .36f, .48f, At(.27f, 1.72f, -1.592f));
            s.Cylinder(Skin.Paper, .065f, .065f, .12f, At(-1.13f, .78f, -1.5f, 0, 0, Pi2)); s.Box(Skin.Paper, .118f, .2f, .006f, At(-1.13f, .69f, -1.437f)); s.Box(Skin.Metal, .17f, .03f, .16f, At(-1.13f, .87f, -1.51f));
            s.NewObject();
            s.Lathe(Skin.Blue, At(-1.5f, 0, -.78f), 0, 0, .13f, 0, .17f, .3f, .155f, .3f, .15f, .22f, 0, .22f);
            s.Cylinder(Skin.Yellow, .014f, .014f, 1.35f, At(-1.56f, .82f, -.9f, -.22f, 0, .08f));
            s.NewObject();
            s.Group = Shapes.At(1.62f, 0, -.72f, 0, -.5f);
            s.Box(Skin.Yellow, .32f, .62f, .02f, At(0, .3f, .1f, -.26f)); s.Box(Skin.Yellow, .32f, .62f, .02f, At(0, .3f, -.08f, .26f));
            s.Panel(Skin.Slippery, .28f, .56f, At(0, .3f, .1125f, -.26f));
            s.Group = Matrix4x4.Identity; s.NewObject();

            // porte, face à la cuvette
            s.Group = Shapes.At(0, 0, -Front, 0, MathF.PI);
            s.Box(Skin.Metal, 1.06f, 2.12f, .05f, At(0, 1.06f, .02f)); s.Box(Skin.Door, .92f, 2.03f, .04f, At(0, 1.02f, .04f));
            s.Sphere(Skin.Yellow, .035f, At(.37f, 1f, .09f)); s.Box(Skin.Metal, .5f, .22f, .01f, At(0, .3f, .062f));
            s.Group = Matrix4x4.Identity; s.NewObject();
            // plafonnier
            s.Box(Skin.Paper, 1.1f, .05f, .22f, At(.2f, Height - .03f, -.2f)); s.Box(Skin.Paper, 1.1f, .05f, .22f, At(0, Height - .03f, 1.9f));

            Meshes = s.Meshes;

            Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
            Surfaces.Add(new Surface { Origin = new Vector3(-HalfWidth, 0, Front), Right = X, Up = Z, Normal = Y, Width = W, Height = D, Weight = 5f });
            Surfaces.Add(new Surface { Origin = new Vector3(-HalfWidth, 0, Back), Right = X, Up = Y, Normal = -Z, Width = W, Height = 2.3f, Weight = 4f });
            Surfaces.Add(new Surface { Origin = new Vector3(-HalfWidth, 0, Front), Right = Z, Up = Y, Normal = X, Width = D, Height = 2.1f, Weight = 3f });
            Surfaces.Add(new Surface { Origin = new Vector3(HalfWidth, 0, Back), Right = -Z, Up = Y, Normal = -X, Width = D, Height = 2.1f, Weight = 3f });
            Surfaces.Add(new Surface { Origin = new Vector3(HalfWidth, 0, Front), Right = -X, Up = Y, Normal = Z, Width = W, Height = 2.0f, Weight = 1.5f });
        }

        /// <summary>Distance du décor dans cette direction, ou infini.</summary>
        public float Raycast(Vector3 o, Vector3 d, float max)
        {
            float best = float.PositiveInfinity;
            foreach (var m in Meshes) best = Math.Min(best, m.Raycast(o, d, Math.Min(max, best)));
            return best;
        }

        /// <summary>Garde le joueur dans la pièce et hors du mobilier.</summary>
        public Vector3 Resolve(Vector3 p)
        {
            const float R = PlayerRadius;
            for (int pass = 0; pass < 2; pass++)
            {
                p.X = Math.Clamp(p.X, -HalfWidth + R, HalfWidth - R);
                p.Z = Math.Clamp(p.Z, Front + R, Back - R);
                foreach (var o in Obstacles)
                {
                    float l = p.X - (o.X - R), r = o.Z + R - p.X, n = p.Z - (o.Y - R), f = o.W + R - p.Z;
                    if (l <= 0 || r <= 0 || n <= 0 || f <= 0) continue;
                    // sort par le côté le plus proche qui reste dans la pièce
                    const float No = 1e9f;
                    if (o.X - 2 * R < -HalfWidth) l = No;
                    if (o.Z + 2 * R > HalfWidth) r = No;
                    if (o.Y - 2 * R < Front) n = No;
                    if (o.W + 2 * R > Back) f = No;
                    float m = Math.Min(Math.Min(l, r), Math.Min(n, f));
                    if (m == n) p.Z -= n; else if (m == l) p.X -= l; else if (m == r) p.X += r; else p.Z += f;
                }
            }
            return p;
        }

        public bool IsFree(float x, float z, float margin)
        {
            if (Math.Abs(x) > HalfWidth - margin || z < Front + margin || z > Back - margin) return false;
            foreach (var o in Obstacles) if (x > o.X - margin && x < o.Z + margin && z > o.Y - margin && z < o.W + margin) return false;
            return true;
        }

        /// <summary>Positions d'yeux d'où l'on teste si une saleté est atteignable.</summary>
        public List<Vector3> Viewpoints()
        {
            var v = new List<Vector3>();
            for (float z = 1.2f; z >= -2.7f; z -= .65f)
                for (float x = -1.7f; x <= 1.71f; x += .68f)
                    if (IsFree(x, z, PlayerRadius + .01f)) v.Add(new Vector3(x, Balance.EyeHeight, z));
            return v;
        }

        public bool CanSee(Vector3 eye, Vector3 p, float reach)
        {
            Vector3 d = p - eye; float len = d.Length();
            return len < reach && Raycast(eye, d / len, len - .02f) > len;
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
