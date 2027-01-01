# Google Play Console: what to upload and how to answer the forms

Written for launch: ads, in-app purchases, online play, cloud save and notifications. The ads (Unity LevelPlay) are never
personalised and don't use the advertising ID. If anything is added later, update these answers and the privacy policy first.

> **Use these with version code 8.** Version 7 and older have the old ad settings, so leave Advertising ID on Yes until 8 is up.

## Store images (Docs/StoreAssets)

| Play Console field | File | Notes |
|---|---|---|
| App icon (512 x 512) | `play-icon-512.png` | Full-bleed square; Google rounds the corners itself |
| Feature graphic (1024 x 500) | `play-feature-graphic-1024x500.png` | Shown at the top of the store page |
| Phone screenshots (2 to 8) | `Screenshots/GooglePlay_1920x1080/` | All 8, captioned, in file-name order (see `Docs/Store-Listing.md`) |

## Main store listing
Text is in `Docs/Store-Listing.md`. Privacy policy:
**https://damonggilbert.github.io/PalaceCardGame/privacy.html** · Support email: **shedheadgame@gmail.com**

Category: **Games → Card**. Tags: Card, Casual, Multiplayer, Offline.

## App content (Policy → App content)

**Privacy policy:** the link above.

**Ads:** **Yes, my app contains ads** (an ad after some single-player matches, and an optional ad for bonus coins).

**Advertising ID** (Policy → App content → Advertising ID): **No**. The build also removes the permission for it.

**App access:** All functionality is available without special access (no login).

**Content rating (IARC questionnaire)**
- Category: **Game**.
- Violence, fear, sexuality, language, drugs: **No** to all.
- Gambling: **No** real-money gambling and **no** simulated gambling. It's a fast-paced burning card game with no
  betting; coins only buy cosmetics.
- Users can interact or exchange content: **Yes**, online games with friends **and random players** (if the form asks
  about interacting with strangers, answer Yes). Players see each other's chosen
  names and pictures and can send preset reactions. There is **no free-text chat** and no user-made content.
- Shares the user's location: **No**.
- Digital purchases: **Yes** (coin bags).
- Expected result: PEGI 3 / Everyone, possibly with "Users Interact" and "In-Game Purchases" notes.

**Target audience:** **13-15, 16-17 and 18+**. Don't tick any under-13 age group. That keeps the game out of
the Designed for Families rules, which matches the privacy policy (13+). When asked whether the game could
unintentionally appeal to children, answer **No**.

**News app:** No. **Government app:** No. **Financial features:** None. **Health:** None.

**Data safety**
- Does the app collect or share user data? **Yes**: online play, friends, cloud save and purchases use IDs.
  The ad service (Unity) gets technical details and the IP address. There are no analytics.
- Is all data encrypted in transit? **Yes**.
- Can users ask for their data to be deleted? **Yes**, in the game (Settings → Save & ads → Delete my data) or by email.
  Link: https://damonggilbert.github.io/PalaceCardGame/delete-data.html
- Data types to declare:

| Data type | Collected | Shared | Optional | Purpose |
|---|---|---|---|---|
| Personal info → **Name** (the nickname players choose, shown to others online) | Yes | No | Yes (only when playing online) | App functionality |
| Personal info → **User IDs** (a random player ID, and the Play Games ID if they sign in) | Yes | No | Yes | App functionality |
| Contacts → **Contacts** (the list of friends made in the game; Google counts these here. Never the phone's own contacts) | Yes | No | Yes | App functionality |
| Financial info → **Purchase history** (Unity's purchasing service is told about each coin bag bought) | Yes | No | Yes | App functionality, Fraud prevention |
| App activity → **Other actions** (cloud save: coins, unlocks, level) | Yes | No | Yes | App functionality |
| Device or other IDs → **Device or other IDs** (random installation ID for purchases and ads, and the notification address) | Yes | **Yes** (ad service) | No | App functionality, Advertising or marketing, Fraud prevention |
| Location → **Approximate location** (from the IP address, by the ad service) | Yes | **Yes** (ad service) | No | Advertising or marketing, Fraud prevention |
| App activity → **App interactions** (whether an ad was watched or tapped) | Yes | **Yes** (ad service) | No | Advertising or marketing |
| App info and performance → **Diagnostics** (phone model, battery and the like, by the ad service) | Yes | **Yes** (ad service) | No | Advertising or marketing, Fraud prevention |

- **Don't** declare: precise location, the phone's contacts, photos, messages, crash logs or the advertising ID. The game
  collects none of them. Google shows crashes in Play Console by itself (Quality → Android vitals), which isn't the game's doing.
- These are my reading of Google's definitions. Read each description as you tick it. Unity's list for its services:
  https://docs.unity.com/en-us/cloud/developer-data/google-data-safety

## In-app products (Monetize → Products → In-app products)
Create these four products with exactly these IDs. The coin bags are **consumable** in Unity's terms (in Play they're plain
"in-app products"):

| Product ID | Name | Price |
|---|---|---|
| `palace.coins.small` | Small Bag of Coins (2,500 coins) | £0.99 |
| `palace.coins.medium` | Medium Bag of Coins (10,000 coins) | £2.99 |
| `palace.coins.big` | Big Bag of Coins (30,000 coins) | £5.99 |
| `palace.removeads` | Remove Ads (no more ads, and 200 coins added every day) | £2.99 |

`palace.removeads` is bought once and kept (**non-consumable** in Unity's terms). You'll also need a payments profile
(Setup → Payments profile) with bank and tax details before you can sell anything.

## Testing tracks
1. New personal accounts must run a **closed test with at least 12 testers for 14 days in a row** before
   applying for production. Add testers by email list or a Google Group.
2. Upload the `.aab` from **Palace → Release → Build Google Play Upload (.aab)**. Before every later upload run
   **Palace → Release → Raise Version Code**.
3. Add yourself under **Setup → License testing** so test purchases don't charge you.
