# Phone notifications – the plan (28 Dec 2026, not built yet)

Notifications on the lock screen while Shedhead is closed, on Android and iPhone.

## What players get
| When | Message | Tapping it |
|---|---|---|
| A friend invites you | "Mia has invited you to their lobby. Tap to join." | Opens the game and joins that lobby |
| Someone asks to be friends | "Mia wants to be friends." | Opens the Pending box |
| Someone accepts | "Mia is now your friend!" | Opens Friends |

- Off until the player says yes. The game asks at a sensible moment (after sending a first request or invite), never at first launch.
- A switch in Settings turns them off. No adverts, sales or "come back" messages go through this.
- Declined players can't send any. At most one invite per friend every 5 minutes, and 20 messages per sender per day.

## How it works
1. Your phone tells a small program in Unity Cloud Code "invite Mia".
2. It checks that you're friends, that Mia hasn't declined you and that you're under the limits.
3. It saves a small note in Mia's own Cloud Save (your name and the lobby, under 128 bytes). A Unity trigger watches for that
   and sends the notification to Mia's phone only.
4. Google (Android) or Apple (iPhone) shows it.

Friend requests would be kept there too, so they'd arrive even if the two people are never on at the same time.
That replaces the current method, which needs both games open.

## Services and cost
| Service | Needed for | Cost |
|---|---|---|
| Firebase Cloud Messaging | Android delivery | Free, on the plan with no payment method |
| Apple Push Notifications | iPhone delivery | Included in the Apple Developer membership |
| Unity Cloud Code | The checks | 1,000,000 calls and 20 hours of running time a month free, then $1.50 per million calls |
| Unity Cloud Save | The notes | 1,000,000 reads and 1,000,000 writes a month free |
| Unity Triggers + Push Notifications 5.0.0 | Sending to one player | No separate price found: check the Unity Dashboard before switching on |

To confirm before building: whether Unity asks for a payment card, and what happens at the end of the free allowance.

## Steps
**1. Build it (Claude)** – once step 2 is done, a tiny trial that one phone can notify another. Then the Cloud Code program, the game's side of it, the Settings switch, limits and the test tools.

**2. Set up the accounts (Damon, about 30 minutes, guided one step at a time)**
- Firebase: make a free project, add the Android app `com.shedhead.game`, download the service key.
- Apple Developer: switch on Push Notifications for the app and make a push key. This is a separate key from the upload key.
- Unity Dashboard: upload both keys. Damon does this. The keys never go into the project, GitHub or a chat.

**3. iPhone build (Claude)** – the GitHub build signs the app at the end, so it needs a change to carry Apple's push permission. This is the riskiest part.

**4. Privacy (Claude drafts, Damon approves)** – privacy policy, Google Data safety and Apple App Privacy: a device token, a player ID, and the sender's display name in the message.

**5. Test** – one Android phone and one iPhone, with the game closed: invite, request, accept, switch off, decline.

**6. Release** – a new Android version and iPhone build to the testers first.

## Risks
- The Cloud Save route is pieced together from Unity's documents and hasn't been tried. An ordinary Cloud Code event can't be aimed at
  another player, so if the trial fails, Cloud Code would talk to Google and Apple directly (more work, no extra service).
- Someone who uninstalls and reinstalls has to allow notifications again.
- Phones can delay or hide notifications (battery saver, Focus), so the in-game banner stays as well.
- The new package must work next to the daily reminder and the ads package. This is checked first, on a copy of the project.
- An invite can be old by the time it's tapped. The game then says the lobby has closed.

## Suggested timing
After the first store release. It adds new permissions and privacy answers, which could slow down the review that's under way.

## Sources
- Triggers: https://docs.unity.com/en-us/triggers/notifications/notification-actions
- Custom events: https://docs.unity.com/en-us/triggers/manage-events/events
- Which player an event is about: https://docs.unity.com/en-us/triggers/tutorials/define-triggers/trigger-structure
- Cloud Save event: https://docs.unity.com/en-us/triggers/manage-events/supported-ugs-events
- Set-up and keys: https://docs.unity.com/en-us/push-notifications/get-started
- Unity prices: https://unity.com/products/gaming-services/pricing
- Firebase prices: https://firebase.google.com/pricing
