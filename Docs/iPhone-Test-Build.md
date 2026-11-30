# Putting a test build on an iPhone or iPad

Windows can't make an iPhone app by itself. Unity makes an **Xcode project** on Windows (the zip in
`Documents\Shedhead\iPhone build`), and a **Mac** turns it into the app and puts it on the device.
You don't need the paid Apple Developer account for this: a free Apple ID can put the game on your own
devices.

## What works in this test build
- Single player, online games with friends, same-Wi-Fi games, the shop's coin items, daily rewards, the wheel.
- **Not yet:** ads (the iPhone ad keys aren't set up in LevelPlay yet), real purchases (the products don't exist in
  App Store Connect yet, so the shop says the store is unavailable), and Game Center sign-in.

## One-time setup on the Mac
1. **Xcode:** install it free from the Mac App Store (it's big, allow an hour). Open it once and let it install
   its extra parts. A very old Mac that can't run a recent macOS may not run a new enough Xcode.
2. **CocoaPods** (fetches the ad network's iPhone code): open **Terminal** and run
   `brew install cocoapods`. If it says `brew: command not found`, first install Homebrew with the one line at
   https://brew.sh, then run `brew install cocoapods` again.
3. **Your Apple ID in Xcode:** Xcode → Settings → Accounts → **+** → Apple ID. Any family member's Apple ID works
   (the game's own Apple ID is better once you have one).

## Each new build
1. Copy `Shedhead-Xcode-<date>.zip` to the Mac (USB stick, Google Drive, OneDrive...) and double-click it to unzip,
   e.g. into Documents.
2. In **Terminal** (type `cd ` then drag the unzipped `Shedhead-Xcode` folder into the window and press Return):
   ```
   chmod +x process_symbols.sh process_symbols_il2cpp.sh usymtool usymtoolarm64
   pod install
   ```
   (The first line puts back file permissions that are lost when zipping on Windows.)
3. Open **`Unity-iPhone.xcworkspace`** (the white icon), **not** `Unity-iPhone.xcodeproj`.
4. In the left column click **Unity-iPhone** (the blue icon at the top) → target **Unity-iPhone** →
   **Signing & Capabilities** → tick **Automatically manage signing** → **Team:** your name *(Personal Team)*.
   - If it says the bundle identifier isn't available, change **Bundle Identifier** to something unique, such as
     `com.shedheadgames.test`.
5. Plug the iPhone or iPad into the Mac with a cable, unlock it and tap **Trust**. On the device turn on
   **Settings → Privacy & Security → Developer Mode** (it restarts).
6. At the top of Xcode pick the device, then press **▶ Run**. The first build takes 10-20 minutes.
7. The first time only, on the device: **Settings → General → VPN & Device Management** → your Apple ID →
   **Trust**. Then open Shedhead.

## Good to know
- **Free Apple ID:** the app stops opening after **7 days**. Plug in and press ▶ Run again to renew it. Up to 3
  devices.
- **Paid Apple Developer account ($99 / year):** builds last a year, and **TestFlight** lets family install the
  game from an invite link, with no cable or Mac on their side. That's also the route to the App Store.
- For the App Store release, Xcode's **Product → Archive** uploads the build (see `Release-Checklist.md`).
