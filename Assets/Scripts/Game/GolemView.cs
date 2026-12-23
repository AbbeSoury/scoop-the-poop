using System.Collections.Generic;
using ScoopThePoop.Core;
using UnityEngine;

namespace ScoopThePoop
{
    /// <summary>Affiche le golem : ses morceaux, son visage et ses réactions.</summary>
    sealed class GolemView : MonoBehaviour
    {
        sealed class Piece { public Lump Data; public Transform T; public List<Material> Mats = new List<Material>(); public float Shake; }

        const float RiseTime = 3f;
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Mesh> meshes = new List<Mesh>();
        Golem golem;
        Transform body, face, mouth;
        readonly Transform[] pupils = new Transform[2], brows = new Transform[2];
        float risen, wiggle;

        /// <summary>1 quand il est debout.</summary>
        public float Risen => Mathf.Clamp01(risen / RiseTime);

        /// <summary>Construit ce golem, encore sous l'herbe. material : matière neuve pour une couleur.</summary>
        public void Show(Golem g, System.Func<Skin, Material> material)
        {
            Clear();
            golem = g;
            risen = 0;
            body = Child("Golem", transform);
            body.position = Golem.Position.U();
            foreach (var l in g.Parts)
            {
                var p = new Piece { Data = l, T = Child(Golem.NameOf(l.Part), body) };
                p.T.localPosition = (l.Center - Golem.Position).U();
                if (l.Part == GolemPart.Plate) p.T.localRotation = Quaternion.FromToRotation(Vector3.up, l.Normal.U());
                if (l.Part == GolemPart.Clog) p.T.localRotation = Quaternion.FromToRotation(Vector3.up, l.Normal.U());
                Build(Look.GolemPiece(l.Part, g.Tour, l.Radius, l.Seed), p.T, material, p.Mats);
                pieces.Add(p);
            }
            face = Child("Visage", body);
            Build(Look.GolemFace(), face, material, null);
            mouth = Child("Bouche", face); Build(Look.GolemMouth(), mouth, material, null);
            for (int i = 0; i < 2; i++) { brows[i] = Child("Sourcil", face); Build(Look.GolemBrow(), brows[i], material, null); pupils[i] = Child("Pupille", face); Build(Look.GolemPupil(), pupils[i], material, null); }
            Pose(Vector3.zero, 0);
        }

