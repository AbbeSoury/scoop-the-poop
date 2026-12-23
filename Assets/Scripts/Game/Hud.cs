using System;
using System.Collections.Generic;
using ScoopThePoop.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScoopThePoop
{
    /// <summary>Toute l'interface, construite par le code : jauge, outils, viseur et panneaux.</summary>
    sealed class Hud : MonoBehaviour
    {
        static readonly Color Ink = Convert.Rgb(Look.Ink), Night = Convert.Rgb(Look.Night), Sun = Convert.Rgb(Look.Sun), Hot = Convert.Rgb(Look.Hot), Dim = Convert.Rgb(0x453A6B);
        Font font;
        RectTransform root, game, panel, aim, targetBox;
        Text toilet, percent, goal, money, message, targetName, targetHint;
        RectTransform lesson;
        Text lessonTitle, lessonText;
        Image gauge, goalBar, targetBar, aimDot, lessonBar;
        readonly Image[] slots = new Image[5];
        readonly Text[] slotNames = new Text[5];
        Text zones, terms;
        float messageUntil, gainUntil;
        int gained, slotCount = -1; // gained : pièces tombées à l'instant, montrées à côté de l'argent
        int again; // toilette choisie dans « Refaire »

        public Action Clicked; // son de clic

        public void Init()
        {
            font = Resources.Load<Font>("Scoop/VT323-Regular");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scale = gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // tout tient, même sur un écran étroit
            gameObject.AddComponent<GraphicRaycaster>();
            var events = new GameObject("Événements");
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
            root = (RectTransform)transform;

            game = Box("Jeu", root, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bar = Box("Bandeau", game, Night, new Vector2(0, 1), Vector2.one, new Vector2(0, -56), Vector2.zero);
            toilet = Label(bar, "", 34, TextAnchor.MiddleLeft, Ink, 24, 0);
            var next = Box("Prochain achat", bar, Dim, new Vector2(.5f, 0), new Vector2(.5f, 1), new Vector2(-230, 8), new Vector2(230, -8));
            goalBar = Box("Économies", next, Convert.Rgb(0x7A5CB0), Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero).GetComponent<Image>();
            goal = Label(next, "", 25, TextAnchor.MiddleCenter, Ink);
            money = Label(bar, "", 38, TextAnchor.MiddleRight, Sun, 0, 24);
            var line = Box("Jauge", game, Dim, new Vector2(0, 1), Vector2.one, new Vector2(0, -78), new Vector2(0, -56));
            gauge = Box("Propre", line, Sun, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero).GetComponent<Image>();
            percent = Label(line, "", 24, TextAnchor.MiddleCenter, Ink);
            percent.gameObject.AddComponent<Shadow>().effectColor = Night;

            for (int i = 0; i < slots.Length; i++)
            {
                var s = Box("Outil " + (i + 1), game, Night, new Vector2(.5f, 0), new Vector2(.5f, 0), Vector2.zero, Vector2.zero);
                slots[i] = s.GetComponent<Image>();
                slotNames[i] = Label(s, "", 25, TextAnchor.MiddleCenter, Ink);
            }

            aim = Box("Viseur", game, Color.clear, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-4, -4), new Vector2(4, 4));
            aimDot = Box("Point", aim, Ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
            targetBox = Box("Cible", game, new Color(Night.r, Night.g, Night.b, .88f), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-200, 88), new Vector2(200, 162));
            targetName = Label(targetBox, "", 27, TextAnchor.UpperCenter, Ink, 8, 8, 4);
            targetHint = Label(targetBox, "", 23, TextAnchor.LowerCenter, Ink, 8, 8, 0, 4);
            var life = Box("Vie", targetBox, Dim, new Vector2(0, 1), Vector2.one, new Vector2(0, 0), new Vector2(0, 8));
            targetBar = Box("Reste", life, Hot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();

            zones = Label(game, "", 27, TextAnchor.UpperRight, Ink, 0, 24, 88);
            zones.gameObject.AddComponent<Outline>().effectColor = Night;

            terms = Label(game, "", 27, TextAnchor.UpperCenter, Hot, 0, 0, 86);
            terms.gameObject.AddComponent<Outline>().effectColor = Night;

            lesson = Box("Consigne", game, Night, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -236), new Vector2(460, -96));
            Box("Liseré", lesson, Sun, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(6, 0));
            lessonTitle = Label(lesson, "", 24, TextAnchor.UpperLeft, Sun, 20, 10, 6);
            lessonText = Label(lesson, "", 27, TextAnchor.UpperLeft, Ink, 20, 10, 34);
            var done = Box("Avancement", lesson, Dim, Vector2.zero, new Vector2(1, 0), new Vector2(6, 0), new Vector2(0, 8));
            lessonBar = Box("Fait", done, Sun, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero).GetComponent<Image>();

            message = Label(game, "", 48, TextAnchor.MiddleCenter, Sun, 0, 0, 0, 130);
            message.gameObject.AddComponent<Outline>().effectColor = Night;
        }

        // ---------- fabrique ----------
        static RectTransform Box(string name, Transform parent, Color color, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
            if (color.a > 0) { var i = go.AddComponent<Image>(); i.color = color; i.raycastTarget = false; }
            return r;
        }

        Text Label(Transform parent, string text, int size, TextAnchor anchor, Color color, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            var r = Box("Texte", parent, Color.clear, Vector2.zero, Vector2.one, new Vector2(left, bottom), new Vector2(-right, -top));
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color; t.text = text; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        void Button(RectTransform r, string text, int size, Color back, Color front, Action act, bool enabled = true)
        {
            var img = r.GetComponent<Image>();
            img.color = enabled ? back : Dim;
            img.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.interactable = enabled;
            var c = b.colors; c.highlightedColor = new Color(1, 1, 1, .8f); c.disabledColor = Color.white; b.colors = c;
            b.onClick.AddListener(() => { Clicked?.Invoke(); act(); });
            Label(r, text, size, TextAnchor.MiddleCenter, enabled ? front : Convert.Rgb(0xA89CC8));
        }

        /// <summary>Ouvre un panneau centré. Les hauteurs sont comptées depuis le haut.</summary>
        RectTransform Open(string title, float w, float h, float shade = .72f)
        {
            Close();
            panel = Box("Panneau", root, new Color(Night.r, Night.g, Night.b, shade), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var half = new Vector2(.5f, .5f);
            Box("Bord", panel, Ink, half, half, new Vector2(-w / 2 - 4, -h / 2 - 4), new Vector2(w / 2 + 4, h / 2 + 4));
            var body = Box("Corps", panel, Night, half, half, new Vector2(-w / 2, -h / 2), new Vector2(w / 2, h / 2));
            Label(Row(body, 18, 64), title, 60, TextAnchor.MiddleCenter, Sun);
            return body;
        }

        static RectTransform Row(RectTransform body, float top, float height, float x0 = 0, float x1 = 1, float pad = 28)
            => Box("Ligne", body, Color.clear, new Vector2(x0, 1), new Vector2(x1, 1), new Vector2(pad, -top - height), new Vector2(-pad, -top));

        static RectTransform Plate(RectTransform body, float top, float height, float x0 = 0, float x1 = 1, float pad = 28)
            => Box("Bouton", body, Dim, new Vector2(x0, 1), new Vector2(x1, 1), new Vector2(pad, -top - height), new Vector2(-pad, -top));

        public void Close() { if (panel != null) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); panel = null; } }
        public void ShowGame(bool on) => game.gameObject.SetActive(on);

        // ---------- en jeu ----------
        static string Clock(float s) => s < 3600 ? $"{(int)s / 60} min" : $"{(int)s / 3600} h {(int)s / 60 % 60:00}";

        /// <summary>number : toilette affichée, à partir de 0. gain : euros versés pendant cette image.</summary>
        public void Refresh(Career c, int number, bool replay, bool golem, float progress, Tool tool, int gain, Contract contract)
        {
            terms.text = contract == Contract.Normal ? "" : $"{Core.Contracts.Of(contract).Name} : + {Core.Contracts.Extra(contract, number)} €";
            toilet.text = golem ? $"Golem de la tournée {Balance.TourOf(number) + 1}" : $"Toilette {number + 1} / {Balance.Toilets.Length}" + (replay ? " (refaite)" : $"   Tournée {Balance.TourOf(number) + 1}");
            if (gain > 0) { gained = Time.time < gainUntil ? gained + gain : gain; gainUntil = Time.time + 1.5f; }
            money.text = (Time.time < gainUntil ? $"(+ {gained} €)  " : "") + c.Money + " €";
            float p = Mathf.Clamp01(progress);
            percent.text = Mathf.FloorToInt(p * 100) + " %";
            gauge.rectTransform.anchorMax = new Vector2(p, 1);

            if (c.Goal is Gear g)
            {
                ToolLevel n = c.Next(g);
                goal.text = c.Money >= n.Price ? $"{n.Name} : passe en boutique !" : $"{n.Name} : {c.Money} / {n.Price} €";
                goalBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(c.Money / (float)n.Price), 1);
            }
            else { goal.text = "Tout est acheté"; goalBar.rectTransform.anchorMax = Vector2.one; }

            PlaceSlots(c);
            for (int i = 0; i < slots.Length; i++)
            {
                var t = (Tool)i;
                if (!c.Owns(t)) continue;
                bool on = tool == t;
                slots[i].color = on ? Sun : Night;
                slotNames[i].color = on ? Night : Ink;
                slotNames[i].text = $"{i + 1}. {c.InHand(t, contract).Name}\n{Balance.Use((Gear)i)}";
            }
            if (Time.time > messageUntil) message.text = "";
        }

        /// <summary>Une case par outil possédé, centrées en bas de l'écran.</summary>
        void PlaceSlots(Career c)
        {
            int n = 0;
            for (int i = 0; i < slots.Length; i++) if (c.Owns((Tool)i)) n++;
            if (n == slotCount) return;
            slotCount = n;
            float step = n > 3 ? 250 : 270, x = -(n - 1) * step / 2;
            for (int i = 0; i < slots.Length; i++)
            {
                bool own = c.Owns((Tool)i);
                slots[i].gameObject.SetActive(own);
                if (!own) continue;
                slots[i].rectTransform.offsetMin = new Vector2(x - step / 2 + 5, 16);
                slots[i].rectTransform.offsetMax = new Vector2(x + step / 2 - 5, 76);
                x += step;
            }
        }

        public void Target(AimHit h, Vector2 screen, Tool tool, Career c, Golem golem = null)
        {
            aim.anchorMin = aim.anchorMax = (screen + Vector2.one) / 2;
            aimDot.color = !h.Hit || !h.InReach ? new Color(1, 1, 1, .35f) : h.OnDirt ? Sun : Ink;
            targetBox.gameObject.SetActive(h.OnDirt);
            if (!h.OnDirt) return;
            Tool ideal = Balance.ToolFor(h.Kind), need = c.BestFor(h.Kind);
            targetName.text = golem == null ? Balance.DirtName(h.Kind) : h.Lump != null ? Golem.NameOf(h.Lump.Part) : "Flaque";
            targetBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(h.LeftRatio), 1);
            targetHint.text = h.Asleep ? "Pas encore : vise ce qui brille"
                : !h.InReach ? "Trop loin, approche-toi"
                : need != tool ? $"Prends l'outil {(int)need + 1} : {Balance.Family((Gear)need).ToLowerInvariant()}"
                : need != ideal ? ideal == Tool.Plunger ? "Garde le clic (lent sans ventouse)" : "Garde le clic (lent sans burin)"
                : Balance.IsStain(h.Kind) ? "Maintiens le clic et frotte" : "Maintiens le clic";
            targetHint.color = !h.Asleep && h.InReach && need == tool && need == ideal ? Ink : Hot;
        }

        /// <summary>Propreté de chaque cabine, dans les salles qui en ont.</summary>
        public void Zones(CleaningRoom r)
        {
            string t = "";
            if (r.Golem == null)
                foreach (var (name, area) in r.Model.Zones)
                {
                    int p = Mathf.FloorToInt(r.CleanIn(area) * 100);
                    t += p >= 100 ? $"{name} : propre\n" : $"{name} : {p} %\n";
                }
            if (zones.text != t) zones.text = t;
        }

        public void ShowLesson(Tutorial t)
        {
            bool on = t.Current != Lesson.None;
            lesson.gameObject.SetActive(on);
            if (!on) return;
            lessonTitle.text = (t.IsNews ? "NOUVEAU" : $"TUTORIEL {t.Number} / {t.Count}") + "   T pour passer";
            lessonText.text = Tutorial.Text(t.Current);
            lessonBar.rectTransform.anchorMax = new Vector2(t.Progress, 1);
        }

        /// <summary>La carte de consigne sert aussi au golem : étape, partie à nettoyer et outil à prendre.</summary>
        public void ShowGolem(CleaningRoom r, Career c, bool on)
        {
            lesson.gameObject.SetActive(on);
            if (!on) return;
            var g = r.Golem;
            var (step, count) = g.Steps;
            Tool need = c.BestFor(g.Kind);
            lessonTitle.text = $"GOLEM DE CACA   Étape {step} / {count}";
            lessonText.text = $"{g.Hint}\nOutil : {c.Current((Gear)need).Name.ToLowerInvariant()} ({(int)need + 1})";
            float p = g.Stage == GolemStage.Puddle && r.Stains.Count > 0 ? 1 - r.Stains[0].Left / r.Stains[0].Total : g.StageProgress;
            lessonBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(p), 1);
        }

        public void Say(string text, float seconds = 2.5f) { message.text = text; messageUntil = Time.time + seconds; }

        // ---------- panneaux ----------
        public void Title(bool canContinue, Action play, Action restart, Action howTo, Action quit)
        {
            float shift = canContinue ? 68 : 0;
            var b = Open("SCOOP THE POOP", 740, 466 + shift);
            Label(Row(b, 96, 130), "Tu es agent d'entretien. Cette pièce est une catastrophe.\nZQSD pour marcher, clic maintenu pour nettoyer,\nles chiffres ou la molette pour changer d'outil.\nF montre ce qui reste, Échap met en pause.", 27, TextAnchor.UpperCenter, Ink);
            Button(Plate(b, 240, 60), canContinue ? "Continuer" : "Commencer", 36, Hot, Night, play);
            if (canContinue) Button(Plate(b, 312, 56), "Nouvelle partie", 30, Dim, Ink, restart);
            Button(Plate(b, 312 + shift, 56), "Comment jouer", 30, Dim, Ink, howTo);
            Button(Plate(b, 380 + shift, 56), "Quitter", 30, Dim, Ink, quit);
        }

        /// <summary>Le principe du jeu en quatre cartes. Les gestes s'apprennent dans la première toilette.</summary>
        public void HowTo(string button, Action close)
        {
            var b = Open("COMMENT JOUER", 1000, 624);
            int now = Mathf.FloorToInt(Balance.PaidWhileCleaning * 100 + .5f), again = Mathf.FloorToInt(Balance.ReplayPay * 100 + .5f);
            string[] titles = { "1. NETTOIE", "2. GAGNE TA PAIE", "3. ÉQUIPE-TOI", "4. FINIS LA TOURNÉE" };
            string[] texts =
            {
                "Chaque caca a son outil : la brosse frotte les traces, la pelle ramasse les crottes, le grattoir décolle les croûtes. Le mauvais outil est très lent.",
                $"{now} % de la paie tombe pendant que tu nettoies. Le reste arrive quand tout est propre et que tu tires la chasse.",
                $"La boutique vend de meilleurs outils. La barre en haut montre ton prochain achat. Dès la toilette {Core.Contracts.FirstToilet + 1}, un contrat plus dur rapporte plus.",
                $"{Balance.ToiletsPerTour} salles font une tournée. À la fin, un golem de caca garde la prime ! Puis les salles reviennent plus sales. Refaire une toilette : {again} % de sa paie.",
            };
            for (int i = 0; i < titles.Length; i++)
            {
                var card = Plate(b, 100 + i / 2 * 212, 200, i % 2 * .5f, (i % 2 + 1) * .5f, 14);
                Label(card, titles[i], 34, TextAnchor.UpperCenter, Sun, 6, 6, 10);
                Label(card, texts[i], 27, TextAnchor.UpperLeft, Ink, 20, 16, 58);
            }
            Button(Plate(b, 534, 64, .25f, .75f), button, 36, Hot, Night, close);
        }

        public void Pause(float sensitivity, bool music, Action resume, Action<float> sense, Action toggleMusic, Action tutorial, Action howTo, Action title)
        {
            var b = Open("PAUSE", 560, 564);
            Button(Plate(b, 100, 60), "Reprendre", 36, Hot, Night, resume);
            Label(Row(b, 176, 52, 0, .6f), $"Souris : {sensitivity:0.0}", 30, TextAnchor.MiddleLeft, Ink);
            Button(Plate(b, 176, 52, .6f, .8f, 8), "-", 36, Dim, Ink, () => sense(-.2f));
            Button(Plate(b, 176, 52, .8f, 1, 8), "+", 36, Dim, Ink, () => sense(.2f));
            Button(Plate(b, 244, 56), music ? "Musique : oui" : "Musique : non", 30, Dim, Ink, toggleMusic);
            Button(Plate(b, 316, 56), "Revoir le tutoriel", 30, Dim, Ink, tutorial);
            Button(Plate(b, 388, 56), "Comment jouer", 30, Dim, Ink, howTo);
            Button(Plate(b, 460, 56), "Écran titre (toilette à refaire)", 30, Dim, Ink, title);
        }

        public void Confirm(string title, string text, Action yes, Action no)
        {
            var b = Open(title.ToUpperInvariant(), 640, 320);
            Label(Row(b, 96, 60), text, 28, TextAnchor.MiddleCenter, Ink);
            Button(Plate(b, 176, 60), "Non, je la garde", 34, Hot, Night, no);
            Button(Plate(b, 248, 52), "Oui, tout effacer", 28, Dim, Ink, yes);
        }

        /// <summary>next : toilette suivante. replay : refaire la toilette choisie. end : écran de fin, quand tout est propre.</summary>
        public void Shop(Career c, string intro, Action<Gear> buy, Action next, Action<int> replay, Action end)
        {
            // première tournée : trois grandes cartes ; ensuite deux rangées plus serrées
            var shown = new List<Gear>();
            foreach (Gear g in Enum.GetValues(typeof(Gear))) if (c.LevelOf(g) > 0 || c.OnSale(g)) shown.Add(g);
            bool small = shown.Count > 3;
            int perRow = small ? 4 : 3, rows = (shown.Count + perRow - 1) / perRow;
            float w = small ? 1160 : 940, height = small ? 184 : 272, top = small ? 126 : 178, foot = top + rows * (height + 12) + 6, h = foot + 154;
            var b = Open("BOUTIQUE", w, h);
            if (small)
            {
                Label(Row(b, 76, 42, 0, .72f), intro, 28, TextAnchor.MiddleLeft, Ink);
                Label(Row(b, 76, 42, .72f, 1), $"Tu as {c.Money} €", 38, TextAnchor.MiddleRight, Sun);
            }
            else
            {
                Label(Row(b, 82, 36), intro, 29, TextAnchor.MiddleCenter, Ink);
                Label(Row(b, 118, 46), $"Tu as {c.Money} €", 40, TextAnchor.MiddleCenter, Sun);
            }
            for (int i = 0; i < shown.Count; i++)
            {
                int row = i / perRow, inRow = Mathf.Min(perRow, shown.Count - row * perRow);
                float x = .5f + (i % perRow - inRow / 2f) / perRow;
                Card(Plate(b, top + row * (height + 12), height, x, x + 1f / perRow, small ? 8 : 14), c, shown[i], buy, small);
            }
            if (c.Toilet > 0)
            {
                again = Mathf.Clamp(again, 0, c.Toilet - 1);
                var line = Row(b, foot, 50);
                Label(line, "Refaire :", 27, TextAnchor.MiddleLeft, Ink, small ? 100 : 20);
                var pick = Box("Refaire", line, Dim, new Vector2(.32f, 0), new Vector2(.86f, 1), Vector2.zero, Vector2.zero);
                Button(pick, "", 26, Dim, Ink, () => replay(again));
                var text = pick.GetChild(pick.childCount - 1).GetComponent<Text>();
                void Choose(int d) { again = (again + d + c.Toilet) % c.Toilet; text.text = $"{again + 1}. {RoomModel.NameOf(again)}, {Career.ReplayPay(again)} €"; }
                Choose(0);
                Button(Box("Avant", line, Dim, new Vector2(.25f, 0), new Vector2(.31f, 1), Vector2.zero, Vector2.zero), "<", 32, Dim, Ink, () => Choose(-1), c.Toilet > 1);
                Button(Box("Après", line, Dim, new Vector2(.87f, 0), new Vector2(.93f, 1), Vector2.zero, Vector2.zero), ">", 32, Dim, Ink, () => Choose(1), c.Toilet > 1);
            }
            string go = c.Finished ? "Tout est propre !" : $"Toilette {c.Toilet + 1} : {RoomModel.NameOf(c.Toilet).ToLowerInvariant()}";
            Button(Plate(b, foot + 66, 64, .2f, .8f), go, 36, Hot, Night, c.Finished ? end : next);
        }

        /// <summary>Le contrat normal et les cartes tirées, avec la paie totale de chacun.</summary>
        public void Contracts(Career c, Contract[] offers, Action<Contract> choose, Action back)
        {
            var b = Open("CHOISIS TON CONTRAT", 1000, 540);
            Label(Row(b, 84, 40), $"Toilette {c.Toilet + 1} : {RoomModel.NameOf(c.Toilet).ToLowerInvariant()}. Plus c'est dur, mieux c'est payé.", 28, TextAnchor.MiddleCenter, Ink);
            for (int i = 0; i <= offers.Length; i++)
            {
                Contract k = i == 0 ? Contract.Normal : offers[i - 1];
                var spec = Core.Contracts.Of(k);
                int extra = Core.Contracts.Extra(k, c.Toilet);
                var card = Plate(b, 138, 304, i / (offers.Length + 1f), (i + 1) / (offers.Length + 1f), 14);
                Label(card, spec.Name.ToUpperInvariant(), 32, TextAnchor.UpperCenter, Sun, 6, 6, 12);
                Label(card, spec.Rule, 27, TextAnchor.UpperCenter, Ink, 14, 14, 58);
                Label(card, $"{Balance.Toilets[c.Toilet].Pay + extra} €", 46, TextAnchor.LowerCenter, extra > 0 ? Sun : Ink, 6, 6, 0, 104);
                Label(card, extra > 0 ? $"dont + {extra} € de bonus" : "paie normale", 23, TextAnchor.LowerCenter, Ink, 6, 6, 0, 78);
                bool signed = k != Contract.Normal && c.Contract == k;
                Button(Box("Signer", card, Hot, Vector2.zero, new Vector2(1, 0), new Vector2(12, 12), new Vector2(-12, 66)), signed ? "Reprendre" : "Signer", 32, Hot, Night, () => choose(k));
            }
            Button(Plate(b, 460, 52, .3f, .7f), "Retour à la boutique", 28, Dim, Ink, back);
        }

        void Card(RectTransform card, Career c, Gear g, Action<Gear> buy, bool small)
        {
            int level = c.LevelOf(g);
            string have = level == 0 ? "Pas encore à toi" : small ? $"{c.Current(g).Name} (niv. {level})" : $"{c.Current(g).Name}\nniveau {level}";
            Label(card, Balance.Family(g).ToUpperInvariant(), small ? 30 : 36, TextAnchor.UpperCenter, Sun, 6, 6, small ? 4 : 8);
            if (small)
            {
                // sans outil, on lit à quoi il sert ; ensuite, ce que l'on a
                Label(card, level == 0 ? Balance.Use(g) : have, 22, TextAnchor.UpperCenter, Ink, 4, 4, 38);
            }
            else
            {
                Label(card, Balance.Use(g), 23, TextAnchor.UpperCenter, Ink, 6, 6, 46);
                Label(card, have, 25, TextAnchor.UpperCenter, Ink, 6, 6, 82);
            }
            if (!c.OnSale(g))
            {
                string why = c.IsMaxed(g) ? "Niveau maximum" : "Suite à la tournée " + (Balance.UnlockTour(g, level + 1) + 1);
                Label(card, why, small ? 24 : 28, TextAnchor.LowerCenter, Sun, 6, 6, 0, small ? 14 : 28);
                return;
            }
            ToolLevel n = c.Next(g);
            string gain = level == 0 ? (g == Gear.Boots ? $"{1 / n.Power:0.0#} fois plus rapide" : "Nouveau !")
                : $"{(g == Gear.Boots ? c.Current(g).Power / n.Power : n.Power / c.Current(g).Power):0.0} fois plus rapide";
            Label(card, $"{n.Name}\n{gain}", small ? 23 : 25, TextAnchor.UpperCenter, Sun, 4, 4, small ? 68 : 142);
            bool ok = c.CanBuy(g);
            var plate = Box("Acheter", card, Hot, Vector2.zero, new Vector2(1, 0), new Vector2(12, small ? 10 : 12), new Vector2(-12, small ? 54 : 64));
            Button(plate, $"{n.Price} €", small ? 30 : 34, Hot, Night, () => buy(g), ok);
            if (!ok) plate.GetComponent<Image>().color = Night;
        }

        public void End(Career c, Action shop, Action restart, Action quit)
        {
            var b = Open("TOUT BRILLE !", 700, 460);
            Label(Row(b, 100, 100), $"Les {Balance.Toilets.Length} toilettes sont propres.\nTemps de travail : {Clock(c.TotalSeconds)}. En poche : {c.Money} €.", 30, TextAnchor.MiddleCenter, Ink);
            Button(Plate(b, 220, 60), "Boutique et toilettes à refaire", 34, Hot, Night, shop);
            Button(Plate(b, 296, 56), "Recommencer à zéro", 30, Dim, Ink, restart);
            Button(Plate(b, 368, 56), "Quitter", 30, Dim, Ink, quit);
        }
    }
}
