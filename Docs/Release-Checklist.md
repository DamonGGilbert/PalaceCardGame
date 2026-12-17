# Shedhead – release checklist

Work top to bottom. Items marked **(blocker)** must be done before the game can go live. Costs are as of late 2026;
check the current prices on each site. Updated 6 December 2026.

**For Google Play, `Docs/Google-Play-First-Upload.md` walks through the first upload step by step.**
**For the App Store, `Docs/App-Store-First-Upload.md` does the same.**

## 1. Accounts and identity (do these first: some take days)
- [x] A dedicated email, **shedheadgame@gmail.com**, for every account below and as the public support email
- [ ] Reserve "Shedhead" on TikTok, Instagram, YouTube and X with that email
- [ ] **(blocker)** Google Play developer account – **$25 one-off**, signed in with the game's email, developer name
      **Shedhead Games**. New *personal* accounts must run a **closed test with at least 12 testers for 14 days in a
      row** before they can publish, so start this early and line up 12 friends with Android phones.
- [ ] **(blocker for iPhone)** Apple Developer Program – **$99 a year**. iPhone builds need a Mac with Xcode (see
      `Docs/iPhone-Test-Build.md`). On the Mac: **Assets → Mobile Dependency Resolver → iOS Resolver → Install Cocoapods**
- [ ] Optional: a domain such as shedhead.com (a few pounds a year) for a homepage and the privacy policy

## 2. The upload file (on your PC)
- [x] Android and iOS build support installed; app id **`com.shedhead.game`** (never change it after launch)
- [x] Upload keystore made: `Documents/Shedhead/shedhead.keystore`, alias `shedhead`, passwords in
      `Documents/Shedhead/Password.txt`. **Back up both files somewhere safe (a USB stick and your cloud drive)**: without
      them you can never update the game on Google Play
- [x] 64-bit ARM64 + IL2CPP for Android, Android 8.0+, iOS 15+, landscape only; no test-only code in release builds
- [ ] **Build it:** open the project, switch to Android (File → Build Profiles → Android → Switch Platform), type the
      two keystore passwords into Player Settings → Android → Publishing Settings, then **Palace → Release → Build Google
      Play Upload (.aab)**. It sets version 1.0.0 (code 1), checks everything and saves the file in
      `Documents/Shedhead/Release`
- [ ] Every later upload: **Palace → Release → Raise Version Code** first, then build again

## 3. Money
- [x] Unity IAP 5.5.1; the shop works (tested with `Palace.exe -palace-shoptest`)
- [x] Ads: Unity LevelPlay connected (Android keys in `AdsConfig.cs`): an ad after every 2nd single-player match and the
      optional "watch an ad for 100 coins" (twice a day); Remove Ads stops the match ads
- [x] The personalised-ads question on first launch, and the switch in Settings → Save & ads
- [ ] Create the 4 products in Google Play Console with the exact ids in `Docs/Play-Console-Answers.md` (3 coin bags and
      **`palace.removeads`**, £2.99, one-time)
- [ ] Payments profile, tax and bank details in Google Play Console (and App Store Connect for iPhone)
- [x] **Ad filters:** Unity dashboard → Monetization → Ad Controls: dating, finance, gambling, political, religion,
      smoking, trading and misleading-UX ads blocked (6 December 2026). Still check the **age limit** suits a 13+ game,
      and block any bad ad you see in Ad Review
- [ ] iPhone ads: add an iOS app in LevelPlay with an Interstitial and a Rewarded ad unit, and send me the keys

## 4. Online services
- [ ] In the Unity Cloud dashboard, check **Lobby**, **Relay** and **Cloud Save** are on, and set up **usage alerts**
      (going over a free limit can pause all of the game's Unity services)
- [ ] Test an online game between two phones on different networks (one on mobile data)
- [ ] Cloud save sign-in with Google Play Games: follow `Docs/Cloud-Save-Setup.md` once the Play Console app exists

## 5. Privacy and ratings
- [x] Privacy policy live at **https://damonggilbert.github.io/PalaceCardGame/privacy.html**, updated 1 December 2026
      (ads, personalised-ads choice, cloud save, purchases, the friends leaderboard; no Wi-Fi play)
- [ ] Google Play **Data safety** form and **Ads** / **Advertising ID** declarations – answers in `Docs/Play-Console-Answers.md`
- [ ] Content rating questionnaire (IARC) – answers in `Docs/Play-Console-Answers.md`
- [ ] Target audience: **13+** only
- [ ] Apple **App Privacy** labels and age rating – the same answers (when doing the iPhone version)

## 6. Testing on real devices (most bugs show up here)
- [ ] Android: one recent phone and one cheap/older phone. Check touch and drag, text size, notch, big burns, sound,
      vibration, pausing the app (and watching an ad) then coming back
- [ ] A full game at 2, 6 and 10 players, the guided game, Swap mode, passing 8s on, and an online game
- [ ] Buy each product with a license-testing account; check Restore purchases on a reinstall
- [ ] A native speaker checks the Polish and Spanish text
- [ ] Google Play **closed test**: 12+ testers for 14 days (see section 1)

## 7. Store listing
- [ ] Text: paste from `Docs/Store-Listing.md`
- [x] Icon (`Docs/StoreAssets/play-icon-512.png`) and feature graphic (`play-feature-graphic-1024x500.png`)
- [x] Screenshots, captioned (8, see `Docs/Store-Listing.md` for the order): `Docs/StoreAssets/Screenshots/GooglePlay_1920x1080`
      for Google Play and `iPhone_6.7in_2796x1290` for the App Store
- [ ] Support email and privacy policy link (above)

## 8. Launch
- [ ] Google Play: closed test → production (a staged rollout at 20% first is a good idea)
- [ ] App Store: TestFlight with family → submit for review (usually 1–3 days). Once listed, send me the App Store id (the number in the app's App Store link) so the Settings "Rate Shedhead" button appears on iPhone too
- [ ] After launch: watch crash reports and reviews; ship a fix update within the first week if needed
- Next big update planned: ranked matchmaking with RR (needs Matchmaker, Cloud Code and Leaderboards switched on).
  Ranked always uses one fixed set of rules: the standard game (1 deck, 3 cards in hand, every card power on, house
  rules off). There is no House rules button in ranked, so every match is fair and comparable.

## Rough costs to launch
| Item | Cost |
|---|---|
| Google Play account | $25 once |
| Apple Developer | $99 / year |
| Unity (Personal) | free under Unity's revenue threshold |
| Unity Lobby / Relay / Cloud Save | free tier to start |
| Domain (optional) | ~£10 / year |
| Mac for iPhone builds | the family's Mac |
