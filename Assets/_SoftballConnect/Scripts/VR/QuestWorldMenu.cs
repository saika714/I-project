using System;
using System.Collections.Generic;
using SoftballConnect.Application;
using UnityEngine;
using UnityEngine.UI;

namespace SoftballConnect.VR
{
    // Fixed world-space panels; gaze selects a button, A also advances the primary action.
    public sealed class QuestWorldMenu : MonoBehaviour
    {
        readonly List<Button> buttons = new List<Button>();
        QuestGameBootstrap game;
        RectTransform panel, cursor;
        Canvas canvas, hud;
        Text title, status, summary, help, selection, hudStatus, hudSummary, hudHelp;
        Button primary, align, restart, mode, pitch, language, direction;
        Font font;
        static readonly Color Background = new Color(0.025f, 0.065f, 0.10f, 0.98f);
        static readonly Color Normal = new Color(0.08f, 0.26f, 0.32f);
        static readonly Color Accent = new Color(0.02f, 0.48f, 0.39f);
        static readonly Color Hover = new Color(0.12f, 0.62f, 0.53f);

        public void Initialize(QuestGameBootstrap owner)
        {
            game = owner;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans CJK JP", "NotoSansCJK", "Hiragino Sans", "Arial" }, 30);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = game.PlayerCamera;
            panel = GetComponent<RectTransform>();
            panel.sizeDelta = new Vector2(1040, 900);
            transform.localScale = Vector3.one * 0.0016f;
            gameObject.AddComponent<Image>().color = Background;
            title = Label("Title", transform, new Vector2(0, 385), new Vector2(980, 60), 38);
            status = Label("Status", transform, new Vector2(0, 310), new Vector2(960, 90), 30);
            status.color = new Color(1, 0.85f, 0.35f);
            summary = Label("Score", transform, new Vector2(0, 205), new Vector2(960, 110), 29);
            primary = MakeButton("Primary", 0, 90, 940, 100, game.PrimaryAction);
            align = MakeButton("Align", -240, -15, 460, 72, game.Align);
            restart = MakeButton("Restart", 240, -15, 460, 72, game.Restart);
            mode = MakeButton("Mode", -240, -105, 460, 72, game.ChangeMode);
            pitch = MakeButton("Pitch", 240, -105, 460, 72, game.CyclePitch);
            direction = MakeButton("BatDirection", -240, -195, 460, 72, game.CycleBatDirection);
            language = MakeButton("Language", 240, -195, 460, 72, game.ToggleLanguage);
            selection = Label("Selection", transform, new Vector2(0, -275), new Vector2(960, 60), 27);
            help = Label("Help", transform, new Vector2(0, -365), new Vector2(960, 105), 25);
            var dot = new GameObject("Gaze Cursor", typeof(RectTransform), typeof(Image));
            cursor = dot.GetComponent<RectTransform>();
            cursor.SetParent(transform, false);
            cursor.sizeDelta = new Vector2(16, 16);
            dot.GetComponent<Image>().color = new Color(1, 0.85f, 0.25f);

            var hudObject = new GameObject("VR Play Status", typeof(RectTransform), typeof(Canvas), typeof(Image));
            hudObject.transform.SetParent(transform.parent, false);
            hud = hudObject.GetComponent<Canvas>();
            hud.renderMode = RenderMode.WorldSpace;
            hudObject.GetComponent<RectTransform>().sizeDelta = new Vector2(560, 340);
            hudObject.GetComponent<Image>().color = Background;
            hudObject.transform.localScale = Vector3.one * 0.0014f;
            hudStatus = Label("Action", hud.transform, new Vector2(0, 100), new Vector2(520, 110), 34);
            hudStatus.color = new Color(1, 0.85f, 0.35f);
            hudSummary = Label("Score", hud.transform, new Vector2(0, -5), new Vector2(520, 90), 27);
            hudHelp = Label("Controls", hud.transform, new Vector2(0, -110), new Vector2(520, 80), 25);
            Place();
            Present();
        }

