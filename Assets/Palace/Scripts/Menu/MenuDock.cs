using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The quiet strip along the foot of the main menu. Each thing in it turns gold only when there's something waiting.
    public sealed class MenuDock
    {
        private const float Height = 136f, Gap = 4f;
        public const float Top = Height + Gap; // from the bottom of the menu
        private const float IconSize = 84f, IconY = 21f, NameY = -42f;

        private readonly Transform strip;
        private readonly float each;
        private readonly int count;
        public readonly List<Item> Items = new List<Item>();

        // parent: pinned to the bottom middle of the screen. count: how many things it will hold.
        public MenuDock(Transform parent, int count, float room)
        {
            this.count = count;
            each = Mathf.Min(252f, (room - 56f) / count);
            var box = ShopLook.Box("Dock", parent, new Color(0.10f, 0.055f, 0.035f, 0.88f), new Vector2(each * count + 44f, Height), new Vector2(0f, Height * 0.5f + Gap), 36f);
            box.raycastTarget = true; // a near miss doesn't press something else
            strip = box.transform;
        }

        public Item Add(string name, Sprite icon, Action open)
        {
            var item = new Item(strip, name, icon, each, (Items.Count - (count - 1) * 0.5f) * each, open);
            Items.Add(item);
            return item;
        }

        public sealed class Item
        {
            public readonly Button Button;
            public readonly RectTransform Picture;
            private readonly string name;
            private readonly Image light, bead;
            private readonly TextMeshProUGUI label, number;

            public Item(Transform strip, string name, Sprite icon, float wide, float x, Action open)
            {
                this.name = name;
                var touch = UIBuild.Image("Button " + name, strip, null, Color.clear, new Vector2(wide, Height), new Vector2(x, 0f));
                touch.raycastTarget = true;
                Button = touch.gameObject.AddComponent<Button>();
                Button.transition = Selectable.Transition.None;
                touch.gameObject.AddComponent<ButtonBounce>();
                Button.onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); open(); });
                light = UIBuild.Image("Light", touch.transform, FxSprites.Dot, new Color(1f, 0.76f, 0.30f, 0.42f), Vector2.one * 150f, new Vector2(0f, IconY));
                Picture = UIBuild.Rect("Picture", touch.transform, Vector2.one * IconSize, new Vector2(0f, IconY));
                UIBuild.Image("Icon", Picture, icon, Color.white, Vector2.one * IconSize, Vector2.zero);
                label = UIKit.Label(touch.transform, name, 25f, new Vector2(wide - 12f, 34f), new Vector2(0f, NameY), TextAlignmentOptions.Center, UIKit.Text, true);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 16f;
                label.fontSizeMax = 25f;
                bead = UIBuild.Image("Bead", touch.transform, UIKit.CircleSprite, UIKit.Gold, Vector2.one * 34f, new Vector2(54f, IconY + 29f));
                number = UIBuild.Text("Number", bead.transform, "", 25f, UIKit.Ink, new Vector2(36f, 36f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
                foreach (var image in touch.GetComponentsInChildren<Image>()) if (image != touch) image.raycastTarget = false;
                Say(false);
            }

            // waiting: how many things there are to do (shown from 1 up). words: said in place of its name.
            public void Say(bool ready, int waiting = 0, string words = null)
            {
                light.enabled = ready;
                label.text = words ?? Loc.T(name);
                label.color = ready ? UIKit.Gold : new Color(0.87f, 0.80f, 0.71f);
                bead.gameObject.SetActive(ready && waiting > 0);
                number.text = waiting > 9 ? "9+" : waiting.ToString();
            }
        }
    }
}
