using System;
using System.Collections.Generic;
using System.Numerics;

namespace ScoopThePoop.Core
{
    public enum Skin { Floor, Wall, Paint, Ceiling, Ceramic, Seat, Metal, Water, Glass, Paper, Yellow, Blue, Dark, Door, Glove, Bristle, Rust, Poster, Slippery, Soft, Sticky, Crust, Wood, Bottle, Partition, Cabin, Clog, Fossil }

    /// <summary>
    /// Triangles à facettes, dans le repère de Unity (Y en haut, Z devant).
    /// Une face est visible du côté de Cross(b - a, c - a), comme dans Unity.
    /// </summary>
    public sealed class MeshData
    {
        public readonly Skin Skin;
        public readonly List<Vector3> Positions = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public Vector3 Min = new Vector3(1e9f), Max = new Vector3(-1e9f);
        public MeshData(Skin skin) { Skin = skin; }

        /// <summary>Ajoute un triangle tourné vers "outward", quel que soit l'ordre des sommets.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float len = n.Length();
            if (len < 1e-9f) return;
            n /= len;
            if (Vector3.Dot(n, outward) < 0) { (b, c) = (c, b); (ub, uc) = (uc, ub); n = -n; }
            Positions.Add(a); Positions.Add(b); Positions.Add(c);
            Uvs.Add(ua); Uvs.Add(ub); Uvs.Add(uc);
            Normals.Add(n); Normals.Add(n); Normals.Add(n);
            foreach (var p in new[] { a, b, c }) { Min = Vector3.Min(Min, p); Max = Vector3.Max(Max, p); }
        }

