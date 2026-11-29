# Shedhead – release checklist

Work top to bottom. Items marked **(blocker)** must be done before the game can go live. Costs are as of late 2026;
check the current prices on each site.

## 1. Accounts and identity (do these first: some take days)
- [ ] Make a dedicated email, e.g. `shedheadgame@gmail.com`, for every account below and as the public support email
- [ ] Reserve "Shedhead" on TikTok, Instagram, YouTube and X with that email
- [ ] **(blocker)** Google Play developer account – **$25 one-off**. New *personal* accounts must run a **closed
      test with at least 12 testers for 14 days in a row** before they can publish, so start this early and line up
      12 friends with Android phones. (Organisation accounts skip this but need a D-U-N-S number.)
- [ ] **(blocker for iPhone)** Apple Developer Program – **$99 a year**. iPhone builds need a Mac with Xcode
      (a borrowed Mac or a cloud Mac service works)
      On the Mac, after opening the project: **Assets → Mobile Dependency Resolver → iOS Resolver → Install Cocoapods**
      (LevelPlay's iPhone libraries; Android's are already set up)
- [ ] Optional: a domain such as shedhead.com (a few pounds a year) for a homepage and the privacy policy

## 2. Unity setup (on your PC)
- [x] Unity Hub → Installs → 6000.6.10f1 → Add modules → **Android Build Support** (tick OpenJDK and
      Android SDK & NDK) and **iOS Build Support**
- [x] App id **`com.shedhead.game`** and Company Name "Shedhead" (set automatically by Palace → Setup → Apply
      Shedhead Branding, which runs whenever the project opens). **Never change the app id after launch** – players'
      saves are tied to it
- [ ] Run Palace → Setup → **Apply Shedhead Branding** (adds the Android adaptive icon once the Android module is in)
- [ ] Let Unity paint the art when it asks (premium range, name fonts, table organising)
- [ ] Version: Player → Version `1.0.0`, Android Bundle Version Code `1` (raise both for every update)
- Already set correctly: 64-bit ARM64 + IL2CPP for Android, Android 8.0+, iOS 15+, landscape only

## 3. Money (the game earns nothing until these are done)
- [x] In App Purchasing 5.5.1 added to the project (Unity downloads it on next open; real purchases switch on by themselves)
- [x] The game's side of ads is done: an ad after every 2nd single-player match (none in a player's first 3 games,
      never online or after the guided game, never with Remove Ads) and the optional "watch an ad for 500 coins".
      Checked with the shop test (`Palace.exe -palace-shoptest`): coins, repeat orders, ad timing and Remove Ads all pass
- [ ] Create the 4 products in both stores with the exact ids in `Docs/Monetization-Setup.md`: the 3 coin bags
      (`palace.coins.small`, `palace.coins.medium`, `palace.coins.big`) and **`palace.removeads` (£2.99, non-consumable)**
- [ ] Set up payments/tax/bank details in Google Play Console and App Store Connect (needed to sell anything)
- [ ] **Ads (Unity LevelPlay, free):** in Unity, Window → Package Manager → Unity Registry → **Ads Mediation** → Install
      (click Import if it offers the Mobile Dependency Resolver). Then create a LevelPlay account at
      https://platform.ironsrc.com/, add the Android and iOS apps, create an **Interstitial** and a **Rewarded** ad unit for
      each, and send me the app keys and ad unit ids (not secret). Until then, release builds show no ads and Remove Ads
      stays hidden
- [ ] **(blocker once ads are on, UK/EU)** an ad consent prompt, plus a "privacy choices" button in Settings – the
      privacy policy promises this, so it must exist before ads go live (part of connecting LevelPlay)

## 4. Online services
- [ ] Link the project to Unity Cloud (Edit → Project Settings → Services) and turn on **Lobby** and **Relay** in the
      Unity dashboard – needed for online games (Same Wi-Fi works without it). Free tier first; check Unity's pricing
- [ ] Test an online game between two phones on different networks (one on mobile data)
- [ ] Cloud Save is installed; sign-in is Google Play Games / Game Center (no Unity account). Turn Cloud Save on in the
      Unity dashboard and follow `Docs/Cloud-Save-Setup.md` (Play Games Services setup, then import the plugin parked
      in `ThirdParty/`). Google Play may ask for a way to delete saved data – ask me to add a button if it does
- [ ] Optional: Mobile Notifications package for streak reminders (`Docs/Notifications-Setup.md`)

## 5. Privacy and ratings
- [x] Privacy policy live at **https://damonggilbert.github.io/PalaceCardGame/privacy.html** (gh-pages branch; written for the
      ad-free launch, contact shedheadgame@gmail.com)
- [ ] **(blocker)** Update the privacy policy (and the gh-pages copy) for **ads (LevelPlay, advertising ID)** and
      **cloud save** before those go live – ask me to rewrite it once LevelPlay is connected
- [ ] Google Play **Data safety** form – answer from the updated policy: purchase history (handled by Google Play);
      the name and picture shown to other online players; advertising ID and ad interactions collected by the ad
      network for ads; game progress backed up by cloud save. Tick **Contains ads** on the store listing
- [ ] Apple **App Privacy** labels – same answers
- [ ] Content rating questionnaires (IARC on Google, age rating on Apple) – see `Docs/Store-Listing.md`
- [ ] Target audience: **13+** only

## 6. Testing on real devices (most bugs show up here)
- [ ] Android: one recent phone and one cheap/older phone. Check: touch and drag, text size, notch/rounded corners,
      speed during big burns, sound, vibration, rotating the phone, pausing the app and coming back
- [ ] iPhone: same checks, plus a small-screen iPhone if possible
- [ ] A full game at every table size (2, 6 and 10 players), the guided game, Swap mode, and an online game
- [ ] Buy each product with the stores' test accounts; check Restore purchases on a reinstall
- [ ] A native speaker checks the Polish and Spanish text
- [ ] Google Play **closed test**: 12+ testers for 14 days (see section 1)

## 7. Store listing
- [ ] Text: paste from `Docs/Store-Listing.md`
- [ ] Icon: done (Art/Icons/shedhead_icon.png, 1024x1024)
- [ ] Screenshots (list in `Docs/Store-Listing.md`) and the Google Play feature graphic (1024x500)
- [ ] Support email and privacy policy link

## 8. Launch
- [ ] Google Play: closed test → production (staged rollout at 20% first is a good idea)
- [ ] App Store: TestFlight with friends → submit for review (usually 1–3 days)
- [ ] After launch: watch crash reports (Unity Cloud Diagnostics is free) and reviews; ship a fix update within the
      first week if needed

## Rough costs to launch
| Item | Cost |
|---|---|
| Google Play account | $25 once |
| Apple Developer | $99 / year |
| Unity (Personal) | free under Unity's revenue threshold |
| Unity Lobby / Relay / Cloud Save | free tier to start |
| Domain (optional) | ~£10 / year |
| Mac for iPhone builds | borrow one, or cloud Mac ~£20–30 / month while needed |
