using System.Collections.Generic;
using ScoopThePoop.Core;
using UnityEngine;

namespace ScoopThePoop
{
    /// <summary>Affiche la pièce, la saleté, l'outil en main et les éclats.</summary>
    sealed class RoomView : MonoBehaviour
    {
        sealed class StainView { public Stain Data; public Texture2D Tex; public byte[] Pixels; public GameObject Go; public Material Mat; public Mesh Mesh; }
        sealed class LumpView { public Lump Data; public GameObject Go; public Mesh Mesh; public float Shake, Flight; public Vector3 From; }
        struct Bit { public Transform T; public Vector3 V; public float Life, Gravity; }

        readonly Dictionary<(Skin, RoomKind), Material> materials = new Dictionary<(Skin, RoomKind), Material>();
        readonly List<GameObject> decor = new List<GameObject>();
        RoomModel shownModel;
        readonly List<StainView> stains = new List<StainView>();
        readonly List<LumpView> lumps = new List<LumpView>();
        readonly List<Transform> marks = new List<Transform>();
        readonly List<Bit> bits = new List<Bit>();
        readonly Stack<Transform>[] idle = { new Stack<Transform>(), new Stack<Transform>() };
        readonly GameObject[,] tools = new GameObject[5, 6];
        readonly GameObject[] robots = new GameObject[3];
        Shader solid, stainShader, flat;
        Mesh bitMesh, markMesh;
        Material bitClean, bitPoop, markMat;
        Transform decorRoot, dirtRoot, hand;
        GameObject shown;
        CleaningRoom room;
        GolemView golem;
        public GolemView Golem => golem;

        public void Init()
        {
            solid = Resources.Load<Shader>("Scoop/ScoopSolid");
            stainShader = Resources.Load<Shader>("Scoop/ScoopStain");
            flat = Resources.Load<Shader>("Scoop/ScoopFlat");
            decorRoot = new GameObject("Décor").transform;
            decorRoot.SetParent(transform);
            dirtRoot = new GameObject("Saleté").transform;
            dirtRoot.SetParent(transform);
            golem = new GameObject("Golem").AddComponent<GolemView>();
            golem.transform.SetParent(transform);
            hand = new GameObject("Main").transform;
            hand.SetParent(transform);

            var s = new Shapes(4); s.Sphere(Skin.Paper, .013f, System.Numerics.Matrix4x4.Identity, 2);
            bitMesh = Convert.Build(s.Meshes[0]);
            s = new Shapes(4); s.Lathe(Skin.Paper, System.Numerics.Matrix4x4.Identity, 0, 0, .04f, .09f, 0, .09f);
            markMesh = Convert.Build(s.Meshes[0]);
            bitClean = Flat(Look.Clean, 4); bitPoop = Flat(Look.Poop, 4); markMat = Flat(Look.Mark, 8);
        }

        Material Flat(int color, int zTest)
        {
            var m = new Material(flat);
            Color c = Convert.Rgb(color);
            m.SetVector("_Tint", new Vector4(c.r, c.g, c.b, 1));
            m.SetFloat("_ZTest", zTest);
            return m;
        }

        Material MaterialFor(Skin s, RoomKind kind = RoomKind.Nook)
        {
            if (!Look.Themed(s)) kind = RoomKind.Nook; // une seule version pour toutes les salles
            if (materials.TryGetValue((s, kind), out var m)) return m;
            m = new Material(solid) { mainTexture = Convert.Build(Look.Texture(s, kind)) };
            m.SetFloat("_CanGlow", s == Skin.Soft || s == Skin.Sticky || s == Skin.Crust || s == Skin.Clog || s == Skin.Fossil ? 1 : 0);
            return materials[(s, kind)] = m;
        }

