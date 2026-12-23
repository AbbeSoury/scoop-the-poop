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
        Contract contract; // contrat de la toilette affichée ; toujours normal quand on en refait une
        SoapWalk soap;
        int skipMouse; // images où l'on ignore la souris, qui saute quand le curseur se bloque

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Scoop the Poop").AddComponent<Game>();

        void Awake()
        {
            Application.targetFrameRate = 60;
            career = Career.Load(PlayerPrefs.GetString(SaveKey, ""));
            if (!PlayerPrefs.HasKey(SaveKey)) career = NewLife();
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

        void NewCareer() { career = NewLife(); replay = -1; tutorial.Forget(); Save(); }
        static Career NewLife() => new Career(Random.Range(1, 100000)); // chaque partie tire ses propres contrats
        void Save() { PlayerPrefs.SetString(SaveKey, career.Save()); PlayerPrefs.SetInt(LessonKey, tutorial.Learned); PlayerPrefs.Save(); }

        void LoadToilet()
        {
            current = replay >= 0 ? replay : Mathf.Min(career.Toilet, Balance.Toilets.Length - 1);
            model = RoomModel.For(current);
            screen.Light(model, contract == Contract.Blackout);
            soap = contract == Contract.Soap ? new SoapWalk() : null;
            room = new CleaningRoom(model, current, contract);
            room.Cleaned += (p, k) => { sound.Play(Sfx.Clean, .1f, .6f); tutorial.Cleaned(k); };
            room.Gurgled += p => { sound.Play(Sfx.Gurgle); hud.Say("Blop... la cuvette refoule !", 2); view.Burst(p.U(), 8, false); };
            room.Spat += (l, from) => { view.Spit(l, from.U()); sound.Play(Sfx.Scoop, .08f, .6f); };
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
            hud.Title(started, () => { if (career.Golem >= 0) StartCoroutine(Rise()); else if (career.Toilet > 0) ShowShop("Content de te revoir !"); else if (started) StartToilet(); else Welcome(); },
                () => hud.Confirm("Effacer ta partie ?", "Ton argent et ton équipement seront perdus.", Restart, ShowTitle),
                () => hud.HowTo("Retour", ShowTitle), Quit);
        }

        /// <summary>Au début d'une partie : le principe du jeu, puis la première toilette.</summary>
        void Welcome() { Set(State.Title); hud.HowTo("C'est parti !", StartToilet); }

        void Restart() { NewCareer(); contract = Contract.Normal; LoadToilet(); Welcome(); }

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
            }, () => { if (career.HasContracts) ShowContracts(); else Leave(-1); }, Leave, ShowEnd);
        }

        void ShowContracts()
        {
            var offers = career.Offers();
            Save(); // relancer le jeu redonne les mêmes cartes
            hud.Contracts(career, offers, k =>
            {
                if (!career.Sign(k)) return;
                Save();
                Leave(-1);
            }, () => ShowShop("Prends ton temps."));
        }

        /// <summary>Quitte la boutique pour la toilette suivante (-1) ou pour en refaire une.</summary>
        void Leave(int again) { replay = again; contract = again < 0 ? career.Contract : Contract.Normal; LoadToilet(); StartToilet(); }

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
                () => { replay = -1; contract = Contract.Normal; Save(); LoadToilet(); ShowTitle(); });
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
            int pay, extra = 0;
            if (replay >= 0) { pay = career.CompleteReplay(replay, seconds); hud.Say($"+ {pay} €"); }
            else
            {
                int rest;
                (rest, extra) = career.CompleteToilet(seconds);
                pay = Balance.Toilets[current].Pay + extra;
                hud.Say($"+ {rest} €" + (extra > 0 ? $"\n{Contracts.Of(contract).Name} : + {extra} €" : ""), 4);
            }
            replay = -1;
            Save();
            sound.Play(Sfx.Money);
            yield return new WaitForSeconds(extra > 0 ? 2.2f : 1.2f);
            contract = Contract.Normal;
            if (career.Golem >= 0) { yield return Rise(); yield break; }
            ShowShop($"Toilette propre : {pay} € en tout.");
        }

        /// <summary>Fin de tournée : le sol gronde et le golem se lève au milieu du festival.</summary>
        IEnumerator Rise()
        {
            current = (career.Golem + 1) * Balance.ToiletsPerTour - 1;
            replay = -1; contract = Contract.Normal; soap = null; robot = null;
            if (state == State.Title)
            {
                // reprise d'une partie quittée pendant le golem
                model = RoomModel.For(current);
                feet = model.Start.U(); look.Yaw = model.StartYaw; look.Pitch = 8; look.Hand = default;
            }
            screen.Light(model, false);
            room = new CleaningRoom(model, new Golem(career.Golem));
            room.Cleaned += (p, k) => sound.Play(Sfx.Clean, .1f, .6f);
            room.GolemChanged += OnGolemChanged;
            robot = career.LevelOf(Gear.Robot) > 0 ? new Robot(room) : null;
            view.Show(room);
            feet = model.Free(feet.N()).U();
            seconds = 0; highlighted = started = false;
            Set(State.Paying);
            PlaceCamera();
            hud.Say("Le sol gronde...", 9);
            sound.Play(Sfx.Rumble);
            Vector3 to = Golem.Position.U() - feet;
            float facing = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            while (view.Golem.Risen < 1)
            {
                // le regard se tourne tout seul vers lui
                look.Yaw = Mathf.LerpAngle(look.Yaw, facing, Time.deltaTime * 3);
                look.Pitch = Mathf.Lerp(look.Pitch, 10, Time.deltaTime * 3);
                look.Hand = System.Numerics.Vector2.Lerp(look.Hand, default, Mathf.Min(1, Time.deltaTime * 6));
                PlaceCamera();
                if (Random.value < Time.deltaTime * 25) view.Burst(Golem.Position.U() + new Vector3(Random.Range(-.5f, .5f), .1f, Random.Range(-.4f, .4f)), 2, false);
                yield return null;
            }
            sound.Play(Sfx.Grumble);
            hud.Say("LE GOLEM DE CACA !\nDémonte-le morceau par morceau", 4);
            Set(State.Cleaning);
        }

        void OnGolemChanged()
        {
            Vector3 at = Golem.Position.U() + Vector3.up;
            view.Burst(at, 25, false);
            switch (room.Golem.Stage)
            {
                case GolemStage.Trunk: sound.Play(room.Golem.Spec.ClogPoints > 0 ? Sfx.Pop : Sfx.Grumble); break;
                case GolemStage.Puddle: sound.Play(Sfx.Pop); hud.Say("Splotch !"); break;
                case GolemStage.Done: break;
                default: sound.Play(Sfx.Grumble); break;
            }
        }

        /// <summary>Le golem est nettoyé : la prime tombe du ciel.</summary>
        IEnumerator GolemDown()
        {
            Set(State.Paying);
            int tour = career.Golem + 1, bonus = career.BeatGolem(seconds);
            Save();
            hud.Say($"Golem nettoyé, tournée {tour} terminée !\nPrime : + {bonus} €", 9);
            for (int i = 0; i < 9; i++)
            {
                if (i % 3 == 0) sound.Play(Sfx.Money);
                view.Burst(Golem.Position.U() + new Vector3(Random.Range(-1f, 1f), 2.6f, Random.Range(-.8f, .8f)), 10, true);
                yield return new WaitForSeconds(.35f);
            }
            if (career.Finished) ShowEnd();
            else ShowShop("Les mêmes salles reviennent, plus sales. La boutique a du nouveau.");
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
            ToolLevel level = career.InHand(tool, contract);
            screen.Torch(eye, dir);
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
                if (started) room.Step(dt);
                if (replay < 0 && room.Golem == null) gain = career.PayProgress(room.Progress / room.DoneAt);
                if (room.Highlight && !highlighted) { highlighted = true; hud.Say("Presque ! Finis ce qui brille"); }
                if (room.Golem != null) { if (room.Done) StartCoroutine(GolemDown()); }
                else if (room.Done)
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
            if (room.Golem != null)
            {
                view.Golem.Pose(eye, dt);
                // la partie sensible brille toujours, sinon on ne saurait pas par où commencer
                if (state == State.Cleaning && room.Golem.Stage < GolemStage.Puddle)
                {
                    Shader.SetGlobalFloat("_ScoopGlow", .35f + .35f * Mathf.Sin(Time.time * 5));
                    marks = false;
                    points = view.Golem.Mark(eye) is Vector3 part ? new[] { part } : points;
                }
            }
            view.ShowMarks(marks, points);
            if (room.Golem != null) hud.ShowGolem(room, career, state == State.Cleaning || state == State.Paused);
            else hud.ShowLesson(tutorial);
            view.ShowTool(tool, career.LevelInHand(tool, contract) - 1, eye, dir, hit.Hit ? hit.Distance : 2, working, state != State.Title);
            view.ShowRobot(state == State.Title ? null : robot, career.LevelOf(Gear.Robot) - 1);
            hud.Refresh(career, current, replay >= 0, room.Golem != null, state == State.Cleaning || state == State.Paused ? room.Progress / room.DoneAt : 1, tool, gain, contract);
            hud.Zones(room);
            hud.Target(state == State.Cleaning ? hit : new AimHit { Hit = hit.Hit, InReach = hit.InReach }, look.Hand.U(), tool, career, room.Golem);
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
            if (x == 0 && z == 0 && soap == null) return;
            Vector3 wish = Quaternion.Euler(0, look.Yaw, 0) * new Vector3(x, 0, z).normalized * career.WalkSpeed;
            Vector3 from = feet;
            feet = (soap != null ? soap.Step(model, feet.N(), wish.N(), career.LevelOf(Gear.Boots), dt) : model.Walk(feet.N(), (wish * dt).N())).U();
            walked += (feet - from).magnitude;
        }

        void PlaceCamera()
        {
            float bob = Mathf.Sin(walked * 7) * .018f;
            screen.Cam.transform.SetPositionAndRotation(feet + Vector3.up * (Balance.EyeHeight + bob), Quaternion.Euler(look.Pitch, look.Yaw, 0));
        }
    }
}
