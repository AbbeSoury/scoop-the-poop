using System;

namespace ScoopThePoop.Core
{
    /// <summary>Image RGBA en mémoire. La ligne 0 est en bas, comme dans Unity.</summary>
    public sealed class PixelImage
    {
        public readonly int W, H;
        public readonly byte[] Rgba;
        public PixelImage(int w, int h) { W = w; H = h; Rgba = new byte[w * h * 4]; }

        public void Set(int x, int y, int rgb, float alpha = 1f)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = (y * W + x) * 4;
            for (int c = 0; c < 3; c++)
            {
                int v = rgb >> (16 - 8 * c) & 255;
                Rgba[i + c] = (byte)(Rgba[i + c] + (v - Rgba[i + c]) * alpha + .5f);
            }
            Rgba[i + 3] = Math.Max(Rgba[i + 3], (byte)(alpha * 255));
        }

        public void Fill(int rgb) => Rect(0, 0, W, H, rgb);
        public void Rect(int x, int y, int w, int h, int rgb, float alpha = 1f)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, rgb, alpha);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, int rgb, float alpha = 1f)
        {
            for (int y = (int)(cy - ry) - 1; y <= cy + ry + 1; y++)
                for (int x = (int)(cx - rx) - 1; x <= cx + rx + 1; x++)
                {
                    float dx = (x + .5f - cx) / rx, dy = (y + .5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, rgb, alpha);
                }
        }

        public void Speckle(Rng r, int n, int[] colors, float alpha)
        {
            for (int i = 0; i < n; i++) Set(r.Int(W), r.Int(H), colors[r.Int(colors.Length)], alpha * r.Next());
        }

        // Petite police 3 x 5, une ligne de 3 bits par rangée, de haut en bas.
        const string Letters = "ACDEGILMNOPRSTV";
        static readonly int[] Glyphs = { 0x2BED, 0x7247, 0x6B6E, 0x79A7, 0x796F, 0x7497, 0x4927, 0x5FED, 0x7B6D, 0x7B6F, 0x7BE4, 0x7BF5, 0x79CF, 0x7492, 0x5B6A };

        public void Text(string text, int centerX, int top, int rgb, int scale = 1)
        {
            int x = centerX - (text.Length * 4 - 1) * scale / 2;
            foreach (char ch in text)
            {
                int g = Letters.IndexOf(ch);
                if (g >= 0)
                    for (int b = 0; b < 15; b++)
                        if ((Glyphs[g] >> (14 - b) & 1) == 1) Rect(x + b % 3 * scale, top - (b / 3 + 1) * scale, scale, scale, rgb);
                x += 4 * scale;
            }
        }
    }
}
