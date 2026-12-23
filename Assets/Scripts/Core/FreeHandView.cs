using System;
using System.Numerics;

namespace ScoopThePoop.Core
{
    /// <summary>
    /// Regard et main. Clic relâché : la souris tourne la tête. Clic maintenu : la souris déplace
    /// l'outil au centre de l'écran, et la tête ne tourne que quand l'outil atteint le bord de la zone.
    /// </summary>
    public sealed class FreeHandView
    {
        public const float Zone = .5f;      // demi-taille de la zone libre, en part de l'écran
        public const float MaxPitch = 80f;
        public float Yaw, Pitch;            // degrés ; Pitch positif = vers le bas, comme dans Unity
        public Vector2 Hand;                // position de l'outil à l'écran, de -1 à 1

        /// <summary>dx, dy : mouvement de la souris en degrés, dy positif vers le haut.</summary>
        public void Step(float dx, float dy, bool held, float dt, float fovY, float aspect)
        {
            float ty = MathF.Tan(fovY * MathF.PI / 360f), tx = ty * aspect;
            const float Deg = 180f / MathF.PI;
            if (held)
            {
                Vector2 h = Hand + new Vector2(dx / Deg / tx, dy / Deg / ty);
                var c = new Vector2(Math.Clamp(h.X, -Zone, Zone), Math.Clamp(h.Y, -Zone, Zone));
                Yaw += (h.X - c.X) * tx * Deg;
                Pitch -= (h.Y - c.Y) * ty * Deg;
                Hand = c;
            }
            else
            {
                Yaw += dx; Pitch -= dy;
                // la vue se recentre sur le point visé
                Vector2 before = Hand;
                Hand *= MathF.Exp(-dt * 12f);
                if (Hand.LengthSquared() < 1e-6f) Hand = Vector2.Zero;
                float cos = Math.Max(.3f, MathF.Cos(Pitch / Deg));
                Yaw += (MathF.Atan(before.X * tx) - MathF.Atan(Hand.X * tx)) * Deg / cos;
                Pitch -= (MathF.Atan(before.Y * ty) - MathF.Atan(Hand.Y * ty)) * Deg;
            }
            Pitch = Math.Clamp(Pitch, -MaxPitch, MaxPitch);
            Yaw %= 360f;
        }

        public Vector3 Forward => Rotate(Vector3.UnitZ);

        /// <summary>Direction visée par l'outil, dans le monde.</summary>
        public Vector3 HandDirection(float fovY, float aspect)
        {
            float ty = MathF.Tan(fovY * MathF.PI / 360f);
            return Rotate(Vector3.Normalize(new Vector3(Hand.X * ty * aspect, Hand.Y * ty, 1)));
        }

        /// <summary>Même rotation que Quaternion.Euler(Pitch, Yaw, 0) dans Unity.</summary>
        public Vector3 Rotate(Vector3 v)
        {
            float p = Pitch * MathF.PI / 180, y = Yaw * MathF.PI / 180, cp = MathF.Cos(p), sp = MathF.Sin(p), cy = MathF.Cos(y), sy = MathF.Sin(y);
            var a = new Vector3(v.X, v.Y * cp - v.Z * sp, v.Y * sp + v.Z * cp);
            return new Vector3(a.X * cy + a.Z * sy, a.Y, -a.X * sy + a.Z * cy);
        }
    }
}
