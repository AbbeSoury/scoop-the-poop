using ScoopThePoop.Core;
using UnityEngine;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace ScoopThePoop
{
    /// <summary>Passe les données du dossier Core vers les types de Unity.</summary>
    static class Convert
    {
        public static Vector3 U(this V3 v) => new Vector3(v.X, v.Y, v.Z);
        public static V3 N(this Vector3 v) => new V3(v.x, v.y, v.z);
        public static Vector2 U(this V2 v) => new Vector2(v.X, v.Y);

        public static Color Rgb(int hex, float a = 1) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, a);

        /// <summary>Couleur en lumière linéaire, à passer aux shaders par SetGlobalVector.</summary>
        public static Vector4 Linear(int hex, float power, float w = 1)
        {
            Color c = Rgb(hex).linear;
            return new Vector4(c.r * power, c.g * power, c.b * power, w);
        }

        public static Mesh Build(MeshData d)
        {
            int n = d.Positions.Count;
            var p = new Vector3[n]; var nn = new Vector3[n]; var uv = new Vector2[n]; var t = new int[n];
            for (int i = 0; i < n; i++) { p[i] = d.Positions[i].U(); nn[i] = d.Normals[i].U(); uv[i] = d.Uvs[i].U(); t[i] = i; }
            var m = new Mesh { name = d.Skin.ToString(), vertices = p, normals = nn, uv = uv, triangles = t };
            m.RecalculateBounds();
            return m;
        }

        public static Texture2D Build(PixelImage i)
        {
            // linear: true : les shaders lisent les couleurs brutes et font eux-mêmes la conversion
            var t = new Texture2D(i.W, i.H, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            t.LoadRawTextureData(i.Rgba);
            t.Apply(false);
            return t;
        }
    }
}
