using System.Collections.Generic;
using Palace.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Your own card table behind the main menu, seen from your chair: two of the regulars across from you and your hand in front.
    public sealed class MenuTable : MonoBehaviour
    {
        private const float DockTop = 146f;     // from the foot of the screen
        private const float ButtonsEnd = -138f;
        private const float FarEdge = 4f;       // where the far side of the table sits
        private static readonly (Rank, Suit)[] Hand = { (Rank.Two, Suit.Hearts), (Rank.Seven, Suit.Clubs), (Rank.Ten, Suit.Spades), (Rank.Eight, Suit.Diamonds), (Rank.Ace, Suit.Hearts) };

        public MenuHost Host => Regulars[0];
        public readonly MenuHost[] Regulars = new MenuHost[2];

        private FlatPicture felt;
        private readonly List<FlatPicture> backs = new List<FlatPicture>();
        private readonly List<(CardView card, Vector2 at, float turn)> hand = new List<(CardView, Vector2, float)>();
        private GameObject people, cards, chat;

        public static MenuTable Create(Transform parent, int siblingIndex, CardView cardPrefab, CardTheme cardTheme)
        {
            var root = UIBuild.Rect("MenuTable", parent, Vector2.zero, Vector2.zero);
            FitScreen.Cover(root); // moves over with the buttons when there's a notch
            root.SetSiblingIndex(siblingIndex);
            var table = root.gameObject.AddComponent<MenuTable>();
            table.Build(root, cardPrefab, cardTheme);
            return table;
        }

        private void Build(Transform root, CardView cardPrefab, CardTheme cardTheme)
        {
            Vector2 area = FitScreen.Area;
            float foot = -area.y * 0.5f, side = 628f + Mathf.Max(0f, area.x * 0.5f - 946f) * 0.5f;
            float farHalf = Mathf.Max(1060f, area.x * 0.56f); // always wider than the screen, so you're sat right up to it
            var view = new ChairView(900f, foot - 110f, FarEdge, farHalf);

            var behind = UIBuild.Rect("People", root, Vector2.zero, Vector2.zero);
            people = behind.gameObject;
            var top = UIBuild.Rect("Table", root, Vector2.zero, Vector2.zero);
            felt = FlatPicture.Create(top, view, new Vector2(0f, 0.5f), new Vector2(2f, 1f));
            felt.Light(new Vector2(0f, 0.62f), 0.55f);

            var laid = UIBuild.Rect("Cards", root, Vector2.zero, Vector2.zero);
            cards = laid.gameObject;
            foreach (float s in new[] { -1f, 1f })
            {
                // Three face-down cards each, the way every game starts.
                float across = s * side / (farHalf * 1.06f);
                for (int i = 0; i < 3; i++)
                {
                    var at = new Vector2(across + (i - 1) * 0.135f, 0.79f);
                    var shadow = FlatPicture.Create(laid, view, at + new Vector2(0.006f, -0.014f), new Vector2(0.135f, 0.19f));
                    shadow.Show(FxSprites.Dot);
                    shadow.color = new Color(0f, 0f, 0f, 0.5f);
                    backs.Add(FlatPicture.Create(laid, view, at, new Vector2(0.115f, 0.161f), (i - 1) * -2.5f));
                }
            }

            var held = UIBuild.Rect("Hand", laid, Vector2.zero, Vector2.zero);
            UIBuild.OwnCanvas(held.gameObject); // they sway, so they're redrawn every frame
            var mine = UIBuild.Rect("Above", held, new Vector2(1600f, 1000f), new Vector2(0f, foot + DockTop - 6f + 500f));
            mine.gameObject.AddComponent<RectMask2D>(); // nothing shows through the strip along the bottom
            float room = ButtonsEnd - (foot + DockTop), big = Mathf.Clamp((room - 40f) / 168f, 1.1f, 1.9f);
            var centre = new Vector2(0f, ButtonsEnd - 40f - CardView.Height * 0.5f * big) - mine.anchoredPosition;
            for (int i = 0; i < Hand.Length; i++)
            {
                float k = i - (Hand.Length - 1) * 0.5f;
                CardView card = CardFactory.Spawn(cardPrefab, cardTheme, mine);
                card.SetInteractable(false);
                card.ShowCard(new Card(i, Hand[i].Item1, Hand[i].Item2), true);
                card.transform.localScale = Vector3.one * big;
                hand.Add((card, centre + new Vector2(k * 92f, -k * k * 8f) * big, k * -7f));
            }

            chat = UIBuild.Rect("Chat", root, Vector2.zero, Vector2.zero).gameObject;
            for (int seat = 0; seat < 2; seat++)
            {
                Regulars[seat] = MenuHost.Create(behind, seat, new Vector2(seat == 0 ? -side : side, FarEdge - 218f), 545f, chat.transform, new Vector2(0f, 150f));
            }
            Pose(0f);
        }

        // Your table and cards, or new ones you've just put on.
        public void Wear(TableTheme tableTheme, CardTheme cardTheme)
        {
            felt.Show(tableTheme.CurrentTable);
            foreach (var back in backs) back.Show(Cosmetics.Back != null ? Cosmetics.Back.Picture : null);
            foreach (var (card, _, _) in hand) card.Theme = cardTheme;
        }

        // The other screens only want the table.
        public void Company(bool here)
        {
            people.SetActive(here);
            cards.SetActive(here);
            chat.SetActive(here);
        }

        private void Update()
        {
            if (UIMotion.Enabled) Pose(Time.unscaledTime);
        }

        private void Pose(float t)
        {
            for (int i = 0; i < hand.Count; i++)
            {
                var (card, at, turn) = hand[i];
                var rt = (RectTransform)card.transform;
                rt.anchoredPosition = at + new Vector2(0f, 4f * Mathf.Sin(t * 0.9f - i * 0.55f));
                rt.localEulerAngles = new Vector3(0f, 0f, turn + 0.7f * Mathf.Sin(t * 0.7f - i * 0.4f));
            }
        }
    }
}
