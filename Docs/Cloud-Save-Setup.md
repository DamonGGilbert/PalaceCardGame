# Cloud Save – Setup and Notes

## What it does
- Backs up **coins, unlocked cosmetics, what's equipped, XP and stats, and real-money purchases** to Unity Cloud Save.
- **Players sign in with the account their phone already has. Nobody makes a new account:**
  - Android: **Google Play Games** (most Android phones are already signed in, so it usually happens by itself at start-up).
  - iPhone: **Game Center** (Apple shows its own "Welcome back" banner, or a sign-in sheet).
  - If the quiet sign-in didn't happen, **Settings → Cloud save → Sign in with Google Play Games / Game Center** does it.
- **Without signing in** (PC, or a player who says no), each install gets a hidden guest account. Progress is backed up, but only that device can restore it.
- On a new phone, signing in with the same Google / Apple account merges the progress in.
- **Merging never loses anything:** unlocks and purchases from both copies are kept. Coins and equipped items come
  from whichever copy changed most recently. XP keeps the higher copy.
- Changes upload a few seconds after they happen, and a sync runs each time the game starts.
  With no internet, everything is still saved on the device and syncs later.

## Costs
- **Unity Cloud Save and Authentication:** free tier, part of Unity Gaming Services (the same account as online multiplayer).
  A small card game's backups are tiny (a few KB per player), so you'd need a very large number of players to go past it.
  Check Unity's current pricing page for the exact limits.
- **Google Play Games Services:** free. You need the Google Play Console account you already need to publish.
- **Game Center:** free. You need the Apple Developer account you already need to publish ($99 a year).

## What's already done
- The **Cloud Save package** (`com.unity.services.cloudsave` 3.4.2) is installed. The game switches the feature on by itself
  (`PALACE_CLOUDSAVE`; run **Palace → Setup → Refresh Optional Features** if it doesn't).
- The sign-in code (`Assets/Palace/Scripts/App/PlatformSignIn.cs`, `CloudProgress.cs`) finds the Google / Apple plugins
  at run time. **The game always builds**, with or without them, and sign-in simply switches on once a plugin is there.
- Google's **Play Games plugin for Unity v2.3.0** (Apache 2.0, from Google's GitHub) is saved in
  `ThirdParty/GooglePlayGames/`, ready to import. It isn't imported yet, because it stops Android builds until step 2 is done.

## One-time setup

### 1. Unity Cloud dashboard (5 minutes)
1. The project is already linked to Unity Cloud (online multiplayer uses it).
2. At <https://cloud.unity.com>, open the **PalaceCardGame** project → **Cloud Save** → turn it on.

### 2. Google Play Games, Android (about 20 minutes)
1. **Play Console** → your app → **Grow users → Play Games Services → Setup and management → Configuration**.
   Choose *"No, my game doesn't use Google APIs"* and create the games project.
2. **Credentials:**
   - Add an **Android** credential (OAuth client) for the package `com.shedhead.game` with your app signing
     certificate's SHA-1. The Play Console shows the SHA-1 under **Test and release → App integrity**.
     If you install test APKs signed with your upload key, add a second credential with that key's SHA-1 too.
   - Add a **Game server** credential (a *Web application* OAuth client). Note its **Client ID** and **Client secret**.
3. On the Configuration page, click **Get resources** and copy the XML.
4. **Unity:** double-click `ThirdParty/GooglePlayGames/GooglePlayGamesPlugin-2.3.0.unitypackage` → **Import**.
   Then **Window → Google Play Games → Setup → Android setup**: paste the resources XML, put the
   **Game server Client ID** in *Web App Client ID*, and click **Setup**.
5. If Unity asks about the **External Dependency Manager** (auto-resolution), say **Enable**. Then run
   **Assets → External Dependency Manager → Android Resolver → Force Resolve** once.
6. **Unity Cloud dashboard** → **Player Authentication → Identity providers → Add → Google Play Games**:
   paste the **Game server Client ID** and **Client secret**.
7. Add yourself as a **tester** under Play Games Services → Testers until the games project is published.

### 3. Game Center, iPhone (needs a Mac)
1. **App Store Connect** → your app → **Features → Game Center**: switch it on.
2. **Xcode / Unity iOS build:** add the **Game Center** capability.
3. Apple's **GameKit plugin** comes as source (<https://github.com/apple/unityplugins>, Apache 2.0) and has to be built on a Mac:
   clone it, build the **Core** and **GameKit** plugins with its `build.py` script (see that repo's README), then in Unity **Window → Package Manager → + → Add package from tarball**
   and add the built `com.apple.unityplugin.core` and `com.apple.unityplugin.gamekit` `.tgz` files.
4. **Unity Cloud dashboard** → **Player Authentication → Identity providers → Add → Apple Game Center**:
   enter the **Bundle ID** (`com.shedhead.game`) and your **Team ID**.

### 4. Test
Install on two phones signed in to the same Google (or Apple) account. Earn some coins on one, open the game on the
other, and check the coins and unlocks arrive (Settings → Cloud save → **Sync now** forces it).

## Notes
- Progress is stored under the Cloud Save key `palace_progress` as a small JSON document. You can see it per player
  in the dashboard under **Cloud Save → Player data**.
- Purchases are still owned by the App Store or Google Play account; **Restore purchases** in the Shop also brings them back.
- Sign-in isn't attempted during an online game, so a match is never interrupted.
- Code: `Assets/Palace/Scripts/App/CloudProgress.cs` and `PlatformSignIn.cs`. `Assets/Palace/link.xml` keeps the plugins'
  code in release builds (they're called by name).