        /// <summary>Distance du premier triangle touché, ou infini.</summary>
        public float Raycast(Vector3 o, Vector3 d, float max)
        {
            if (!HitsBounds(o, d, max)) return float.PositiveInfinity;
            float best = float.PositiveInfinity;
            for (int i = 0; i < Positions.Count; i += 3)
            {
                Vector3 a = Positions[i], e1 = Positions[i + 1] - a, e2 = Positions[i + 2] - a;
                Vector3 p = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, p);
                if (det > -1e-9f && det < 1e-9f) continue;
                float inv = 1f / det;
                Vector3 s = o - a;
                float u = Vector3.Dot(s, p) * inv;
                if (u < 0 || u > 1) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float v = Vector3.Dot(d, q) * inv;
                if (v < 0 || u + v > 1) continue;
                float t = Vector3.Dot(e2, q) * inv;
                if (t > 1e-4f && t < best && t <= max) best = t;
            }
            return best;
        }

        bool HitsBounds(Vector3 o, Vector3 d, float max)
        {
            float lo = 0, hi = max;
            for (int k = 0; k < 3; k++)
            {
                float ok = k == 0 ? o.X : k == 1 ? o.Y : o.Z, dk = k == 0 ? d.X : k == 1 ? d.Y : d.Z;
                float mn = (k == 0 ? Min.X : k == 1 ? Min.Y : Min.Z) - .001f, mx = (k == 0 ? Max.X : k == 1 ? Max.Y : Max.Z) + .001f;
                if (Math.Abs(dk) < 1e-9f) { if (ok < mn || ok > mx) return false; continue; }
                float t0 = (mn - ok) / dk, t1 = (mx - ok) / dk;
                if (t0 > t1) (t0, t1) = (t1, t0);
                lo = Math.Max(lo, t0); hi = Math.Min(hi, t1);
                if (lo > hi) return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Formes de base. Les cotes viennent du prototype navigateur, où Z pointe vers le joueur :
    /// Shapes inverse Z à la sortie pour donner la même image dans le repère de Unity.
    /// </summary>
    public sealed class Shapes
    {
        public readonly List<MeshData> Meshes = new List<MeshData>();
        readonly Dictionary<Skin, MeshData> bySkin = new Dictionary<Skin, MeshData>();
        readonly int seg;
        public Matrix4x4 Group = Matrix4x4.Identity;
        public Shapes(int segments = 9) { seg = segments; }

        public static Matrix4x4 At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0, float sx = 1, float sy = 1, float sz = 1)
            => Matrix4x4.CreateScale(sx, sy, sz) * Matrix4x4.CreateRotationZ(rz) * Matrix4x4.CreateRotationY(ry) * Matrix4x4.CreateRotationX(rx) * Matrix4x4.CreateTranslation(x, y, z);

        MeshData Of(Skin s)
        {
            if (!bySkin.TryGetValue(s, out var m)) { bySkin[s] = m = new MeshData(s); Meshes.Add(m); }
            return m;
        }

        /// <summary>Sépare les meshes suivants des précédents, pour que chaque objet ait ses propres limites.</summary>
        public void NewObject() => bySkin.Clear();

        void Quad(MeshData m, Matrix4x4 t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 want, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1)
        {
            t *= Group;
            Vector3 P(Vector3 p) { p = Vector3.Transform(p, t); p.Z = -p.Z; return p; }
            Vector3 w = Vector3.TransformNormal(want, t); w.Z = -w.Z;
            Vector3 A = P(a), B = P(b), C = P(c), D = P(d);
            m.Tri(A, B, C, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), w);
            m.Tri(A, C, D, new Vector2(u0, v0), new Vector2(u1, v1), new Vector2(u0, v1), w);
        }

        /// <summary>Panneau vertical face à +Z, découpé pour que l'accrochage des sommets reste discret.</summary>
        public void Panel(Skin s, float w, float h, Matrix4x4 t, float repeatU = 1, float repeatV = 1, int cuts = 1)
        {
            var m = Of(s);
            for (int j = 0; j < cuts; j++)
                for (int i = 0; i < cuts; i++)
                {
                    float x0 = (i / (float)cuts - .5f) * w, x1 = ((i + 1f) / cuts - .5f) * w, y0 = (j / (float)cuts - .5f) * h, y1 = ((j + 1f) / cuts - .5f) * h;
                    Quad(m, t, new Vector3(x0, y0, 0), new Vector3(x1, y0, 0), new Vector3(x1, y1, 0), new Vector3(x0, y1, 0), Vector3.UnitZ,
                        repeatU * i / cuts, repeatV * j / cuts, repeatU * (i + 1) / cuts, repeatV * (j + 1) / cuts);
                }
        }

        public void Box(Skin s, float w, float h, float d, Matrix4x4 t)
        {
            var m = Of(s);
            float x = w / 2, y = h / 2, z = d / 2;
            Vector3 V(float a, float b, float c) => new Vector3(a, b, c);
            Quad(m, t, V(-x, -y, z), V(x, -y, z), V(x, y, z), V(-x, y, z), Vector3.UnitZ);
            Quad(m, t, V(x, -y, -z), V(-x, -y, -z), V(-x, y, -z), V(x, y, -z), -Vector3.UnitZ);
            Quad(m, t, V(x, -y, z), V(x, -y, -z), V(x, y, -z), V(x, y, z), Vector3.UnitX);
            Quad(m, t, V(-x, -y, -z), V(-x, -y, z), V(-x, y, z), V(-x, y, -z), -Vector3.UnitX);
            Quad(m, t, V(-x, y, z), V(x, y, z), V(x, y, -z), V(-x, y, -z), Vector3.UnitY);
            Quad(m, t, V(-x, -y, -z), V(x, -y, -z), V(x, -y, z), V(-x, -y, z), -Vector3.UnitY);
        }

        /// <summary>Profil (rayon, hauteur) tourné autour de Y. L'extérieur est à droite du sens de parcours.</summary>
        public void Lathe(Skin s, Matrix4x4 t, params float[] profile)
        {
            var m = Of(s);
            for (int i = 0; i + 3 < profile.Length; i += 2)
            {
                float r0 = profile[i], y0 = profile[i + 1], r1 = profile[i + 2], y1 = profile[i + 3];
                for (int j = 0; j < seg; j++)
                {
                    float a = j * 2 * MathF.PI / seg, b = (j + 1) * 2 * MathF.PI / seg, mid = (a + b) / 2;
                    Vector3 P(float r, float y, float w) => new Vector3(MathF.Sin(w) * r, y, MathF.Cos(w) * r);
                    var want = new Vector3(MathF.Sin(mid) * (y1 - y0), -(r1 - r0), MathF.Cos(mid) * (y1 - y0));
                    Quad(m, t, P(r0, y0, a), P(r0, y0, b), P(r1, y1, b), P(r1, y1, a), want, j / (float)seg, i / (float)profile.Length, (j + 1f) / seg, (i + 2f) / profile.Length);
                }
            }
        }

        public void Cylinder(Skin s, float top, float bottom, float h, Matrix4x4 t) => Lathe(s, t, 0, -h / 2, bottom, -h / 2, top, h / 2, 0, h / 2);

        public void Sphere(Skin s, float r, Matrix4x4 t, int rings = 4)
        {
            var p = new float[(rings + 1) * 2];
            for (int i = 0; i <= rings; i++) { float a = MathF.PI * i / rings; p[i * 2] = i == 0 || i == rings ? 0 : MathF.Sin(a) * r; p[i * 2 + 1] = -MathF.Cos(a) * r; }
            Lathe(s, t, p);
        }

        /// <summary>Anneau ovale extrudé vers le haut : la lunette.</summary>
        public void Ring(Skin s, float rx, float rz, float ix, float iz, float h, Matrix4x4 t)
        {
            var m = Of(s);
            for (int j = 0; j < seg; j++)
            {
                float a = j * 2 * MathF.PI / seg, b = (j + 1) * 2 * MathF.PI / seg;
                Vector3 P(float x, float z, float y, float w) => new Vector3(MathF.Sin(w) * x, y, MathF.Cos(w) * z);
                var o = P(1, 1, 0, (a + b) / 2);
                Quad(m, t, P(rx, rz, h, a), P(rx, rz, h, b), P(ix, iz, h, b), P(ix, iz, h, a), Vector3.UnitY);
                Quad(m, t, P(rx, rz, 0, a), P(rx, rz, 0, b), P(rx, rz, h, b), P(rx, rz, h, a), o);
                Quad(m, t, P(ix, iz, 0, a), P(ix, iz, 0, b), P(ix, iz, h, b), P(ix, iz, h, a), -o);
            }
        }

        /// <summary>Tube le long d'une courbe. f(t) donne le centre et, dans W, le rayon.</summary>
        public void Tube(Skin s, Func<float, Vector4> f, int n, int sides, Matrix4x4 t)
        {
            var m = Of(s);
            Vector3[] prev = null; Vector3 prevC = default;
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                Vector3 C(float q) { var v = f(q); return new Vector3(v.X, v.Y, v.Z); }
                Vector3 c = C(k), d = Vector3.Normalize(C(Math.Min(1, k + .01f)) - C(Math.Max(0, k - .01f)));
                Vector3 a = Vector3.Cross(Vector3.UnitY, d);
                a = a.LengthSquared() < 1e-4f ? Vector3.UnitX : Vector3.Normalize(a);
                Vector3 b = Vector3.Cross(d, a);
                float r = f(k).W;
                var ring = new Vector3[sides + 1];
                for (int j = 0; j <= sides; j++) { float w = j * 2 * MathF.PI / sides; ring[j] = c + (a * MathF.Cos(w) + b * MathF.Sin(w)) * r; }
                if (prev != null)
                    for (int j = 0; j < sides; j++)
                    {
                        Vector3 want = (prev[j] + prev[j + 1] + ring[j] + ring[j + 1]) / 4 - (c + prevC) / 2;
                        Quad(m, t, prev[j], prev[j + 1], ring[j + 1], ring[j], want, j / (float)sides, (i - 1f) / n * 4, (j + 1f) / sides, k * 4);
                    }
                prev = ring; prevC = c;
            }
        }
    }
}
