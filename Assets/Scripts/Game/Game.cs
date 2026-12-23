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

        State state, before;
        Career career;
        RoomModel model;
        Vector3[] flushMarks;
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
        bool highlighted, started; // started : le temps de travail et le robot partent au premier coup d'outil
        int current, replay = -1; // toilette affichée ; replay : toilette déjà finie que l'on refait, ou -1
        Robot robot;
        int skipMouse; // images où l'on ignore la souris, qui saute quand le curseur se bloque

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Scoop the Poop").AddComponent<Game>();

        void Awake()
        {
            Application.targetFrameRate = 60;
            career = Career.Load(PlayerPrefs.GetString(SaveKey, ""));
            sensitivity = PlayerPrefs.GetFloat(SenseKey, 2f);
            tutorial = new Tutorial(PlayerPrefs.GetInt(LessonKey, 0));
            screen = Child<RetroScreen>("Écran");
            sound = Child<Sound>("Sons");
            view = Child<RoomView>("Pièce");
            view.Init();
            hud = Child<Hud>("Interface");
            hud.Init();
            hud.Clicked = () => sound.Play(Sfx.Click);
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

        void NewCareer() { career = new Career(); replay = -1; tutorial.Forget(); Save(); }
        void Save() { PlayerPrefs.SetString(SaveKey, career.Save()); PlayerPrefs.SetInt(LessonKey, tutorial.Learned); PlayerPrefs.Save(); }

        void LoadToilet()
        {
            current = replay >= 0 ? replay : Mathf.Min(career.Toilet, Balance.Toilets.Length - 1);
            model = RoomModel.For(current);
            screen.Light(model);
            room = new CleaningRoom(model, current);
            room.Cleaned += (p, k) => { sound.Play(Sfx.Clean, .1f, .6f); tutorial.Cleaned(k); };
            robot = career.LevelOf(Gear.Robot) > 0 ? new Robot(room) : null;
            view.Show(room);
            flushMarks = model.FlushButtons.ConvertAll(b => b.U() + Vector3.up * .06f).ToArray();
            feet = model.Start.U();
            look.Yaw = model.StartYaw; look.Pitch = 14; look.Hand = default;
            seconds = 0; highlighted = started = false; tool = Tool.Shovel;
            tutorial.Begin(Balance.Toilets[current], current == 0);
        }

        void ShowTitle()
        {
            Set(State.Title);
            bool started = career.Toilet > 0 || career.Money > 0;
            hud.Title(started, () => { if (career.Toilet > 0) ShowShop("Content de te revoir !"); else if (started) StartToilet(); else Welcome(); },
                () => hud.Confirm("Effacer ta partie ?", "Ton argent et ton équipement seront perdus.", Restart, ShowTitle),
                () => hud.HowTo("Retour", ShowTitle), Quit);
        }

        /// <summary>Au début d'une partie : le principe du jeu, puis la première toilette.</summary>
        void Welcome() { Set(State.Title); hud.HowTo("C'est parti !", StartToilet); }

        void Restart() { NewCareer(); LoadToilet(); Welcome(); }

        void StartToilet()
        {
            Set(State.Cleaning);
            if (current == 0) return;
            string text = model.Name + (replay >= 0 ? "\nToilette refaite, demi-paie" : current < Balance.ToiletsPerTour ? "\n" + model.Idea : "\nTournée " + (Balance.TourOf(current) + 1) + " : c'est plus sale et plus dur");
            hud.Say(text, 5);
        }

        void ShowShop(string intro)
        {
            Set(State.Shop);
            hud.Shop(career, intro, g =>
            {
                if (!career.Buy(g)) return;
                Save();
                sound.Play(Sfx.Money);
                ShowShop(career.Current(g).Name + " : c'est à toi !");
            }, () => Leave(-1), Leave, ShowEnd);
        }

        /// <summary>Quitte la boutique pour la toilette suivante (-1) ou pour en refaire une.</summary>
        void Leave(int again) { replay = again; LoadToilet(); StartToilet(); }

        void ShowEnd()
        {
            Set(State.End);
            hud.End(career, () => ShowShop("Tu peux refaire les toilettes que tu veux."), () => hud.Confirm("Recommencer à zéro ?", "Ton argent et ton équipement seront perdus.", Restart, ShowEnd), Quit);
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
                () => { tutorial.Forget(); tutorial.Begin(Balance.Toilets[current], true); if (before == State.Flush) tutorial.RoomDone(); Set(before); },
                () => hud.HowTo("Retour", RedrawPause),
                () => { replay = -1; Save(); LoadToilet(); ShowTitle(); });
        }

        void RedrawPause() { State b = before; Pause(); before = b; }

        IEnumerator Pay()
        {
            Set(State.Paying);
            tutorial.Flushed();
            sound.Play(Sfx.Flush);
            foreach (var b in model.FlushButtons) view.Burst(b.U(), 30, true);
            hud.Say("Pschhhhh !");
            yield return new WaitForSeconds(1.5f);
            int pay, bonus = 0;
            if (replay >= 0) { pay = career.CompleteReplay(replay, seconds); hud.Say($"+ {pay} €"); }
            else
            {
                int rest;
                pay = Balance.Toilets[current].Pay;
                (rest, bonus) = career.CompleteToilet(seconds);
                hud.Say($"+ {rest} €");
            }
            bool last = replay < 0 && career.Finished;
            replay = -1;
            Save();
            sound.Play(Sfx.Money);
            yield return new WaitForSeconds(1.2f);
            if (bonus > 0)
            {
                hud.Say($"Tournée {Balance.TourOf(current) + 1} terminée !\nPrime : + {bonus} €", 9);
                sound.Play(Sfx.Money);
                foreach (var b in model.FlushButtons) view.Burst(b.U(), 40, true);
                yield return new WaitForSeconds(2.8f);
            }
            if (last) ShowEnd();
            else ShowShop(bonus > 0 ? "Les mêmes salles reviennent, plus sales. La boutique a du nouveau." : $"Toilette propre : {pay} € en tout.");
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnApplicationQuit() => Save();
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
            if (state == State.Title) { look.Yaw = model.StartYaw + Mathf.Sin(Time.time * .25f) * 16; look.Pitch = 14; PlaceCamera(); }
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
            int gain = 0;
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
                if (started && robot != null) robot.Step(career.Current(Gear.Robot), dt);
                if (replay < 0) gain = career.PayProgress(room.Progress / Balance.DoneAt);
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
            Vector3[] points = System.Array.Empty<Vector3>();
            if (state == State.Flush) points = flushMarks;
            else if (state == State.Cleaning && !marks && tutorial.Target.HasValue && view.Nearest(tutorial.Target.Value, eye) is Vector3 near) points = new[] { near };
            view.ShowMarks(marks, points);
            hud.ShowLesson(tutorial);
            view.ShowTool(tool, career.LevelOf(tool) - 1, eye, dir, hit.Hit ? hit.Distance : 2, working, state != State.Title);
            view.ShowRobot(state == State.Title ? null : robot, career.LevelOf(Gear.Robot) - 1);
            hud.Refresh(career, current, replay >= 0, state == State.Cleaning || state == State.Paused ? room.Progress / Balance.DoneAt : 1, tool, gain);
            hud.Zones(room);
            hud.Target(state == State.Cleaning ? hit : new AimHit { Hit = hit.Hit, InReach = hit.InReach }, look.Hand.U(), tool, career);
        }

        bool Clean(AimHit hit, ToolLevel level, float dt)
        {
            WorkResult r = room.Work(tool, level, hit, dt);
            if (r == WorkResult.Nothing) return false;
            if (hit.Lump != null) view.ShakeLump(hit.Lump);
            if (r == WorkResult.WrongTool && tool != career.BestFor(hit.Kind)) { sound.Play(Sfx.Denied, .5f, .4f); return true; }
            sound.Play(tool == Tool.Brush ? Sfx.Scrub : tool == Tool.Shovel || tool == Tool.Plunger ? Sfx.Scoop : Sfx.Scrape, tool == Tool.Plunger ? .45f : .2f, .55f);
            if (Random.value < dt * 12) view.Burst(hit.Point.U(), 1, tool == Tool.Brush);
            return true;
        }

        void PickTool()
        {
            int t = (int)tool;
            const int N = 5;
            for (int i = 0; i < N; i++) if (career.Owns((Tool)i) && (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))) t = i;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0) do t = (t + (wheel < 0 ? 1 : N - 1)) % N; while (!career.Owns((Tool)t));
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
            Vector3 move = Quaternion.Euler(0, look.Yaw, 0) * new Vector3(x, 0, z).normalized * (career.WalkSpeed * dt);
            Vector3 from = feet;
            feet = model.Walk(feet.N(), move.N()).U();
            walked += (feet - from).magnitude;
        }

        void PlaceCamera()
        {
            float bob = Mathf.Sin(walked * 7) * .018f;
            screen.Cam.transform.SetPositionAndRotation(feet + Vector3.up * (Balance.EyeHeight + bob), Quaternion.Euler(look.Pitch, look.Yaw, 0));
        }
    }
}
