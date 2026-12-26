using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // One player's place at the table: name plate with avatar, hand-size badge, three face-down cards and three face-up cards on top of them.
    [RequireComponent(typeof(RectTransform))]
    public class SeatView : MonoBehaviour
    {
        public enum PlateSide { Below, Above, Left }

        public const float TableCardScale = 0.85f;   // table cards (was 0.6): bigger for everyone
        public static readonly Vector2 StackedSize = new Vector2(390f, 340f);   // plate above or below the cards
        public static readonly Vector2 SideBySideSize = new Vector2(630f, 264f); // plate to the left of the cards

        // Two rows, like cards laid out on a real table: the face-up row on top and the face-down row below it.
        private const float CardStep = 127f;                                     // horizontal distance between table cards
        private const float RowGap = 94f;                                        // vertical distance between the two rows
        private static float CardW => CardView.Width * TableCardScale;           // 119
        private static float CardH => CardView.Height * TableCardScale;          // 167
        private static Vector2 BlockSize => new Vector2(CardStep * 2f + CardW, CardH + RowGap);

        [SerializeField] private TableTheme tableTheme;
        [SerializeField] private CardTheme cardTheme;
        [SerializeField] private CardView cardPrefab;

        [Header("Built automatically - do not assign")]
        [SerializeField] private RectTransform content;
        [SerializeField] private Image turnGlow;
        [SerializeField] private RectTransform cardsBlock;
        [SerializeField] private CardView[] faceDownCards;
        [SerializeField] private CardView[] faceUpCards;
        [SerializeField] private Image plate;
        [SerializeField] private Image avatar;
        [SerializeField] private Image avatarRing;
        [SerializeField] private TextMeshProUGUI avatarInitial;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private RectTransform handBadge;
        [SerializeField] private Image[] handFan;
        [SerializeField] private TextMeshProUGUI handCountText;

        private PlateSide plateSide = PlateSide.Below;
        private bool isTurn;

        public CardView[] FaceDownCards => faceDownCards;
        public CardView[] FaceUpCards => faceUpCards;
        public Vector2 Size => plateSide == PlateSide.Left ? SideBySideSize : StackedSize;

        public void Configure(TableTheme table, CardTheme cards, CardView prefab)
        {
            tableTheme = table;
            cardTheme = cards;
            cardPrefab = prefab;
        }

        [SerializeField] private Image placeBadge;
        [SerializeField] private TextMeshProUGUI placeText;

        private void Awake()
        {
            EnsureBuilt();
            LayoutTableCards(); // seats come from a prefab built with the old layout, so lay the cards out again
            SetPlateSide(plateSide);
            if (cardTheme != null)
            {
                foreach (var fan in handFan) fan.sprite = cardTheme.CurrentBack; // card back chosen in Settings
                foreach (var card in stackCards) if (card != null) card.sprite = cardTheme.CurrentBack;
            }
        }

        // Shows "1st", "2nd"... once the player has finished. 0 hides it.
        public void SetFinished(int position)
        {
            EnsureBuilt();
            if (placeBadge == null)
            {
                bool painted = tableTheme != null && tableTheme.buttonPrimary != null;
                placeBadge = UIBuild.Image("PlaceBadge", content, painted ? tableTheme.buttonPrimary : (tableTheme != null ? tableTheme.panel : null),
                    painted ? Color.white : (tableTheme != null ? tableTheme.accent : Color.yellow), new Vector2(120f, 56f), Vector2.zero);
                placeBadge.type = Image.Type.Sliced;
                placeText = UIBuild.Text("Place", placeBadge.transform, "", 32f, new Color(0.15f, 0.1f, 0.02f),
                    new Vector2(120f, 56f), Vector2.zero, TextAlignmentOptions.Center, tableTheme != null ? tableTheme.font : null, true);
            }

            if (placeBadge.transform.parent != plate.transform)
            {
                placeBadge.transform.SetParent(plate.transform, false);
                var rt = placeBadge.rectTransform;
                // Where the hand count was; on your own seat, where your table cards were.
                bool own = plateSide == PlateSide.Left;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(own ? 0f : 0.5f, 0.5f);
                rt.sizeDelta = new Vector2(104f, 44f);
                rt.anchoredPosition = new Vector2(own ? 10f : -72f, 0f);
                placeText.rectTransform.sizeDelta = new Vector2(104f, 44f);
                placeText.fontSize = 28f;
                placeText.fontSizeMax = 28f;
            }

            bool finished = position > 0;
            placeBadge.gameObject.SetActive(finished);
            if (finished) placeBadge.transform.SetAsLastSibling();
            if (finished) placeText.text = Ordinal(position);
            if (finished && handBadge != null) handBadge.gameObject.SetActive(false);
            if (finished && handStack != null) handStack.gameObject.SetActive(false);
        }

        public static string Ordinal(int n) => Loc.Ordinal(n);

        // Public display API

        public void SetPlayer(string playerName, int avatarIndex)
        {
            EnsureBuilt();
            nameText.overflowMode = TextOverflowModes.Ellipsis; // long names end in "…" instead of spilling over
            nameText.text = playerName;
            avatarInitial.text = string.IsNullOrEmpty(playerName) ? "?" : playerName.Substring(0, 1).ToUpperInvariant();
            avatar.color = tableTheme != null ? tableTheme.GetAvatarColor(avatarIndex) : Color.gray;
        }

        private Image picture;

        // A profile picture (AvatarArt) in the circle instead of the initial; null shows the initial again.
        public void SetPicture(Sprite sprite)
        {
            EnsureBuilt();
            if (picture == null)
            {
                picture = UIBuild.Image("Picture", avatar.transform, null, Color.white, new Vector2(60f, 60f), Vector2.zero);
                picture.raycastTarget = false;
                picture.preserveAspect = true;
            }
            picture.sprite = sprite;
            picture.gameObject.SetActive(sprite != null);
            avatarInitial.gameObject.SetActive(sprite == null);
        }

        // Where the portrait is, so a speech bubble can sit next to it.
        public Vector3 PortraitPosition { get { EnsureBuilt(); return avatar.transform.position; } }
        public bool PlateIsBelow => plateSide == PlateSide.Below;

        // The portrait moves in its own way when a character talks.
        private Coroutine wobbling;
        public void MovePortrait(Wobble kind)
        {
            if (picture == null || !picture.gameObject.activeInHierarchy || !UIMotion.Enabled) return;
            if (wobbling != null) StopCoroutine(wobbling);
            wobbling = StartCoroutine(Wobbling(kind));
        }

        private System.Collections.IEnumerator Wobbling(Wobble kind)
        {
            var rt = picture.rectTransform;
            float seconds = kind == Wobble.Float ? 2.2f : kind == Wobble.Spin ? 1.1f : 0.8f;
            yield return Tween.Run(seconds, t =>
            {
                if (rt == null) return;
                float fade = 1f - t, wave = Mathf.Sin(t * Mathf.PI * 2f), x = 0f, y = 0f, turn = 0f, scale = 1f;
                switch (kind)
                {
                    case Wobble.Rumble: x = Mathf.Sin(t * 70f) * 3f * fade; y = Mathf.Abs(Mathf.Sin(t * 25f)) * 5f * fade; break;
                    case Wobble.Nod: y = -Mathf.Abs(wave) * 5f; turn = wave * 8f; break;
                    case Wobble.Lunge: x = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 14f; turn = -x * 1.2f; break;
                    case Wobble.Shake: turn = Mathf.Sin(t * 28f) * 16f * fade; break;
                    case Wobble.Grow: scale = 1f + 0.45f * Mathf.Sin(t * Mathf.PI); break;
                    case Wobble.Jitter: x = Mathf.Sin(t * 95f) * 4f; y = Mathf.Cos(t * 83f) * 4f; break;
                    case Wobble.Sway: x = wave * 8f; turn = -wave * 18f; break;
                    case Wobble.Spin: turn = -720f * Tween.EaseInOut(t); scale = 1f + 0.2f * Mathf.Sin(t * Mathf.PI); break;
                    case Wobble.Float: y = Mathf.Sin(t * Mathf.PI) * 12f; break;
                    case Wobble.Sulk: y = -Mathf.Sin(t * Mathf.PI) * 7f; scale = 1f - 0.14f * Mathf.Sin(t * Mathf.PI); break;
                    case Wobble.Click: turn = Mathf.Floor(t * 4f) * 90f; break;
                    default: y = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 12f * fade; break;
                }
                rt.anchoredPosition = new Vector2(x, y);
                rt.localEulerAngles = new Vector3(0f, 0f, turn);
                rt.localScale = Vector3.one * scale;
            }, t => t);
            if (rt == null) yield break;
            rt.anchoredPosition = Vector2.zero;
            rt.localEulerAngles = Vector3.zero;
            rt.localScale = Vector3.one;
        }

        // multiplayer turn timer

        private Image timerTrack, timerRing, timerShade, timerInner;
        private static readonly Color TimerInnerColour = new Color(0.1f, 0.07f, 0.04f, 0.96f);
        private TextMeshProUGUI timerText;
        private int timerSeconds = -1;

        // The countdown round this player's picture: a ring that empties (green, then amber, then red).
        public void SetTimer(float fraction, int seconds)
        {
            EnsureBuilt();
            bool show = fraction >= 0f && avatar != null;
            if (timerRing == null)
            {
                if (!show) return;
                Transform parent = avatar.transform.parent;
                Vector2 at = avatar.rectTransform.anchoredPosition;
                timerTrack = UIBuild.Image("TimerTrack", parent, FxSprites.Ring, new Color(0f, 0f, 0f, 0.6f), new Vector2(TimerSize, TimerSize), Vector2.zero);
                timerRing = UIBuild.Image("TimerRing", parent, FxSprites.Ring, Color.green, new Vector2(TimerSize, TimerSize), Vector2.zero);
                timerRing.type = Image.Type.Filled;
                timerRing.fillMethod = Image.FillMethod.Radial360;
                timerRing.fillOrigin = (int)Image.Origin360.Top;
                timerRing.fillClockwise = false;
                // The seconds sit in a small gold-edged badge just above the picture, clear of the name and the level badge.
                float size = avatar.rectTransform.sizeDelta.y * PortraitScale;
                timerShade = UIBuild.Image("TimerBadge", parent, UIKit.CircleSprite, UIKit.Gold, new Vector2(70f, 40f), Vector2.zero);
                timerInner = UIBuild.Image("Inner", timerShade.transform, UIKit.CircleSprite, TimerInnerColour, new Vector2(64f, 34f), Vector2.zero);
                timerText = UIBuild.Text("TimerText", timerShade.transform, "", 26f, Color.white, new Vector2(60f, 34f), Vector2.zero,
                    TextAlignmentOptions.Center, tableTheme != null ? tableTheme.font : UIKit.Font, true, false);
                timerText.enableAutoSizing = true;
                timerText.fontSizeMin = 14f;
                timerText.fontSizeMax = 26f;
                foreach (var img in new[] { timerTrack, timerRing, timerShade })
                {
                    var r = img.rectTransform;
                    r.anchorMin = r.anchorMax = avatar.rectTransform.anchorMin;
                    r.anchoredPosition = at;
                }
                timerShade.rectTransform.anchoredPosition = at + new Vector2(0f, size * 0.5f + 34f);
            }
            timerTrack.gameObject.SetActive(show);
            timerRing.gameObject.SetActive(show);
            timerShade.gameObject.SetActive(show);
            if (!show) return;
            timerShade.transform.SetAsLastSibling();

            fraction = Mathf.Clamp01(fraction);
            timerRing.fillAmount = fraction;
            // Green, easing to amber; red for the last 10 seconds, with the clock throbbing so it can't be missed.
            Color green = new Color(0.35f, 0.85f, 0.4f), amber = new Color(1f, 0.75f, 0.2f), red = new Color(0.95f, 0.22f, 0.18f);
            bool hurry = seconds <= RedSeconds;
            timerRing.color = hurry ? red : Color.Lerp(amber, green, fraction);
            if (seconds != timerSeconds) { timerSeconds = seconds; timerText.text = seconds.ToString(); } // once a second, not every frame
            timerText.color = hurry ? new Color(1f, 0.42f, 0.36f) : Color.white;
            timerShade.color = hurry ? red : UIKit.Gold;
            timerInner.color = hurry ? new Color(0.35f, 0.04f, 0.03f, 0.97f) : TimerInnerColour;
            float beat = hurry && UIMotion.Enabled ? Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI)), 6f) : 0f; // once a second
            Vector3 scale = Vector3.one * (1f + 0.09f * beat);
            timerRing.rectTransform.localScale = timerTrack.rectTransform.localScale = scale;
            timerShade.rectTransform.localScale = Vector3.one * (1f + 0.12f * beat);
        }

        private const float TimerSize = 108f;    // a thin ring hugging the picture and its frame
        private const int RedSeconds = 10;

        private GameObject bossGlow;

        // The boss of Five Waves: a red glow behind them, and a small red tag.
        public void SetBoss(bool on)
        {
            EnsureBuilt();
            if (!on || bossGlow != null) { UIBuild.SetActive(bossGlow != null ? bossGlow.GetComponent<Image>() : null, on); if (bossTag != null) bossTag.SetActive(on); return; }
            var glow = UIBuild.Image("BossGlow", content, FxSprites.Dot, new Color(1f, 0.08f, 0.05f, 0.9f), Size + new Vector2(300f, 220f), Vector2.zero);
            var near = UIBuild.Image("Near", glow.transform, FxSprites.Dot, new Color(1f, 0.16f, 0.08f, 0.95f), plate.rectTransform.sizeDelta + new Vector2(230f, 130f), Vector2.zero); // brightest round their name
            near.raycastTarget = false;
            near.transform.position = plate.transform.position;
            glow.raycastTarget = false;
            glow.transform.SetAsFirstSibling();
            glow.gameObject.AddComponent<Pulse>().Amount = 0.05f;
            bossGlow = glow.gameObject;
            var tag = UIBuild.Image("BossTag", plate.transform, FxSprites.Bubble, UIKit.Gold, new Vector2(92f, 34f), new Vector2(0f, 38f));
            tag.type = Image.Type.Sliced;
            tag.raycastTarget = false;
            var red = UIBuild.Image("Red", tag.transform, FxSprites.Bubble, new Color(0.78f, 0.10f, 0.08f), new Vector2(86f, 28f), Vector2.zero);
            red.type = Image.Type.Sliced;
            red.raycastTarget = false;
            UIKit.Label(tag.transform, "BOSS", 20f, new Vector2(86f, 28f), Vector2.zero, TMPro.TextAlignmentOptions.Center, Color.white, true).raycastTarget = false;
            bossTag = tag.gameObject;
        }

        private GameObject bossTag;

        public void SetTurn(bool value)
        {
            EnsureBuilt();
            isTurn = value;
            UIBuild.SetActive(turnGlow, value);
            UIBuild.SetActive(avatarRing, value);
            EnsureBadge();
            badgeRim.color = value ? new Color(1f, 0.8f, 0.32f) : new Color(0.5f, 0.38f, 0.2f); // the edge lights up on their go
            if (banner == null && tableTheme != null) flag.color = tableTheme.panelColor;
            if (nameStyle == null && tableTheme != null)
                nameText.color = value ? Color.white : (banner != null ? OnDark(banner.text) : tableTheme.textColor);
        }

        // cosmetics (your own seat)

        private BannerSkin banner;
        private NameStyle nameStyle;
        private Image levelBadge;
        private TMPro.TextMeshProUGUI levelText;

        private Image levelInner;

        // A small badge with the player's level on the corner of their picture (0 hides it).
        public void ApplyLevel(int level)
        {
            EnsureBuilt();
            if (avatar == null) return;
            if (level <= 0)
            {
                if (levelBadge != null) levelBadge.gameObject.SetActive(false);
                return;
            }
            if (levelBadge == null)
            {
                float size = avatar.rectTransform.sizeDelta.x * PortraitScale;
                levelBadge = UIBuild.Image("LevelBadge", avatar.transform.parent, UIKit.CircleSprite, new Color(0.12f, 0.08f, 0.04f), new Vector2(34f, 34f), Vector2.zero);
                var r = levelBadge.rectTransform;
                r.anchorMin = r.anchorMax = avatar.rectTransform.anchorMin;
                r.anchoredPosition = avatar.rectTransform.anchoredPosition + new Vector2(-size * 0.38f, -size * 0.38f); // bottom left, clear of the name
                levelBadge.raycastTarget = false;
                var ring = UIBuild.Image("Ring", levelBadge.transform, UIKit.CircleSprite, UIKit.Gold, new Vector2(30f, 30f), Vector2.zero);
                ring.raycastTarget = false;
                var inner = UIBuild.Image("Inner", levelBadge.transform, UIKit.CircleSprite, new Color(0.16f, 0.1f, 0.05f), new Vector2(25f, 25f), Vector2.zero);
                inner.raycastTarget = false;
                levelInner = inner;
                levelText = UIBuild.Text("Level", levelBadge.transform, "", 17f, UIKit.Gold, new Vector2(34f, 30f), Vector2.zero,
                    TMPro.TextAlignmentOptions.Center, UIKit.Font, true, false);
                levelText.enableAutoSizing = true;
                levelText.fontSizeMin = 9f;
                levelText.fontSizeMax = 17f;
            }
            levelBadge.transform.SetAsLastSibling(); // over the picture and its frame
            levelText.text = level.ToString();
            if (levelInner != null) levelInner.color = LevelRewards.BadgeColour(level);
            levelBadge.gameObject.SetActive(true);
        }

        // Your name banner from the Customise screen.
        private Image frameImage;

        // This player's card back on their face-down table cards, so everyone sees it (null = the viewer's own).
        public void ApplyBack(BackSkin skin)
        {
            EnsureBuilt();
            if (faceDownCards == null) return;
            foreach (var card in faceDownCards) if (card != null) card.SetBackSkin(skin);
        }

        // The avatar frame round this player's picture (null or "No frame" hides it). Animated ones move.
        public void ApplyFrame(FrameSkin skin)
        {
            EnsureBuilt();
            Sprite sprite = skin != null ? skin.Sprite : null;
            if (sprite == null)
            {
                if (frameImage != null) frameImage.gameObject.SetActive(false);
                return;
            }
            if (frameImage == null)
            {
                // Sized so the ring hugs the picture (its inner edge just round it), keeping it off the cards nearby.
                float size = avatar.rectTransform.sizeDelta.x * PortraitScale / AvatarFrames.Inner * 1.04f;
                frameImage = UIBuild.Image("AvatarFrame", avatar.transform.parent, sprite, Color.white, new Vector2(size, size), Vector2.zero);
                var r = frameImage.rectTransform;
                r.anchorMin = r.anchorMax = avatar.rectTransform.anchorMin;
                r.anchoredPosition = avatar.rectTransform.anchoredPosition;
                frameImage.raycastTarget = false;
                frameImage.transform.SetSiblingIndex(avatar.transform.GetSiblingIndex() + 1); // over the picture, under the name
            }
            frameImage.sprite = sprite;
            frameImage.gameObject.SetActive(true);
            FrameAnimator.Apply(frameImage, skin);
        }

        public void ApplyBanner(BannerSkin skin)
        {
            EnsureBuilt();
            if (skin == null || skin.Plate == null) return; // no picture: keep the plain dark plate (never a white one)
            banner = skin;
            EnsureBadge();
            flag.type = Image.Type.Simple; // the window has the picture's own shape, so it all shows and nothing is squashed
            flag.sprite = skin.Plate;
            flag.color = skin.tint;
            CosmeticAnimator.Apply(flag, skin); // animated banners shimmer, twinkle or pulse
            nameText.color = OnDark(skin.text);
            if (skin.textOutline > 0f)
            {
                nameText.outlineWidth = skin.textOutline;
                nameText.outlineColor = new Color32(20, 12, 6, 255);
            }
            SetTurn(isTurn);
        }

        // Your name lettering from the Customise screen.
        private TMPro.TMP_FontAsset defaultNameFont;
        private const float NameSizeMin = 17f; // long names shrink to fit before they're cut short
        private float NameSize => plateSide == PlateSide.Left ? 38f : 32f;

        // The seat badge, laid out like the player badges at a casino table: a big round portrait, the banner picture in its own window
        // beside it, and the name on a solid bar underneath, so neither covers the other.
        private const float PortraitX = 34f, PortraitScale = 1.3f, PictureEdge = 76f, BadgePad = 5f;
        private float FlagWidth => plateSide == PlateSide.Left ? 212f : 164f;
        private float FlagHeight => FlagWidth * 0.25f; // every banner picture is 4 wide to 1 high
        private float NameBar => plateSide == PlateSide.Left ? 42f : 34f;
        private float BadgeWidth => PictureEdge + FlagWidth + BadgePad;
        private float BadgeHeight => BadgePad + NameBar + FlagHeight + BadgePad;

        private Image badgeRim, badgeBody, flag;

        // One part of the badge. A saved seat may already have it, without its picture (those are drawn while the game runs).
        private Image BadgePart(string partName, Sprite sprite, Color colour)
        {
            var saved = plate.transform.Find(partName);
            Image part = saved != null ? saved.GetComponent<Image>() : UIBuild.Image(partName, plate.transform, sprite, colour, Vector2.zero, Vector2.zero);
            part.sprite = sprite;
            part.color = colour;
            part.type = Image.Type.Sliced;
            part.raycastTarget = false;
            return part;
        }

        private void EnsureBadge()
        {
            if (flag != null) return;
            plate.enabled = false; // the old full-width plate only holds the parts together now
            badgeRim = BadgePart("BadgeRim", FxSprites.Bubble, Color.white);
            badgeBody = BadgePart("BadgeBody", FxSprites.Bubble, new Color(0.075f, 0.055f, 0.045f));
            flag = BadgePart("BannerPicture", tableTheme != null ? tableTheme.panel : null, Color.white);
            badgeRim.pixelsPerUnitMultiplier = badgeBody.pixelsPerUnitMultiplier = 1.5f;
            badgeRim.transform.SetSiblingIndex(0);
            badgeBody.transform.SetSiblingIndex(1);
            flag.transform.SetSiblingIndex(2);
        }

        private void LayoutBadge()
        {
            EnsureBadge();
            var left = new Vector2(0f, 0.5f);
            float width = BadgeWidth - PortraitX, height = BadgeHeight;
            foreach (var img in new[] { badgeRim, badgeBody, flag }) img.rectTransform.pivot = left;
            SetAnchor(badgeRim.rectTransform, left, new Vector2(PortraitX - 2f, 0f));
            badgeRim.rectTransform.sizeDelta = new Vector2(width + 4f, height + 4f);
            SetAnchor(badgeBody.rectTransform, left, new Vector2(PortraitX, 0f));
            badgeBody.rectTransform.sizeDelta = new Vector2(width, height);
            SetAnchor(flag.rectTransform, left, new Vector2(PictureEdge, (height - FlagHeight) * 0.5f - BadgePad));
            flag.rectTransform.sizeDelta = new Vector2(FlagWidth, FlagHeight);

            foreach (var img in new[] { avatarRing, avatar })
            {
                SetAnchor(img.rectTransform, left, new Vector2(PortraitX, 0f));
                img.rectTransform.localScale = Vector3.one * PortraitScale;
            }

            var nameRt = nameText.rectTransform;
            nameRt.pivot = left;
            SetAnchor(nameRt, left, new Vector2(PictureEdge + 2f, (NameBar - height) * 0.5f + BadgePad * 0.5f));
            nameRt.sizeDelta = new Vector2(FlagWidth - 4f, NameBar + 14f); // taller than the bar, so only a long name makes the letters shrink
            nameText.alignment = TextAlignmentOptions.Center;
        }

        // The name sits on a dark bar: a banner's dark lettering would be lost there.
        private static Color OnDark(Color c) => c.grayscale < 0.5f ? new Color(1f, 0.95f, 0.84f) : c;

        // A name font from the Customise screen (null or the default puts the game font back).
        public void ApplyFont(FontSkin skin)
        {
            EnsureBuilt();
            if (defaultNameFont == null)
            {
                defaultNameFont = nameText.font;
            }
            bool custom = skin != null && skin.font != null;
            nameText.font = custom ? skin.font : defaultNameFont;
            // An outline (from the banner or name style) gives the text its own copy of the font's material.
            if (nameText.font != null) nameText.fontSharedMaterial = nameText.font.material;
            ReapplyOutline();
            float size = NameSize * (custom ? skin.sizeScale : 1f);
            nameText.fontSize = size;
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = NameSizeMin;
            nameText.fontSizeMax = size;
        }

        // The name's outline: the name style's if it has one, otherwise the banner's.
        private void ReapplyOutline()
        {
            if (nameStyle != null)
            {
                nameText.outlineWidth = nameStyle.outlineWidth;
                nameText.outlineColor = nameStyle.outline;
            }
            else if (banner != null && banner.textOutline > 0f)
            {
                nameText.outlineWidth = banner.textOutline;
                nameText.outlineColor = new Color32(20, 12, 6, 255);
            }
        }

        public void ApplyNameStyle(NameStyle style)
        {
            EnsureBuilt();
            // "Plain" lettering just uses the banner's own text colour.
            nameStyle = style != null && style.outlineWidth > 0f ? style : null;
            if (nameStyle == null) return;
            nameText.color = style.face;
            nameText.outlineWidth = style.outlineWidth;
            nameText.outlineColor = style.outline;
        }

        // Hand size: a fan of card backs that grows with the hand, plus a big count bubble coloured by how close the player is to going out.

        private const int MaxFanCards = 8;
        private const float BubbleSize = 68f;
        private static readonly Color BubbleNone = new Color(0.42f, 0.44f, 0.46f, 1f);   // 0: on the table cards
        private static readonly Color BubbleLast = new Color(0.86f, 0.12f, 0.12f, 1f);   // 1
        private static readonly Color BubbleTwo = new Color(0.95f, 0.47f, 0.08f, 1f);    // 2
        private static readonly Color BubbleThree = new Color(0.98f, 0.80f, 0.16f, 1f);  // 3
        private static readonly Color BubbleFew = new Color(0.20f, 0.62f, 0.30f, 1f);    // 4-7
        private static readonly Color BubbleBig = new Color(0.18f, 0.42f, 0.82f, 1f);    // 8-14
        private static readonly Color BubbleHuge = new Color(0.50f, 0.24f, 0.72f, 1f);   // 15+

        private static Color BubbleColour(int count) =>
            count <= 0 ? BubbleNone : count == 1 ? BubbleLast : count == 2 ? BubbleTwo : count == 3 ? BubbleThree
            : count <= 7 ? BubbleFew : count <= 14 ? BubbleBig : BubbleHuge;

        private Image countRim, lastGlow;

        // The bigger bubble with a dark rim, and the red glow for the last card (made once).
        private void EnsureCountStyle()
        {
            if (countRim != null) return;
            if (countLabel == null) // seats from the prefab: the label exists but isn't linked
            {
                var found = countBubble.transform.Find("Cards");
                if (found != null) countLabel = found.GetComponent<TextMeshProUGUI>();
            }
            var rt = countBubble.rectTransform;
            rt.sizeDelta = new Vector2(BubbleSize, BubbleSize);
            rt.anchoredPosition = new Vector2(50f, 2f);
            countText.rectTransform.sizeDelta = new Vector2(BubbleSize, BubbleSize);
            countText.fontSize = 40f;
            countText.outlineWidth = 0.2f;
            countText.outlineColor = new Color32(0, 0, 0, 160);
            if (countLabel != null)
            {
                countLabel.fontSize = 19f;
                countLabel.rectTransform.sizeDelta = new Vector2(130f, 24f);
                countLabel.rectTransform.anchoredPosition = new Vector2(0f, -BubbleSize * 0.5f - 12f);
            }

            Sprite circle = tableTheme != null ? tableTheme.circle : null;
            // Red glow behind the bubble that pulses on the last card.
            lastGlow = UIBuild.Image("LastCardGlow", handStack, FxSprites.Dot, new Color(1f, 0.15f, 0.1f, 0.85f),
                new Vector2(BubbleSize * 2f, BubbleSize * 2f), rt.anchoredPosition);
            lastGlow.raycastTarget = false;
            var pulse = lastGlow.gameObject.AddComponent<Pulse>();
            pulse.Amount = 0.25f;
            pulse.Speed = 1.4f;
            // A dark rim so the colour stands out on any table.
            countRim = UIBuild.Image("CountRim", handStack, circle, new Color(0.03f, 0.03f, 0.03f, 0.95f),
                new Vector2(BubbleSize + 8f, BubbleSize + 8f), rt.anchoredPosition);
            countRim.raycastTarget = false;
            int at = countBubble.transform.GetSiblingIndex();
            lastGlow.transform.SetSiblingIndex(at);
            countRim.transform.SetSiblingIndex(at + 1);
            countBubble.transform.SetAsLastSibling();
        }

        [SerializeField] private RectTransform handStack;
        [SerializeField] private System.Collections.Generic.List<Image> stackCards = new System.Collections.Generic.List<Image>();
        [SerializeField] private Image countBubble;
        [SerializeField] private TextMeshProUGUI countText;
        private int shownCount = -1;

        public void SetHandCount(int count)
        {
            EnsureBuilt();
            EnsureHandStack();

            int k = Mathf.Min(count, MaxFanCards);
            float spread = k <= 1 ? 0f : Mathf.Lerp(16f, 84f, (k - 2) / (float)(MaxFanCards - 2));
            for (int i = 0; i < stackCards.Count; i++)
            {
                bool active = i < k;
                UIBuild.SetActive(stackCards[i], active);
                if (!active) continue;
                var rt = stackCards[i].rectTransform;
                float angle = k <= 1 ? 0f : spread * 0.5f - i * spread / (k - 1);
                rt.anchoredPosition = new Vector2(-20f + (i - (k - 1) * 0.5f) * 5f, -22f);
                rt.localEulerAngles = new Vector3(0f, 0f, angle);
            }

            EnsureCountStyle();
            countText.text = count.ToString();
            countBubble.color = BubbleColour(count);
            countText.color = count == 3 ? new Color(0.18f, 0.12f, 0.02f) : Color.white; // dark on yellow, white on the rest
            if (countLabel != null)
            {
                bool last = count == 1 && onLastCard; // the very last card (hand and table together)
                countLabel.text = Loc.T(last ? "LAST CARD" : count == 1 ? "card" : "cards");
                countLabel.color = last ? new Color(1f, 0.55f, 0.5f) : new Color(1f, 1f, 1f, 0.9f);
                countLabel.fontStyle = last ? FontStyles.Bold : FontStyles.Normal;
            }
            UIBuild.SetActive(lastGlow, count == 1 && onLastCard);

            if (shownCount >= 0 && count > shownCount && isActiveAndEnabled) StartCoroutine(PopCount());
            shownCount = count;
        }

        private bool onLastCard;

        // True when this player has exactly one card left in total: the bubble says LAST CARD and glows.
        public void SetLastCard(bool on)
        {
            if (onLastCard == on) return;
            onLastCard = on;
            if (shownCount >= 0) { int c = shownCount; shownCount = -1; SetHandCount(c); }
        }

        public void SetHandBadgeVisible(bool visible)
        {
            EnsureBuilt();
            EnsureHandStack();
            handStack.gameObject.SetActive(visible);
        }

        private System.Collections.IEnumerator PopCount()
        {
            var rt = countBubble.rectTransform;
            yield return Tween.Run(0.35f, t => rt.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, t));
        }

        private void EnsureHandStack()
        {
            if (handStack != null) return;
            if (handBadge != null) handBadge.gameObject.SetActive(false); // older, smaller design

            handStack = UIBuild.Rect("HandStack", plate.transform, new Vector2(140f, 70f), Vector2.zero);
            SetAnchor(handStack, new Vector2(1f, 0.5f), new Vector2(-70f, 0f));

            Sprite back = cardTheme != null ? cardTheme.CurrentBack : null;
            for (int i = 0; i < MaxFanCards; i++)
            {
                var img = UIBuild.Image("HandCard", handStack, back, Color.white, new Vector2(34f, 48f), Vector2.zero);
                img.rectTransform.pivot = new Vector2(0.5f, 0.1f);
                stackCards.Add(img);
            }

            // A big, plain number: the decorative font's 0 looked like an o.
            var plainFont = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
            countBubble = UIBuild.Image("CountBubble", handStack, tableTheme != null ? tableTheme.circle : null, BubbleThree,
                new Vector2(52f, 52f), new Vector2(44f, 0f));
            countText = UIBuild.Text("Count", countBubble.transform, "0", 30f, Color.white, new Vector2(52f, 52f), Vector2.zero,
                TextAlignmentOptions.Center, plainFont != null ? plainFont : (tableTheme != null ? tableTheme.font : null), true, false);
            countLabel = UIBuild.Text("Cards", countBubble.transform, "cards", 15f, new Color(1f, 1f, 1f, 0.85f), new Vector2(70f, 20f),
                new Vector2(0f, -36f), TextAlignmentOptions.Center, plainFont != null ? plainFont : (tableTheme != null ? tableTheme.font : null), true);
            countLabel.outlineWidth = 0.25f;
            countLabel.outlineColor = new Color32(0, 0, 0, 200);
        }

        private TextMeshProUGUI countLabel;

        // How many face-down cards this game deals (3, unless a Five Waves game says otherwise). Call once the seat is in its place.
        public void SetFaceDownCount(int count)
        {
            EnsureBuilt();
            int had = faceDownCards.Length;
            if (count > had)
            {
                System.Array.Resize(ref faceDownCards, count);
                for (int i = had; i < count; i++) faceDownCards[i] = SpawnCard("FaceDown" + (i + 1), Vector2.zero);
            }
            faceDownCount = count;
            LayoutTableCards();
        }

        private int faceDownCount = 3;

        // slot 0-2. present = false means that face-down card has been played.
        public void SetFaceDownSlot(int slot, bool present)
        {
            EnsureBuilt();
            faceDownCards[slot].ShowBack();
            faceDownCards[slot].gameObject.SetActive(present);
        }

        // slot 0-2. Pass null when that face-up card has been played.
        public void SetFaceUpSlot(int slot, Card? card)
        {
            EnsureBuilt();
            faceUpCards[slot].gameObject.SetActive(card.HasValue);
            if (card.HasValue) faceUpCards[slot].ShowCard(card.Value, true);
        }

        public void SetPlateSide(PlateSide side)
        {
            EnsureBuilt();
            plateSide = side;
            var rt = (RectTransform)transform;
            rt.sizeDelta = Size;

            var plateRt = plate.rectTransform;
            switch (side)
            {
                case PlateSide.Below:
                    cardsBlock.anchoredPosition = new Vector2(0f, StackedSize.y * 0.5f - BlockSize.y * 0.5f);
                    plateRt.sizeDelta = new Vector2(StackedSize.x, BadgeHeight);
                    plateRt.anchoredPosition = new Vector2(0f, -StackedSize.y * 0.5f + 28f);
                    break;
                case PlateSide.Above:
                    cardsBlock.anchoredPosition = new Vector2(0f, -StackedSize.y * 0.5f + BlockSize.y * 0.5f);
                    plateRt.sizeDelta = new Vector2(StackedSize.x, BadgeHeight);
                    plateRt.anchoredPosition = new Vector2(0f, StackedSize.y * 0.5f - 28f);
                    break;
                default:
                    // Name plate on the left, the two rows of cards to its right.
                    cardsBlock.anchoredPosition = new Vector2(SideBySideSize.x * 0.5f - BlockSize.x * 0.5f - 8f, 0f);
                    // It grows to the left, so it never touches the cards.
                    plateRt.sizeDelta = new Vector2(BadgeWidth, BadgeHeight);
                    plateRt.anchoredPosition = new Vector2(-SideBySideSize.x * 0.5f + 230f - BadgeWidth * 0.5f, 0f);
                    break;
            }

            LayoutBadge();

            turnGlow.rectTransform.sizeDelta = Size + new Vector2(150f, 120f);
        }

        // Building

        public void EnsureBuilt()
        {
            if (content != null) return;

            var rt = (RectTransform)transform;
            rt.sizeDelta = StackedSize;

            content = UIBuild.Stretch("Content", transform);

            Sprite glowSprite = tableTheme != null ? tableTheme.softGlow : null;
            Color glowColor = tableTheme != null ? tableTheme.turnGlow : new Color(1f, 0.8f, 0.3f, 0.5f);
            turnGlow = UIBuild.Image("TurnGlow", content, glowSprite, glowColor, StackedSize + new Vector2(150f, 120f), Vector2.zero);

            cardsBlock = UIBuild.Rect("TableCards", content, BlockSize, Vector2.zero);
            faceDownCards = new CardView[3];
            faceUpCards = new CardView[3];
            for (int i = 0; i < 3; i++) faceDownCards[i] = SpawnCard("FaceDown" + (i + 1), Vector2.zero);
            for (int i = 0; i < 3; i++) faceUpCards[i] = SpawnCard("FaceUp" + (i + 1), Vector2.zero);
            LayoutTableCards();

            BuildPlate();
            SetPlateSide(PlateSide.Below);
            SetTurn(false);
            SetHandCount(3);
        }

        private void BuildPlate()
        {
            Sprite panelSprite = tableTheme != null ? tableTheme.panel : null;
            Sprite circleSprite = tableTheme != null ? tableTheme.circle : null;
            Color textColor = tableTheme != null ? tableTheme.textColor : Color.white;
            TMP_FontAsset font = tableTheme != null ? tableTheme.font : null;

            plate = UIBuild.Image("NamePlate", content, panelSprite, Color.black, new Vector2(StackedSize.x, 44f), Vector2.zero);
            plate.type = Image.Type.Sliced;

            var left = new Vector2(0f, 0.5f);
            var right = new Vector2(1f, 0.5f);

            avatarRing = UIBuild.Image("AvatarRing", plate.transform, tableTheme != null ? tableTheme.ring : null,
                tableTheme != null ? tableTheme.accent : Color.yellow, new Vector2(72f, 72f), Vector2.zero);
            SetAnchor(avatarRing.rectTransform, left, new Vector2(16f, 0f));

            avatar = UIBuild.Image("Avatar", plate.transform, circleSprite, Color.gray, new Vector2(56f, 56f), Vector2.zero);
            SetAnchor(avatar.rectTransform, left, new Vector2(16f, 0f));
            avatarInitial = UIBuild.Text("Initial", avatar.transform, "?", 30f, Color.white, new Vector2(56f, 56f),
                Vector2.zero, TextAlignmentOptions.Center, font, true);

            nameText = UIBuild.Text("Name", plate.transform, "Player", 24f, textColor, Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Left, font, true);
            var nameRt = nameText.rectTransform;
            nameRt.anchorMin = new Vector2(0f, 0f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.offsetMin = new Vector2(52f, 0f);
            nameRt.offsetMax = new Vector2(-84f, 0f);

            handBadge = UIBuild.Rect("HandBadge", plate.transform, new Vector2(80f, 44f), Vector2.zero);
            SetAnchor(handBadge, right, new Vector2(-42f, 0f));
            handFan = new Image[3];
            Sprite backSprite = cardTheme != null ? cardTheme.CurrentBack : null;
            for (int i = 0; i < 3; i++)
            {
                handFan[i] = UIBuild.Image("HandCard" + (i + 1), handBadge, backSprite, Color.white, new Vector2(24f, 34f),
                    new Vector2(-22f + i * 9f, 0f));
                handFan[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 12f - i * 12f);
            }
            handCountText = UIBuild.Text("HandCount", handBadge, "3", 24f, textColor, new Vector2(32f, 40f),
                new Vector2(22f, 0f), TextAlignmentOptions.Center, font, true);
        }

        // Places the two rows of table cards (face-up row on top, face-down row below).
        private void LayoutTableCards()
        {
            if (cardsBlock == null) return;
            cardsBlock.sizeDelta = BlockSize;
            // More than three: yours spread out to the right, where there is room; everyone else's overlap in the same width.
            bool wide = plateSide == PlateSide.Left && faceDownCount > 3;
            float step = faceDownCount <= 3 ? CardStep : wide ? 100f : CardStep * 2f / (faceDownCount - 1);
            float first = wide ? -CardStep : -step * (faceDownCount - 1) * 0.5f;
            for (int i = 0; i < faceDownCards.Length; i++) Place(faceDownCards[i], new Vector2(first + i * step, -RowGap * 0.5f));
            for (int i = 0; i < 3; i++) Place(faceUpCards[i], new Vector2((i - 1) * CardStep, RowGap * 0.5f));
            // Face-down cards first, so the face-up row is drawn over the top edge of the row below.
            foreach (var c in faceDownCards) if (c != null) c.transform.SetSiblingIndex(0);
        }

        private static void Place(CardView card, Vector2 position)
        {
            if (card == null) return;
            var rt = (RectTransform)card.transform;
            rt.anchoredPosition = position;
            rt.localScale = Vector3.one * TableCardScale;
        }

        private static void SetAnchor(RectTransform rt, Vector2 anchor, Vector2 position)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = position;
        }

        private CardView SpawnCard(string objectName, Vector2 position)
        {
            CardView card = CardFactory.Spawn(cardPrefab, cardTheme, cardsBlock);
            card.name = objectName;
            var rt = (RectTransform)card.transform;
            rt.anchoredPosition = position;
            rt.localScale = Vector3.one * TableCardScale;
            card.SetInteractable(false);
            card.ShowBack();
            return card;
        }
    }
}
