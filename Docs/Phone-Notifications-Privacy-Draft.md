# Phone notifications – privacy wording (draft, nothing public has been changed)

Damon needs to say yes before any of this goes live. It must be live before the first version with friend alerts reaches players.

## 1. Privacy policy (`privacy-policy.html`)
**Add to section 2, "Playing online":**

> When you send a friend request, accept one or invite a friend, your chosen name, picture, frame and level (and the join code for an
> invite) are sent to that friend through Unity's servers. A request or answer is kept there until your friend's game collects it, or for
> up to 14 days. So that only your friends can invite you, Unity also holds your random player ID and shortened codes for the
> people on your friends list, the people you've asked and the people you've declined.
>
> **Friend alerts (optional).** If you turn them on, your phone can show a notification when a friend invites you, asks to be
> friends or accepts, even when the game is closed. For this, Google (Android) or Apple (iPhone) gives your phone a notification
> address, which Unity uses to send them. They're never used for advertising. You can turn them off in
> *Settings → Playing → Friend alerts* or in your phone's settings.

**Section 7, add a point:** "Turn friend alerts off in *Settings → Playing*."

**Section 8, add a row:** Google Firebase Cloud Messaging and Apple Push Notification service | Delivering friend alerts, if you turn them on |
https://policies.google.com/privacy and https://www.apple.com/legal/privacy/

**Change the date at the top.**

## 2. Google Play → Data safety
| Data type | Change |
|---|---|
| Device or other IDs | Already declared. The notification address comes under it, and "App functionality" is already ticked. |
| Name | Already declared. No change. |
| Contacts | **New.** Google counts friend lists ("social graph") here. Collected: Yes. Shared: No. Optional: Yes. Purpose: App functionality. |

## 3. Apple → App Privacy
| Data type | Answer |
|---|---|
| Identifiers → Device ID | **New.** App Functionality, linked to the player: Yes, tracking: No |
| Contacts | **New.** Apple also counts a friends list. App Functionality, linked: Yes, tracking: No. The game never reads the phone's own contacts. |

These are my reading of the two stores' definitions. Read each store's own description when ticking the boxes.

## 4. Delete my data (`delete-data.html` and policy section 7)
**Add at the top of "How to ask for your data to be deleted":**

> The quickest way is in the game: *Settings → Save & ads → Delete my data*. It deletes your online backup, friend records and player ID
> straight away, and clears the game on that phone. A friend request you've sent stays with the person you asked for up to 14 days.
> If you no longer have the game, email us instead:

**Add to policy section 7:** "Delete your data yourself in *Settings → Save & ads → Delete my data*." and "Block or report another player from
their card in *Friends*."