        static GameObject Add(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public void Show(CleaningRoom r)
        {
            if (room != null) { room.Cleaned -= OnCleaned; room.Appeared -= AddStain; }
            foreach (var s in stains) { Destroy(s.Go); Destroy(s.Tex); Destroy(s.Mat); Destroy(s.Mesh); }
            foreach (var l in lumps) { Destroy(l.Go); Destroy(l.Mesh); }
            stains.Clear(); lumps.Clear();
            room = r;
            room.Cleaned += OnCleaned;
            room.Appeared += AddStain;
            if (shownModel != r.Model)
            {
                foreach (var g in decor) { Destroy(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); }
                decor.Clear();
                foreach (var m in r.Model.Meshes) decor.Add(Add(m.Skin.ToString(), Convert.Build(m), MaterialFor(m.Skin, r.Model.Kind), decorRoot));
                shownModel = r.Model;
            }
            foreach (var d in r.Stains) AddStain(d);
            if (r.Golem != null) golem.Show(r.Golem, skin => { var m = new Material(MaterialFor(skin)); m.SetFloat("_CanGlow", 0); return m; });
            else { golem.Clear(); foreach (var l in r.Lumps) AddLump(l); }
        }

        void AddStain(Stain d)
        {
            var quad = new MeshData(Skin.Soft);
            var a = d.CellPoint(0, 0); var b = d.CellPoint(Stain.Cells, 0); var c = d.CellPoint(Stain.Cells, Stain.Cells); var e = d.CellPoint(0, Stain.Cells);
            System.Numerics.Vector2 U(float x, float y) => new System.Numerics.Vector2(x, y);
            quad.Tri(a, b, c, U(0, 0), U(1, 0), U(1, 1), d.Normal);
            quad.Tri(a, c, e, U(0, 0), U(1, 1), U(0, 1), d.Normal);
            var tex = Convert.Build(d.Image);
            tex.wrapMode = TextureWrapMode.Clamp;
            var v = new StainView { Data = d, Tex = tex, Pixels = (byte[])d.Image.Rgba.Clone(), Mat = new Material(stainShader) { mainTexture = tex }, Mesh = Convert.Build(quad) };
            v.Mat.renderQueue = 3000 + stains.Count; // ordre stable quand deux traces se recouvrent
            v.Go = Add("Trace", v.Mesh, v.Mat, dirtRoot);
            stains.Add(v);
        }

        LumpView AddLump(Lump l)
        {
            var mesh = Convert.Build(Look.Lump(l.Kind, l.Radius, l.Seed));
            var go = Add(Balance.DirtName(l.Kind), mesh, MaterialFor(Look.SkinOf(l.Kind)), dirtRoot);
            go.transform.position = l.Base.U();
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, l.Normal.U());
            var v = new LumpView { Data = l, Go = go, Mesh = mesh };
            lumps.Add(v);
            return v;
        }

        const float FlightTime = .7f;

        /// <summary>Une crotte jaillit de la cuvette et retombe à sa place.</summary>
        public void Spit(Lump l, Vector3 from)
        {
            var v = AddLump(l);
            v.Flight = FlightTime; v.From = from + Vector3.up * .2f;
            Burst(v.From, 4, false);
        }

        void OnCleaned(System.Numerics.Vector3 at, DirtKind kind) => Burst(at.U(), 12, true);

        public void Burst(Vector3 at, int count, bool clean)
        {
            for (int i = 0; i < count && bits.Count < 160; i++)
            {
                var pool = idle[clean ? 0 : 1];
                Transform t = pool.Count > 0 ? pool.Pop() : Add("Éclat", bitMesh, clean ? bitClean : bitPoop, transform).transform;
                t.gameObject.SetActive(true);
                t.position = at;
                t.name = clean ? "Étincelle" : "Éclat";
                Vector3 v = Random.insideUnitSphere * .9f; v.y = Mathf.Abs(v.y) * 1.6f + (clean ? .2f : 0);
                bits.Add(new Bit { T = t, V = v, Life = Random.Range(.4f, .85f), Gravity = clean ? 1.2f : 6f });
            }
        }

        public void ShakeLump(Lump l) { golem.Shake(l); foreach (var v in lumps) if (v.Data == l) v.Shake = .1f; }

        /// <summary>Place l'outil contre le point visé, orienté depuis l'œil.</summary>
        public void ShowTool(Tool tool, int level, Vector3 eye, Vector3 dir, float distance, bool working, bool visible)
        {
            var go = tools[(int)tool, level];
            if (go == null)
            {
                go = new GameObject(tool + " " + (level + 1));
                go.transform.SetParent(hand, false);
                go.transform.localRotation = Quaternion.Euler(14.3f, 0, 0) * Quaternion.Euler(0, 0, 6.9f);
                foreach (var m in Look.ToolModel(tool, level).Meshes) Add(m.Skin.ToString(), Convert.Build(m), MaterialFor(m.Skin), go.transform);
                tools[(int)tool, level] = go;
            }
            if (shown != go) { if (shown != null) shown.SetActive(false); shown = go; }
            go.SetActive(visible);
            Vector3 p = eye + dir * Mathf.Clamp(distance - .02f, .45f, 1.1f);
            // la ventouse pompe, le burin frappe, les autres outils tremblent
            if (working && tool == Tool.Plunger) p -= dir * (.05f + .05f * Mathf.Sin(Time.time * 11));
            else if (working && tool == Tool.Chisel) p -= dir * (.05f * Mathf.Repeat(Time.time * (level > 0 ? 12 : 4), 1));
            else if (working) p += new Vector3(Mathf.Sin(Time.time * 38) * .01f, Mathf.Cos(Time.time * 31) * .008f, 0);
            hand.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
        }

