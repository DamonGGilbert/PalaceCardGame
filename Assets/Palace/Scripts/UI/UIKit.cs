using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Builds the game's menu widgets (buttons, sliders, toggles, text boxes) in one consistent style.
    public static class UIKit
    {
        // Style colours: set from the TableTheme by Init (these are the classic defaults).
        public static Color Gold = new Color(0.95f, 0.76f, 0.30f);
        public static Color Dark = new Color(0.05f, 0.07f, 0.06f, 0.94f);
        public static Color DarkButton = new Color(0.10f, 0.14f, 0.12f, 0.96f);
        public static Color Ink = new Color(0.14f, 0.09f, 0.02f);
        public static Color Text = new Color(0.95f, 0.93f, 0.89f);
        public static Color Muted = new Color(0.68f, 0.72f, 0.66f);
        public static readonly Color Scrim = new Color(0f, 0f, 0f, 0.72f);

        public static Sprite PanelSprite;
        public static Sprite CircleSprite;
        public static Sprite PrimarySprite;    // painted button art (optional)
        public static Sprite SecondarySprite;
        public static TMP_FontAsset Font;

        private static TMP_FontAsset warmed;

        // Draws every letter the game uses in one go. One at a time, as each first appears, made small stutters all through a game.
        private static void WarmFont()
        {
            if (Font == null || warmed == Font || !Application.isPlaying) return;
            warmed = Font;
            Font.TryAddCharacters("etaoinshrdlucmfwypvbgkjqxzETAOINSHRDLUCMFWYPVBGKJQXZ0123456789.,!?':;-+%()/&\"£•×…–’=#@* ");
        }

        public static void Init(TableTheme theme)
        {
            if (theme == null) return;
            PanelSprite = MenuColours.Apply(theme.panel); // wood, or the colour chosen in Settings
            CircleSprite = theme.circle;
            PrimarySprite = theme.buttonPrimary;
            SecondarySprite = MenuColours.Apply(theme.buttonSecondary);
            Font = theme.font;
            WarmFont();
            Gold = theme.uiAccentColor;
            Text = theme.uiTextColor;
            Muted = theme.uiMutedColor;
            Dark = theme.uiPanelColor;
            Ink = theme.uiInkColor;
        }

        // Full-screen layer. With blockClicks it stops taps reaching anything underneath.
        public static RectTransform Layer(Transform parent, string name, Color color, bool blockClicks = true)
        {
            var img = UIBuild.StretchImage(name, parent, null, color);
            img.raycastTarget = blockClicks;
            return img.rectTransform;
        }

        // A backdrop inside the 1920 x 1080 menu area: runs past it so it covers wider and taller screens too.
        public static void Bleed(RectTransform backdrop)
        {
            backdrop.offsetMin = Vector2.one * -900f;
            backdrop.offsetMax = Vector2.one * 900f;
        }

        public static Image Panel(Transform parent, Vector2 size, Vector2 position, Color? color = null)
        {
            var img = UIBuild.Image("Panel", parent, PanelSprite, color ?? Dark, size, position);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            return img;
        }

        // A menu screen: wood over nearly the whole screen, with what you build on it (size units) scaled up to fit.
        public static Transform FullPanel(Transform parent, Vector2 size) => FitScreen.Create(parent, size, true, 1.6f).Content;

        // A pop-up: as big as it can comfortably be.
        public static Transform PopupPanel(Transform parent, Vector2 size, float maxScale = 1.4f) => FitScreen.Create(parent, size, false, maxScale).Content;

        public static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 rectSize, Vector2 position,
            TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null, bool bold = false)
        {
            return UIBuild.Text("Label", parent, text, size, color ?? Text, rectSize, position, align, Font, bold);
        }

        // A rounded tick box: an empty dark box with a pale edge, or (done) a green box with a white tick.
        public static Image TickBox(Transform parent, float size, Vector2 position, bool done)
        {
            // Plain rounded shapes (not the wood panel), so the "done" colour shows at full strength.
            var edge = UIBuild.Image("TickBox", parent, FxSprites.Bubble, done ? Color.white : new Color(1f, 0.92f, 0.75f, 0.6f), new Vector2(size, size), position);
            edge.type = Image.Type.Sliced;
            edge.pixelsPerUnitMultiplier = 2f;
            edge.raycastTarget = false;
            var inner = UIBuild.Image("Inside", edge.transform, FxSprites.Bubble, done ? Good : new Color(0.06f, 0.045f, 0.03f, 0.95f),
                new Vector2(size - 8f, size - 8f), Vector2.zero);
            inner.type = Image.Type.Sliced;
            inner.pixelsPerUnitMultiplier = 2.2f;
            inner.raycastTarget = false;
            if (done)
            {
                float u = size / 64f; // the tick's arms scale with the box
                var shortArm = UIBuild.Image("Tick1", inner.transform, null, Color.white, new Vector2(9f * u, 22f * u), new Vector2(-9f * u, -4f * u));
                shortArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
                var longArm = UIBuild.Image("Tick2", inner.transform, null, Color.white, new Vector2(9f * u, 38f * u), new Vector2(7f * u, 3f * u));
                longArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, -40f);
                shortArm.raycastTarget = longArm.raycastTarget = false;
            }
            return edge;
        }

        // A finished row: a soft "done" colour wash over a panel (behind its text), so it reads as complete.
        public static Image DoneWash(Transform panel, Vector2 size)
        {
            Color c = Good;
            c.a = 0.28f;
            var wash = UIBuild.Image("Done", panel, FxSprites.Bubble, c, size - new Vector2(10f, 10f), Vector2.zero);
            wash.type = Image.Type.Sliced;
            wash.pixelsPerUnitMultiplier = 1.5f;
            wash.raycastTarget = false;
            wash.transform.SetAsFirstSibling();
            return wash;
        }

        // "Done" green for ticks and finished rows (a blue in the colour-blind modes, see GameSettings.ColourMode).
        public static Color Good => ColourModes.Good;

        // A small button in a corner of the table screen, a third smaller than the rest. It can be pressed a little outside its edges, so it's still easy to hit.
        public static Button CornerButton(Transform parent, string label, Vector2 corner, Vector2 position, Action onClick, bool primary = false)
        {
            var button = Button(parent, label, new Vector2(130f, 58f), Vector2.zero, onClick, primary, 26f);
            button.targetGraphic.raycastPadding = new Vector4(-12f, -7f, -12f, -7f);
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = corner;
            rt.anchoredPosition = position;
            return button;
        }

        public static Button Button(Transform parent, string label, Vector2 size, Vector2 position, Action onClick,
            bool primary = false, float fontSize = 30f)
        {
            var img = UIBuild.Image("Button " + label, parent, PanelSprite, Color.white, size, position);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;

            var button = img.gameObject.AddComponent<Button>();
            img.gameObject.AddComponent<ButtonBounce>(); // a little squish when pressed
            button.targetGraphic = img;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.45f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            var text = UIBuild.Text("Text", img.transform, label, fontSize, Text, size - new Vector2(16f, 0f), Vector2.zero,
                TextAlignmentOptions.Center, Font, true);
            SetButtonStyle(button, primary);

            button.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Button, 0.7f);
                onClick?.Invoke();
            });
            return button;
        }

        // A small round "i" button that opens a pop-up explaining something.
        public static Button InfoButton(Transform parent, Vector2 position, string title, string body)
        {
            var img = UIBuild.Image("Info", parent, CircleSprite, Gold, new Vector2(48f, 48f), position);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            img.gameObject.AddComponent<ButtonBounce>(); // a little squish when pressed
            button.targetGraphic = img;
            UIBuild.Text("i", img.transform, "i", 32f, Ink, new Vector2(48f, 48f), Vector2.zero, TextAlignmentOptions.Center, Font, true, false);
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Button, 0.7f);
                var canvas = button.GetComponentInParent<Canvas>();
                InfoPopup(canvas != null ? canvas.rootCanvas.transform : parent, title, body);
            });
            return button;
        }

        // A pop-up with a title, some text and an OK button. Tapping outside also closes it.
        public static void InfoPopup(Transform parent, string title, string body)
        {
            var layer = Layer(parent, "InfoPopup", Scrim);
            layer.SetAsLastSibling();
            layer.gameObject.AddComponent<Button>().onClick.AddListener(() => UnityEngine.Object.Destroy(layer.gameObject));
            Transform panel = PopupPanel(layer, new Vector2(980f, 520f));
            Label(panel, title, 46f, new Vector2(900f, 64f), new Vector2(0f, 190f), TextAlignmentOptions.Center, Gold, true);
            var text = Label(panel, body, 28f, new Vector2(900f, 290f), new Vector2(0f, 10f), TextAlignmentOptions.Center, Text);
            text.textWrappingMode = TextWrappingModes.Normal;
            Button(panel, "OK", new Vector2(240f, 76f), new Vector2(0f, -190f), () => UnityEngine.Object.Destroy(layer.gameObject), true);
        }

        public const string SwapInfoTitle = "Swap before play";
        public const string SwapInfoText =
            "An optional game mode. After the deal, and before the first turn, everyone can swap cards between their hand and their face-up cards.\n\n" +
            "Tap a card in your hand, then one of your face-up cards, to swap them. Press READY when you're happy. Play starts when everyone is ready.\n\n" +
            "Tip: put strong cards (10s, 2s, Aces and high cards) face up for the end of the game, and keep low cards in your hand to play early.";

        public static void SetButtonStyle(Button button, bool primary)
        {
            var image = (Image)button.targetGraphic;
            if (PrimarySprite != null && SecondarySprite != null)
            {
                // Painted style: brass for the main action, wood for everything else.
                image.sprite = primary ? PrimarySprite : SecondarySprite;
                image.color = Color.white;
            }
            else image.color = primary ? Gold : DarkButton;

            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.color = primary ? Ink : Text;
        }

        public static void SetButtonLabel(Button button, string label)
        {
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.text = Loc.T(label);
        }

        public static Slider Slider(Transform parent, Vector2 size, Vector2 position, float min, float max, float value,
            bool wholeNumbers, Action<float> onChange)
        {
            var root = UIBuild.Rect("Slider", parent, size, position);
            var slider = root.gameObject.AddComponent<Slider>();

            var bg = UIBuild.Image("Background", root, PanelSprite, new Color(0f, 0f, 0f, 0.55f), new Vector2(size.x, 14f), Vector2.zero);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 3f;

            var fillArea = UIBuild.Stretch("Fill Area", root);
            fillArea.offsetMin = new Vector2(8f, size.y * 0.5f - 7f);
            fillArea.offsetMax = new Vector2(-8f, -(size.y * 0.5f - 7f));
            var fill = UIBuild.StretchImage("Fill", fillArea, PrimarySprite != null ? PrimarySprite : PanelSprite,
                PrimarySprite != null ? Color.white : Gold);
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 3f;

            var handleArea = UIBuild.Stretch("Handle Area", root);
            handleArea.offsetMin = new Vector2(16f, 0f);
            handleArea.offsetMax = new Vector2(-16f, 0f);
            var handle = UIBuild.Image("Handle", handleArea, CircleSprite, Color.white, new Vector2(40f, 0f), Vector2.zero);
            handle.rectTransform.sizeDelta = new Vector2(40f, 0f);
            handle.raycastTarget = true;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return slider;
        }

        // A row of options where exactly one is highlighted (like a radio group).
        public static Button[] Segmented(Transform parent, string[] options, int selected, Vector2 size, Vector2 position, Action<int> onChange)
        {
            var buttons = new Button[options.Length];
            float width = size.x / options.Length;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var pos = position + new Vector2((i - (options.Length - 1) * 0.5f) * width, 0f);
                buttons[i] = Button(parent, options[i], new Vector2(width - 8f, size.y), pos, () =>
                {
                    for (int b = 0; b < buttons.Length; b++) SetButtonStyle(buttons[b], b == index);
                    onChange?.Invoke(index);
                }, i == selected, 27f);
            }
            return buttons;
        }

        public static TMP_InputField Input(Transform parent, Vector2 size, Vector2 position, string value, string placeholder,
            int characterLimit, Action<string> onEndEdit)
        {
            var bg = UIBuild.Image("Input", parent, PanelSprite, new Color(0f, 0f, 0f, 0.5f), size, position);
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            var viewport = UIBuild.Stretch("Text Area", bg.transform, 12f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var hint = UIBuild.Text("Placeholder", viewport, placeholder, 28f, Muted, Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, Font);
            Fill(hint.rectTransform);
            hint.fontStyle = FontStyles.Italic;
            var text = UIBuild.Text("Text", viewport, "", 28f, Text, Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, Font, true);
            Fill(text.rectTransform);
            text.overflowMode = TextOverflowModes.Overflow;

            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = viewport;
            input.textComponent = text;
            input.placeholder = hint;
            input.characterLimit = characterLimit;
            input.targetGraphic = bg;
            input.text = value;
            input.onEndEdit.AddListener(v => onEndEdit?.Invoke(v));
            return input;
        }

        // The "Your name" box.
        public static TMP_InputField NameInput(Transform parent, Vector2 size, Vector2 position)
        {
            TextMeshProUGUI note = null;
            TMP_InputField input = null;
            input = Input(parent, size, position, GameSettings.PlayerName, "Enter your name", PlayerNames.MaxLength, typed =>
            {
                if (NameFilter.IsBlocked(typed))
                {
                    input.SetTextWithoutNotify(GameSettings.PlayerName);
                    note.text = Loc.T("Please choose a different name.");
                    note.gameObject.SetActive(true);
                    return;
                }
                GameSettings.PlayerName = typed;
                input.SetTextWithoutNotify(GameSettings.PlayerName); // shows the tidied name
                note.gameObject.SetActive(false);
            });
            note = Label(parent, "", 20f, new Vector2(size.x + 80f, 26f), position + new Vector2(0f, -size.y * 0.5f - 13f),
                TextAlignmentOptions.Center, new Color(1f, 0.6f, 0.5f));
            note.gameObject.SetActive(false);
            return input;
        }

        public static ScrollRect ScrollText(Transform parent, Vector2 size, Vector2 position, string text, float fontSize)
        {
            var view = UIBuild.Image("Scroll View", parent, null, new Color(0f, 0f, 0f, 0.001f), size, position);
            view.raycastTarget = true; // lets the player drag anywhere in the box
            view.gameObject.AddComponent<RectMask2D>();

            var body = UIBuild.Text("Content", view.transform, text, fontSize, Text, Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft, Font);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Overflow;
            body.richText = true;
            var rt = body.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(8f, 0f);
            rt.offsetMax = new Vector2(-8f, 0f);
            rt.anchoredPosition = Vector2.zero;
            var fitter = body.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = rt;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return scroll;
        }

        private static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
