using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace InfiniteStore
{
    // Title screen, HUD (timer + stamina), pause menu and the receipt death screen.
    // Built in code with uGUI so the scene needs no hand-made UI.
    public sealed class GameUI : MonoBehaviour
    {
        static readonly Color Ink = new Color(0.86f, 0.86f, 0.82f);
        static readonly Color Dim = new Color(0.86f, 0.86f, 0.82f, 0.55f);
        static readonly Color Paper = new Color(0.93f, 0.91f, 0.85f);
        static readonly Color PaperInk = new Color(0.16f, 0.15f, 0.14f);
        static readonly Color Exhausted = new Color(0.75f, 0.18f, 0.15f);

        [SerializeField] GameManager game;

        Font font;
        GameObject title, hud, pauseMenu, receipt;
        CanvasGroup receiptGroup;
        Image fade;
        Text timerText, receiptTime, receiptBest, receiptNewBest;
        RectTransform staminaFill;
        Image staminaFillImage;
        GameObject staminaRoot;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
        }

        void OnEnable() => game.StateChanged += OnStateChanged;
        void OnDisable() => game.StateChanged -= OnStateChanged;

        void Start() => OnStateChanged(game.State);

        void Update()
        {
            if (!hud.activeSelf) return;
            timerText.text = GameManager.FormatTime(game.SurvivalTime);

            var p = game.Player;
            staminaFill.anchorMax = new Vector2(p.Stamina01, 1f);
            staminaFillImage.color = p.Exhausted ? Exhausted : Ink;
            staminaRoot.SetActive(p.Stamina01 < 0.999f || p.Exhausted);
        }

        void OnStateChanged(RunState state)
        {
            title.SetActive(state == RunState.Ready);
            hud.SetActive(state == RunState.Running || state == RunState.Paused || state == RunState.Dying);
            pauseMenu.SetActive(state == RunState.Paused);
            if (state == RunState.Dead) StartCoroutine(ShowReceipt());
        }

        IEnumerator ShowReceipt()
        {
            hud.SetActive(false);
            fade.gameObject.SetActive(true);
            fade.color = Color.black; // the cut to black
            yield return new WaitForSecondsRealtime(0.8f);

            receiptTime.text = GameManager.FormatTime(game.SurvivalTime);
            receiptBest.text = GameManager.FormatTime(game.BestTime);
            receiptNewBest.gameObject.SetActive(game.IsNewBest);
            receipt.SetActive(true);
            receiptGroup.alpha = 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
            {
                receiptGroup.alpha = t;
                yield return null;
            }
            receiptGroup.alpha = 1f;
        }

        // ---------- construction ----------

        void BuildCanvas()
        {
            var canvasGo = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            // HUD
            hud = Panel(root, "HUD", Color.clear);
            timerText = Label(hud.transform, "00:00", 46, TextAnchor.UpperCenter, Ink);
            Place(timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(400f, 60f));

            staminaRoot = new GameObject("Stamina", typeof(RectTransform), typeof(Image));
            staminaRoot.transform.SetParent(hud.transform, false);
            staminaRoot.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            Place((RectTransform)staminaRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(320f, 6f));
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(staminaRoot.transform, false);
            staminaFill = (RectTransform)fill.transform;
            staminaFill.anchorMin = Vector2.zero;
            staminaFill.anchorMax = Vector2.one;
            staminaFill.offsetMin = staminaFill.offsetMax = Vector2.zero;
            staminaFillImage = fill.GetComponent<Image>();

            // Title
            title = Panel(root, "Title", new Color(0f, 0f, 0f, 0.65f));
            var name = Label(title.transform, "INFINITE STORE", 96, TextAnchor.MiddleCenter, Ink);
            Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1400f, 120f));
            var tag = Label(title.transform, "The store is closed. There is no exit. Keep moving.", 30, TextAnchor.MiddleCenter, Dim);
            Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1400f, 50f));
            var enter = MakeButton(title.transform, "Enter the store", new Color(0.85f, 0.85f, 0.8f), new Color(0.08f, 0.08f, 0.08f), game.StartRun);
            Place((RectTransform)enter.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(360f, 70f));
            var controls = Label(title.transform,
                "WASD move    Mouse look    Shift sprint    C crouch    Esc / P pause\n" +
                "Sprinting is loud. Crouching is almost silent. If they catch you, it is over.",
                24, TextAnchor.MiddleCenter, Dim);
            Place(controls.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(1400f, 90f));
            if (game.BestTime > 0f)
            {
                var best = Label(title.transform, "Best time  " + GameManager.FormatTime(game.BestTime), 26, TextAnchor.MiddleCenter, Dim);
                Place(best.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(600f, 40f));
            }

            // Pause
            pauseMenu = Panel(root, "Pause", new Color(0f, 0f, 0f, 0.7f));
            var paused = Label(pauseMenu.transform, "PAUSED", 72, TextAnchor.MiddleCenter, Ink);
            Place(paused.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(800f, 100f));
            var resume = MakeButton(pauseMenu.transform, "Resume", new Color(0.85f, 0.85f, 0.8f), new Color(0.08f, 0.08f, 0.08f), game.Resume);
            Place((RectTransform)resume.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(320f, 64f));
            var menu = MakeButton(pauseMenu.transform, "Menu", new Color(1f, 1f, 1f, 0.12f), Ink, game.GoToMenu);
            Place((RectTransform)menu.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(320f, 64f));

            // Fade + receipt
            var fadeGo = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            fadeGo.transform.SetParent(root, false);
            Stretch((RectTransform)fadeGo.transform);
            fade = fadeGo.GetComponent<Image>();
            fade.color = Color.clear;
            fade.raycastTarget = false;
            fadeGo.SetActive(false);

            BuildReceipt(root);
        }

        void BuildReceipt(Transform root)
        {
            receipt = new GameObject("Receipt", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            receipt.transform.SetParent(root, false);
            var rt = (RectTransform)receipt.transform;
            Place(rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 700f));
            rt.localRotation = Quaternion.Euler(0f, 0f, -2.5f); // crumpled, not quite straight
            receipt.GetComponent<Image>().color = Paper;
            receiptGroup = receipt.GetComponent<CanvasGroup>();

            float y = 290f;
            Line("INFINITE STORE", 44, ref y, 64f);
            Line("────────────────────────", 24, ref y, 40f);
            receiptTime = Row("TIME IN STORE", ref y);
            receiptBest = Row("BEST TIME", ref y);
            receiptNewBest = Label(receipt.transform, "*** NEW BEST ***", 28, TextAnchor.MiddleCenter, PaperInk);
            Place(receiptNewBest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(480f, 40f));
            y -= 50f;
            Line("────────────────────────", 24, ref y, 50f);
            Line("THANK YOU FOR SHOPPING", 30, ref y, 44f);
            Line("PLEASE COME AGAIN", 30, ref y, 90f);

            var again = MakeButton(receipt.transform, "Try again", PaperInk, Paper, game.TryAgain);
            Place((RectTransform)again.transform, new Vector2(0.5f, 0.5f), new Vector2(-120f, -270f), new Vector2(210f, 60f));
            var menu = MakeButton(receipt.transform, "Menu", new Color(0f, 0f, 0f, 0.1f), PaperInk, game.GoToMenu);
            Place((RectTransform)menu.transform, new Vector2(0.5f, 0.5f), new Vector2(120f, -270f), new Vector2(210f, 60f));

            receipt.SetActive(false);
        }

        void Line(string text, int size, ref float y, float advance)
        {
            var t = Label(receipt.transform, text, size, TextAnchor.MiddleCenter, PaperInk);
            Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(500f, advance));
            y -= advance;
        }

        Text Row(string label, ref float y)
        {
            var l = Label(receipt.transform, label, 30, TextAnchor.MiddleLeft, PaperInk);
            Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(460f, 46f));
            var v = Label(receipt.transform, "00:00", 30, TextAnchor.MiddleRight, PaperInk);
            Place(v.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(460f, 46f));
            y -= 50f;
            return v;
        }

        GameObject Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0f;
            return go;
        }

        Text Label(Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        GameObject MakeButton(Transform parent, string text, Color background, Color textColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = background;
            var button = go.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            go.AddComponent<ButtonSound>().confirmOnClick = onClick != (UnityEngine.Events.UnityAction)game.Resume;
            var label = Label(go.transform, text, 30, TextAnchor.MiddleCenter, textColor);
            Stretch(label.rectTransform);
            return go;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