        /// <summary>Le robot qui frotte tout seul. robot : null pour le cacher.</summary>
        public void ShowRobot(Robot robot, int level)
        {
            for (int i = 0; i < robots.Length; i++) if (robots[i] != null) robots[i].SetActive(robot != null && i == level);
            if (robot == null) return;
            if (robots[level] == null)
            {
                robots[level] = new GameObject("Robot " + (level + 1));
                robots[level].transform.SetParent(transform, false);
                foreach (var m in Look.RobotModel(level).Meshes) Add(m.Skin.ToString(), Convert.Build(m), MaterialFor(m.Skin), robots[level].transform);
            }
            Vector3 up = robot.Up.U(), at = robot.Position.U() + up * (Mathf.Sin(Time.time * 5) * .01f);
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, Time.time * (robot.Working ? 420 : 60) % 360, 0);
            robots[level].transform.SetPositionAndRotation(at, turn);
            if (robot.Working && Random.value < Time.deltaTime * 5) Burst(at - up * .06f, 1, true);
        }

        /// <summary>Flèches au-dessus de ce qui reste. extra : repères en plus, pour la chasse d'eau ou le tutoriel.</summary>
        public void ShowMarks(bool on, params Vector3[] extra)
        {
            int n = 0;
            float bob = Mathf.Sin(Time.time * 5) * .02f;
            void Mark(Vector3 p)
            {
                if (n == marks.Count) { var g = Add("Flèche", markMesh, markMat, transform); marks.Add(g.transform); }
                marks[n].gameObject.SetActive(true);
                marks[n++].position = p + Vector3.up * bob;
            }
            if (on && Time.time % .6f < .42f)
            {
                foreach (var l in lumps) if (!l.Data.Gone) Mark(l.Data.Center.U() + Vector3.up * (l.Data.Radius + .06f));
                foreach (var s in stains) if (!s.Data.Gone) Mark(Dirtiest(s.Data));
            }
            foreach (var p in extra) Mark(p);
            for (int i = n; i < marks.Count; i++) marks[i].gameObject.SetActive(false);
        }

        /// <summary>Endroit où pointer la flèche du tutoriel : la saleté de ce type la plus proche.</summary>
        public Vector3? Nearest(DirtKind kind, Vector3 from)
        {
            Vector3? best = null;
            void Try(Vector3 p) { if (best == null || (p - from).sqrMagnitude < (best.Value - from).sqrMagnitude) best = p; }
            if (Balance.IsStain(kind)) { foreach (var s in stains) if (!s.Data.Gone && s.Data.Kind == kind) Try(Dirtiest(s.Data)); }
            else foreach (var l in lumps) if (!l.Data.Gone && l.Data.Kind == kind) Try(l.Data.Center.U() + Vector3.up * (l.Data.Radius + .06f));
            return best;
        }

        /// <summary>Milieu de ce qui reste d'une trace.</summary>
        static Vector3 Dirtiest(Stain s)
        {
            float x = 0, y = 0, w = 0;
            for (int i = 0; i < s.Amount.Length; i++) { float a = s.Amount[i]; if (a <= 0) continue; x += (i % Stain.Cells + .5f) * a; y += (i / Stain.Cells + .5f) * a; w += a; }
            return w > 0 ? s.CellPoint(x / w, y / w).U() + Vector3.up * .05f : s.Center.U();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit b = bits[i];
                b.Life -= dt;
                if (b.Life <= 0)
                {
                    b.T.gameObject.SetActive(false);
                    idle[b.Gravity < 2 ? 0 : 1].Push(b.T);
                    bits.RemoveAt(i);
                    continue;
                }
                b.V.y -= b.Gravity * dt;
                b.T.position += b.V * dt;
                b.T.localScale = Vector3.one * Mathf.Min(1, b.Life * 3);
                bits[i] = b;
            }
        }

        void LateUpdate()
        {
            foreach (var s in stains)
            {
                if (!s.Data.Changed) continue;
                s.Data.Changed = false;
                s.Go.SetActive(!s.Data.Gone);
                if (s.Data.Gone) continue;
                for (int i = 0; i < s.Data.Amount.Length; i++) s.Pixels[i * 4 + 3] = (byte)(s.Data.Amount[i] * 255);
                s.Tex.LoadRawTextureData(s.Pixels);
                s.Tex.Apply(false);
            }
            foreach (var l in lumps)
            {
                if (l.Data.Gone) { if (l.Go.activeSelf) l.Go.SetActive(false); continue; }
                Vector3 k = l.Data.Scale.U();
                if (l.Shake > 0) { l.Shake -= Time.deltaTime; k *= 1 + Mathf.Sin(Time.time * 60) * .05f; }
                if (l.Flight > 0)
                {
                    l.Flight = Mathf.Max(0, l.Flight - Time.deltaTime);
                    float t = 1 - l.Flight / FlightTime;
                    l.Go.transform.position = Vector3.Lerp(l.From, l.Data.Base.U(), t) + Vector3.up * (4 * t * (1 - t) * 1.1f);
                    k *= .4f + .6f * t;
                }
                l.Go.transform.localScale = k;
            }
        }
    }
}
