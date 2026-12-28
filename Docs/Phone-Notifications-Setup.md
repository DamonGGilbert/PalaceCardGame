# Phone notifications – setting them up

About 45 minutes, on your PC. Do one part at a time, in this order. Nothing changes for players until you upload a new version.

**Never send anyone these two files, put them in the project or upload them to GitHub:** the Firebase key (`.json`) and the Apple key (`.p8`).
They only go into the Unity Dashboard, and only you upload them.

## Part 1. Check Unity has what we need (1 minute, do this first)
1. Go to https://cloud.unity.com and sign in.
2. Open the Shedhead project and choose the **production** environment.
3. Open **Products → Triggers**.
4. Look for a page called **Notifications**.

It's there: carry on. It isn't there: **stop** and contact Unity support. Ask them to "switch on notification actions in Triggers for my project".
Unity says some projects don't have it yet, and the rest can't work without it.

If Unity asks for a payment card anywhere, stop and tell Claude first.

## Part 2. Firebase, for Android (10 minutes, free)
1. Go to https://console.firebase.google.com and sign in with the game's Google account.
2. **Create a project**, name it `Shedhead`. Turn **off** Google Analytics when it asks.
3. Add an app → the **Android** symbol. Package name: `com.shedhead.game`. Press **Register app**.
4. Download `google-services.json`, then skip the other steps on that page.
5. Press the cog → **Project settings** → **Service accounts** → **Generate new private key** → **Generate key**. Keep this file private.

## Part 3. Apple, for iPhone (10 minutes)
1. Go to https://developer.apple.com/account → **Identifiers**.
2. Open `com.shedhead.game`, tick **Push Notifications**, press **Save**.
3. Press **+** → **App IDs** → **App**. Description: `Shedhead notifications`. Bundle ID (Explicit): `com.shedhead.game.notificationservice`.
   Press **Continue**, then **Register**.
4. Open **Keys** → **+**. Name: `Shedhead notifications`. Tick **Apple Push Notifications service (APNs)**. If it asks for an
   environment, choose **Sandbox & Production**. Press **Continue**, then **Register**.
5. Write down the **Key ID** and press **Download**. Apple only lets you download it once.

This is a different key from the one GitHub uses. Keep both.

## Part 4. Give both keys to Unity (5 minutes)
1. In https://cloud.unity.com, production environment, open **Products → Push Notifications → Settings**.
2. **Google Key** → **Add Key** → upload the Firebase key from Part 2, step 5.
3. **Apple Key** → **Add Key** → upload the `.p8` file, then fill in:
   - Key ID: from Part 3, step 5
   - Team ID: `K9LH39596W`
   - Topic ID: `com.shedhead.game`
   - Sandbox: **False**

## Part 5. In Unity on your PC (10 minutes)
1. **Window → Package Manager → + → Install package by name**. Add these one at a time:
   - `com.unity.services.push-notifications`
   - `com.unity.services.deployment`
   - `com.unity.services.cloudcode`
2. **Edit → Project Settings → Services → Push Notifications**. Fill in the four boxes:

   | Box | Where to find it (Firebase → cog → Project settings → General) |
   |---|---|
   | Firebase Web API Key | open `google-services.json` in Notepad and copy `current_key` |
   | Firebase Project Number | Project number |
   | Firebase App ID | Your apps → App ID |
   | Firebase Project ID | Project ID |

3. **Services → Deployment**. Choose the **production** environment, tick **ShedheadFriends** and press **Deploy**.
   It should say it's up to date.

Leave **Project Settings → Mobile Notifications → iOS → Request Authorization on App Launch** off. The game asks at a better moment.

## Part 6. The message itself (5 minutes)
In https://cloud.unity.com, production environment, **Products → Triggers → Notifications → Create notification**:

| Box | Type exactly |
|---|---|
| Notification name | `friend-note` |
| Title | `Shedhead` |
| Content | `{{m}}` |
| Deep link URL | `shedhead://{{l}}` |
| Variables | `m`, default empty, max bytes `120`, and `l`, default empty, max bytes `20` |

Press **Create**. Then **Triggers → New Trigger**:

| Box | Choose or type |
|---|---|
| Name | `friend-note` |
| Source | Event |
| Trigger event | Cloud Save → **Key saved** |
| Filter | `data['key'] == 'note' && data['idType'] == 'player' && data['accessClass'] == 'protected'` |
| Add Action | Notification |
| Platforms | iOS and Android |
| Send to | **The player the event is about** (not "Every player") |
| Keep in players' inboxes | off |
| Notification | `friend-note` |
| Variable paths | `m` is `data.value.m`, and `l` is `data.value.l` |

Press **Confirm**, then finish creating it. **Check "Send to" twice:** "Every player" would send your invite to everybody.

## Part 7. Try it
1. Build a new Android version (Palace → Release → Raise Version Code, then Build Google Play Upload). Claude makes the iPhone file.
2. On two phones, open the game once, become friends, and say **Yes please** to friend alerts.
3. Close Shedhead completely on one phone. Invite that person from the other.
4. A notification should appear. Tap it: the game should open and join the lobby.
5. Also try: a friend request, accepting one, and turning alerts off (nothing should arrive).

**Nothing arrived?** Dashboard → Triggers → `friend-note` → **View Trigger Logs**. Send Claude a screenshot.
