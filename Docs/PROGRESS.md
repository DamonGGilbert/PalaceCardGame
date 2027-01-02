# Palace – Progress Log

## Stage 1 – Project foundation ✅
- [x] Project structure, landscape/PC settings, original generated art, Card and Seat prefabs
- [x] Responsive 2–10 player table layout with guaranteed no-overlap
- [x] Project on GitHub (local repo created 2026-11-23; publish via GitHub Desktop)

## Stages 2–4 – Card system, rules, full single-player game ✅ (branch `feature/playable-game`)
- [x] Rules engine `Palace.Core.PalaceGame`: deck(s), shuffle, deal 3/3/3, every house rule, three stages,
      replenishing, picking up, finishing order, game over
- [x] Rule options in `HouseRules.cs` (proposed defaults for Q1–Q21, each switchable in one place)
- [x] Computer players (`BotBrain`): use only information a real player could see
- [x] `GameController`: taps → commands, bot turns, event-by-event animations and sounds
- [x] Hand view (fans out for big hands), playable cards highlighted, tap a darkened card to see why
- [x] Prompts for 7 HIGHER/LOWER and Ace high/burn; Pick Up button only when forced
- [x] Results screen (positions, winner, player count, Play Again / Main Menu), pause menu
- [x] Splash, Main Menu, Single Player (name + bot slider 1–9), Multiplayer (placeholder), How to Play, Settings, Credits
- [x] Settings saved on the device: music, SFX, animation speed (Off/Fast/Normal), 30/60 FPS, table colour, card back
- [x] Procedural sound effects and background music (no audio files)
- [x] Tests: 64 automated rule checks plus 3,600 simulated games (`Tests/Palace.Core.Tests`), and an automated
      end-to-end run of a real Windows build

## Play-test round 1 ✅
- [x] Ace as a high card counts as a chosen value that matches or beats the pile (equal allowed); on a LOWER 7 it can be 2-6; or burn
- [x] Direction arrows around the felt; skip / 7 / reset / reverse / Ace effects; burning-cards effect
- [x] Drag and drop cards onto the pile
- [x] Hand-size fan + count bubble (gold = last card, orange 8+, red 15+)
- [x] Pause after a pick-up; slower computer players with a Computer speed setting (Relaxed / Normal / Quick)
- [x] Pile viewer: tap the pile to see every card and a count per rank

## Stage 5 – Multiplayer ✅ (Wi-Fi tested; online needs Unity Cloud linking)
- [x] Host / join on the same Wi-Fi with automatic discovery (or type the address)
- [x] Online host / join with a code (Unity Lobby + Relay via Multiplayer Services 2.5)
- [x] Game room: players, ready status, add/remove computer players, Start
- [x] Host-authoritative: the host runs the rules; each device receives only its own private view
- [x] Everyone sees themselves at the bottom; leavers are replaced by a computer player
- [x] Tests: privacy and consistency of every network update (85 checks); two builds played a full game over the network
- [x] Single player: Speed 1x/2x/4x once you've finished
- [ ] **You:** link the project to Unity Cloud and turn on Lobby + Relay (Docs/Multiplayer-Setup.md)

## Art style + cosmetics ✅
- [x] Hand-painted pub style (default): walnut and brass table, painted felt, pub backdrop, parchment cards,
      painted suits, illustrated court cards, wooden menus with brass buttons
- [x] Rebrand tagline: "The classic Shedhead card game" (last place is the Shedhead). Audience: teens and young adults
- [x] Cosmetics: 7 tables (incl. animated Lagoon water), 3 decks, 5 card backs, 4 banners, 5 name styles, 2 effect themes
- [x] Coins earned per finish; Customise screen to buy and equip; Water effect theme (SPLASH, bubbles, blue arrows)
- [x] Alegreya serif font (SIL OFL) for titles, buttons, names and card ranks

## Monetization ✅ (code) — store setup is yours
- [x] Shop tab: coin packs, Water/Midnight bundles, Remove Ads (instant bonus), Supporter Pack (exclusive items)
- [x] Unity IAP 5 backend (auto-enabled when the package is installed), test store in editor/dev builds
- [x] Rewarded ads only (opt-in, 50 coins, 5/day); test ad in dev builds
- [ ] **You:** install In App Purchasing; create the 7 products in Play Console + App Store Connect (Docs/Monetization-Setup.md)
- [x] All ads were taken out again on 30 Dec 2026 (see "No ads, no tracking" near the end)


## Polish, languages, flags, cloud save ✅ (code) — needs a check in the editor
- [x] Country flags: England, Scotland, United Kingdom, Ireland, Poland, Spain, France, Germany, Italy, USA —
      a painted flag table (250 coins), flag card back in a gilt frame (150) and flag name banner (100) for each
- [x] Customise grid scrolls (17 tables now)
- [x] Languages: English only. Polish and Spanish were taken out on 20 December 2026 because nobody could check them
      Menus, game messages, rules, shop and How to Play are translated. **Worth a check by a native speaker.**
- [x] Settings split into tabs: Sound & speed / Display / Cloud save
- [x] ~~Music track~~: background music removed (not suited to the game); sound effects only
- [x] Vibration on burns, skips, pick-ups and your turn (phones; Settings toggle)
- [x] Accessibility: 4-colour deck (diamonds blue, clubs green) and Large text
- [x] Curved hand fan; hand order by rank or by suit (S key toggles in game)
- [x] PC keyboard: 1-9 pick, Enter/Space play, P pick up, H/L sevens, J Q K A / 2-9 / B for Aces, V pile, F speed, Esc menu
- [x] Cloud save code: guest backup + optional Unity account sign-in, merging that never loses unlocks or purchases
- [x] The "Generate Art" step is gone: every picture is now a finished file in the project
- [ ] **You:** to switch cloud save on, follow Docs/Cloud-Save-Setup.md (install Cloud Save, enable Player Accounts)

## Tutorial, bot skill levels, progression ✅ (code) — needs a check in the editor
- [x] Computer skill: Easy / Normal / Hard (Single Player screen). Same rules at every level. Measured over thousands of
      bot games (`dotnet run` in Tests/Palace.Core.Tests): Hard beats Easy 72% and Normal 56% one-on-one, and wins 32% of
      4-player games against Normal bots (a fair share is 25%)
- [x] Guided first game: you + 2 Easy bots, stacked deal, 16 tips that appear the first time each thing happens
      (special cards, pick-ups, face-up / face-down stages, pile viewer). Bots wait while a tip is open. Offered the first
      time you press Single Player; also on the Single Player and How to Play screens
- [x] Levels and XP (every game earns XP, more for finishing higher; level-ups pay coins)
- [x] 27 achievements with coin rewards, progress bars and an unlock banner during play
- [x] 3 daily challenges (same for everyone each day, reset at local midnight) + a bonus for finishing all 3
- [x] Daily streak reward on the first visit each day (10 coins a day in a row, up to 70)
- [x] Progress screen (Daily / Achievements / Stats), level badge on the main menu, red dot = challenges left
- [x] Results screen shows the XP bar filling, level-ups and everything earned that game
- [x] Stats, XP and achievements are included in the cloud backup
- [ ] **You:** play the guided game once and check the tips read well and appear at the right moments
- [x] 2-player 8s stalemate fixed: with only 2 players left an 8 is a normal card (your choice, Q24 in DESIGN.md)
- All reward numbers (XP, coins, targets) are in the tables at the top of `Scripts/App/Progress.cs`

