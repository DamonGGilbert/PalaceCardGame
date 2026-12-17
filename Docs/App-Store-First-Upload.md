# Putting Shedhead on the App Store (first time)

Plain steps, in order. Apple changes its screens now and then, so if a button has moved, send me a screenshot.

**Costs:** the Apple Developer Program, **$99 a year** (about £79 in the UK). Xcode and App Store Connect are free.
**You need:** the Mac (2019 or newer), an iPhone or iPad to test on, and about an hour for each of parts 2 and 4.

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

## Part 2. Get the Mac ready (one time)

1. Check the Mac is up to date: **Apple menu → System Settings → General → Software Update**.
2. Install **Xcode** from the Mac App Store (free, very big, allow an hour). Open it once and let it install its
   extra parts. If the App Store says Xcode needs a newer macOS than your Mac can run, tell me.
3. Install **CocoaPods** (it fetches the ad network's iPhone code). Open **Terminal** and run
   `brew install cocoapods`. If it says `brew: command not found`, first install Homebrew with the one line shown at
   https://brew.sh, then run `brew install cocoapods` again.
4. Xcode → **Settings → Accounts → +** → Apple Account → sign in with the developer Apple Account from part 1.

## Part 3. Make the app's page in App Store Connect (in any web browser)

1. Go to https://developer.apple.com/account → **Certificates, IDs & Profiles → Identifiers → +** → **App IDs** →
   **App** → Continue.
   - Description: `Shedhead`. Bundle ID: **Explicit**, `com.shedhead.game` (exactly this, it can never change).
   - Under Capabilities tick **Game Center** (In-App Purchase is already on). **Continue → Register**.
2. Go to https://appstoreconnect.apple.com → **Apps → + → New App**.
   - Platform **iOS**. Name `Shedhead: Classic Card Game`. Primary language **English (U.K.)**.
   - Bundle ID: pick **com.shedhead.game**. SKU: `shedhead-001`. User access: **Full Access**. **Create**.

## Part 4. Build and upload (on the Mac)

1. Copy the newest `Shedhead-Xcode-<date>.zip` from `Documents\Shedhead\iPhone build` on the PC to the Mac (USB
   stick, Google Drive or OneDrive) and double-click it to unzip.
2. Open **Terminal**, type `cd ` (with a space), drag the unzipped **Shedhead-Xcode** folder into the window, press
   Return, then paste these two lines (the first puts back file permissions that zipping on Windows loses):
   ```
   chmod +x process_symbols.sh process_symbols_il2cpp.sh usymtool usymtoolarm64
   pod install
   ```
3. Open **Unity-iPhone.xcworkspace** (the white icon), **not** the blue `.xcodeproj`.
4. In the left column click **Unity-iPhone** (the blue icon at the top) → under Targets **Unity-iPhone** →
   **Signing & Capabilities** → tick **Automatically manage signing** → **Team:** your name (not "Personal Team").
5. Same screen: **+ Capability → Game Center** (needed later for cloud save sign-in).
6. At the top of the window, where it shows a device, choose **Any iOS Device (arm64)**.
7. Menu **Product → Archive**. The first time takes 10-30 minutes. If it stops with a red error, screenshot it for me.
8. The **Organizer** window opens with the archive. **Distribute App → App Store Connect → Distribute**. Leave
   the ticked options as they are. When it says **Uploaded**, you're done here.
9. Apple processes it for 10-30 minutes and emails you. It then appears in App Store Connect under **TestFlight**.

Every later version: I make a new zip with a higher build number; repeat steps 1-9 (step 4 and 5 are remembered).

## Part 5. Try it with TestFlight (before anyone else sees it)

1. App Store Connect → your app → **TestFlight → Internal Testing → +** → make a group called `Family`, add yourself.
2. On your iPhone install **TestFlight** from the App Store, open the email invite, and install Shedhead.
3. Play a full game, an online game with an Android phone, Wi-Fi play (the iPhone asks to use the local network:
   tap **Allow**), Customise, the shop, and daily rewards. Tell me anything odd.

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
| Identifiers → **Device ID** (advertising ID, only if the player allows tracking) | Third-Party Advertising | No | **Yes** |
| Location → **Coarse Location** (from the IP address, ad network) | Third-Party Advertising | No | No |
| Usage Data → **Advertising Data** (which ads were seen) | Third-Party Advertising, Analytics | No | Yes |
| Usage Data → **Product Interaction** | Analytics | No | No |
| User Content → **Gameplay Content** (cloud save: coins, unlocks, level; your nickname) | App Functionality | Yes | No |
| Diagnostics → **Crash Data** and **Performance Data** | App Functionality, Analytics | No | No |

Unity publishes its own App Store privacy guidance for LevelPlay: compare against it before submitting in case it
has changed.

**The version page (iOS App 1.0)**
- **Screenshots:** iPhone 6.9" display: drag in the 8 files from `Docs/StoreAssets/Screenshots/iPhone_6.7in_2796x1290`
  in name order. Then iPad 13" display: the 8 files from `Docs/StoreAssets/Screenshots/iPad_13in_2732x2048`, also in name order.
- Promotional text, description and keywords: from `Docs/Store-Listing.md`.
- Support URL: a web page with a way to contact you (I can add a small support page next to the privacy policy).
  Marketing URL: leave empty. Privacy policy: https://damonggilbert.github.io/PalaceCardGame/privacy.html
- **Build:** click **+** and pick the one you uploaded.
- **App Review information:** sign-in required: **No**. Notes: `Single player works offline. Online games need a
  second device. No account or login.` Give your phone number and the game's email.
- **Version release:** "Manually release this version", so you choose the day.

## Part 7. Before you press Submit: money and ads

These two need doing first, or the reviewer finds a shop whose buttons don't work:

1. **Paid apps:** App Store Connect → **Business** → accept the **Paid Apps Agreement**, then add bank and tax
   details (a UK W-8BEN form, Apple guides you through it).
2. **In-app purchases:** your app → **Monetization → In-App Purchases → +**. Make the same four as Google Play,
   with exactly the same IDs (`Docs/Play-Console-Answers.md`): three **Consumable** coin bags and
   `palace.removeads` as **Non-Consumable**. Each needs a display name, a description, a price and a screenshot of
   the shop. Then on the version page, under **In-App Purchases**, add all four so they're reviewed with the app.
3. **iPhone ads:** in LevelPlay add an **iOS** app (`com.shedhead.game`) with an Interstitial and a Rewarded ad unit,
   and send me the app key and the two IDs. I'll put them in and make a new build.

## Part 8. Submit

Version page → **Add for Review → Submit**. Apple usually answers within 1-3 days. If they reject it, they say why
in **App Review**: screenshot it for me and we'll fix it. Once it's live, send me the App Store link so the
**Rate Shedhead** button in Settings works on iPhone too.
