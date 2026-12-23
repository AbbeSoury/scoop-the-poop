using System.Collections;
using ScoopThePoop.Core;
using UnityEngine;

namespace ScoopThePoop
{
    /// <summary>Chef d'orchestre : états de la partie, entrées, joueur. Se crée tout seul quand on lance le jeu.</summary>
    sealed class Game : MonoBehaviour
    {
        enum State { Title, Cleaning, Flush, Paying, Shop, Paused, End }

        const string SaveKey = "scoop.save", SenseKey = "scoop.mouse", LessonKey = "scoop.lessons";
        static readonly Vector3 Start0 = new Vector3(.2f, 0, -1.3f);

        State state, before;
        Career career;
        RoomModel model;
        CleaningRoom room;
        RetroScreen screen;
        RoomView view;
        Hud hud;
        Sound sound;
        readonly FreeHandView look = new FreeHandView();
        Tool tool;
        Tutorial tutorial;
        Vector3 feet;
        float seconds, sensitivity, walked;
        bool highlighted, started; // started : le chronomètre part au premier coup d'outil
        int skipMouse; // images où l'on ignore la souris, qui saute quand le curseur se bloque

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Scoop the Poop").AddComponent<Game>();

        void Awake()
        {
            Application.targetFrameRate = 60;
            career = Career.Load(PlayerPrefs.GetString(SaveKey, ""));
            sensitivity = PlayerPrefs.GetFloat(SenseKey, 2f);
            tutorial = new Tutorial(PlayerPrefs.GetInt(LessonKey, 0));
            model = new RoomModel();
            screen = Child<RetroScreen>("Écran");
            sound = Child<Sound>("Sons");
            view = Child<RoomView>("Pièce");
            view.Init(model);
            hud = Child<Hud>("Interface");
            hud.Init();
            hud.Clicked = () => sound.Play(Sfx.Click);
            if (career.Finished) NewCareer();
            LoadToilet();
            ShowTitle();
        }

        T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            return go.AddComponent<T>();
        }

        // ---------- états ----------
        void Set(State s)
        {
            state = s;
            bool free = s == State.Cleaning || s == State.Flush || s == State.Paying;
            Cursor.lockState = free ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !free;
            Time.timeScale = s == State.Paused ? 0 : 1;
            hud.ShowGame(s != State.Title);
            if (free) hud.Close();
            skipMouse = 2;
        }

        void NewCareer() { career = new Career(); tutorial.Forget(); Save(); }
        void Save() { PlayerPrefs.SetString(SaveKey, career.Save()); PlayerPrefs.SetInt(LessonKey, tutorial.Learned); PlayerPrefs.Save(); }

        void LoadToilet()
        {
            room = new CleaningRoom(model, career.Toilet);
            room.Cleaned += (p, k) => { sound.Play(Sfx.Clean, .1f, .6f); tutorial.Cleaned(k); };
            view.Show(room);
            feet = Start0;
            look.Yaw = 0; look.Pitch = 14; look.Hand = default;
            seconds = 0; highlighted = started = false; tool = Tool.Shovel;
            tutorial.Begin(Balance.Toilets[career.Toilet], career.Toilet == 0);
        }

        void ShowTitle()
        {
            Set(State.Title);
            bool started = career.Toilet > 0;
            hud.Title(started, () => { if (started) ShowShop("Content de te revoir !"); else StartToilet(); },
                () => { NewCareer(); LoadToilet(); StartToilet(); }, Quit);
        }

        void StartToilet()
        {
            Set(State.Cleaning);
            if (career.Toilet > 0) hud.Say(NewDirtMessage(career.Toilet), 3.5f);
        }

        static string NewDirtMessage(int i)
        {
            ToiletSpec now = Balance.Toilets[i], old = Balance.Toilets[i - 1];
            if (now.Crusts > 0 && old.Crusts == 0) return "Des croûtes sèches ! Sors le grattoir";
            if (now.Sticky > 0 && old.Sticky == 0) return "Des crottes collantes, bien plus tenaces";
            return "Encore plus sale que la précédente";
        }

        void ShowShop(string intro)
        {
            Set(State.Shop);
            hud.Shop(career, intro, t =>
            {
                if (!career.Buy(t)) return;
                Save();
                sound.Play(Sfx.Money);
                ShowShop(career.Current(t).Name + " : c'est à toi !");
            }, () => { LoadToilet(); StartToilet(); });
        }

        void Pause()
        {
            before = state;
            Set(State.Paused);
            hud.Pause(sensitivity, sound.MusicOn, () => Set(before), d =>
            {
                sensitivity = Mathf.Clamp(sensitivity + d, .4f, 6f);
                PlayerPrefs.SetFloat(SenseKey, sensitivity);
                RedrawPause();
            }, () => { sound.MusicOn = !sound.MusicOn; RedrawPause(); },
                () => { tutorial.Forget(); tutorial.Begin(Balance.Toilets[career.Toilet], true); if (before == State.Flush) tutorial.RoomDone(); Set(before); },
                () => { LoadToilet(); ShowTitle(); });
        }

        void RedrawPause() { State b = before; Pause(); before = b; }

