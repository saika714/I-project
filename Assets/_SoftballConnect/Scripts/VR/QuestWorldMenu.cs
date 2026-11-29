using System;
using System.Collections.Generic;
using SoftballConnect.Application;
using UnityEngine;
using UnityEngine.UI;

namespace SoftballConnect.VR
{
    // World-space UI uses gaze plus a controller button; no desktop EventSystem is needed.
    public sealed class QuestWorldMenu : MonoBehaviour
    {
        readonly List<Button> buttons = new List<Button>();
        QuestGameBootstrap game;
        RectTransform panel, cursor;
        Text title, status, summary, help;
        Button start, next, mode, pitch, language;
        Font font;
        static readonly Color Background = new Color(0.025f, 0.065f, 0.10f, 0.98f);
        static readonly Color Normal = new Color(0.08f, 0.26f, 0.32f);
        static readonly Color Hover = new Color(0.1f, 0.55f, 0.5f);

        public void Initialize(QuestGameBootstrap owner)
        {
            game = owner;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans CJK JP", "NotoSansCJK", "Hiragino Sans", "Arial" }, 30);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = game.PlayerCamera;
            panel = GetComponent<RectTransform>();
            panel.sizeDelta = new Vector2(960, 760);
            transform.localScale = Vector3.one * 0.0016f;
            var background = gameObject.AddComponent<Image>();
            background.color = Background;
            title = Label("Title", new Vector2(0, 320), new Vector2(900, 70), 40);
            status = Label("Status", new Vector2(0, 245), new Vector2(900, 70), 25);
            summary = Label("Summary", new Vector2(0, 140), new Vector2(900, 130), 26);
            start = MakeButton("Start", -235, 20, game.Resume);
            MakeButton("Align", 235, 20, game.Align);
            next = MakeButton("Next", -235, -65, game.Next);
            MakeButton("Restart", 235, -65, game.Restart);
            mode = MakeButton("Mode", -235, -150, game.ChangeMode);
            pitch = MakeButton("Pitch", 235, -150, game.CyclePitch);
            language = MakeButton("Language", 0, -235, game.ToggleLanguage);
            help = Label("Help", new Vector2(0, -325), new Vector2(900, 100), 23);
            var dot = new GameObject("Gaze Cursor", typeof(RectTransform), typeof(Image));
            cursor = dot.GetComponent<RectTransform>();
            cursor.SetParent(transform, false);
            cursor.sizeDelta = new Vector2(12, 12);
            dot.GetComponent<Image>().color = new Color(1, 0.85f, 0.25f);
            Place();
            Present();
        }

        public void Place()
        {
            transform.SetPositionAndRotation(game.PanelPosition, game.PanelRotation);
            GetComponent<Canvas>().worldCamera = game.PlayerCamera;
        }

        Text Label(string name, Vector2 position, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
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

        Button MakeButton(string name, float x, float y, Action action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(430, 68);
            go.GetComponent<Image>().color = Normal;
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => action());
            var text = Label(name + " Label", Vector2.zero, rect.sizeDelta, 28);
            text.transform.SetParent(go.transform, false);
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
                    if (button.interactable && button.GetComponent<RectTransform>().rect.Contains(button.transform.InverseTransformPoint(point))) return button;
            return null;
        }

        public void Select()
        {
            if (!game.MenuVisible) return;
            Hovered(out _)?.onClick.Invoke();
        }

        static void SetLabel(Button button, string value) { button.GetComponentInChildren<Text>().text = value; }
        public void Present()
        {
            bool visible = game.MenuVisible;
            GetComponent<Canvas>().enabled = visible;
            if (!visible) return;
            bool jp = game.Japanese;
            var session = game.Session;
            title.text = jp ? "SOFTBALL CONNECT — VR打撃" : "SOFTBALL CONNECT — VR BATTING";
            status.text = jp ? (!game.Ready ? "HMD・右手・床の追跡を確認してください" : !game.Calibrated ? "投手の方向を向き「位置合わせ」を選択" : session.Paused ? "一時停止中 — 開始 / 再開を選択" : "右グリップを握ってスイング") : game.Status;
            summary.text = string.Format(jp ? "{0}  |  {1}/{2}球  |  ヒット {3}  |  得点 {4}\n結果: {5}  {6:0.0} m" : "{0}  |  Ball {1}/{2}  |  Hits {3}  |  Score {4}\nResult: {5}  {6:0.0} m",
                session.Mode, session.BallNumber, session.BallsPerRound, session.Contacts, session.Score, session.LastResult, session.LastDistance);
            SetLabel(start, jp ? "開始 / 再開" : "START / RESUME");
            SetLabel(buttons[1], jp ? "位置合わせ" : "ALIGN");
            SetLabel(next, jp ? "次の球 / 再挑戦" : "NEXT / PLAY AGAIN");
            SetLabel(buttons[3], jp ? "最初から" : "RESTART");
            SetLabel(mode, jp ? "モード切替: " + session.Mode : "MODE: " + session.Mode);
            SetLabel(pitch, jp ? "球種: " + session.PracticePitch : "PITCH: " + session.PracticePitch);
            SetLabel(language, jp ? "LANGUAGE: 日本語" : "LANGUAGE: ENGLISH");
            start.interactable = game.Ready && game.Calibrated && session.Paused;
            next.interactable = game.Ready && game.Calibrated && (session.State == GameState.Feedback || session.State == GameState.RoundResult);
            buttons[1].interactable = game.Ready;
            mode.interactable = session.Paused || session.State == GameState.RoundResult;
            pitch.interactable = session.Mode == GameMode.Practice && (session.State == GameState.Prepare || session.State == GameState.Feedback || session.State == GameState.RoundResult);
            help.text = jp ? "視線 + 右トリガー / A: 選択   B: 一時停止\n右グリップ: バットを有効化   A長押し: 走塁\nコントローラー単体で使用してください" : "Look + right trigger / A: select   B: pause\nHold right GRIP: enable bat   Hold A: run bases\nUse the controller alone; keep your play area clear";
            var hover = Hovered(out Vector3 point);
            foreach (var button in buttons) button.GetComponent<Image>().color = !button.interactable ? new Color(0.12f, 0.15f, 0.18f) : button == hover ? Hover : Normal;
            cursor.gameObject.SetActive(GazePoint(out point));
            if (cursor.gameObject.activeSelf) cursor.position = point - transform.forward * 0.003f;
        }

        void OnDestroy()
        {
            if (font != null && font != Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")) Destroy(font);
        }
    }
}