        public void Place()
        {
            transform.SetPositionAndRotation(game.PanelPosition, game.PanelRotation);
            canvas.worldCamera = game.PlayerCamera;
            hud.transform.SetPositionAndRotation(game.PanelPosition + game.PanelRotation * new Vector3(-1.25f, -0.25f, 0.4f), game.PanelRotation);
            hud.worldCamera = game.PlayerCamera;
        }

        Text Label(string name, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        Button MakeButton(string name, float x, float y, float width, float height, Action action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => action());
            Label(name + " Label", go.transform, Vector2.zero, rect.sizeDelta - new Vector2(20, 8), name == "Primary" ? 36 : 27);
            buttons.Add(button);
            return button;
        }

        bool GazePoint(out Vector3 point)
        {
            var camera = game.PlayerCamera.transform;
            var ray = new Ray(camera.position, camera.forward);
            var plane = new Plane(transform.forward, transform.position);
            if (plane.Raycast(ray, out float distance) && distance < 5)
            {
                point = ray.GetPoint(distance);
                return panel.rect.Contains(panel.InverseTransformPoint(point));
            }
            point = default;
            return false;
        }

        Button Hovered(out Vector3 point)
        {
            if (GazePoint(out point))
                foreach (var button in buttons)
                    if (button.GetComponent<RectTransform>().rect.Contains(button.transform.InverseTransformPoint(point))) return button;
            return null;
        }

        public void Select(bool primaryShortcut = false)
        {
            if (!game.MenuVisible) return;
            var hovered = Hovered(out _);
            if (hovered != null) { if (hovered.interactable) hovered.onClick.Invoke(); }
            else if (primaryShortcut && primary.interactable) game.PrimaryAction();
        }

        static void SetLabel(Button button, string value) { button.GetComponentInChildren<Text>().text = value; }
        string T(string english, string japanese) => game.Japanese ? japanese : english;
        string PitchName() => game.Session.PracticePitch == SoftballConnect.Domain.PitchType.Curve ? T("CURVE", "カーブ") :
            game.Session.PracticePitch == SoftballConnect.Domain.PitchType.Slider ? T("SLIDER", "スライダー") : T("FASTBALL", "ストレート");
        string BatName() => Vector3.Dot(game.BatDirection.normalized, Vector3.forward) > 0.9f ? T("FORWARD", "前向き") :
            Vector3.Dot(game.BatDirection.normalized, Vector3.back) > 0.9f ? T("BACKWARD", "後ろ向き") : T("UP", "上向き");
        string ResultName()
        {
            switch (game.Session.LastResult.ToString())
            {
                case "Miss": return T("MISS", "空振り / 見送り");
                case "Foul": return T("FOUL", "ファウル");
                case "HomeRun": return T("HOME RUN", "ホームラン");
                case "FairGrounder": return T("GROUNDER", "ゴロ");
                case "FairFly": return T("FLY", "フライ");
                default: return game.Session.LastResult.ToString();
            }
        }

        string CurrentAction()
        {
            if (!game.Ready) return T(game.Status ?? "Waiting for tracking", "HMD・右手・床の追跡を確認してください");
            if (!game.Calibrated) return T("1 / 2  ALIGN YOUR POSITION", "1 / 2  まず「位置合わせ」を選択");
            if (game.Session.State == GameState.RoundResult) return T("ROUND COMPLETE - PLAY AGAIN", "5球終了 — もう一度プレイできます");
            if (game.Session.State == GameState.Feedback) return T("RESULT - SELECT NEXT BALL", "結果を確認して「次の球」へ");
            if (game.Session.Paused) return T("2 / 2  READY - SELECT START", "2 / 2  準備完了 — 開始を選択");
            switch (game.Session.State)
            {
                case GameState.Prepare: return T("GET READY", "バットを構えてください");
                case GameState.PitchWindup: return T("PITCH INCOMING", "まもなく投球");
                case GameState.BallInFlight: return game.GripHeld ? T("SWING!", "スイング！") : T("HOLD RIGHT GRIP + SWING", "右グリップを握ってスイング");
                case GameState.BaseRunning: return T("HOLD A TO RUN", "Aを長押しして走塁");
                default: return T("WATCH THE BALL", "打球の行方を確認");
            }
        }