        static Transform Child(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

        void Build(Shapes s, Transform parent, System.Func<Skin, Material> material, List<Material> keep)
        {
            foreach (var m in s.Meshes)
            {
                var mesh = Convert.Build(m); meshes.Add(mesh);
                var mat = material(m.Skin);
                var go = Child(m.Skin.ToString(), parent).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                mats.Add(mat); keep?.Add(mat);
            }
        }
        readonly List<Material> mats = new List<Material>();

        public void Clear()
        {
            if (body != null) { body.gameObject.SetActive(false); Destroy(body.gameObject); }
            foreach (var m in meshes) Destroy(m);
            foreach (var m in mats) Destroy(m);
            meshes.Clear(); mats.Clear(); pieces.Clear();
            body = null; golem = null;
        }

        public void Shake(Lump l) { foreach (var p in pieces) if (p.Data == l) { p.Shake = .12f; wiggle = .3f; } }

        /// <summary>Où pointer la flèche : la partie sensible la plus proche, ou null.</summary>
        public Vector3? Mark(Vector3 eye)
        {
            Vector3? best = null; float close = 1e9f;
            foreach (var p in pieces)
            {
                if (!golem.Sensitive(p.Data)) continue;
                Vector3 at = p.Data.Center.U(), side = eye - at; side.y = 0;
                float d = side.sqrMagnitude + (Vector3.Dot(side, p.Data.Normal.U()) < 0 ? 4 : 0);
                if (d >= close) continue;
                close = d;
                // devant la partie, du côté du joueur : une couche de tronc cacherait une flèche posée dessus
                best = at + side.normalized * (p.Data.Radius + .05f) + Vector3.up * .06f;
            }
            return best;
        }

        /// <summary>Une image de vie. eye : yeux du joueur, que le golem suit du regard.</summary>
        public void Pose(Vector3 eye, float dt)
        {
            if (body == null) return;
            risen += dt; wiggle = Mathf.Max(0, wiggle - dt);
            float up = Mathf.SmoothStep(0, 1, Risen), time = Time.time;
            float jitter = Risen < 1 ? Mathf.Sin(time * 47) * .03f : 0;
            body.position = Golem.Position.U() + new Vector3(jitter, (up - 1) * 2f, 0);
            float breath = Mathf.Sin(time * 2.2f) * .012f, tickle = wiggle > 0 ? Mathf.Sin(time * 26) * 3f : 0;
            body.localScale = new Vector3(1 - breath, 1 + breath, 1 - breath);
            body.rotation = Quaternion.Euler(0, tickle, tickle * .5f);

            Piece host = null;
            foreach (var p in pieces)
            {
                bool on = golem.Solid(p.Data) || p.Data.Part == GolemPart.Clog && !p.Data.Gone;
                p.T.gameObject.SetActive(on);
                if (!on) continue;
                float glow = Risen >= 1 && golem.Sensitive(p.Data) ? 1 : 0;
                foreach (var m in p.Mats) m.SetFloat("_CanGlow", glow);
                Vector3 k = p.Data.Scale.U();
                bool layer = p.Data.Part >= GolemPart.LayerTop && p.Data.Part <= GolemPart.LayerBottom;
                if (layer) { float left = p.Data.Left / p.Data.Total; k = new Vector3(.75f + .25f * left, .35f + .65f * left, .75f + .25f * left); }
                if (p.Shake > 0) { p.Shake -= dt; k *= 1 + Mathf.Sin(time * 60) * .04f; }
                p.T.localScale = k;
                // une couche s'écrase vers le bas, elle ne flotte pas
                Vector3 home = (p.Data.Center - Golem.Position).U();
                if (layer) p.T.localPosition = home + Vector3.down * ((1 - k.y) * Look.GolemLayerHalf);
                if (p.Data.Part == GolemPart.Head) host = p;
                else if (host == null && (layer || p.Data.Part == GolemPart.Heart)) host = p;
            }
            foreach (var p in pieces) if (p.Data.Part == GolemPart.Head && !p.Data.Gone) host = p;
            face.gameObject.SetActive(host != null);
            if (host == null) return;

            bool head = host.Data.Part == GolemPart.Head;
            Vector3 center = host.T.localPosition, look = eye - (body.position + center); look.y = 0;
            // la tête suit le joueur ; sur le tronc, le visage reste devant et seules les pupilles bougent
            Quaternion turn = head && look.sqrMagnitude > .01f ? Quaternion.LookRotation(look) : Quaternion.Euler(0, 180, 0);
            if (head) host.T.localRotation = turn;
            float r = host.Data.Radius * host.T.localScale.x;
            face.localRotation = turn;
            face.localPosition = center + turn * new Vector3(0, head ? .02f : .08f * host.T.localScale.y, r * (head ? .93f : .86f));
            Vector3 seen = Quaternion.Inverse(turn) * (eye - body.TransformPoint(face.localPosition)).normalized;
            for (int i = 0; i < 2; i++) pupils[i].localPosition = new Vector3((i * 2 - 1) * Look.GolemEyeGap + Mathf.Clamp(seen.x, -1, 1) * .022f, .05f + Mathf.Clamp(seen.y, -1, 1) * .02f, .05f);
            // fier, inquiet, puis vexé
            float tilt = golem.Stage == GolemStage.Shell ? 4 : golem.Stage == GolemStage.Limbs ? -22 : 24;
            for (int i = 0; i < 2; i++)
            {
                brows[i].localPosition = new Vector3((i * 2 - 1) * Look.GolemEyeGap, golem.Stage == GolemStage.Shell ? .16f : .145f, .05f);
                brows[i].localRotation = Quaternion.Euler(0, 0, (i * 2 - 1) * tilt);
            }
            Transform plug = null; bool plugged = false;
            foreach (var p in pieces) if (p.Data.Part == GolemPart.Clog) { plug = p.T; plugged = !p.Data.Gone; }
            mouth.localScale = plugged ? new Vector3(1.5f, 2f, 1) : golem.Stage == GolemStage.Shell ? new Vector3(1.3f, 1, 1) : wiggle > 0 ? new Vector3(.9f, 2.4f, 1) : new Vector3(.9f, .7f, 1);
            if (plugged && golem.Stage < GolemStage.Clog)
            {
                // tant qu'il a sa tête, le bouchon est dans la bouche
                plug.localPosition = face.localPosition + turn * new Vector3(0, -.1f, 0);
                plug.localRotation = turn * Quaternion.Euler(90, 0, 0);
                plug.localScale = Vector3.one * .6f;
            }
            else if (plugged)
            {
                foreach (var p in pieces) if (p.T == plug) { plug.localPosition = (p.Data.Center - Golem.Position).U() + Vector3.down * .03f; plug.localRotation = Quaternion.FromToRotation(Vector3.up, p.Data.Normal.U()); }
            }
        }
    }
}
