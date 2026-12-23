using ScoopThePoop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ScoopThePoop
{
    /// <summary>Caméra du jeu : rend 340 lignes dans une texture, puis l'affiche en gros pixels.</summary>
    sealed class RetroScreen : MonoBehaviour
    {
        const int Lines = 340;
        public const float Fov = 60;
        public Camera Cam { get; private set; }
        public float Aspect => Screen.width / (float)Mathf.Max(1, Screen.height);
        RenderTexture target;
        RawImage image;
        RoomModel room;
        float dim = 1; // part de lumière qui reste, pendant une panne de courant

        void Awake()
        {
            // une caméra vide garde l'écran actif : l'autre rend dans une texture
            var blank = new GameObject("Caméra écran").AddComponent<Camera>();
            blank.transform.SetParent(transform);
            blank.cullingMask = 0; blank.clearFlags = CameraClearFlags.SolidColor; blank.backgroundColor = Color.black; blank.depth = 10;

            Cam = new GameObject("Caméra joueur").AddComponent<Camera>();
            Cam.transform.SetParent(transform);
            Cam.gameObject.AddComponent<AudioListener>();
            Cam.fieldOfView = Fov; Cam.nearClipPlane = .05f; Cam.farClipPlane = 20;
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = Convert.Rgb(0x0C0A18);
            Cam.allowHDR = false; Cam.allowMSAA = false;

            var canvas = new GameObject("Image").AddComponent<Canvas>();
            canvas.transform.SetParent(transform);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = -10;
            image = new GameObject("Pixels").AddComponent<RawImage>();
            image.transform.SetParent(canvas.transform, false);
            image.rectTransform.anchorMin = Vector2.zero; image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            image.material = new Material(Resources.Load<Shader>("Scoop/ScoopScreen"));

            Resize();
        }

        /// <summary>Prend la lumière et le brouillard de cette salle.</summary>
        public void Light(RoomModel m, bool blackout)
        {
            room = m;
            dim = blackout ? Contracts.DarkLight : 1;
            Shader.SetGlobalVector("_ScoopSky", Convert.Linear(Look.Sky, m.Ambient * dim));
            Shader.SetGlobalVector("_ScoopGround", Convert.Linear(Look.Ground, m.Ambient * dim));
            Shader.SetGlobalVector("_ScoopFogColor", Convert.Linear(Look.FogColor, dim));
            Shader.SetGlobalVector("_ScoopLamp", Convert.Linear(m.LampColor, 1, m.LampRange));
            Shader.SetGlobalVector("_ScoopFog", new Vector4(m.FogStart, m.FogEnd, Look.Exposure, Look.LampDecay));
        }

        /// <summary>Lampe torche tenue par le joueur, allumée seulement pendant une panne.</summary>
        public void Torch(Vector3 at, Vector3 dir)
        {
            Shader.SetGlobalVector("_ScoopTorch", new Vector4(at.x, at.y, at.z, dim < 1 ? Contracts.TorchPower : 0));
            Shader.SetGlobalVector("_ScoopTorchDir", new Vector4(dir.x, dir.y, dir.z, Contracts.TorchRange));
        }

        void Resize()
        {
            int w = Mathf.Max(16, Mathf.RoundToInt(Lines * Aspect));
            if (target != null && target.width == w) return;
            if (target != null) { Cam.targetTexture = null; target.Release(); Destroy(target); }
            target = new RenderTexture(w, Lines, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, antiAliasing = 1 };
            Cam.targetTexture = target;
            Cam.aspect = w / (float)Lines;
            image.texture = target;
            Shader.SetGlobalVector("_ScoopRes", new Vector4(w / 2f, Lines / 2f, 0, 0));
        }

        void Update()
        {
            Resize();
            if (room == null) return;
            // le néon faiblit par instants
            float a = room.LampPower * dim * (Mathf.FloorToInt(Time.time * 7) % (room.Flicker ? 19 : 41) == 0 ? .7f : 1);
            Vector3 p = room.LampA.U(), q = room.LampB.U();
            Shader.SetGlobalVector("_ScoopLampA", new Vector4(p.x, p.y, p.z, a));
            Shader.SetGlobalVector("_ScoopLampB", new Vector4(q.x, q.y, q.z, room.LampPowerB * dim));
        }

        void OnDestroy() { if (target != null) target.Release(); }
    }
}