        public void Present()
        {
            bool visible = game.MenuVisible;
            canvas.enabled = visible;
            hud.enabled = !visible;
            var session = game.Session;
            string score = string.Format(T("BALL {0}/{1}   HITS {2}   SCORE {3}", "{0}/{1}球   ヒット {2}   得点 {3}"),
                session.BallNumber, session.BallsPerRound, session.Contacts, session.Score);
            hudStatus.text = CurrentAction();
            hudSummary.text = score;
            if (session.State == GameState.BaseRunning) hudSummary.text += "\n" + T("NEXT BASE: ", "次の塁: ") + session.RunningPlay.NextBase;
            hudHelp.text = T("GRIP: hold to swing\nB: pause / show menu", "グリップを握って振る\nB: 一時停止・メニュー表示");
            if (!visible) return;
            title.text = "SOFTBALL CONNECT  /  " + (session.Mode == GameMode.Practice ? T("PRACTICE", "練習") : T("MATCH", "試合"));
            status.text = CurrentAction();
            bool result = session.State == GameState.Feedback || session.State == GameState.RoundResult;
            summary.text = score + (result ? "\n" + ResultName() + string.Format("   {0:0.0} m", session.LastDistance) : "\n" + T("Right-hand controller = bat", "右手のコントローラーがバットです"));
            SetLabel(primary, !game.Calibrated ? T("1. ALIGN POSITION", "1. 位置合わせ") : session.State == GameState.RoundResult ? T("PLAY AGAIN", "もう一度プレイ") : session.State == GameState.Feedback ? T("NEXT BALL", "次の球へ") : T("2. START / RESUME", "2. 開始 / 再開"));
            primary.interactable = game.Ready && (!game.Calibrated || session.Paused || result);
            SetLabel(align, T("REALIGN POSITION", "位置を合わせ直す"));
            align.interactable = game.Ready;
            SetLabel(restart, T("RESTART ROUND", "最初からやり直す"));
            SetLabel(mode, T("MODE: ", "モード: ") + (session.Mode == GameMode.Practice ? T("PRACTICE", "練習") : T("MATCH", "試合")));
            mode.interactable = session.Paused || session.State == GameState.RoundResult;
            SetLabel(pitch, T("PITCH: ", "球種: ") + PitchName());
            pitch.interactable = session.Mode == GameMode.Practice && (session.State == GameState.Prepare || result);
            SetLabel(direction, T("BAT: ", "バット方向: ") + BatName());
            direction.interactable = session.Paused || result;
            SetLabel(language, game.Japanese ? "LANGUAGE: 日本語" : "LANGUAGE: ENGLISH");
            help.text = T("Look at a button, then press right TRIGGER or A.\nNo button selected? A advances the big green button.\nB: pause / bring menu in front of you", "ボタンを見て、右トリガー または Aで決定\n未選択のときは Aで大きな緑のボタンを実行\nB: 一時停止・メニューを正面に表示");
            var hover = Hovered(out Vector3 point);
            selection.text = hover != null ? (hover.interactable ? T("SELECT: ", "選択中: ") : T("UNAVAILABLE: ", "現在は変更できません: ")) + hover.GetComponentInChildren<Text>().text :
                !game.Ready ? T("Waiting for tracking - controls disabled", "追跡待ちのため操作できません") : T("A: ", "A: ") + primary.GetComponentInChildren<Text>().text;
            foreach (var button in buttons) button.GetComponent<Image>().color = !button.interactable ? new Color(0.12f, 0.15f, 0.18f) : button == hover ? Hover : button == primary ? Accent : Normal;
            cursor.gameObject.SetActive(GazePoint(out point));
            if (cursor.gameObject.activeSelf) cursor.position = point - transform.forward * 0.003f;
        }

        void OnDestroy()
        {
            if (hud != null) Destroy(hud.gameObject);
            if (font != null && font != Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")) Destroy(font);
        }
    }
}