        IEnumerator Pay()
        {
            Set(State.Paying);
            tutorial.Flushed();
            sound.Play(Sfx.Flush);
            view.Burst(RoomModel.FlushButton.U(), 30, true);
            hud.Say("Pschhhhh !");
            yield return new WaitForSeconds(1.5f);
            float t = seconds;
            int pay = career.CompleteToilet(t);
            Save();
            sound.Play(Sfx.Money);
            hud.Say($"+ {pay} €");
            yield return new WaitForSeconds(1.2f);
            if (career.Finished) { Set(State.End); hud.End(career, () => { NewCareer(); LoadToilet(); StartToilet(); }, Quit); }
            else ShowShop($"Toilette propre en {(int)t / 60}:{(int)t % 60:00}. Tu gagnes {pay} €.");
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnApplicationFocus(bool on) { if (!on && (state == State.Cleaning || state == State.Flush)) Pause(); }

        // ---------- chaque image ----------
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (state == State.Cleaning || state == State.Flush) { Pause(); return; }
                if (state == State.Paused) { Set(before); return; }
            }
            if (state == State.Title) { look.Yaw = Mathf.Sin(Time.time * .25f) * 16; look.Pitch = 14; PlaceCamera(); }
            bool playing = state == State.Cleaning || state == State.Flush;
            var did = new PlayerInput();
            if (playing && Input.GetKeyDown(KeyCode.T) && tutorial.Current != Lesson.None) { tutorial.Skip(); Save(); }
            bool help = playing && Input.GetKey(KeyCode.F);
            bool held = playing && Input.GetMouseButton(0);
            if (playing)
            {
                PickTool();
                float mouse = skipMouse-- > 0 ? 0 : sensitivity;
                float mx = Input.GetAxisRaw("Mouse X") * mouse, my = Input.GetAxisRaw("Mouse Y") * mouse, was = walked;
                look.Step(mx, my, held, dt, RetroScreen.Fov, screen.Aspect);
                Walk(dt);
                did.Turned = Mathf.Abs(mx) + Mathf.Abs(my); did.Walked = walked - was;
                PlaceCamera();
            }

            Vector3 eye = screen.Cam.transform.position, dir = look.HandDirection(RetroScreen.Fov, screen.Aspect).U();
            ToolLevel level = career.Current(tool);
            AimHit hit = room.Aim(eye.N(), dir.N(), level.Radius);
            bool working = false;
            if (state == State.Cleaning)
            {
                float dirty = room.StainPointsLeft;
                if (held) working = Clean(hit, level, dt); else room.Release();
                started |= working;
                if (started) seconds += dt;
                did.Tool = tool; did.Help = help; did.StainPoints = dirty - room.StainPointsLeft;
                tutorial.Step(did);
                if (room.Highlight && !highlighted) { highlighted = true; hud.Say("Presque ! Finis ce qui brille"); }
                if (room.Done)
                {
                    room.FinishAll();
                    tutorial.RoomDone();
                    Set(State.Flush);
                    hud.Say("Impeccable ! Tire la chasse", 9999);
                }
            }
            else if (state == State.Flush && Input.GetMouseButtonDown(0) && hit.Tank && hit.InReach) StartCoroutine(Pay());

            bool marks = state == State.Cleaning && (help || highlighted);
            Shader.SetGlobalFloat("_ScoopGlow", marks ? .5f + .5f * Mathf.Sin(Time.time * 6) : 0);
            Vector3? point = state == State.Flush ? RoomModel.FlushButton.U() + Vector3.up * .06f : (Vector3?)null;
            if (state == State.Cleaning && !marks && tutorial.Target.HasValue) point = view.Nearest(tutorial.Target.Value, eye);
            view.ShowMarks(marks, point);
            hud.ShowLesson(tutorial);
            view.ShowTool(tool, career.LevelOf(tool), eye, dir, hit.Hit ? hit.Distance : 2, working, state != State.Title);
            hud.Refresh(career, state == State.Cleaning || state == State.Paused ? room.Progress / Balance.DoneAt : 1, seconds, tool);
            hud.Target(state == State.Cleaning ? hit : new AimHit { Hit = hit.Hit, InReach = hit.InReach }, look.Hand.U(), tool);
        }

        bool Clean(AimHit hit, ToolLevel level, float dt)
        {
            WorkResult r = room.Work(tool, level, hit, dt);
            if (r == WorkResult.Nothing) return false;
            if (hit.Lump != null) view.ShakeLump(hit.Lump);
            if (r == WorkResult.WrongTool) { sound.Play(Sfx.Denied, .5f, .4f); return true; }
            sound.Play(tool == Tool.Brush ? Sfx.Scrub : tool == Tool.Shovel ? Sfx.Scoop : Sfx.Scrape, .2f, .55f);
            if (Random.value < dt * 12) view.Burst(hit.Point.U(), 1, tool == Tool.Brush);
            return true;
        }

        void PickTool()
        {
            int t = (int)tool;
            for (int i = 0; i < 3; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) t = i;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0) t = (t + (wheel < 0 ? 1 : 2)) % 3;
            if (t == (int)tool) return;
            tool = (Tool)t;
            room.Release();
            sound.Play(Sfx.Click);
        }

        void Walk(float dt)
        {
            // ZQSD et WASD marchent tous les deux, comme les flèches
            float x = 0, z = 0;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) z += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) z -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1;
            if (x == 0 && z == 0) return;
            Vector3 move = Quaternion.Euler(0, look.Yaw, 0) * new Vector3(x, 0, z).normalized * (Balance.WalkSpeed * dt);
            Vector3 from = feet;
            feet = model.Resolve((feet + move).N()).U();
            walked += (feet - from).magnitude;
        }

        void PlaceCamera()
        {
            float bob = Mathf.Sin(walked * 7) * .018f;
            screen.Cam.transform.SetPositionAndRotation(feet + Vector3.up * (Balance.EyeHeight + bob), Quaternion.Euler(look.Pitch, look.Yaw, 0));
        }
    }
}
