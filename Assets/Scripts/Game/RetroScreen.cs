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

            Shader.SetGlobalVector("_ScoopSky", Convert.Linear(Look.Sky, Look.AmbientPower));
            Shader.SetGlobalVector("_ScoopGround", Convert.Linear(Look.Ground, Look.AmbientPower));
            Shader.SetGlobalVector("_ScoopFogColor", Convert.Linear(Look.FogColor, 1));
            Shader.SetGlobalVector("_ScoopLamp", Convert.Linear(Look.Lamp, 1, Look.LampRange));
            Shader.SetGlobalVector("_ScoopFog", new Vector4(Look.FogStart, Look.FogEnd, Look.Exposure, Look.LampDecay));
            Resize();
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
            // le néon faiblit par instants
            float a = Look.LampPower * (Mathf.FloorToInt(Time.time * 7) % 41 == 0 ? .7f : 1);
            Vector3 p = Look.LampA.U(), q = Look.LampB.U();
            Shader.SetGlobalVector("_ScoopLampA", new Vector4(p.x, p.y, p.z, a));
            Shader.SetGlobalVector("_ScoopLampB", new Vector4(q.x, q.y, q.z, Look.LampPower * .6f));
        }

        void OnDestroy() { if (target != null) target.Release(); }
    }
}
