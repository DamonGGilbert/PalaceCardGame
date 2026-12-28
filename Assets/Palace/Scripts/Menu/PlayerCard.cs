using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A player's card: their picture, banner, level and collection, with the items they're showing off. Opened from the Friends tab.
    public static class PlayerCard
    {
        public sealed class Info
        {
            public bool me;
            public string name, crewTag, stats;
            public int avatar = -1, level, collected, crewColour;
            public string frame, banner, nameStyle, font;
            public string showcase;          // the items they picked
            public string wearing;           // shown instead when they haven't picked any
            public string bond;              // friends only: how close you are
            public string playLabel;         // friends only: "Join" or "Invite to play"
            public Action onPlay, onForget;
            public Action onReport, onBlock; // other people only
        }

        // draw fills a 350 x 300 tile with an item's picture (tap it to see it big); onChoose opens your own items.
        public static GameObject Open(Transform parent, Info p, Action<CosmeticItem, Transform, Info> draw, Action onChoose, Action onRemoved)
        {
            var lib = CosmeticLibrary.Instance;
            var shade = UIBuild.StretchImage("PlayerCard", parent, null, new Color(0f, 0f, 0f, 0.78f));
            shade.raycastTarget = true;
            shade.transform.SetAsLastSibling();
            GameObject overlay = shade.gameObject;
            void Close() { if (overlay != null) UnityEngine.Object.Destroy(overlay); }
            shade.gameObject.AddComponent<Button>().onClick.AddListener(Close); // tapping outside the card closes it

            Transform b = UIKit.PopupPanel(shade.transform, new Vector2(1400f, 860f));

            Portrait(b, p, 170f, new Vector2(-530f, 265f));
            NamePlate(b, p, lib, new Vector2(-170f, 305f));

            string line = p.level > 0 ? Loc.F("Level {0}", p.level) : "";
            if (p.collected > 0) line += (line.Length > 0 ? "   ·   " : "") + Loc.F("{0} of {1} items collected", p.collected, Showcase.Total);
            UIKit.Label(b, line, 30f, new Vector2(1000f, 44f), new Vector2(95f, 232f), TextAlignmentOptions.Left, UIKit.Gold, true);
            UIKit.Label(b, p.stats, 22f, new Vector2(1000f, 36f), new Vector2(95f, 190f), TextAlignmentOptions.Left, UIKit.Muted);

            if (!string.IsNullOrEmpty(p.bond)) UIKit.Label(b, p.bond, 24f, new Vector2(1000f, 36f), new Vector2(95f, 155f), TextAlignmentOptions.Left, UIKit.Gold, true);

            var items = Showcase.Parse(p.showcase);
            bool picked = items.Count > 0;
            if (!picked) items = Showcase.Parse(p.wearing).Where(i => i.price > 0 || i.storeOnly).ToList();
            UIKit.Label(b, picked ? "Showing off" : items.Count > 0 ? "Wearing now" : "Showcase", 36f, new Vector2(1000f, 50f), new Vector2(0f, 108f), TextAlignmentOptions.Center, UIKit.Gold, true);

            const float scale = 0.9f;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var slot = UIBuild.Rect("Slot", b, new Vector2(350f, 300f), new Vector2((i - (items.Count - 1) * 0.5f) * 330f, -60f));
                slot.localScale = Vector3.one * scale;
                if (item.premium)
                {
                    var glow = UIBuild.Image("PremiumGlow", slot, UIKit.PanelSprite, new Color(1f, 0.78f, 0.3f, 0.9f), new Vector2(366f, 316f), Vector2.zero);
                    glow.type = Image.Type.Sliced;
                }
                var tile = UIKit.Panel(slot, new Vector2(350f, 300f), Vector2.zero, new Color(0.75f, 0.72f, 0.68f, 1f));
                draw(item, tile.transform, p);
                UIKit.Label(tile.transform, item.displayName, 28f, new Vector2(330f, 40f), new Vector2(0f, -62f), TextAlignmentOptions.Center, UIKit.Text, true);
                if (p.me && picked)
                    UIKit.Button(tile.transform, "Remove", new Vector2(200f, 54f), new Vector2(0f, -112f), () => { Showcase.Toggle(item); Close(); onRemoved(); }, false, 24f);
                else
                    UIKit.Label(tile.transform, Capital(Loc.T(RewardBag.CategoryName(ItemReveal.CategoryOf(item)))), 24f, new Vector2(330f, 40f), new Vector2(0f, -108f), TextAlignmentOptions.Center, UIKit.Muted);
            }

            string hint = p.me ? "Pick up to four favourites. Friends see them after your next online game together."
                : items.Count == 0 ? "Nothing to show yet. Play another online game together to see their items."
                : "Tap an item to see it bigger.";
            var note = UIKit.Label(b, hint, 24f, new Vector2(1240f, 40f), new Vector2(0f, items.Count == 0 ? -40f : -252f), TextAlignmentOptions.Center, UIKit.Muted);
            note.textWrappingMode = TextWrappingModes.Normal;

            if (p.me) UIKit.Button(b, "Choose items", new Vector2(320f, 74f), new Vector2(-180f, -345f), () => { Close(); onChoose(); }, true, 30f);
            if (p.onPlay != null) UIKit.Button(b, p.playLabel, new Vector2(340f, 82f), new Vector2(-350f, -345f), () => { Close(); p.onPlay(); }, true, 32f);
            if (p.onForget != null)
            {
                Button forget = null;
                bool sure = false; // needs a second tap
                forget = UIKit.Button(b, "Remove friend", new Vector2(320f, 74f), new Vector2(350f, -345f), () =>
                {
                    if (sure) { Close(); p.onForget(); return; }
                    sure = true;
                    UIKit.SetButtonLabel(forget, "Tap again to remove");
                }, false, 25f);
            }
            if (p.onBlock != null)
                UIKit.Button(b, "Report or block", new Vector2(270f, 56f), new Vector2(535f, 375f), () => ReportOrBlock(shade.transform, p, Close), false, 23f);
            UIKit.Button(b, "Close", new Vector2(p.me ? 320f : 280f, 74f), new Vector2(p.me ? 180f : 0f, -345f), Close, !p.me, 30f);
            return overlay;
        }

        private static void ReportOrBlock(Transform over, Info p, Action closeCard)
        {
            var shade = UIBuild.StretchImage("ReportOrBlock", over, null, new Color(0f, 0f, 0f, 0.7f));
            shade.raycastTarget = true;
            void Back() => UnityEngine.Object.Destroy(shade.gameObject);
            Transform b = UIKit.PopupPanel(shade.transform, new Vector2(1000f, 560f));
            var title = UIKit.Label(b, p.name ?? "?", 46f, new Vector2(900f, 66f), new Vector2(0f, 210f), TextAlignmentOptions.Center, UIKit.Gold, true);
            title.richText = false;
            var text = UIKit.Label(b, "Blocked players can't join your random games, invite you or ask to be friends, and they aren't told. Add their friend code to undo it.\n\nReporting a rude or hurtful name opens an email to us.",
                27f, new Vector2(900f, 230f), new Vector2(0f, 45f), TextAlignmentOptions.Center, UIKit.Text);
            text.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(b, "Block", new Vector2(290f, 78f), new Vector2(-310f, -175f), () => { closeCard(); p.onBlock(); }, true, 30f);
            UIKit.Button(b, "Report name", new Vector2(290f, 78f), new Vector2(0f, -175f), () => { Back(); p.onReport(); }, true, 30f);
            UIKit.Button(b, "Cancel", new Vector2(290f, 78f), new Vector2(310f, -175f), Back, false, 30f);
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpper(s[0]) + s.Substring(1);

        private static void Portrait(Transform parent, Info p, float size, Vector2 pos)
        {
            var disc = UIBuild.Image("Avatar", parent, UIKit.CircleSprite, new Color(0.3f, 0.22f, 0.14f), new Vector2(size, size), pos);
            Sprite pic = p.avatar >= 0 ? AvatarArt.Get(p.avatar) : null;
            if (pic != null) UIBuild.Image("Picture", disc.transform, pic, Color.white, new Vector2(size, size), Vector2.zero);
            else UIKit.Label(disc.transform, string.IsNullOrEmpty(p.name) ? "?" : p.name.Substring(0, 1).ToUpperInvariant(), size * 0.5f,
                new Vector2(size, size), Vector2.zero, TextAlignmentOptions.Center, UIKit.Text, true);
            var frame = AvatarFrames.Items.Find(f => f.id == p.frame) as FrameSkin;
            if (frame == null || !frame.HasRing) return;
            float ring = size / AvatarFrames.Inner * 1.04f;
            var img = UIBuild.Image("Frame", parent, frame.Sprite, Color.white, new Vector2(ring, ring), pos);
            img.raycastTarget = false;
            FrameAnimator.Apply(img, frame);
        }

        // Their name on their own banner, in their own colour and font, as it looks at the table.
        private static void NamePlate(Transform parent, Info p, CosmeticLibrary lib, Vector2 pos)
        {
            var banner = lib != null ? lib.Find(CosmeticCategory.Banner, p.banner) as BannerSkin ?? lib.banners.FirstOrDefault() : null;
            var style = lib != null ? lib.Find(CosmeticCategory.NameStyle, p.nameStyle) as NameStyle : null;
            var font = lib != null ? lib.Find(CosmeticCategory.Font, p.font) as FontSkin : null;
            var plate = UIBuild.Image("Banner", parent, banner is IAnimatedArt ? null : banner?.Plate, banner?.tint ?? Color.white, new Vector2(470f, 94f), pos);
            plate.type = Image.Type.Sliced;
            if (banner != null) CosmeticAnimator.Apply(plate, banner, true);
            float size = 42f * (font != null ? font.sizeScale : 1f);
            var text = UIBuild.Text("Name", plate.transform, p.name ?? "?", size, banner?.text ?? Color.white, new Vector2(430f, 84f), Vector2.zero,
                TextAlignmentOptions.Center, font != null && font.font != null ? font.font : UIKit.Font, true, false);
            text.richText = false;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = 18f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            if (style != null && style.outlineWidth > 0f)
            {
                text.color = style.face;
                text.outlineWidth = style.outlineWidth;
                text.outlineColor = style.outline;
            }
            else if (banner != null && banner.textOutline > 0f)
            {
                text.outlineWidth = banner.textOutline;
                text.outlineColor = new Color32(20, 12, 6, 255);
            }
            if (!string.IsNullOrEmpty(p.crewTag))
                UIKit.Label(parent, Crew.TagPrefix(p.crewTag, p.crewColour).Trim(), 34f, new Vector2(260f, 60f), pos + new Vector2(385f, 0f), TextAlignmentOptions.Left, UIKit.Text, true);
        }
    }
}
