# Putting Shedhead on Google Play: the first upload, step by step

Follow these in order. Steps 1, 3 and 5 are yours (they need your identity, passwords and testers); everything you
need to paste is in `Docs/Store-Listing.md` and `Docs/Play-Console-Answers.md`. Written 6 December 2026: Google
changes the screens now and then, so the button names may differ slightly.

**How long it takes:** about 2 to 3 weeks in total. Most of that is the 14-day closed test Google demands from new
personal accounts, so the sooner step 5 starts, the sooner the game is live.

## 1. Make the Google Play developer account (you, about an hour, then a few days of checks)
1. On the PC, sign in to Google as **shedheadgame@gmail.com** (not your personal account).
2. Go to **play.google.com/console/signup** and choose **Yourself** (a personal account). An organisation account
   avoids the 12-tester rule but needs a registered company and a D-U-N-S number, which can take a month.
3. Developer name: **Shedhead Games**. Contact email: shedheadgame@gmail.com.
4. Pay the **$25** one-off fee.
5. Google checks your identity (a photo of your ID), your phone number and email, and asks you to install the
   **Google Play Console** app on an Android phone to show you have a real device. This can take a few days.
6. Read the questions about selling carefully: the game sells coin bags, so Google may say it will show some contact
   details (such as an address) on the store page. Read what it says at that step before you continue.

## 2. Create the app (you, 5 minutes)
In Play Console: **Create app**.
- App name: `Shedhead: Classic Card Game`
- Default language: English (United Kingdom)
- App or game: **Game**. Free or paid: **Free** (a free app can never be changed to paid; in-app purchases are fine)
- Tick the two declarations (developer policies and US export laws)

## 3. Build the upload file (you, on the PC, 10 to 20 minutes)
1. Open the project in Unity.
2. **File → Build Profiles → Android → Switch Platform** (the first switch takes a while).
3. **Edit → Project Settings → Player → Android → Publishing Settings:** tick Custom Keystore if it isn't, choose
   `Documents/Shedhead/shedhead.keystore`, and type the keystore password and the key password (alias `shedhead`)
   from `Documents/Shedhead/Password.txt`. Unity forgets them when it closes.
4. **Palace → Release → Build Google Play Upload (.aab)**. It sets version 1.0.0 (code 1), checks the release settings
   and saves `Shedhead-1.0.0-1.aab` in `Documents/Shedhead/Release`.
5. If anything looks wrong, tell me what the pop-up or the Console says.

Before this, **back up** `shedhead.keystore` and `Password.txt` (a USB stick and your cloud drive). Without them you
can never update the game.

## 4. Fill in the app's set-up pages (you paste, I wrote the answers)
Play Console shows a **Set up your app** list on the app's dashboard. Work through it with
`Docs/Play-Console-Answers.md` open:
- **App content:** privacy policy link, app access (no login needed), ads (yes), advertising ID, content rating
  questionnaire, target audience (13+ only), data safety, and the news, government, financial and health questions (all no)
- **Store settings:** category **Card**, contact email shedheadgame@gmail.com
- **Main store listing:** title, short and full description from `Docs/Store-Listing.md`; icon
  `Docs/StoreAssets/play-icon-512.png`; feature graphic `play-feature-graphic-1024x500.png`; the 8 screenshots in
  `Docs/StoreAssets/Screenshots/GooglePlay_1920x1080` in file-name order

## 5. Start the closed test (you, then 14 days of waiting)
1. **Test and release → Testing → Closed testing → Create track** (or use the ready-made "Closed testing - Alpha").
2. **Testers:** make an email list with at least **12 people** (more is safer: if someone leaves, the 14 days can
   restart). Each tester needs the Gmail address they use for the Play Store on their Android phone. Friends and
   family are fine.
3. **Countries:** pick at least the United Kingdom (add others you want).
4. **Create new release:** accept **Play App Signing** (Google keeps the final signing key; your keystore is the
   upload key), upload the `.aab`, release name `1.0.0`, release notes such as "First test version".
5. **Send for review.** The first review can take a few days.
6. When it's approved, copy the **opt-in link** from the Testers tab and send it to your testers. They open it, tap
   **Become a tester**, then install Shedhead from the Play Store. They must stay opted in for **14 days in a row**,
   and Google likes to see them actually play, so ask them to open it every few days and send you feedback.

## 6. While the test runs (you and me)
- **In-app products:** once the first upload exists, **Monetize → Products → In-app products** unlocks. Create the 4
  products with the exact ids in `Docs/Play-Console-Answers.md`, and set up the **payments profile** (bank and tax).
- **License testing:** add your own Gmail under **Setup → License testing** so test purchases don't charge you, then
  buy each product on your phone and check Restore purchases.
- **Cloud save sign-in:** follow `Docs/Cloud-Save-Setup.md` (it needs the app to exist in Play Console).
- **Ad filters:** done (dating, gambling and the other sensitive categories are blocked). Just check the age
  limit in Unity dashboard → Monetization → Ad Controls suits a 13+ game.
- **Every new test version:** Palace → Release → Raise Version Code, build the .aab again, and upload it to the
  same closed test track as a new release.

## 7. Go live (after the 14 days)
1. On the dashboard, **Apply for production**. Google asks a few questions about the test (how testers found it,
   what you changed after feedback). Answer honestly; approval usually takes up to a week.
2. **Production → Create new release:** promote the tested release. A **staged rollout** at 20% first is a good idea,
   then raise it to 100% after a few days with no crashes.
3. Watch **Quality → Android vitals** (crashes) and the reviews in the first week.
