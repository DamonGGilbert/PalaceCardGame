# Putting Shedhead on the App Store (first time)

Plain steps, in order. Apple changes its screens now and then, so if a button has moved, send me a screenshot.

**Costs:** the Apple Developer Program, **$99 a year** (about £79 in the UK). Everything else here is free.
**You need:** this PC and a web browser. No Mac: GitHub builds the app on one of its own Macs, free, because the project is
public. An iPhone (yours or a friend's) is worth having to try the game before it goes out.

**Where you are (18 Dec 2026):** part 1 is done, and Shedhead has its page in App Store Connect. Start at part 2.

---

## Part 1. Join the Apple Developer Program (on your iPhone or iPad, 10 minutes, then wait 1-2 days)

1. Use an Apple Account for the game, ideally a new one made with **shedheadgame@gmail.com** at
   https://account.apple.com (you don't need to sign out of your own on the iPhone). It must have **two-factor
   authentication** turned on (Apple turns it on when you add a phone number).
2. Install the free **Apple Developer** app from the App Store, open it, sign in with that Apple Account, and tap
   **Account → Enroll Now**.
3. Choose **Individual**. Apple asks you to scan photo ID in the app: do that yourself, I never need to see it.
   - **Good to know:** with an Individual account, the App Store shows **your legal name** as the seller (Apple
     doesn't allow a made-up company name unless you register a company, which needs a D-U-N-S number).
4. Pay the $99. Apple emails you when you're approved, usually within 48 hours.

## Part 2. Make the key that lets GitHub talk to Apple (one time, 10 minutes)

1. https://appstoreconnect.apple.com → **Users and Access → Integrations → App Store Connect API**. The first time,
   click **Request Access** and agree.
2. Stay on **Team Keys** → **Generate API Key** (or **+**). Name `GitHub`, Access **Admin** → **Generate**.
   Admin is needed so Apple can sign the app for you.
3. Keep that page open. You need three things from it: the **Issuer ID** (above the list), the **Key ID** (next to the
   key) and the file from **Download**. Apple only lets you download the file **once**, so keep it somewhere safe.
4. In another tab: https://github.com/DamonGGilbert/PalaceCardGame/settings/secrets/actions →
   **New repository secret**, three times:

   | Name (exactly) | Secret |
   |---|---|
   | `APPLE_ISSUER_ID` | the Issuer ID |
   | `APPLE_KEY_ID` | the Key ID |
   | `APPLE_KEY_FILE` | open the downloaded `.p8` file in Notepad, select everything, copy, paste |

**This key is like a password to your Apple account.** Only paste it into that GitHub page. Never send it to anyone
(me included), and never put the file in the project folder. If it ever gets out, press **Revoke** on Apple's page.

## Part 3. Give GitHub the game (5 minutes plus the upload)

1. https://github.com/DamonGGilbert/PalaceCardGame/releases/new
2. Tag: type `iphone-1` and choose **Create new tag**. Title: `iPhone 1`.
3. Drag in the newest `Shedhead-Xcode-<date>.zip` from `Documents\Shedhead\iPhone build`. Wait for the bar to finish.
4. Press **Save draft**, **not** Publish. A draft is only visible to you.

## Part 4. Press the button

1. https://github.com/DamonGGilbert/PalaceCardGame/actions → **Send iPhone app to Apple** → **Run workflow** →
   **Run workflow**.
2. Wait for it to finish (it could take up to an hour). **Green tick:** it's gone to Apple. **Red cross:** click it,
   open the step with the cross, and send me a screenshot.
3. Apple checks the app for another 10-30 minutes, then emails you. It then shows in App Store Connect → Shedhead →
   **TestFlight**.

Every later version: I make a new zip, then you repeat parts 3 and 4 with `iphone-2`, `iphone-3` and so on.

## Part 5. Play it once on an iPhone (no waiting, no tester count)

Apple doesn't ask for testers, but the game has never run on a real iPhone, and a crash means a rejection.

1. App Store Connect → Shedhead → **TestFlight → Internal Testing → +** → name it `Me`, add yourself, and add the build.
2. On the iPhone install **TestFlight** from the App Store, sign in with the same Apple Account, and install Shedhead.
   No iPhone? Add a friend under **Users and Access** first (role **Customer Support**), then to that group.
3. Play one whole game, one online game with an Android phone, and open the shop and Settings.

## Part 6. Fill in the store page (App Store Connect → your app)

**App Information**
- Subtitle: `Play friends, beat the bots`. Category: **Games**, subcategories **Card** and **Casual**.
- Content rights: **Yes, it contains third-party content and I have the rights to use it** (the fonts and sounds,
  all licensed, see `Docs/Third-Party-Assets.md`).
- Age rating: **Edit** and answer like Google Play (`Docs/Play-Console-Answers.md`): no violence, fear, sexual
  content, swearing, drugs or gambling (no betting, coins only buy looks); **in-app purchases: Yes**; **players can
  interact: Yes** (online games, preset reactions only, no chat); **no** unrestricted web access; **no** contests.
  Apple works out the rating; it should come out **9+** or **13+**. Either is fine.
- **Digital Services Act (EU):** Apple asks whether you're a trader. On Google Play you declared yourself a trader,
  so answer the same. Apple then shows your address, phone and email to EU customers: use the game's email.

**Pricing and Availability:** price **Free**. Countries: all, or start with the UK and Poland like the Google test.

**App Privacy** (Get Started). Answer **Yes, we collect data**, then tick:

| Apple data type | Used for | Linked to the player? | Used to track? |
|---|---|---|---|
| Identifiers → **User ID** (anonymous Unity player ID) | App Functionality | Yes | No |
| Usage Data → **Product Interaction** | Analytics | No | No |
| User Content → **Gameplay Content** (cloud save: coins, unlocks, level; your nickname) | App Functionality | Yes | No |
| Diagnostics → **Crash Data** and **Performance Data** | App Functionality, Analytics | No | No |

The first iPhone version has no ads. If ads are added later, this section and the tracking answers must change first.

**The version page (iOS App 1.0)**
- **Screenshots:** iPhone 6.9" display: drag in the 8 files from `Docs/StoreAssets/Screenshots/iPhone_6.7in_2796x1290`
  in name order. Then iPad 13" display: the 8 files from `Docs/StoreAssets/Screenshots/iPad_13in_2732x2048`, also in name order.
- Description: all of `Docs/App-Store-Paste.txt`. Promotional text and keywords: from `Docs/Store-Listing.md`.
- Support URL: a web page with a way to contact you (I can add a small support page next to the privacy policy).
  Marketing URL: leave empty. Privacy policy: https://damonggilbert.github.io/PalaceCardGame/privacy.html
- **Build:** click **+** and pick the one you uploaded.
- **App Review information:** sign-in required: **No**. Notes: `Single player works offline. Online games need a
  second device. No account or login.` Give your phone number and the game's email.
- **Version release:** "Manually release this version", so you choose the day.

## Part 7. Before you press Submit: the shop

These need doing first, or the reviewer finds a shop whose buttons don't work:

1. **Paid apps:** App Store Connect → **Business** → accept the **Paid Apps Agreement**, then add bank and tax
   details (a UK W-8BEN form, Apple guides you through it).
2. **In-app purchases:** your app → **Monetization → In-App Purchases → +**. Make three, all **Consumable**, with
   exactly these IDs: `palace.coins.small` (£0.99), `palace.coins.medium` (£2.99), `palace.coins.big` (£5.99).
   Don't make `palace.removeads`: the iPhone version hides it while it has no ads. Each needs a display name, a description, a price and a screenshot of
   the shop. Then on the version page, under **In-App Purchases**, add all three so they're reviewed with the app.
3. **iPhone ads (not for the first version):** later, in LevelPlay add an **iOS** app (`com.shedhead.game`) with an Interstitial and a Rewarded ad unit,
   and send me the app key and the two IDs. I'll put them in and make a new build.

## Part 8. Submit

Version page → **Add for Review → Submit**. Apple usually answers within 1-3 days. If they reject it, they say why
in **App Review**: screenshot it for me and we'll fix it. Once it's live, send me the App Store link so the
**Rate Shedhead** button in Settings works on iPhone too.