## Reactions, swap mode, rematch, streak reminders ✅ (code) — needs a check in the editor
- [x] Quick reactions: 12 friendly preset phrases ("Nice one!", "Unlucky!", "Good game!", "Big brain move!"...) in a
      speech bubble over your seat. Presets only, no typing, so nothing needs moderating. One every 2 seconds, and the
      host enforces a limit online. Computer players react kindly now and then. Settings → Display → Reactions Off hides them all
- [x] Optional mode **Swap before play** (Single Player screen, or the host's toggle in a game room): after the deal,
      tap a hand card then a face-up card to swap them, then press READY. Play starts when everyone is ready. Normal and Hard
      bots put their 10s, 2s, Aces and high cards face up. Engine-tested, including online sync
- [x] Rematch button on the results screen. Online, the host starts the rematch for everyone, and the other players can
      press "Ask for a rematch" (the host sees who asked)
- [x] Daily streak reminder (optional, off by default): one notification the next day at 6pm
- [ ] **You:** to switch reminders on, install the Mobile Notifications package (Docs/Notifications-Setup.md)
- [ ] **You:** try a Swap-before-play game and check the swapping feels clear

## Play-test round 2 fixes ✅ (code)
- [x] Empty table on start fixed (the guitar music generator crashed before the deal)
- [x] HIGHER / LOWER and the Ace buttons no longer open the pile viewer (the pile's tap area was on top)
- [x] All fixed-size text shrinks to fit its box, in every language
- [x] Your rule (Q11): stuck on face-up cards = pick up the pile **and** one face-up card of your choice
      (tap it). Bots take their weakest. Switch: `HouseRules.FaceUpPickUpTakesOne`
- [x] "i" button explaining Swap before play
- [x] React panel scrolls: 12 code-drawn emojis (smile, laughing, wink, wow, aww, cool, heart eyes, heart,
      fire, crown, star, cards) plus the phrases; computer players use emojis too
- [x] Profile pictures (Customise → Picture): 16 simple code-drawn logos, 6 free, the rest unlock at levels
      2–15. Shown in your seat; online players see each other's; computer players have their own
- [x] Menu animations: bobbing title and cards, buttons pop in and squish
      when pressed, screens pop open, pulsing challenges dot (all off with Settings → Animations: Off)
- [x] 32 more country flags (42 in all): Netherlands, Belgium, Luxembourg, Austria, Switzerland, Sweden, Norway,
      Denmark, Finland, Iceland, Greece, Czechia, Hungary, Romania, Bulgaria, Ukraine, Russia, Lithuania, Latvia,
      Estonia, Armenia, Turkey, Japan, Vietnam, India, Nigeria, Ivory Coast, Mali, Jamaica, Colombia, Peru, Chile.
      Each: table 2,500, card back 1,500, banner 1,000 coins. Flags with detailed emblems (Wales, Canada, Brazil, Mexico,
      Portugal...) are left out rather than drawn wrongly

## Waiting on you
- [ ] Confirm or change the proposed rule defaults in `DESIGN.md` (each is one line in `HouseRules.cs`)
- [ ] Play it and report anything that feels wrong

## Next: Stage 5 – Multiplayer
- Decide on services (Unity Gaming Services Lobby + Relay, free tier) and confirm costs together
- Local network play (same Wi-Fi) and online play with join codes
- Host-authoritative: the host runs `PalaceGame`; clients send commands and receive events
- Hidden information: each client only receives its own hand

## Later
- Stage 6: more polish (recorded sounds if wanted, more animation)
- Stage 7: device testing on Android and iOS

## Known limitations / notes
- The hand area is positioned relative to the table, so 4:3 tablets have spare space below it.
- **2-player 8s (decided, Q24):** with only 2 players left an 8 is a normal card. Skipping the only other player could
  trap both players in an endless loop. `HouseRules.EightSkipsWithTwoLeft` turns the old behaviour back on.
- `AutoPlayHarness` only runs when the game is launched with `-palace-autoplay` (used for automated testing).

## Prices
- All cosmetic prices are x10 (`Cosmetics.PriceMultiplier`): flag tables 2,500 coins, flag backs 1,500, flag banners
  1,000, Water effect 5,000, Lagoon table 4,000, Midnight Gold deck 3,000. Coin rewards and coin packs are unchanged.

## Heavy customisation round ✅
- [x] Coin packs scaled up: 6,000 / 18,000 / 50,000 coins, Supporter Pack 60,000; rewarded ad 500 coins
      (product ids unchanged, so nothing to redo in the stores)
- [x] **Font** tab: 12 name fonts from Google Fonts (licences in Assets/Palace/Fonts/Names): Righteous, Bangers,
      Luckiest Guy, Marker, Lobster, Pacifico, Typewriter, Black Ops, Bungee, Creepster, Monoton, Pixel (1,500–2,500 coins).
      Accented letters fall back to the game font. Run **Palace → Setup → Rebuild Name Fonts** (Unity offers it)
- [x] 8 more burn effects (10 in all): Neon, Frost, Gold Rush, Galaxy, Toxic, Party, Lightning, Shadow (4,000–7,000 coins)
- [x] **Win** tab: celebrations when you win: Confetti (free), Fireworks, Coin Shower, Starburst, Bubbles
- [x] Online, friends see each other's banner, name style, font, burn effect, win celebration and picture
- [x] Computer players wear a steady random mix of items, which shows off what's in the Customise screen

## Shop simplified, four of a kind, clearer seats ✅ (code)
- [x] Shop: Small 2,000 (£0.99), Medium 8,000 (£2.99), Big 20,000 (£5.99) coin bags + Remove Ads (£2.99). New product ids
      (`palace.coins.small/medium/big`, `palace.removeads`); bundles and the Supporter Pack removed. Its Royal Gold banner
      (8,000) and Royal name style (6,000) are now coin items
- [x] Rule Q20 on: four of a kind in a row on the pile burns it (played together or one after another); "FOUR OF A KIND!"
      announcement. Normal and Hard computers finish a four when they can; Hard computers avoid leaving three in a row
- [x] Seats: bigger card fan (up to 8), large plain-font count with "cards" under it; finishing place sits on the banner

## Shedhead branding ✅ (code)
- [x] Your Shedhead logo is the app icon (Assets/Palace/Resources/Brand/shedhead_logo.png) and opens the game on the splash screen
- [x] Every name players see says Shedhead: menu title, credits, pop-ups, tips, notifications (all 3 languages); the app's
      display name is "Shedhead". Code, save keys and product ids keep their internal "palace" names
- [x] App id set to **com.shedhead.game** (Android, iOS and Windows) and company name "Shedhead", applied by
      Editor/PalaceBranding.cs; builds make an App Bundle (.aab) for Google Play. Never change the id after launch
- [x] Universal icon: square, full-bleed, no transparency (Art/Icons/shedhead_icon.png) for iOS, Windows and older
      Android; Android adaptive icon layers keep the whole logo inside circle / squircle masks
- [x] Saved progress carried over from the old "PalaceCardGame" name (App/PrefsMigration.cs; also covers a future
      company-name change). On phones, saves follow the bundle id, so set it once and never change it after launch
- [ ] **You:** Unity Hub → Installs → 6000.6.10f1 → Add modules → **Android Build Support** (with OpenJDK and
      Android SDK & NDK) and **iOS Build Support**. Then run Palace → Setup → Apply Shedhead Branding once for the
      Android adaptive icon. iOS builds also need a Mac with Xcode
- [ ] **You:** set your company name (Project Settings → Player) before launch

## Premium range ✅
- [x] 8 premium card backs (15,000–25,000 coins): Carbon Fibre, Neon Grid, Marble, Gold Filigree, Royal Damask, Galaxy,
      Dragon Scale, Holographic
- [x] 5 premium decks (28,000–35,000): Royal Ivory, Obsidian Gold, Rose Quartz, Emerald Prestige, Neon Noir
- [x] 6 premium tables (38,000–50,000): Marble Hall, Gold Filigree, Royal Velvet, Neon Arcade, Galaxy, Holographic
- [x] Gold PREMIUM ribbon and glow on the Customise screen; premium items listed before the flags

## Launch preparation ✅ (code + docs)
- [x] Tables load on demand (only the equipped one is in memory; Customise uses thumbnails); flag tables stored at 1536
      wide and all tables at normal compression to cut the download
- [x] Build settings checked: 64-bit ARM64 + IL2CPP, Android 8.0+, iOS 15+, landscape, version 1.0
- [x] `Docs/privacy-policy.html` (fill in the [brackets], host it publicly), `Docs/Store-Listing.md` (title, descriptions,
      keywords, screenshots, rating answers), `Docs/Release-Checklist.md` (everything left, in order, with costs)
- [ ] **Blockers found:** In App Purchasing package not installed (shop unavailable in release builds); no ad network
      connected (release builds have no ads); Android/iOS build modules not installed; app id still the template's

## Characters and secrets ✅ (code)
- [x] 12 computer characters (App/Characters.cs): each has a portrait (Visuals/CharacterArt.cs), a look they always wear, lines in
      English, and a quirk (what sets them off, what they say, how often). Looks and talk only: they play like
      any other computer player. About half of a table's computer players are characters. Settings → Display → Reactions Off hides it all
- [x] The surprise events (golden geese, the van, poking portraits) and the secret boss were taken out: too random. A picture someone already found stays theirs (App/Secrets.cs)
- [x] To add a character: add them to Characters.All at the END and a drawing at the END of
      CharacterArt.Names (its order is what saves and online games use for the secret pictures)
- [x] Test games: `-palace-chatty` lets the computer players talk

## Three new sets: Sunset Drive, Vapour Dream, Crimson Clan ✅ (code)
- [x] Two synthwave sets (a striped sun over wire mountains and a grid road; a pastel sunset with palms, a neon triangle and a checked floor)
      and Crimson Clan (koi under a red moon, gold waves, lanterns, an oni mask).
      Each has a card back, table, deck, banner, name style, frame, burn (Night Drive, Glitch Out, Katana) and win
      (Horizon Rush, Dreamwave, Oni Rising). All drawn in code (Visuals/ThemeArt.cs, Cosmetics/ThemeMotifs.cs, Table/TableFxThemes.cs)

## Matchday sets and softer sounds ✅ (code)
- [x] Matchday Red and Matchday Blue (StrikeCollections, drawing in Visuals/FootballArt.cs and CodeCosmetics): card back, table, deck, banner,
      name style, frame, burn (Top Corner / Screamer) and win (Red Roar / Blue Roar). No real club's name, badge or kit
- [x] Every sound is about 3 dB quieter with its sharp edges rolled off (AudioManager.Soften and Master); the burn's loud crackles are halved

## Fairer prices and player cards ✅ (code)
- [x] PREMIUM tag only on animated items and the sets they belong to (the Strike sets, animated tables, backs, banners and frames, and Lagoon).
      Everything else is capped at 15,000 coins: the old luxury tables are 12,000–15,000, decks 8,000–10,000, card backs 8,000–10,000.
      Plain colour card backs are 2,000
- [x] Player cards (Menu/PlayerCard.cs): tap anyone on the Friends tab to see their picture, banner, level, how many items they've collected and up to
      four favourites (Cosmetics/Showcase.cs). Pick yours with Show off on an item's big picture in Customise. Someone with no picks shows what they wear
- [x] The picks go on the end of the room messages (LobbySeat.WriteExtras), so versions without them can still join (tested both ways round)

## Beginner help, cartoon burns and quieter opponents ✅ (code)
- [x] Beginner help (on for the first 15 games, or switch it on in Help or Settings → Playing): short tips the first time something comes up,
      a Hint button on your turn (single player), and labels on special cards in hand. Help (always there, under React) opens a one-page quick guide
      (UI/HelpSheet.cs); How to Play opens on it too. The guided game is offered the first time either Play button is pressed. No rules changed
- [x] Nearly every burn is now its own little show (Table/TableFxShows.cs, drawings in Visuals/BurnArt.cs, sounds in AudioManager.MakeBurnSounds): toxic goo melts
      the cards, a shark eats them, a dragon, a tornado, a black hole, balloons and more. New: Quickdraw (12,000 coins), a raccoon with a star blaster
- [x] Computer players speak about once every 40–65 seconds for the whole table
- [x] Tests: `-palace-burnshots <dir> [ids]` photographs the burns; `-palace-beginner` turns beginner help on in a test game
- [ ] Not yet tried on a phone, and the new sounds haven't been listened to

## Near full-screen menus, daily tip and the shop lag ✅ (code)
- [x] The lag after the shop: browsing left every painted card back, banner and frame in memory (measured: 731 pictures, 232 MB) and kept painting more. Now only
      the tiles near the screen are built, and changing tab or leaving clears the rest (Cosmetics/DrawnArt.cs). Coming back from an ad or a payment
      window re-sends pictures a few per frame. Measure it with `-palace-leavetest`
- [x] Menus fill the safe area and scale up to fit (UI/FitScreen.cs: UIKit.FullPanel for screens, UIKit.PopupPanel for pop-ups). All text about 18% bigger, small print
      more; Large is 32%. In-game buttons and questions about 25% bigger. Settings has a fourth tab, Playing (beginner help, hand order, reminders, reactions, card log)
- [x] New main menu layout, with twinkles and gold dust, light sweeping over gold buttons, sparkle bursts, and coins that fly to your total
      (UI/MenuFx.cs, MenuDrift.cs, MenuShine.cs). Animations: Off in Settings turns them all off
- [x] Anyone who skips the guided game sees the whole game on one screen first (a card quiz was tried here too, then taken out)
- [x] Daily tip on the main menu (UI/DailyTip.cs); tap it for another
- [x] Daily rewards fits squarer screens too (it ran off the sides). Check menus at 1400 x 900 and 1200 x 900 as well as phone shape
- [x] Tests: `-palace-leavetest`
- [ ] Not yet tried on a phone

## New burns, Frost and Toxic retired ✅ (code)
- [x] Frost and Toxic are out: they were cheap copies of Frostbite and Biohazard. Owners have Shredder and Big Bonk instead (CosmeticLibrary.Retired; saves keep the old ids, so never remove a line from it). Anyone wearing one goes back to the free Fire & Embers
- [x] Snowstorm (Winter Festival) has its own show: a snowball rolls through a blizzard, scoops up the cards and bursts
- [x] New burns: Shredder (4,000), Big Bonk (4,500), Hungry Frog (8,000) and Alien Abduction (12,000, premium)

## First place feels like first place ✅ (code)
- [x] Every win celebration is a full-table show (Table/TableFxWins.cs): the table dims, light fans out, a comet leaps from the winner's seat, then a bang with big characters either side, corner cannons and a last burst. Each has its own: dragons breathing fire, chests erupting, rockets, lightning, waves, paint on the glass...
- [x] The WINS banner is bigger, with a crown dropping onto it and FIRST PLACE underneath; the results screen gives first place a gold plate and the crown
- [x] Tunes and chimes are half as loud (AudioManager.Jingle); card noises and bangs unchanged
- [x] Tests: `-palace-burnshots <dir> wins` (or win ids) photographs the wins

## Friends made easy ✅ (code)
- [x] Friends see each other's rooms: a "Mia invited you to play!" banner in the menus with a Join button, no code needed (Menu/FriendWatch.cs, Net/NetSession.Friends.cs). Same free Unity rooms as before: nothing new to set up or pay for. A room carries short keys for the host's friends, and only phones on that list show it
- [x] Multiplayer screen: a row of friends. Tap one to join them, or to open a room with an invite for them
- [x] Friend codes (App/FriendsExtra.cs): add someone before you've played together; a mistyped code is caught
- [x] The game room shows everyone as tiles (picture, frame, level, ready) and empty seats invite friends. "Friends can join" can be turned off there
- [x] A daily streak and a friendship level with each friend (3, 10, 25, 50, 100 games: 50 to 1,000 coins, once each), and the 6pm reminder mentions a streak about to end
- [x] Tap-to-join links (App/InviteLinks.cs, Docs/join.html, shedhead:// on Android and iPhone). On since 20 December 2026; the page is live at damonggilbert.github.io/PalaceCardGame/join.html
- [x] The privacy page on the website has the new "Playing online" paragraph
- [x] Tests: `-palace-net friend-host|friend-join` with `-palace-profile A|B` (two copies), `-palace-friendshots <dir>`

## Coins that feel good ✅ (code)
- [x] Your total sits on a gold plate with a turning coin; coins pour into it one by one with a chime that climbs (UI/CoinBling.cs, UI/MenuFx.cs), in the menus, the shop and on the results screen
- [x] Coin bags have pictures with light behind them, buying an item sparkles, and a new level bursts on the results screen
- [x] No gambling tricks: no near misses, nothing fake, no paid chances. Only real coins and real rewards are celebrated

## Slicker movement ✅ (code)
- [x] Cards glide and spring into place in your hand, spring up with a glint when picked, and the ones you can play jump in a wave when your go starts (Visuals/CardSpring.cs)
- [x] Played cards curve through the air with a trail in the colour of the player's burn style, and land with a thump, a ring and sparks (GameController.FlyCard, Table/TableFxMoves.cs)
- [x] PAIR!, TRIPLE! and COMBO x2, x3... call-outs beside the pile for several cards at once or several goes in a row. Looks only: the rules and the coins are unchanged
- [x] A light flies from player to player as the go passes round
- [x] Big words (BURN!, YOUR TURN...) slam in with a flare and a gleam; the menu title and the fanned cards gleam every few seconds (Visuals/TextGleam.cs, CardGlints.cs)
- [x] Buttons spring back and light up where you touch them; screens open with a sweep of light
- [x] All of it follows Settings → Animations: Fast is quicker, Off turns it off

## Six new sets, a real katana and coming back after ads ✅ (code)
- [x] Grand Illusion (magician), Clockwork (machine cogs), Downpour (heavy rain) and Azure Veins (glowing blue veins): every item about 10,000 coins (9,000 to 11,000, `Set.about = 10`), each with its own burn and win (Table/TableFxSets.cs, Cosmetics/ThemeMotifsSets.cs, Visuals/ThemeArtSets.cs)
- [x] Kraken, a sixth new set at the same prices: tentacles rise from a whirlpool and drag the cards under (Visuals/KrakenArt.cs, Cosmetics/KrakenMotif.cs, Table/TableFxKraken.cs)
- [x] Matchday White: the same pieces and the same prices as Matchday Red and Blue
- [x] Crimson Clan's katana is a proper curved sword: it waits, cuts the whole row in one fast slash, then the cards slide apart along the cut
- [x] Ads: if the player leaves through an ad and comes back by the game's icon, the game carries on instead of waiting for the ad for ever (still to try on a real Android phone)

## Six more sets: two at 10k, two at 12k, two at 14k ✅ (code)
- [x] About 10,000 coins a piece (9,000 to 11,000): Sugar Rush (a bouncing gobstopper squashes the cards into sweets) and Pharaoh's Gold (two carved slabs slam shut and pour away as sand)
- [x] About 12,000 coins a piece (11,000 to 13,000): Emerald Dragon (the cards freeze into emerald and a dragon bites through them) and Event Horizon (a black hole draws the cards out into strands)
- [x] About 14,000 coins a piece (13,000 to 15,000): Origami Garden (the cards fold themselves into paper cranes and fly off) and Ghost Train (the cards leap into the wagons of a ghost train)
- [x] Drawn in code: Visuals/ThemeArtMore.cs and ThemeArtStory.cs, Cosmetics/ThemeMotifsMore.cs and ThemeMotifsStory.cs, Table/TableFxMore.cs and TableFxStory.cs. `Set.about` sets the price range. Thirty sets in all


## Two new daily games and bigger prizes ✅ (code)
- [x] **Don't Get Burnt and Card Sudoku are switched off** (players weren't keen). Their code is kept: set `DailyGames.Puzzles` to true to bring both back
- [x] Don't Get Burned: 24 cards face down with the four 10s hidden among them. Turn over the rest, using the numbers to work out where the 10s are; never a guess. The first table cleared each day pays 500 coins, and getting burned costs nothing (Core/BurnField.cs, UI/BurnFieldPanel.cs)
- [x] Turning over a 10 sweeps every card into a pile, which burns with the player's own burn effect
- [x] Card Sudoku: a 6 x 6 puzzle, a new one every day, worked out without guessing. 100 coins once a day; a half-finished puzzle is kept until midnight; three hints (Core/CardSudoku.cs, UI/CardSudokuPanel.cs)
- [x] Both use the player's own deck and card back, and neither has a clock
- [x] Higher or Lower pays 100, 200 or 300 coins for 1, 2 or 3 in a row, and winning the Quick Duel pays 250
- [x] The Daily games screen shows these four in a 2 x 2 grid, with Five Waves across the top. Test: `-palace-field <dir>`
- [x] Daily challenges pay 80 to 100 coins for easy ones and 150 to 200 for harder ones, plus 200 for finishing all three (Progress.DailyPool)
- [x] Equip Item (was "Equip it"): a new picture or frame shows on the menu straight away. Test: `-palace-equip <dir>`
- [x] The month calendar shows a coin beside every coin reward, and the ticks no longer cover the words

## Four fixes ✅ (code)
- [x] Signing in on a new phone no longer replaces your saved coins: the cloud's coins and the ones won since are added together, even if an upload's answer gets lost (App/CloudProgress.cs)
- [x] Your name and profile picture are backed up with the rest, and the privacy policy says so
- [x] Android's back button (Esc on a computer) closes menu screens one at a time and asks before leaving the game (UI/BackKey.cs)
- [x] A sudoku finished just after midnight pays for its own day and leaves the new day's prize
- [x] Test: `-palace-fixes <picture file>`. Still to try with a real sign-in and back button on a phone

## Faster and smoother ✅ (code)
- [x] Same 5-player test game on the PC: the table appears in 4.8 s (was 6.3), and frames over 8 ms fell from 165 to 17
- [x] Pictures are painted on spare processor cores, sounds are made in the background, and letters are drawn once up front
- [x] A card's face is only redrawn when it would look different; guided tips only look again when something changed
- [x] Opening the Burns tab no longer freezes (300 ms down to 26 ms); 553 pictures checked, none changed
- [ ] Not yet timed on a real phone

## Worlds without a table ✅ (code)
- [x] Twenty-eight living worlds to play in, sold on the Table tab for 18,000 to 22,000 coins each (coins only, never a prize)
- [x] Kraken's Deep, Dragon's Hollow, Edge of Nothing, Firefly Forest, Wizard's Circle, Floating Isles, Crimson Moon,
      Valley of Gold, Midnight Line, Paper Sky, Moonlit Lotus, Frostlight Cavern, Ember Falls, Clockwork Heart,
      Ghost Ship Bay, Sugar Kingdom, Neon Horizon, Midnight Carnival, Eye of the Storm, Hollow Manor
- [x] Five deep-sky ones after Edge of Nothing: Total Eclipse, Twin Abyss, Heart of a Star, The Wormhole, Shattered World (`WorldArtSky.cs`, `WorldViewScenesSky.cs`)
- [x] Three of overwhelming power, listed first: Starbreaker, Thousand Fates, Hall of Illusions (`WorldArtPower.cs`, `WorldViewScenesPower.cs`)
- [x] The Hall of Illusions is calm: the great mirror melts from one place to another, and wavers when the pile burns (it used to shatter, which was too often)
- [x] Shattered Illusion burn (25,000 coins, the dearest thing in the shop): glass closes over the whole screen, cracks right across it and bursts out at you (`Visuals/GlassPane.cs`)
- [x] They look towards whoever's turn it is, stir when the pile burns, and show behind the main menu when equipped
- [x] All drawn in code (`Worlds.cs`, `WorldView*.cs`). Redrawn as pictures in Blender on 30 and 31 Dec 2026, so the old `WorldArt*.cs` painters are gone
- [x] Full test games in the newer ones and seven of the first twenty with no errors; painted in under 3 s each on the PC
- [ ] Not yet tried on a real phone

## Table prices and the results screen ✅ (code)
- [x] Tables that don't move are 4,000 coins cheaper (now 7,000 to 11,000), and the small painted and flag tables are half price (500 to 1,500)
- [x] PREMIUM is only on tables that move: the five animated ones and the worlds, and Lagoon (prices since changed, see below)
- [x] New results screen (`Game/ResultsScreen.cs`): a gold, silver and bronze podium with everyone's picture and frame, the crown on top,
      a treasure chest for the coins, where they came from, a level ring with what the next level pays, and today's challenges

## Older card backs, banners and burns repainted ✅ (code)
- [x] 30 card backs are now whole pictures instead of small repeating patterns, among them every animated one but The All-Seeing,
      all eight seasonal ones, and the sci-fi and fantasy ones (`Cosmetics/ThemeMotifsBacks.cs`)
- [x] The nine one-colour backs are satin with a crest pressed into them; the simple patterns are softly lit, and hearts, dots, stars, flowers and paws look raised
- [x] 17 banners repainted to match (Sunset, Ocean, Forest, Neon Pulse, Gold Confetti, Cobweb Night, Sparkler and the animated ones)
- [x] Burns remade: Violet Rift tears the air open, Overload wires a chip to every card, Frostbite shatters as ice, Lightning and Thunderstrike
      use real forked lightning (`Visuals/BoltLine.cs`), and Shadow Veil has eyes in the dark (`Table/TableFxShowsGrand.cs`)
- [x] Burns improved: real flames for Fire & Embers, a spiral galaxy, the All-Seeing eye, and Sanctuary's ring of leaves
- [x] Names, prices and what players own are unchanged. Test: `-palace-artsheet <file> <id,id> [0-1]` paints any backs or banners side by side
- [ ] Not yet tried on a real phone

## Prices by movement, remade frames, and no wait in the shop ✅ (code)
- [x] Prices follow how much a thing moves, spread out so few match (`Cosmetics/ShopPrices.cs`): still ones 500 to 6,000 coins, a little movement 4,000 to 10,000,
      whole moving scenes 9,000 to 20,000, simple moving tables 14,000 to 16,000, worlds 18,000 to 22,000. The PREMIUM tag is only on things that move
- [x] Free things, flags, seasonal rewards and real-money items keep their prices, and nothing anyone owns changes. Test: `-palace-pricelist`
- [x] All the picture frames redrawn (`Cosmetics/FrameArt.cs`): polished metal, cut gems, laurel leaves, flames with embers, ice crystals, lightning, waves, wound tentacles and more
- [x] Carbon Strike is a racing car under five red lights, Gale is a real turning tornado that carries the cards round it (`Table/TableFxRace.cs`)
- [x] Wins: cars race past in Chequered Flag, tornadoes roam in Gale Force, and Thunderclap has real forked lightning
- [x] The All-Seeing card back and banner have one great living eye with smaller ones opening round it
- [x] Burns, wins and worlds open straight away in the shop: their pictures are painted ahead in the background (84 previews: longest wait 19 ms, was 300). Test: `-palace-previewtimes`
- [x] Fixed the "no CanvasRenderer attached to Picture" error that only showed in the Unity editor
- [ ] Not yet tried on a real phone

## Five Waves, a daily run with changing rules ✅ (code)
- [x] Five games in a row, from Daily games. Every wave switches 1 to 3 card powers off and deals 1, 3 or 5 face-down cards each (`Core/WaveRules.cs`)
- [x] 4 or 5, 5 or 6, 6 or 7, 3 to 5 players, then one against one with the boss, and the computers go from easy to hard. Only coming last loses a wave
- [x] One loss lets you try that wave again (same rules, new cards); a second loss ends the run. Beating all five pays 1,000 coins, on top of what each game earns
- [x] The next run opens 24 hours after a run is started, and a run has to be finished in that time (`App/WaveRun.cs`). It's kept if the app is closed; giving up from the pause menu counts as a loss
- [x] A card before each wave shows its rules (`Game/WaveIntro.cs`). Every other game still deals three face-down cards. Test: `-palace-autoplay 9 -palace-waves`
- [ ] Not yet tried on a real phone

## Level rewards up to 100 ✅ (code)
- [x] The Aurora Wings set, earned and never sold: card back (60), winged frame (70), banner and name style (75), Ascension burn (80), Take Flight win (90), Crown of Stars frame (95), Above the Stars world and 10,000 coins (100), with profile pictures at 55, 65, 85 and 100 (`App/LevelRewards.cs`)
- [x] Progress has a Levels tab with the next reward and the whole road. Each item sits in its own Customise section; only the four pictures are in Picture
- [x] Level badges turn midnight blue at 60 and violet at 100. Test: `-palace-levels <dir>`

## Rules button, The All-Seeing world and a brighter shop ✅ (code)
- [x] A small Rules button, bottom left in every game, shows which card powers are on or off, how many cards and players, and the other rules (`Game/RulesPanel.cs`)
- [x] Five Waves: 2 to 7 players, and one twist a wave (4 or 5 cards in hand, swap first, 8s can't be passed on, only pick up when stuck). Every run has all five
- [x] The All-Seeing is a world in the shop (21,500 coins) to go with its back, banner, frame, burn and win (`Table/WorldViewScenesEyes.cs`, `Visuals/WorldArtEyes.cs`)
- [x] Skip appears once your win animation is over, and "Game over" no longer shows behind the results
- [x] The Shop and Customise buttons on the menu are bright and change colour (`Visuals/ShopGlow.cs`)
- [x] UK English checked across the game's text
- [x] Friend codes tested online with two copies: added by a pasted code, invited, joined with no code, and played to the end. Test: `-palace-net friend-host|friend-join -palace-bycode`
- [ ] Not yet tried on a real phone

## Spin all, a boss for wave 5, and Performance in Settings ✅ (code)
- [x] With two or more spins waiting, Spin all uses every one (and any extra spins won) at the same chances, then deals the prizes as cards that turn over, with the totals underneath. Tapping a new item offers to equip it (`UI/WheelCards.cs`). Test: `-palace-spinall <dir>`
- [x] Wave 5 is always one against one with a boss: a character with a red glow and a BOSS tag, in a random moving world of their own (`WaveRun.BossTable`, `SeatView.SetBoss`)
- [x] Trying a wave again brings back the same opponents in the same cosmetics, and the same boss world (`WaveRun.PeopleSeed`); only the cards change
- [x] Settings says Performance: Normal or High (was 30 or 60 FPS)
- [ ] Not yet tried on a real phone

## Shop check, friend requests and a new turn timer (27 Dec 2026)
- [x] Shop: Buy shows the item (moving, if it moves) with the price and what you'll have left, then Buy or Go back. A double tap can't buy
- [x] Friend requests: people accept or decline in a Pending box on the Friends tab; requests you've sent are listed and can be cancelled. Playing with a room code still makes you friends
- [x] In-game banners for friend requests, answers and invites; invites also show during a game against computers
- [x] Requests need no extra service: they arrive when both people have the game open, and are kept for two weeks
- [x] Turn timer moved to the name plate (a bar and a small seconds tag), so it's always on screen and covers nothing
- [x] Settings shows the version and build number (PalaceBuildStamp writes it into each phone build)
- [x] Invite banner: smaller, "Mia has invited you to their lobby! Tap here to join.", and the whole banner can be tapped

## Phone notifications, 28 Dec 2026 (built, waiting for the accounts)
- [x] Friend alerts: invites, friend requests and answers on the phone while the game is closed. Tapping one joins the lobby or opens Friends.
      Off until the player says yes. It asks once, after they have a friend or have asked someone. Settings > Playing > Friend alerts
- [x] The program that decides who may send what (`Cloud/ShedheadFriends`, checked by `Cloud/Tests`): friends only for invites, nothing from
      people you declined, one invite per friend every 5 minutes, 60 messages a day, rude names hidden
- [x] Friend requests wait in the cloud, so they arrive even if you're never on at the same time. The older way carries on until the cloud is switched on
- [x] iPhone: a trial build with the notification package worked on a project copy. Two faults the package has on Windows are corrected after each
      build, and the GitHub build keeps the notification permission. The GitHub part is not tried until the next upload
- [ ] **You:** set up the accounts, one part at a time (Docs/Phone-Notifications-Setup.md)
- [x] The privacy wording is live on the website (28 Dec 2026)
- [ ] Try it on one Android phone and one iPhone

## Privacy, safety and updates, 28 Dec 2026
- [x] Settings > Save & privacy (it was Save & ads): Privacy policy (opens the web page) and Delete my data (asks twice, then clears the online backup, friend
      records, player ID and this phone). Tried for real with a throwaway player
- [x] Report or block on another player's card (Friends > tap them). Blocked players can't join your random games, invite you or ask to be
      friends. Reporting opens an email. The random-game part is not tried with real players yet
- [x] New update pop-up: Update now opens the store, Later asks again tomorrow. Also shown after trying to join someone on a newer version
- [x] `version.json` is on the website (28 Dec 2026), all zeros: nothing pops up until a newer build number is put in
- After each release, once the new version can be downloaded: put its build number in `version.json` on the website (branch `gh-pages`).
  `androidOldest` / `iosOldest` force an update for anything older: only for serious faults. `iosId` is the number in the App Store link

## Continue your game and crash reports, 28 Dec 2026
- [x] A game against computers is saved after every move. If the phone closes Shedhead, or you leave part way, opening it asks "Continue your
      game?", and Single Player has Continue game beside New game. Coins earned so far are kept and it pays out once. Not for online games,
      the guided game, the daily duel or Five Waves. Checked: 120 games saved and loaded after every move, and one force-closed for real
- [x] Crash reports: Unity's own (Dashboard > Diagnostics). They were already switched on in version 7; the phone builds now make sure of it
- [x] The update pop-up just says there's a new version and to please update. Players never see version numbers
- [x] The crash report privacy wording is live on the website (28 Dec 2026)
- [ ] **You:** look at Unity Dashboard > Diagnostics once, to see that reports arrive
- [ ] Not yet tried on a real phone

## Five budget sets for the testers, 28 Dec 2026
- [x] Country Barn (country music), Power Trio (big progressive rock), Cottage Garden (flowers), Warsaw Folk (the Warsaw mermaid and Polish folk
      art) and Head Chef (food). Each has a table, card back, card faces, banner, frame, name style, burn and win
- [x] A whole set costs 17,000 coins: burn 4,000, table 3,000, win 2,500, back 2,000, banner, frame and card faces 1,500 each, name 1,000. Their
      pictures don't move, which is why they cost less. Prices: `StrikeCollections.CheapPrices`. Nobody else's prices changed
- [x] All drawn in code. Power Trio uses nothing from any real band: no names, logos, album pictures or words
- [ ] Not yet tried on a real phone

## The shop shows the real thing, 28 Dec 2026
- [x] Win tiles in Customise play the real celebration, small and silent, then stop at its best moment (before: scattered shapes)
- [x] Burn tiles keep their picture, and now and then the real burn plays on three cards
- [x] Animated tables and the no-table worlds move on their tiles. Card faces show a Queen, King and Ace fan that opens
- [x] Only a few tiles move at once, in turns, and none behind the big preview. Animations off in Settings: they hold still. Code: `Menu/ShopShows.cs`
- [x] Banners, name styles, fonts, frames and card backs already showed the real item, so they're unchanged
- [x] The cockerels' tails in Folk Festival are no longer cut off
- [x] Every tab looked at in a test game on the PC: no errors, no slower than before
- [ ] Not yet tried on a real phone

## Sharp 4K logo, 28 Dec 2026
- [x] The same picture as before, redrawn as line art: 4096x4096 master in `Art-Source/Logo`. New app icon, Android layer, in-game logo and Play icon
- [x] Android phones now show the whole picture, not just its middle
- [ ] **You:** upload `Docs/StoreAssets/play-icon-512.png` to the Google Play listing when the next version goes out

## Code tidy-up and fixes, 29 Dec 2026
- [x] The test switches (`-palace-...`) no longer do anything in phone releases. One of them unlocked every item. `App/TestArgs.cs`
- [x] Pressing Back while joining a game cancels it. Before, it could pull you into the room a few seconds later. Tapping Join twice no longer joins twice
- [x] No internet when the game opened: the shop tries the store again when you open it
- [x] Online and cloud save problems show a plain message, not a technical one
- [x] Less work every frame: friends' banner checks, coin glint, animated frames scrolled out of sight. Animations off now also stops the table arrows and water
- [x] Test code moved out of the main menu and multiplayer menu into their own `.Tests.cs` files, left out of phone releases
- [x] 512 comments shortened or reworded. The compiled game is identical before and after, on PC and Android
- [x] The rules haven't changed. Same test results as before, and a full game on the PC with no errors
- [ ] Not yet tried on a real phone

## Shop redesign, 29 Dec 2026
- [x] Flat rounded tiles in your menu colour instead of wood boxes with thick gold buttons. Prices show a coin, Equip is an outline, and what you're wearing has a tick
- [x] Sections down the left with their own icons, easy to reach with a thumb. A gold marker slides to the one you pick
- [x] The dressing table on the right: tap anything to see it on your own table, cards, card back, banner, frame and name. Mix and match, or put a whole set on. Nothing is bought or changed until you press the button
- [x] Taller on tablets, wider on phones. A thin bar shows there's more below
- [x] Banner samples no longer have a name written across them
- [x] Prices, daily deals and the "are you sure" step before buying haven't changed
- [ ] Not yet tried on a real phone or tablet

## Shop highlight, bigger deals and faster samples, 29 Dec 2026
- [x] The Shop section in Customise is plain red, so it stands out
- [x] Daily deals vary. The deal of the day is usually 50% off, sometimes 60 or 70, and about 1 day in 20 it's 80. The others are 25, 30, 40 or 50. Prices stay the same all day
- [x] The coloured light on the main menu's Shop and Customise buttons now appears with the button, not before it
- [x] Win samples fill a whole screen in about 1 to 2.5 seconds on the PC (before, some were still empty after 5). Fewer play at once if the phone starts to struggle
- [x] Quick Duel has its own badge. Five Waves keeps the fan of card backs
- [ ] Not yet tried on a real phone

## Calmer main menu, 29 Dec 2026 (a tester found the old one too stimulating)
- [x] Customise and Shop are one button, and Progress is the level plate, top left
- [x] Daily rewards and the event are round buttons on the left, matching the prize wheel and mystery cards on the right. (They were briefly behind one "Today" list, which didn't feel right)
- [x] Daily games has its own button. Under it, today's challenge you're closest to finishing, with its progress and coins: tap it for all three
- [x] The tip is plain text along the bottom. Tap it for another
- [x] Shop & Customise drifts slowly from violet to blue to pink instead of plain red, and the Shop section inside is violet to match. Animations off: it stays violet
- [x] The line under Friends no longer touches its icon
- [x] No red dots on the main menu. Anything ready says so in gold, and the level plate says how many are new
- [x] Spins left show in the middle of the prize wheel, which turns slower and no longer pulses
- [x] Exit has gone. Back on Android (Esc on a computer) still asks if you want to leave
- [x] Flat buttons in your menu colour on every screen and in games. This also fixed the notch half way up the old ones
- [x] New tagline: "Burn the pile. Don't be the Shedhead." in the game, the store text and the Google Play banner
- [ ] Still to do in the stores by hand: the name, subtitle, description and banner. The store screenshots show the old menus and buttons, so they need retaking
- [ ] Not yet tried on a real phone or tablet

## Five Waves rules checked, 29 Dec 2026
- [x] Each wave's own rules reach the game, and a normal Single Player game always uses your own. New tests cover both
- [x] The computers no longer save a 10 or a 2 whose power is off, or treat an Ace as low when it can't be
- [x] Run messages and new-player tips only mention powers that are on, and the right number of cards
- [x] The deal shows all 4 or 5 hand cards going out, not just 3
- [x] House rules: choose 1, 3 or 5 face-down cards for Single Player. Classic is still 3, and online games always have 3
- [x] Buttons round the edge of the main menu and on Daily games are slightly smaller
- [x] Unused code removed, and one place now sets up a single player game
- [ ] Not yet tried on a real phone

## Shop error fixed, 29 Dec 2026
- [x] Going from the Shop to another tab with an outlined name style on no longer gives an error or leaves the tab empty. All outlined text now goes through one safe helper, and a new test covers it

## No ads, no tracking, 30 Dec 2026
- [x] The ad kit has gone, and with it the advertising ID, the phone checks and the motion sensor it used. Undo commit `a5e895a` to bring it back
- [x] Unity's own reports are switched off, and a build stops by itself if an ad or tracking kit ever gets added (`Editor/PalacePrivacyBuild.cs`)
- [x] Phone permissions left: internet, network state, vibrate, notifications and store billing
- [x] Everyone gets 200 free coins a day instead of the coins for watching an ad
- [x] Text that arrives from another phone is cleaned before it's shown, and friend requests are capped
- [ ] Unity's shop kit still contacts Unity when the game starts and when someone buys. Version 5.3.1 may not: it needs a download and retesting
- [ ] Your steps in Play Console with version 8: Contains ads = Yes, Advertising ID = No, and Data safety. The Apple privacy answers too
- [ ] The public privacy page still talks about the old version: publish the new one when version 8 is live
- [ ] Purchase receipts aren't checked on the phone yet: paste the Play licence key into Unity's Receipt Validation Obfuscator and the check switches itself on

## Cosmetics redrawn, 30 and 31 Dec 2026
- [x] All 97 tables and 91 avatar rings redrawn as modelled, properly lit objects. The moving rings really move now (`Living/LivingPicture.shader`)
- [x] All 35 worlds redrawn full screen with no table, including the five that used to be animated tables. Clouds, water, fire and smoke flow, near things
      slide past far ones as it looks from player to player, and lights pulse (`Living/LivingWorld.shader`, `Resources/Worlds`)
- [x] The Shattered Illusion burn, Ascension and Take Flight use the new hall, ring and feathers
- [x] About 1,900 lines of old painting code removed. The worlds load as pictures, so nothing has to be painted first
- [x] All 156 card backs and 128 banners redrawn the same way. Each has its own name, a collection and a line about it. The moving ones really move: wheels turn,
      snow falls, flames lick and light runs through the crystals
- [x] The shop shows the collection under each name, and searching for a collection finds everything in it. Premium items have a small gold star instead of a
      wide tag that covered the picture
- [x] At the table, each opponent's hand shows their own card back instead of yours
- [x] The old card painting code and the 98 pictures it made have gone, and so has the "Generate Art" step
- [x] Phone picture formats set for the tables, worlds, card backs and banners, which should cut the download a lot
- [ ] Measure the download size with a phone build before uploading version 8 (Google's limit is 200 MB)
- [ ] Not yet tried on a real phone
- [ ] Next: name styles, decks, profile pictures, new names for everything else, sounds and the eight characters
- [x] Tapping anything in the shop, owned or not, opens it big with the choice to buy it, equip it or go back. Profile pictures and today's deals too

## Ads back, never personalised, 1 Jan 2027
- [x] Android has Unity LevelPlay ads again: after every 2nd single-player match, and two optional ads a day for 100 coins each
- [x] Ads are never based on the player. The advertising ID isn't read, and the game doesn't ask about tracking any more
- [x] Remove Ads (£2.99) stops every ad and the ad kit itself, and quietly adds the same 200 coins once a day
- [x] iPhone has no ads yet, so it keeps the free 200 coins in the Shop
- [ ] The ad kit still reads some technical details (model, battery, sensors, whether the phone is modified). That can't be switched off
- [ ] Not yet tried on a real phone

## Room to breathe (1 January 2027) ✅
- [x] The main menu's title is centred over its line and buttons on every screen shape
- [x] Skip sits bottom left, where Hint was, and the speed (x1, x2, x4) is under the stopwatch, so neither is near a player
- [x] Players keep clear of the stopwatch, Menu, React and each other, checked from 2 to 10 players on three screen shapes
- [x] More space around the menu's round buttons, Settings and How to Play, and the tip fits on one line
- [ ] Not yet tried on a real phone

## One look, real faces and new sounds, 1 Jan 2027
- [x] One font family, one wooden panel and one button style everywhere. Numbers are now all the same height
- [x] The eight characters, all the profile pictures, the emojis and the icons redrawn as modelled toys (`Resources/Cast`)
- [x] Computer players are the characters at the table now: they blink, cheer, worry, sulk and gasp at what happens
- [x] Main menu calmed down: one moving forest world, one character, the big Play buttons and a row of icons at the bottom
- [x] Every sound remade, several versions of each so they don't repeat: card snaps, a proper burn whoosh, wooden buttons, character voices. Still no music
- [x] 42 burn and win sprites redrawn to match: dragons, shark, frog, octopus, train, frying pan, bomb, top hat and rabbit, and more. The red dragon now opens its mouth to breathe fire
- [x] "COMBO" has its own space, and big words like "SKIP" never land on top of each other
- [ ] The sounds were checked by measurement only: have a listen, and say which ones you don't like
- [ ] Not yet tried on a real phone. All of this goes in version 8

## New store and social media pictures, 1 Jan 2027
- [x] Eight store pictures made again from the new game, for Google Play phones, Google Play tablets, iPhone 6.9" and iPad 13". See `Docs/Store-Listing.md` for the order and the captions
- [x] New Google Play banner, and eight social media pictures in `Docs/StoreAssets/Social`
- [x] Nettie's thread on the main menu no longer shows through the level panel
- [ ] Upload them by hand, once version 8 (with the new look) is ready in each store

## You must choose a card, 1 Jan 2027
- [x] Stuck on the face-up row: PICK UP PILE only appears once you've chosen the face-up card to take with the pile. Another tap changes your mind
- [x] Running out of time online can't dodge it: the lowest face-up card goes with the pile
- [x] The face-down row already worked this way: the card you turned over comes with the pile
- [x] The rules tests run again (the Crew text cleaning is now in its own file, `App/CrewText.cs`)
- [ ] Two of the 352 test checks fail, as they did before this change: the Hard computer only just beats Normal (53% one against one), a hair under the pass mark

## Your own table on the main menu, 1 Jan 2027
- [x] The main menu shows the whole table you've equipped, seen from above, with your card back and cards from your deck either side of the buttons. This is the original design again: a garden scene and a seat-at-the-table view were both tried and taken out
- [x] The strip along the bottom stays, with one matching set of icons: brass and enamel badges in four colours (`Resources/Cast/Badges`, drawn by `Art-Source/Blender/badges.py`)
- [x] Playing in a world with no table: that world still fills the whole menu, with a character standing in it to tap for a tip
- [x] The garden scene's pictures and code are out of the game, which saves about 2.4 MB
- [x] The table is bigger and lower, so it fills the space above the strip. On tablets the table, title and buttons all sit lower together
- [x] The store pictures of the main menu retaken in all four sizes
- [ ] Not yet tried on a real phone

## The characters are out for now, 1 Jan 2027
- [x] Some players found the characters creepy, so they're out of the game, the store pictures and the social pictures
- [x] Computer players have everyday names and ordinary profile pictures again
- [x] The loading screen shows your own card back, the Friends icon is two plain players, and the thunder cloud has no face
- [x] Nothing is lost: the pictures are in `Assets/Palace/Art/Characters~` (Unity leaves that folder out of the game) and the models are in `Art-Source/Blender` on this PC
- [x] To bring them back: set `Characters.On` to true in `App/Characters.cs`, and move those pictures back to `Resources/Cast`
- [x] Hidden-surprise pictures a player already found are remembered, but not shown while the characters are out
- [ ] Upload the new store pictures and banner by hand, once version 8 is ready in each store

## Purchase history and four silly burns, 2 Jan 2027 (testers asked for both)
- [x] **Purchase history** in the Shop, next to Restore purchases. One list for real money (what, when, the price the store charged and the order number for a refund) and one for what coins were spent on
- [x] It's saved on the player's phone with the rest of the game. Nothing new is sent anywhere, and "Delete my data" wipes it. Google's private purchase token is never shown or saved in it
- [x] On a phone, a button opens the store's own receipts page (Google Play or Apple), which is where payments and refunds are looked after
- [x] **One Ton** (10,000 coins): a shadow, a whistle, and a one-ton weight flattens the cards. One slips away, and the weight hops over and gets that one too
- [x] **Knockout** (9,000): a boxing glove on a spring punches the cards into the inside of the screen, and they squeak down it
- [x] **Clean Sweep** (8,000): a vacuum cleaner swallows the cards, and its bag has never been so full
- [x] **Burnt Toast** (7,000): the cards go in a toaster and come out as charcoal
- [x] No other price moved. All the pictures (`Resources/Cast/Props4`) and the four new sounds were made for the game
- [ ] Have a listen to the new sounds: they were checked by measurement only
- [ ] Not yet tried on a real phone. All of this goes in version 8
