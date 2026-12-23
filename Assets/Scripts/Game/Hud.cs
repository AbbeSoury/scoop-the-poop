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
        Text toilet, percent, timer, money, message, targetName, targetHint;
        RectTransform lesson;
        Text lessonTitle, lessonText;
        Image gauge, targetBar, aimDot, lessonBar;
        readonly Image[] slots = new Image[3];
        readonly Text[] slotNames = new Text[3];
        Text zones;
        float messageUntil;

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
            scale.matchWidthOrHeight = 1;
            gameObject.AddComponent<GraphicRaycaster>();
            var events = new GameObject("Événements");
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
            root = (RectTransform)transform;

            game = Box("Jeu", root, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bar = Box("Bandeau", game, Night, new Vector2(0, 1), Vector2.one, new Vector2(0, -56), Vector2.zero);
            toilet = Label(bar, "", 34, TextAnchor.MiddleLeft, Ink, 24, 0);
            timer = Label(bar, "", 34, TextAnchor.MiddleCenter, Ink);
            money = Label(bar, "", 38, TextAnchor.MiddleRight, Sun, 0, 24);
            var line = Box("Jauge", game, Dim, new Vector2(0, 1), Vector2.one, new Vector2(0, -78), new Vector2(0, -56));
            gauge = Box("Propre", line, Sun, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero).GetComponent<Image>();
            percent = Label(line, "", 24, TextAnchor.MiddleCenter, Ink);
            percent.gameObject.AddComponent<Shadow>().effectColor = Night;

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 270;
                var s = Box("Outil " + (i + 1), game, Night, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(x - 130, 16), new Vector2(x + 130, 76));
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

            lesson = Box("Consigne", game, Night, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -236), new Vector2(460, -96));
            Box("Liseré", lesson, Sun, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(6, 0));
            lessonTitle = Label(lesson, "", 24, TextAnchor.UpperLeft, Sun, 20, 10, 6);
            lessonText = Label(lesson, "", 27, TextAnchor.UpperLeft, Ink, 20, 10, 34);
            var done = Box("Avancement", lesson, Dim, Vector2.zero, new Vector2(1, 0), new Vector2(6, 0), new Vector2(0, 8));
            lessonBar = Box("Fait", done, Sun, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero).GetComponent<Image>();

            message = Label(game, "", 48, TextAnchor.MiddleCenter, Sun, 0, 0, 0, 300);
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
        static string Clock(float s) => $"{(int)s / 60}:{(int)s % 60:00}";

        public void Refresh(Career c, float progress, float seconds, Tool tool)
        {
            toilet.text = $"Toilette {Mathf.Min(c.Toilet + 1, Balance.Toilets.Length)} / {Balance.Toilets.Length}";
            timer.text = Clock(seconds);
            money.text = c.Money + " €";
            float p = Mathf.Clamp01(progress);
            percent.text = Mathf.FloorToInt(p * 100) + " %";
            gauge.rectTransform.anchorMax = new Vector2(p, 1);
            for (int i = 0; i < 3; i++)
            {
                bool on = (int)tool == i;
                slots[i].color = on ? Sun : Night;
                slotNames[i].color = on ? Night : Ink;
                slotNames[i].text = $"{i + 1}. {c.Current((Tool)i).Name}\n{Balance.ToolUse((Tool)i)}";
            }
            if (Time.time > messageUntil) message.text = "";
        }

        public void Target(AimHit h, Vector2 screen, Tool tool)
        {
            aim.anchorMin = aim.anchorMax = (screen + Vector2.one) / 2;
            aimDot.color = !h.Hit || !h.InReach ? new Color(1, 1, 1, .35f) : h.OnDirt ? Sun : Ink;
            targetBox.gameObject.SetActive(h.OnDirt);
            if (!h.OnDirt) return;
            Tool need = Balance.ToolFor(h.Kind);
            targetName.text = Balance.DirtName(h.Kind);
            targetBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(h.LeftRatio), 1);
            targetHint.text = !h.InReach ? "Trop loin, approche-toi"
                : need != tool ? $"Prends l'outil {(int)need + 1} : {Balance.ToolFamily(need).ToLowerInvariant()}"
                : h.Kind == DirtKind.Stain ? "Maintiens le clic et frotte" : "Maintiens le clic";
            targetHint.color = h.InReach && need == tool ? Ink : Hot;
        }

        /// <summary>Propreté de chaque cabine, dans les salles qui en ont.</summary>
        public void Zones(CleaningRoom r)
        {
            string t = "";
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
            lessonTitle.text = (t.Count > 1 ? $"TUTORIEL {t.Number} / {t.Count}" : "NOUVEAU") + "   T pour passer";
            lessonText.text = Tutorial.Text(t.Current);
            lessonBar.rectTransform.anchorMax = new Vector2(t.Progress, 1);
        }

        public void Say(string text, float seconds = 2.5f) { message.text = text; messageUntil = Time.time + seconds; }

        // ---------- panneaux ----------
        public void Title(bool canContinue, Action play, Action restart, Action quit)
        {
            var b = Open("SCOOP THE POOP", 740, canContinue ? 470 : 400);
            Label(Row(b, 96, 130), "Tu es agent d'entretien. Cette pièce est une catastrophe.\nZQSD pour marcher, clic maintenu pour nettoyer,\n1, 2, 3 ou la molette pour changer d'outil.\nF montre ce qui reste, Échap met en pause.", 27, TextAnchor.UpperCenter, Ink);
            Button(Plate(b, 240, 60), canContinue ? "Continuer" : "Commencer", 36, Hot, Night, play);
            if (canContinue) Button(Plate(b, 312, 56), "Nouvelle partie", 30, Dim, Ink, restart);
            Button(Plate(b, canContinue ? 380 : 312, 56), "Quitter", 30, Dim, Ink, quit);
        }

        public void Pause(float sensitivity, bool music, Action resume, Action<float> sense, Action toggleMusic, Action tutorial, Action title)
        {
            var b = Open("PAUSE", 560, 492);
            Button(Plate(b, 100, 60), "Reprendre", 36, Hot, Night, resume);
            Label(Row(b, 176, 52, 0, .6f), $"Souris : {sensitivity:0.0}", 30, TextAnchor.MiddleLeft, Ink);
            Button(Plate(b, 176, 52, .6f, .8f, 8), "-", 36, Dim, Ink, () => sense(-.2f));
            Button(Plate(b, 176, 52, .8f, 1, 8), "+", 36, Dim, Ink, () => sense(.2f));
            Button(Plate(b, 244, 56), music ? "Musique : oui" : "Musique : non", 30, Dim, Ink, toggleMusic);
            Button(Plate(b, 316, 56), "Revoir le tutoriel", 30, Dim, Ink, tutorial);
            Button(Plate(b, 388, 56), "Écran titre (toilette à refaire)", 30, Dim, Ink, title);
        }

        public void Shop(Career c, string intro, Action<Tool> buy, Action next)
        {
            var b = Open("BOUTIQUE", 940, 560);
            Label(Row(b, 82, 36), intro, 29, TextAnchor.MiddleCenter, Ink);
            Label(Row(b, 118, 46), $"Tu as {c.Money} €", 40, TextAnchor.MiddleCenter, Sun);
            for (int i = 0; i < 3; i++)
            {
                var t = (Tool)i;
                var card = Plate(b, 178, 272, i / 3f, (i + 1) / 3f, 14);
                Label(card, Balance.ToolFamily(t).ToUpperInvariant(), 36, TextAnchor.UpperCenter, Sun, 6, 6, 8);
                Label(card, Balance.ToolUse(t), 23, TextAnchor.UpperCenter, Ink, 6, 6, 46);
                Label(card, $"{c.Current(t).Name}\nniveau {c.LevelOf(t) + 1}", 25, TextAnchor.UpperCenter, Ink, 6, 6, 82);
                if (c.IsMaxed(t)) { Label(card, "Niveau maximum", 28, TextAnchor.LowerCenter, Sun, 6, 6, 0, 28); continue; }
                ToolLevel n = c.Next(t);
                Label(card, $"{n.Name}\n{n.Power / c.Current(t).Power:0.0} fois plus rapide", 25, TextAnchor.UpperCenter, Sun, 6, 6, 142);
                bool ok = c.CanBuy(t);
                var plate = Box("Acheter", card, Hot, Vector2.zero, new Vector2(1, 0), new Vector2(12, 12), new Vector2(-12, 64));
                Button(plate, $"{n.Price} €", 34, Hot, Night, () => buy(t), ok);
                if (!ok) plate.GetComponent<Image>().color = Night;
            }
            Button(Plate(b, 472, 62, .25f, .75f), $"Toilette {c.Toilet + 1}", 38, Hot, Night, next);
        }

        public void End(Career c, Action restart, Action quit)
        {
            var b = Open("TOUT BRILLE !", 640, 400);
            Label(Row(b, 100, 100), $"Les {Balance.Toilets.Length} toilettes sont propres.\nTemps de travail : {Clock(c.TotalSeconds)}. En poche : {c.Money} €.", 30, TextAnchor.MiddleCenter, Ink);
            Button(Plate(b, 226, 60), "Recommencer à zéro", 36, Hot, Night, restart);
            Button(Plate(b, 304, 56), "Quitter", 30, Dim, Ink, quit);
        }
    }
}
