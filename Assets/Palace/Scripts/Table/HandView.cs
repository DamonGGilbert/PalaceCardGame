using System;
using System.Collections.Generic;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The local player's hand along the bottom of the screen.
    public sealed class HandView
    {
        private const float MaxSpacing = 150f;
        private const float AreaWidth = 1000f;
        private const float FanAngle = 12f;   // degrees at the ends of a full hand
        private const float FanDip = 34f;     // how far the end cards drop

        private readonly TableView table;
        private readonly List<CardView> pool = new List<CardView>();
        private readonly Dictionary<int, CardView> byId = new Dictionary<int, CardView>();
        private readonly Dictionary<int, (Vector2 at, float angle, CardView view)> before = new Dictionary<int, (Vector2, float, CardView)>();

        // Set when your go starts: the cards you can play jump up in a wave, once.
        public bool Wave;

        public event Action<Card> CardTapped;

        // A short label for a special card ("BURN"), or null. Shown on your hand while beginner help is on.
        public Func<Card, string> Label;
        private readonly List<Image> tags = new List<Image>();

        // Asked when the player starts dragging a hand card; return false to refuse.
        public Func<Card, bool> CanDrag;
        public event Action<CardView, UnityEngine.EventSystems.PointerEventData> CardDragged;
        public event Action<CardView, UnityEngine.EventSystems.PointerEventData> CardDropped;

        public HandView(TableView table)
        {
            this.table = table;
        }

        public CardView Find(int cardId) => byId.TryGetValue(cardId, out var v) ? v : null;

        public void Show(IReadOnlyList<Card> cards, ICollection<int> selected, Func<Card, bool> isPlayable, bool interactable)
        {
            while (pool.Count < cards.Count)
            {
                CardView view = CardFactory.Spawn(table.CardPrefab, table.CardTheme, table.HandRoot);
                view.Clicked += OnClicked;
                view.CanDrag = v => v.CurrentCard.HasValue && CanDrag != null && CanDrag(v.CurrentCard.Value);
                view.DragMoved += (v, e) => CardDragged?.Invoke(v, e);
                view.DragEnded += (v, e) => CardDropped?.Invoke(v, e);
                pool.Add(view);
            }

            // Where each card is now, so it can glide to its new place.
            before.Clear();
            foreach (var kv in byId)
            {
                var at = (RectTransform)kv.Value.transform;
                before[kv.Key] = (at.anchoredPosition, Mathf.DeltaAngle(0f, at.localEulerAngles.z), kv.Value);
            }
            byId.Clear();
            bool wave = Wave && interactable;
            if (wave) Wave = false;
            int hopped = 0;
            int n = cards.Count;
            float spacing = n > 1 ? Mathf.Min(MaxSpacing, (AreaWidth - CardView.Width) / (n - 1)) : 0f;

            for (int i = 0; i < pool.Count; i++)
            {
                CardView view = pool[i];
                bool active = i < n;
                view.gameObject.SetActive(active);
                if (!active) continue;

                Card card = cards[i];
                byId[card.Id] = view;
#if UNITY_EDITOR
                view.name = "Hand " + card;
#endif
                view.ShowCard(card, true);
                view.SetSelected(selected != null && selected.Contains(card.Id));
                view.SetDimmed(isPlayable != null && !isPlayable(card));
                view.SetInteractable(interactable);

                // A gentle curved fan, like cards held in a hand: outer cards tilt out and dip down.
                float x = (i - (n - 1) * 0.5f) * spacing;
                float k = x / (AreaWidth * 0.5f);   // -1 .. 1 across the hand area
                var rt = (RectTransform)view.transform;
                rt.SetSiblingIndex(i);
                rt.localScale = Vector3.one;
                var spring = CardSpring.Of(view);
                if (view.Held) spring.Pause();
                bool known = before.TryGetValue(card.Id, out var was); // a new card fans out from the middle, where it landed
                if (!known) was = (new Vector2(x * 0.35f, 30f), 0f, null);
                if (!view.Held) spring.Glide(was.at, was.angle, new Vector2(x, -k * k * FanDip), -k * FanAngle, known && was.view == view);
                if (wave && (isPlayable == null || isPlayable(card))) spring.Hop(0.12f + 0.055f * hopped++);
                ShowTag(i, view, Label?.Invoke(card), card.Rank, Mathf.Min(spacing > 0f ? spacing - 6f : 130f, 130f));
            }
        }

        // The label sits on the card's top edge and moves with it.
        private void ShowTag(int i, CardView view, string word, Rank rank, float width)
        {
            while (tags.Count <= i) tags.Add(null);
            bool show = word != null && width > 44f; // no room in a very full hand
            if (tags[i] == null)
            {
                if (!show) return;
                var tag = UIBuild.Image("Power", view.TagRoot, FxSprites.Bubble, Color.white, new Vector2(130f, 32f), Vector2.zero);
                tag.type = Image.Type.Sliced;
                tag.pixelsPerUnitMultiplier = 2.6f;
                tag.raycastTarget = false;
                var text = UIBuild.Text("Word", tag.transform, "", 21f, Color.white, new Vector2(120f, 30f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
                text.enableAutoSizing = true;
                text.fontSizeMin = 9f;
                text.fontSizeMax = 21f;
                tags[i] = tag;
            }
            tags[i].gameObject.SetActive(show);
            if (!show) return;
            tags[i].color = HelpSheet.PowerColour(rank);
            tags[i].rectTransform.sizeDelta = new Vector2(width, 32f);
            tags[i].rectTransform.anchoredPosition = new Vector2((width - CardView.Width) * 0.5f + 5f, CardView.Height * 0.5f - 2f); // from the left corner, so the next card never covers it
            var label = tags[i].GetComponentInChildren<TextMeshProUGUI>();
            label.rectTransform.sizeDelta = new Vector2(width - 8f, 30f);
            label.text = Loc.T(word);
        }

        private void OnClicked(CardView view)
        {
            if (view.CurrentCard.HasValue) CardTapped?.Invoke(view.CurrentCard.Value);
        }
    }
}
