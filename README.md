<div align="center">

<img src="docs/banner.png" alt="Dao Protector" width="100%">

**Stands guard while you play Tale of Cultivation: it watches your training, plays the alchemy minigame, fights a boss, and repeats what you record.**

![Windows](https://img.shields.io/badge/Windows-11-C8402C?style=flat-square&labelColor=0A0808)
![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204-D9A441?style=flat-square&labelColor=0A0808)
![Dependencies](https://img.shields.io/badge/dependencies-none-F2E8D8?style=flat-square&labelColor=0A0808)

[**Download 1.4.1**](https://github.com/1alipede/Dao-Protector/releases/latest) · [Quick Start](#quick-start) · [Themes](#themes) · [Cultivation](#cultivation) · [Alchemy](#alchemy) · [Macro](#macro) · [Boss](#boss) · [Tips](#tips-and-fixes) · [Working Together](#working-together) · [Discord](#discord) · [Frame Rate and Ping](#frame-rate-and-ping) · [Privacy](#privacy-and-safety) · [Fonts](#fonts) · [Build](#build-from-source)

<img src="docs/preview.webp" alt="The window in each of its six themes" width="352">

<sub>The numbers in all pictures on this page are examples, not results.</sub>

</div>

A **Dao Protector** (护道者) is the one who stands guard while someone else cultivates. This app combines [Cultivation Watcher](https://github.com/1alipede/Cultivation-Watcher) and [Cauldron Keeper](https://github.com/1alipede/Cauldron-Keeper) in one window, and adds a macro recorder.

> [!WARNING]
> Roblox or the game may not allow macros or automatic clicking. Check the rules first. You use this at your own risk.

> [!IMPORTANT]
> **Alchemy still needs work.** On the fast rings of high grades, a ring can come out Good instead of Perfect. Make a cheap pill first, and keep good herbs for later.
>
> **Bosses:** made for Han Bi-Ryeong, the Dawn Sky. With other bosses the app uses your skills and keeps the lock, but it does not know their skill checks or the way to their tickets.

## Features

### For Cultivation

| | |
|---|---|
| **Qi and Physique** | Reads the gains that float above your character |
| **In the background** | Works while other windows cover the game, as long as it is not minimized |
| **Discord alerts** | A ping with a picture of your game when your gains stop, or when Roblox is minimized, closed or disconnected |
| **Anti AFK** | An optional right-click before the 20-minute idle kick, also while Roblox is minimized |
| **Back to training** | When your training stops, Anti AFK presses Physique or Qi in the toolbar again, whichever you trained last |
| **Status Card** | Your boosts, their time left and a picture of your stats in Discord, every 5 to 180 minutes |
| **Auto Pills** | Takes your Supreme pills while you train: the weak ones first, a strong one on top, then it lets them run out. A message tells what it took |
| **Herb Timer** | Reads your garden and tells you in Discord when the herbs are ready to harvest |
| **Claim Rewards** | Claims the free Daily and Playtime Rewards, then leaves them alone until the game resets |
| **Totals** | How long you trained, what you gained, your pills and stops, for each of the last seven days, and one card in Discord after midnight |
| **Pause** | Stops alerts and clicks for 1 to 15 minutes, with a button or by itself when you walk |
| **Boost signs** | Show which boosts are on and how long your pill still works |

### For Alchemy

| | |
|---|---|
| **Rings** | Follows each closing ring and presses Space |
| **Fire** | Holds and releases Space to keep the fire ball in the jade zone |
| **Pill Tribulation** | Plays the extra circles when one appears |
| **Repeat** | Starts the next brew, and stops when the game does not allow another one |
| **Pill cards** | Counts your pills by multiplier, in the window and on one Discord card for each run |
| **Log** | Shows each ring with its grade and milliseconds, and why a run stopped |

### For Macros

| | |
|---|---|
| **Record and play** | Keys, clicks, the mouse wheel, mouse moves and turning the camera |
| **Repeat and speed** | 1 to 100 times or until you stop it, at 0.5x to 3x |
| **Only in Roblox** | Records and plays only while Roblox is in front, and waits when it is not |
| **Your collection** | Saves as many macros as you want, each as a small text file |

### For Bosses

| | |
|---|---|
| **Enter** | Goes in at the gate, on the difficulty you choose |
| **Fight** | Presses your skills again and again, keeps the camera locked on the boss, and clicks **Skip** |
| **Skill checks** | Presses the key that the game asks for, once or many times |
| **Tickets** | Can call the next boss with your Boss Summon Tickets, at most as many as you allow, or all of them |
| **Boss Cards** | A Discord card after every so many bosses, with your tickets and your pity |

### For All

| | |
|---|---|
| **Work together** | Alchemy and a boss fight pause the watch, and Anti AFK does not click into a brew, a fight or a running macro |
| **Small window** | Shrinks the app to a small bar with the buttons and the status |
| **Performance Mode** | Turns off all animations to save power |
| **Six themes** | Each with its own scene, letters, colors, buttons and icon |
| **Living icon** | Shows on the taskbar whether everything runs |
| **Stay on top** | Pins the window above all others |
| **Tips** | What to do for each part, and what helps when something does not work |

## Quick Start

> [!IMPORTANT]
> Close Cultivation Watcher and Cauldron Keeper first. If one of them runs next to this app, you get double alerts and double key presses.

1. Download [**Dao Protector 1.4.1**](https://github.com/1alipede/Dao-Protector/releases/latest) and put it in a folder of its own. There is nothing to install.
2. For messages on your phone, [create a webhook](#create-a-webhook) in Discord and paste its link into **Webhook** on the **Discord** page. To be pinged, also enter [your Discord ID](#get-your-discord-id) into **ID to Ping**.
3. **To watch your training:** start Roblox and begin to train. Choose **Cultivation** at the top of the app and press **Start**.
4. **To brew:** go to the cauldron. Choose **Alchemy** at the top of the app, then **Minigame Only** or **Repeat**. Press **F6** or **Start**, then start the brew in the game. Press **F6** again to stop.
5. **To record a macro:** choose **Macro** at the top of the app and press **F8**. Do in Roblox what you want to repeat, and press **F8** again. **F9** plays it.
6. **To fight a boss:** go to the gate of Han Bi-Ryeong, or into the arena. Choose **Boss** at the top of the app and press **F10**. See [Boss](#boss).

> [!TIP]
> Make one cheap pill first. That shows you whether the app works on your PC. Better pills have faster rings and are harder to time. See [Frame Rate and Ping](#frame-rate-and-ping).

The app is not signed, so Windows may show a warning when you open it for the first time.

> [!WARNING]
> **Some antivirus programs flag this app**, among them BitDefender. **Microsoft Defender flags 1.4.1** (`Trojan:Win32/Wacatac.C!ml`), but found nothing in [1.4.0](https://github.com/1alipede/Dao-Protector/releases/tag/v1.4.0), which is the same app without **All Tickets**. So Windows may block or delete the download. This looks like a false alarm. [Why, and what you can do](#why-antivirus-programs-flag-it).

## The Window

**Cultivation**, **Alchemy**, **Macro** and **Boss** at the top switch between the four parts. **Start** and **Stop** belong to the part that is open, and the others go on. The small light beside a name shows how that part is doing: no light is off, in color is running, and red needs a look.

### Themes

<img src="docs/themes.webp" alt="The six themes: Moon, Ink, Blade, Incense, Talisman and Lilies" width="100%">

<sub>The page Watch in all six themes, during Physique. Example numbers.</sub>

Open the gear and click one of the six small signs at **Theme**. The window fades over, and everything that runs goes on.

Each theme tells the same in its own way. For Cultivation it is warm for Physique and cold for Qi. After a gain it is full, and it drains until the alert goes out.

| Theme | For Cultivation | For Alchemy | For Macro | For Boss |
|---|---|---|---|---|
| **Moon** | The moon wanes, and goes dark when you stopped | A golden moon, with the closing ring and the fire in it | A black sun, whose edge fills with light | A dark giant before a violet moon. The moon wanes with its life |
| **Ink** | A circle of ink that gets shorter | The closing ring and the fire, painted | The circle is painted again as the rounds go on | A horned circle of ink. It gets shorter with its life |
| **Blade** | A sword slides back into its scabbard | A blade in the forge | A sword, and a second one that follows it | A great dark sword against yours. It cracks and goes out |
| **Incense** | A stick of incense burns down | A cauldron with a tall flame | A hanging coil burns once in each round | A demon of smoke, thinner with less life |
| **Talisman** | A paper talisman burns up from below | Red papers, with the closing ring and the fire | One white paper for each round | A demon mask on a seal that burns up |
| **Lilies** | Spider lilies drop their petals one by one | One golden lily, with the closing ring and the fire | Lilies open over dark water, round by round | A dark swordsman among black lilies that lose their petals |

| <img src="src/theme/icon-moon-256.png" width="72" alt="Icon of Moon"> | <img src="src/theme/icon-ink-256.png" width="72" alt="Icon of Ink"> | <img src="src/theme/icon-blade-256.png" width="72" alt="Icon of Blade"> | <img src="src/theme/icon-incense-256.png" width="72" alt="Icon of Incense"> | <img src="src/theme/icon-talisman-256.png" width="72" alt="Icon of Talisman"> | <img src="src/theme/icon-lilies-256.png" width="72" alt="Icon of Lilies"> |
|:---:|:---:|:---:|:---:|:---:|:---:|
| **Moon** | **Ink** | **Blade** | **Incense** | **Talisman** | **Lilies** |

**The icon** on the taskbar belongs to the theme. A green dot on it means that something runs. A red one means that something needs a look: your training stopped, Roblox is closed or disconnected, or a part stopped by itself.

Cultivation has the pages **Watch**, **Pills**, **Auto**, **Totals** and **Discord**. Alchemy has **Play**, **Pills**, **Log** and **Discord**. Macro has **Play** and **Macros**. Boss has **Fight**, **Skills** and **Discord**. A big button shows its key next to its name. Rest the mouse on the small **i** beside a function to read what it does. Buttons explain themselves when the mouse rests on them.

### Small Window

<img src="docs/small.png" alt="The small window during cultivation, alchemy and a macro" width="340">

The button next to minimize shrinks the window to a small bar. It shows what the open part does and has its **Start** and **Stop**, for a macro also **Record**. A click on the small picture goes to the next part. The same button makes the window large again. Everything that runs goes on.

If the bar stays on top of the game, keep it away from the places where a macro clicks. The macro waits while something covers them.

### Settings

The gear next to the pin opens the settings:

- **Performance Mode** turns off all animations. The window then changes only when there is something new to show, so it needs less power. The parts themselves work the same.
- **Theme** changes the whole look. See [Themes](#themes).
- **Anti AFK Clicks Every** sets the time between two clicks of Anti AFK.
- **Status Card Every** sets the time between two status cards.
- **Pause For** sets how long a pause lasts.
- **Log** switches the log of alchemy and the boss on or off.
- **Keys** holds the hotkeys of all parts. **Change** next to a key lets you choose another one. Alchemy, Macro and Boss can also share one key: then it works only for the part that is open, and it always stops what runs.
- **About** shows the version, opens this page on GitHub, and copies my Discord username.

## Cultivation

The app looks at the game about once a second. When it sees no gain for the time you choose at **Alert After**, from 15 to 300 seconds, it sends an alert. The last 5 looks must also show no gain, so on a busy PC the alert can come a few seconds later. To change the time, press **Stop** first.

Zoom in until you can easily read the gains yourself, and close the game's menus. The app reads the same picture that you see.

<img src="docs/pages.png" alt="The pages Watch, Auto and Totals" width="100%">

<sub>The pages Watch, Auto and Totals, with example numbers.</sub>

### Boost Signs

The line at the top of the **Watch** page shows the boosts for what you train, and your pill. A full sign is on, a red one is missing, and a gray one is not known yet. So you see at once why Auto Pills waits. The signs come from the last look at the boost list, which **Wait for Boosts**, the **Status Card** and the **Daily Card** take.

### Pause

Press **Pause** next to **Stop** when you want to play for a while. Until it is over, no alert goes out, nothing is taken or claimed, and nothing starts your training again. Only the click of Anti AFK still comes when the game was idle for too long, so that Roblox does not close it. **Resume** ends the pause earlier.

It also begins by itself when you walk with **W**, **A**, **S** or **D** in the game, and then counts from your last step. Afterwards the app goes back to your training if **Anti AFK** is on. Choose 1 to 15 minutes at **Pause For** in the settings.

### Alerts

<img src="docs/alerts.png" alt="Four of the alerts in Discord" width="100%">

<sub>Example numbers. You choose the picture of the webhook in Discord.</sub>

| Alert | When | Ping |
|---|---|:---:|
| **You Stopped Cultivating** | No gain for the time you chose | Yes |
| **Roblox Disconnected** | The game shows a disconnect message | Yes |
| **I Cannot See the Game** | Roblox is minimized | Yes |
| **Roblox Is Closed** | The game is not open | Yes |
| **Cultivating Again** | The gains are back | No |

While you stay stopped, it reminds you every 5 minutes, up to 3 times. Without a webhook link, or with **Alerts** switched off, the alert shows only in the window.

### Anti AFK

Off until you turn it on. Choose 1 to 18 minutes at **Anti AFK Clicks Every** in the settings.

- Against the idle kick it uses a **right-click**, because a left click could press a button in the game.
- The first click comes about a minute after it starts, because the app cannot know how long the game was idle before.
- The countdown starts over while you play, so it does not click then.
- When a click is due, it waits until you leave the mouse and keyboard alone for 2 seconds, for up to about 20 seconds. The switch counts that down, for example **WAITING 0:14**. After that it clicks anyway, and a key you press at that moment can go to the game.
- For the click, the game comes to the front for a moment. Then your window and mouse go back to where they were.
- **It also works while Roblox is minimized.** It opens the game, clicks once and minimizes it again, which takes about a second.
- After three tries that did not work, the switch says **CANNOT CLICK**, and the app tries again once a minute.
- It runs only while Cultivation is started.
- It cannot click in a game that is closed.

**When your training stops**, Anti AFK also goes back to it:

- It presses **Physique** or **Qi** in the toolbar, whichever you trained last. The slot does not matter, because the app finds the square by its picture. Keep it in the toolbar.
- It presses about 6 seconds after the last gain, and only a white square. A golden square trains already, and a press would stop it.
- It waits until you have not played for 15 seconds and leave the mouse and keyboard alone. To stop on purpose and stay away, switch Anti AFK off.
- If the gains do not come back, it tries again, 8 times at most.
- It does not press while alchemy is on, while a macro records or plays, or while Roblox is minimized.

> [!NOTE]
> Anti AFK does not need the game to be open on your screen, but the watch does. The app cannot read the gains while Roblox is minimized, so you get the alert **I Cannot See the Game**. To train, leave the game open behind your other windows.

### Status Card

A message in Discord that tells how your training goes, without a ping. Off until you turn on **Status Card** on the **Auto** page of Cultivation. Choose 5 to 180 minutes at **Status Card Every** in the settings.

<img src="docs/status.png" alt="The status card in Discord" width="440">

<sub>Example numbers.</sub>

| On the card | |
|---|---|
| **At the top** | What you train and the last gain, how long the watch runs, and how often the training stopped and started again |
| **Pills** | Refined Qi Pill, Refined Body Pill and others, each with its multiplier and time left, or **paused**, **ready to use** or **not active** |
| **Server Boosts** | 2x Qi and 2x Physique with their time left |
| **Admin Abuse** | What it boosts, and for how long |
| **Garden** | How many herbs grow and when they are ready, if **Herb Timer** is on |
| **Your stats** | A picture of your profile in the game |

- To read them, the app brings the game to the front for some seconds. It opens the list of your boosts and your profile, closes both, and puts your window and mouse back.
- It presses only the buttons that open and close these two pages. It never clicks inside the list, because a click on a pill would pause it.
- It starts only when you leave the mouse and keyboard alone and have not played for 10 seconds. **Move the mouse and it stops at once.** It tries again a minute later.
- The first card comes about a minute after you press **Start**.
- The game shows the button for its list only when you have more than five boosts. With fewer, the card says that the list could not be read.
- It waits while alchemy is on, and while a macro records or plays.
- The picture shows your name and stats to everyone who can read the channel.

### Auto Pills

Takes the Supreme pills out of your Medicine Pouch while you train. Off until you turn on **Auto Pills** on the **Pills** page of Cultivation. **It uses up your real pills.**

It goes in rounds, one for Qi and one for Physique:

1. **The weakest first.** It takes your Supreme pills with the lowest multiplier until at least 3 hours 20 minutes are on the clock.
2. **The strongest on top.** Then it takes one with the highest multiplier. The game holds 4 hours at most. If that pill does not fit yet, the app waits until it does, so no minute is lost.
3. **Let it run out.** It takes nothing more until the time is over. Then it begins again.

**The clock can jump down when a stronger pill goes on top.** The game counts the time of the weaker pill for less then: 1:05:46 of 7.75x become 0:54:48 of 9.1x. Nothing is lost, your training gets about the same out of it.

If all your pills have the same multiplier, it does the same with those.

The game refuses a pill that is weaker than the one that runs. The app leaves those out until the time is over.

- **Qi pills for Qi, Physique pills for Physique.** It looks at what you train right now, and takes nothing while you do not train.
- **Only Supreme,** unless you turn on **Lower Grades First**. It never takes pills for both Qi and Physique. It reads the grade of a pill before it takes one, and never goes near the buttons that buy something.
- **The other kind rests.** While you train Qi, a running Physique pill is paused, so its time is not lost, and the other way round. Switch your training, and about 20 seconds later the right one goes on and the other one is paused.
- **Pills for both are left alone,** such as the Fortune Pill, unless you turn on **Fortune Pill**.
- **When the Fortune Pill hides your pill.** The game works with your strongest pill of a kind only, and shows just that one. A paused Fortune Pill can stand there in place of a weak pill. The app then looks into the list of your boosts, which takes some seconds more.
- After each pill it reads the clock in the game. If the game did not take it, it stops and shows **Cannot Take**. Turn the switch off and on to try again.
- Beside the switch stands how long your pill still lasts, or **No Pills**, **Paused**, **Waiting**, **Cannot Read** or **Cannot Take**, or which boost is missing.
- For it the game comes to the front, usually for less than a minute. Like the status card it starts only when you leave the mouse and keyboard alone, and **stops at once when you move the mouse**. Roblox must not be minimized. If you pinned the app, it steps behind the game for that time and comes back on top.

<img src="docs/pillpage.png" alt="The Pills page with its switch, the four choices and the boosts that count" width="440">

**Four choices** stand below the switch. All are off at first, and you can combine them.

| Choice | What it does |
| --- | --- |
| **Sleep Mode** | Never takes a 10x pill, and adds nothing on top of a running one. It uses your next strongest pills instead. |
| **Lower Grades First** | Fills the time with your weakest pills, also those below Supreme. Then one or two of the strongest Supreme pills go on top. The weak ones stay in your pouch when there is no Supreme pill to go on top. |
| **Wait for Boosts** | Takes pills only while your boosts are on. When one ends, your pill is paused. When all are back, it goes on. |
| **Fortune Pill** | Lets a Fortune Pill that you already took run while no Qi or Physique pill runs, and pauses it again. It never takes a new one. |

For **Wait for Boosts** you choose which boosts count: **Server 2x** (of what you train), Heaven's **Blessing** (for what you train, or for both), **Mandate** of Heaven and Sect **Territory** (any percentage is enough).

- It reads the list of your boosts in the game: every 5 minutes while one is missing, otherwise when the next one runs out, or after half an hour at the latest.
- Beside the switch stands which boost is missing. Turn off the ones that you never have, or no pill is ever taken.
- The game has a button for that list only when you have more than five effects. If the list cannot be read, the app changes nothing and takes nothing, and shows **Cannot Read**.

With a webhook link you get a message each time it took or paused something, and a ping when no Supreme pill is left or when the game did not take one:

<img src="docs/autopills.png" alt="The messages of Auto Pills in Discord" width="100%">

<img src="docs/choices.png" alt="The messages when a boost is missing, when it is back, and when the Fortune Pill runs" width="100%">

<sub>Example numbers.</sub>

### Herb Timer

Tells you in Discord when the herbs in your garden are ready to harvest. Off until you turn on **Herb Timer** on the **Auto** page of Cultivation. It needs a webhook link.

<img src="docs/herbs.png" alt="The messages of the herb timer in Discord" width="100%">

<sub>Example numbers.</sub>

- About once an hour it opens the garden in the game, reads the time below each plot and closes it again. In between, the app counts down by itself.
- When herbs are ready, you get a message with a ping. Herbs that get ready within 5 minutes share one message.
- **It only looks.** It does not harvest, plant or water, and presses none of the plots.
- Beside the switch stands when the next herbs are ready, or **Harvest Now**, **Nothing Planted**, **Cannot Read** or **Waiting**.
- For it the game comes to the front for some seconds. Like the status card it starts only when you leave the mouse and keyboard alone, and **stops at once when you move the mouse**. Roblox must not be minimized, and Cultivation must be started.

### Claim Rewards

Claims the free **Daily** and **Playtime Rewards** of the game. Off until you turn on **Claim Rewards** on the **Auto** page of Cultivation.

- Soon after it starts, it claims the daily reward and every playtime reward that is ready. It comes back when you have played for 3 hours that day, because then the last one is ready.
- What is claimed is not looked at again until the game resets. That is one moment for all players, so it is a different hour in each time zone. The app works it out from the clock of your PC.
- The switch shows when it goes again, for example **NEXT IN 2:15**, or **ALL CLAIMED**. With a webhook link, a message tells you what you got.
- It presses only buttons that say **Claim** in the window **Rewards**. It never buys anything.
- For it the game comes to the front for some seconds. It starts only when you leave the mouse and keyboard alone, and **stops at once when you move the mouse**.

### Totals

The **Totals** page shows how long you trained on each of the last seven days, in the cold color for Qi and the warm one for Physique. On the left are the numbers of today. Rest the mouse on a bar to see another day.

**Daily Card** sends one message about the finished day soon after midnight, by the clock of your PC. If the app was closed then, it comes at the next start. To know what you gained, the app opens your stats in the game when you begin, every three hours, and shortly before midnight. It needs a webhook link.

The numbers are kept for 60 days in `totals.txt`, next to the app. They stay on your PC.

## Alchemy

| | Minigame Only | Repeat |
|---|---|---|
| **Starts the brew** | You | The app clicks **Refine again** and **Refine** |
| **Plays the rings and the fire** | Yes | Yes |
| **Taps the result away** | Yes | Yes |
| **Stops** | When you stop it | When you stop it, or by itself when **Refine again** is greyed out: you are out of herbs, or your inventory is full |

Repeat also stops at the breakthrough screen, because that choice is yours.

**Keep Roblox in front while you brew.** Alchemy plays only while the game is the active window. If you switch to another window, it waits until you come back, and a ring that closes in that time is a Miss.

While alchemy is on, the app moves your mouse into the circle, because the game needs it there.

### Pill Cards

<img src="docs/pills.png" alt="The Discord card during a run and after it, with the pills of each multiplier" width="100%">

<sub>Example numbers.</sub>

Each run gets one card in Discord. The app edits it after every pill, so your phone buzzes only for the first pill of a run. The card shows the pills of each multiplier, the share of Perfect rings, the running time and why the run stopped. A pill that could not be read is counted as **Not read**.

### Log

The **Log** page shows what alchemy does, with the newest line at the bottom:

<img src="docs/log.png" alt="The Log page with the lines of one brew" width="440">

<sub>Example numbers.</sub>

- **Rings:** the grade, how many milliseconds before the circle the app pressed Space, how many it had planned, and the speed of the ring. In the log, a speed of 2 means that the ring closes by twice the radius of the circle in a second.
- **Runs:** when alchemy started and stopped, and why. Also each brew, the fire, each pill, **Check View**, and whether the game is in front.
- **Errors:** for example a pill card that Discord did not take.

A switch in the settings turns the log on and off. It is on at first. Turn the mouse wheel to look back. **Copy** puts all lines on the clipboard.

The app keeps the last 500 lines, only in its memory and only until it closes. It writes them to no file and sends them to nobody. Webhook links, folders and your Windows user name are replaced with **(hidden)**, so you can share the lines when you ask for help.

## Macro

A macro repeats what you did in Roblox: the same keys and clicks, with the same timing.

<img src="docs/macro.png" alt="The Macro tab while a macro plays, and the settings" width="600">

<sub>Left: a macro plays. Right: the settings, behind the gear. Example numbers.</sub>

1. Press **F8** or **Record**, then play in Roblox. Press **F8** again to save. The recording gets a name such as **Macro 1**.
2. Choose how often to repeat it and how fast.
3. Press **F9** or **Start**. Press **F9** again to stop at any moment.

**It does not see the game.** It repeats your input blindly, so start from the same place, with the same camera and zoom, and best with the same window size. Something that moves or loads slower than before can make it miss.

> [!CAUTION]
> While you record, everything you type in Roblox is recorded too, also in its chat and on its login screen. Do not type a password or a private message then. Nothing from other windows is recorded.

- **Roblox has to be in front.** If you switch to another window, the macro lets go of all keys and waits. It goes on when you come back.
- **Clicks stay inside the game.** They are placed relative to the Roblox window, so you can move or resize it. If something covers the place of the next click, the macro waits.
- **It always lets go.** When a macro stops, no key and no button stays pressed.
- **One recording** can have 30 minutes, or 120,000 stored moves and keys. A recording without a key or click is not saved.
- **Never recorded:** the keys of this app, the Windows keys, and combinations that leave the game, such as Alt+Tab and Alt+F4.
- **Rename and delete** macros on the page **Macros**. Deleted ones go to the Recycle Bin.
- **Files:** each macro is a readable text file in the folder `macros` next to the app. Copy them there to keep or share them. Use only files from people you trust, because they press keys in your game.
- **Touchpads:** Windows may report some laptop touchpads like a program, and then their clicks may be missing from a recording. Use a mouse for those.

## Boss

<img src="docs/boss.png" alt="A boss fight in all six themes" width="100%">

<sub>Example numbers.</sub>

Go to the gate of a boss in the game, choose **Boss** at the top of the app and press **F10** or **Start**. The large word shows how much life the boss has, and during a skill check the key. Press **F10** again to stop.

- **Difficulty** is chosen at the gate, before the app goes in. The game keeps it, also for tickets. Inside of the arena it cannot be changed. **As in the Game** leaves it alone.
- **Lock On** clicks the middle mouse button whenever the boss is not locked. Turn it off if you want to turn the camera yourself.
- **Use Tickets** burns a Boss Summon Ticket when there is no boss. It uses up your real tickets, but after each Start no more than **Tickets at Most**. Choose 1 to 50, or **All Tickets** at the right end: then it goes on until none is left. Without it, the app waits until a boss is there.
- **Skills** holds up to four keys that are pressed again and again during a fight, at first **E** and **Q**. Click one, then press a letter or a number. **Backspace** leaves its place empty. W, A, S, D, Space and F cannot be chosen, because the game needs them.
- **Boss Cards**, on the **Discord** page, sends a card after every so many bosses and one more at the end. It holds the bosses you defeated, the tickets, the time and the pity from the Bestiary. **Card Every** sets how many bosses lie between two cards, from 1 to 50.
- **Reset** sets the kills and the skill checks in the window back to zero.
- **The window moves aside.** When it lies on the middle of the game, it slides to the edge at **Start**, because the camera has to turn there.
- **One skill check says "Don't move".** The app presses nothing then.

<img src="docs/bosscard.png" alt="The Discord card about five bosses" width="440">

<sub>Example numbers.</sub>

It was tried in the real game with Han Bi-Ryeong only.

## Tips and Fixes

The same tips are in the app: open the gear and press **Tips**.

### Tips for the Whole App

**Use it right**

- **Rest the mouse on the small i.** It tells what each function does.
- **Keep Roblox open, not minimized.** While you train it may lie behind other windows. The app cannot see a minimized game.
- **Use UI Scale 100% in the game.** From 80% to 120% works too, but 100% is the safest.

**If something does not work**

| What happens | What helps |
|---|---|
| **The app reads nothing** | Windows needs English for that. Add it under Settings > Time & language > Language. |
| **Everything comes twice** | Close Cultivation Watcher and Cauldron Keeper. This app does their work. |
| **No message in Discord** | Press Send a Test on a Discord page. If it fails, copy the webhook link again. |
| **A key does nothing** | Another program may use it, so choose another one. A key that parts share works only for the part that is open. |
| **The PC gets slow** | Turn on Performance Mode in the settings. |

### Tips for Cultivation

**Use it right**

- **Zoom in.** You should be able to read the gains yourself. From far away the app misses many.
- **Keep Qi and Physique in your toolbar.** When your training stops, Anti AFK presses the one that you trained last.
- **Leave the mouse alone.** Pills, herbs, rewards and cards begin only while you do not play. They stop when you move the mouse.
- **Press Pause when you want to play.** Walking pauses it too. After that it goes back to your training if Anti AFK is on.

**If something does not work**

| What happens | What helps |
|---|---|
| **Alerts while you train** | Zoom in and close the menus of the game, or choose a longer time at Alert After. |
| **Auto Pills takes nothing** | Read what stands beside its switch. It needs Supreme pills in your Medicine Pouch, and under Wait for Boosts only boosts that you really get. |
| **The boosts cannot be read** | The game has a button for its list only while you have more than five. |

### Tips for Alchemy

**Use it right**

- **Press Start first, then begin the pill.** Keep Roblox in front until the pill is done. A ring that closes while you are in another window is a Miss.
- **Make a cheap pill first.** The app learns your timing from the first rings, and keeps it until you close it.
- **Keep the game at an even 60 FPS.** Close heavy programs. A freeze right before a ring closes can cost it.
- **Keep the circle free.** No other window may lie on the rings, the fire bar or the result.

**If something does not work**

| What happens | What helps |
|---|---|
| **It does not see the brew** | Press Check View while the minigame is open, and use UI Scale 100%. |
| **Rings come out Good** | That is normal for the first ones and for high grades. Even frames and a stable connection help. |
| **Repeat stops by itself** | You are out of herbs, or your inventory is full. |

### Tips for Macro

**Use it right**

- **Start from the same place.** Use the same camera, zoom and window size as in the recording. A macro does not see the game.
- **Take your time while you record.** Wait a moment after each click, so that a menu that opens slowly does no harm.
- **Play it once before you repeat it.** Then you see at once whether it hits everything.
- **Type no password while you record.** Everything that you type in Roblox is recorded, also in its chat.

**If something does not work**

| What happens | What helps |
|---|---|
| **It clicks beside the button** | Make the game as large as it was, or record again. |
| **It only waits** | Roblox must be in front, and nothing may cover the place of the next click. |
| **Clicks are missing** | Some touchpads cannot be recorded. Use a mouse. |

### Tips for Boss

**Use it right**

- **Start at the gate or in the arena.** It goes in by itself. The way to the ticket is known only for Han Bi-Ryeong.
- **Choose your skills.** Put the keys of your attacks on the page Skills. They are pressed all the time.
- **Take a difficulty that you can win.** The app attacks and plays the skill checks, but it does not dodge.
- **Look at Tickets at Most.** It burns real Boss Summon Tickets, but never more than that after each Start. All the way right it uses all of them.
- **Hands off while it fights.** It needs your mouse and keys. Keep Roblox in front, and do not leave the chat open for typing.

**If something does not work**

| What happens | What helps |
|---|---|
| **It cannot find the ticket** | Nothing may cover the middle of the game. Or walk to the ticket yourself and press Start. |
| **The pity could not be read** | Do not touch the mouse while the Bestiary is open, and use UI Scale 100%. |
| **Another boss** | The app uses your skills, the lock and Skip there, but it does not know its skill checks. |

## Working Together

Start each part on its own. Cultivation can be on next to alchemy or next to a macro. Alchemy, a macro and a boss fight cannot run at the same time, because each needs your mouse and keys.

**While the boss part is on**, the watch pauses as it does for alchemy. Anti AFK does not click during a fight, but it does while the app only waits for a boss.

**While you record or play a macro**, Anti AFK does not click. If the macro waits for more than a minute because Roblox is not in front, Anti AFK clicks again, so that Roblox does not kick you. The watch goes on, so a macro that does not train can cause an alert.

| While alchemy is on | What happens |
|---|---|
| **The watch** | Pauses. You cannot cultivate and brew at once, so a missing gain sends no alert |
| **Roblox is closed or minimized** | You still get the alert |
| **Roblox loses its connection** | You still get the alert. The app checks for this about every 30 seconds, and less often during a brew, so it can take a few minutes |
| **Anti AFK** | Does not click while a brew is open. A click that is due waits until the brew is over. If Roblox is not in front for more than a minute, the brew counts as given up, and Anti AFK clicks again |

When alchemy stops, the time for the alert starts new. So if Repeat runs out of herbs while the watch is on and you do not go back to training, you get **You Stopped Cultivating** after the time you chose.

## Keys

| Key | What it does |
|:---:|---|
| **F6** | Alchemy: starts and stops alchemy, also from another window |
| **F7** | Check View: shows for 15 seconds what alchemy sees, and presses nothing |
| **F8** | Record Macro: starts and stops the recording of a macro |
| **F9** | Play Macro: starts and stops the chosen macro |
| **F10** | Boss: starts and stops the fight |

To change one, open **Settings** with the gear at the top, press **Change** and then the new key. While the app is open, other programs do not get these five keys. Roblox opens its developer console with F9, so choose another key for **Play Macro** if you need that. Keys that you need in the game, such as W, A, S, D and Space, cannot be chosen. Letters and numbers need Ctrl or Alt.

## Discord

One webhook link serves all parts. Cultivation, Alchemy and Boss each have a **Discord** page with it. A saved link shows only as **Connected**, and **Change** lets you paste another one. These switches decide what is sent:

- **Alerts** come from the watch. They can ping you.
- **Status Card** also comes from the watch. It never pings you, and works with **Alerts** off too.
- **Herb Timer** pings you when herbs are ready to harvest.
- **Claim Rewards** and the **Daily Card** never ping you.
- **Auto Pills** tells what it took. It pings you when no pill is left or when it could not take one.
- **Pill Cards** come from alchemy. They never ping you.
- **Boss Cards** come from the boss part. They never ping you.

### Create a Webhook

A webhook is a link that lets the app post messages in one Discord channel. You need a server where you have the **Manage Webhooks** permission. Your own server always works: press **+** in the server list, then **Create My Own**.

1. Make a **private channel** that only you can see. The alerts hold a picture of your game, and that includes its chat.
2. Point at the channel and press the gear, **Edit Channel**.
3. Open **Integrations**, then **Webhooks**.
4. Press **New Webhook**. Click the new webhook to open it, and change its picture if you like.
5. Press **Copy Webhook URL**.
6. Paste it into **Webhook** in the app and press **Send a Test**. A test message appears in your channel. From Cultivation it is an alert with a picture of your game, and from Alchemy or Boss a small card. In Alchemy, the button is in the place of **Check View** while the **Discord** page is open.

> [!CAUTION]
> Keep the link secret. Anyone who has it can post in your channel. If it leaks, delete the webhook in the same place and create a new one.

### Get Your Discord ID

The ID is a long number. With it, the alerts can ping you. Your user name does not work here.

1. In Discord, open **User Settings**, then **Advanced**, and turn on **Developer Mode**.
2. Right-click your own name in a chat or in the member list and choose **Copy User ID**.
3. Paste it into **ID to Ping** in the app.

## How It Works

```mermaid
flowchart LR
    A[Picture of the game] --> B{Alchemy on?}
    B -->|no| C[Read the gains]
    C -->|none for too long| D[Alert in Discord]
    B -->|yes| E{What is on screen?}
    E -->|closing ring| F[Predict when it meets the circle, press Space]
    E -->|fire bar| G[Hold or release Space]
    E -->|result| H[Read the pill]
    H --> I[Pill card in Discord]
```

**Cultivation:** the app takes a picture of the game window with **Windows Graphics Capture** and reads it with the **OCR that is built into Windows**. It looks for the small icon next to each gain, cuts out that line, cleans it and reads it several times until two readings agree. Without an icon in sight, it reads the whole area with several color filters. Two readings within 10 seconds count as a gain, so a single mistake does not matter.

**Alchemy:** the app measures the closing ring several times, calculates when it will meet the circle, and presses Space shortly before that. How long before depends on the speed of the ring, and the app corrects it from the words Perfect and Good that it reads. It sends normal key presses, mouse moves and clicks.

**Macro:** the app listens to the keyboard and mouse with **Raw Input** from Windows. It does that only while you record and Roblox is in front, and switches it off for every other window. It plays the macro with normal key presses, mouse moves and clicks, and checks before each one that Roblox is in front.

## Frame Rate and Ping

This is about alchemy. The timing decides between Perfect, Good and Miss. It was made on **one PC, at a cap of 60 FPS**, and your results can differ. They depend on:

- **The speed of the ring.** The rings of better pills close faster and are harder to time.
- **Your frame rate.** The app sees a new position of the ring only when the game draws a new frame. A low or uneven frame rate makes the prediction less exact, and a freeze right before the press can cost a ring.
- **Your ping, maybe.** Its effect was not measured.

| Grade of the pill | Speed of the ring | The app aims to press |
|---|---|---|
| **Heaven and Spirit** | About 155 to 165 pixels a second | 135 ms before the ring meets the circle |
| **Primordial** | About 185 pixels a second | About 110 ms before, as a starting point |
| **Supreme** | About 200 pixels a second | About 105 ms before, as a starting point |

The speeds belong to a game window of 1920x1008.

**The app corrects itself.** After each ring it reads the word Perfect or Good, and moves its timing a little if needed. It keeps what it learned until you close it. There is no timing setting that you can change yourself, and the first rings may be Good while it learns. The [Log](#log) shows the milliseconds of each ring.

For the best result:

1. Press **F6** first, then start the pill.
2. Keep Roblox in front for the whole brew.
3. Keep the game at a stable frame rate near 60 FPS.
4. Close heavy programs and use a stable connection.
5. Try **F7** and one cheap pill before you use good herbs.

## Privacy and Safety

- **It does not touch the game's memory.** It does not read or change it, and it injects nothing.
- **Pictures are not saved.** They stay in the memory of your PC. One leaves it only with an alert, a status card or a test, and only to your own webhook.
- **Keys are recorded only when you ask for it.** That happens only during a recording, and only while Roblox is in front. Macros stay on your PC. For the pause while you walk, the app checks whether **W**, **A**, **S** or **D** is held down in Roblox while Cultivation runs. It keeps nothing of that.
- **The log stays in memory.** It is gone when the app closes, unless you copy it.
- **Your webhook link is encrypted** in `settings.txt`, next to the app, for your Windows account. Never share that file.
- **No tracking.** The app contacts nothing but your own Discord webhook.

## Why Antivirus Programs Flag It

On VirusTotal, 11 of 69 engines flag version **1.4.1**. The other 58 detected nothing, including Kaspersky, ESET, Malwarebytes, Avast and Sophos. Scanned on December 28, 2026.

| Engine | Label |
|---|---|
| BitDefender, ALYac, eScan, GData, VIPRE | `IL:Trojan.MSILZilla.277366` |
| Emsisoft | `IL:Trojan.MSILZilla.277366 (B)` |
| Arcabit | `IL:Trojan.MSILZilla.D43B76` |
| CTX | `Exe.trojan.msilzilla` |
| Microsoft | `Trojan:Win32/Wacatac.C!ml` |
| SecureAge | `Malicious` |
| Trapmine | `Malicious.moderate.ml.score` |

Version 1.4.0 was flagged by 10 of 69 on the same day, without Microsoft. Only the ticket limit changed between the two. Version 1.3.0 Beta was flagged by 11 of 70 on December 28, 2026, with Microsoft. Version 1.2.1 Beta was flagged by 10 of 67 on December 27, 2026, without Microsoft. Version 1.1.0 was flagged by 10 of 68 on December 25, 2026, with Microsoft.

**Why this looks like a false alarm**

- Eight of the eleven give almost the same label. Several of these programs use the engine of BitDefender, so this is mostly one opinion that is counted many times.
- The `ml` in the labels of Microsoft and Trapmine stands for machine learning: a model rated the file as suspicious. It is not a match with a known virus.
- `MSIL` is the kind of code that every C# program is made of. The label names a broad family, not something that this app does.
- The app is new and not signed. It also takes pictures of a window, sends them to Discord, presses keys and clicks, and records them for a macro. Harmful programs do such things too. Here they are the features of the app, and they only do what this page describes.

### What VirusTotal Lists Under Behavior

The [Behavior](https://www.virustotal.com/gui/file/9179135c7160ece21dd42d306ac3cac3d61b72e0e9d5fa45f88829af8ca4a1b1/behavior) page lists what a program is able to do, and describes it as if every program were harmful. On December 28, 2026, the entries for 1.3.0 Beta had the levels "info", "low" and "medium", none higher. This is what the ones that sound bad mean here:

| VirusTotal says | What it is in this app |
|---|---|
| **Keylogging, Input Capture**, register raw input devices | The macro recorder and the hotkeys. Keys are recorded only after you press **Record** or its key, and only while Roblox is in front. A macro stays in the `macros` folder on your PC and is never sent. "Log keystrokes via polling" is how the app sees that you walk with **W**, **A**, **S** or **D**, or that you use the mouse and keyboard, so that it waits. |
| **Send Data, HTTP Communication, C2 Communication** | The alerts, status cards and pill cards, sent to your own Discord webhook. Without a webhook link the app sends nothing. |
| **Encrypt Data** (DPAPI), **Base64** | Your webhook link is stored encrypted in `settings.txt`. |
| **Obfuscated Files** | The same Base64. The code is not hidden or packed. |
| **Application Window and Process Discovery** | The app looks for the window of Roblox. |
| **System Owner/User Discovery, Account Discovery** | It reads your Windows name only to blank it out in its own log. |
| **Create Process** | The **GitHub** button opens this page in your browser. |
| **Clipboard Modification** | The buttons that copy the log and my Discord username. |
| **Create, Read, Write, Move and Delete File** | Your settings, your saved macros, the totals of each day and what is claimed. |
| **Hide graphical window** | Anti AFK opens a minimized Roblox and minimizes it again. |
| **Analysis Tool Discovery** | A match with some text in the file. The app does not look for such tools. |
| **Process Injection, Impair Defenses, WMI, Sandbox Evasion**, most of the "medium" entries | The entries mostly say that code runs from "dynamically allocated memory". Every .NET program does that: .NET turns the program into machine code in memory while it runs. The app has no code that writes into other programs, uses WMI, or changes Windows security or antivirus settings. |
| **Creates a process in a suspended state** | One sandbox saw this, and I do not know why. The app starts another program only when you press **GitHub**: your browser. |
| **Data Destruction, Permission Groups Discovery** | Many questions to Windows about the rights of the user. The app has no code for that, so it probably comes from .NET. The only files it deletes are its own temporary ones. |
| **Masquerading, Subvert Trust Controls** | The file has no valid signature, because the app is not signed. |

VirusTotal found no network traffic, no dropped files and no matches with its attack rules (IDS and Sigma). That says little, because the game does not run there.

**Is it safe?** Yes, for what this page describes. The app has no code that steals passwords or files, reads the memory of other programs, installs itself or starts with Windows. You do not have to take my word for it: everything is in the source.

**What you can do**

- **Check it.** The full source is in this repository, and you can [build the app yourself](#build-from-source).
- **Do not turn your antivirus off for it.** If you are not sure, do not use the app.

Only files with these SHA-256 values are the original:

| Version | SHA-256 | Report |
|---|---|---|
| **1.4.1** | `84ae0c6158d8261f13803b1b98382df75bdac7d15d205421bcd94a61ebb94637` | [VirusTotal](https://www.virustotal.com/gui/file/84ae0c6158d8261f13803b1b98382df75bdac7d15d205421bcd94a61ebb94637) |
| **1.4.0** | `9b0aa98cbca453ceb6a80b796353c2bfedc20973498a1a7fcdffb46dcd72423f` | [VirusTotal](https://www.virustotal.com/gui/file/9b0aa98cbca453ceb6a80b796353c2bfedc20973498a1a7fcdffb46dcd72423f) |
| **1.3.0 Beta** | `9179135c7160ece21dd42d306ac3cac3d61b72e0e9d5fa45f88829af8ca4a1b1` | [VirusTotal](https://www.virustotal.com/gui/file/9179135c7160ece21dd42d306ac3cac3d61b72e0e9d5fa45f88829af8ca4a1b1) |
| **1.2.1 Beta** | `ae68d5e07d09f382ca24481c7e93c1d6beaa65bb101c80a76e2332cdf2d4d3ce` | [VirusTotal](https://www.virustotal.com/gui/file/ae68d5e07d09f382ca24481c7e93c1d6beaa65bb101c80a76e2332cdf2d4d3ce) |
| **1.2.0 Beta** | `b7615253b546724e71a2d7a70d616b513d26de6f229fdd202b9a74cc883aea75` | [VirusTotal](https://www.virustotal.com/gui/file/b7615253b546724e71a2d7a70d616b513d26de6f229fdd202b9a74cc883aea75) |
| **1.1.2 Beta** | `bc4ca9a3722db92e471a8de4c995cf812bc284a011494bc0637d44da8244567b` | [VirusTotal](https://www.virustotal.com/gui/file/bc4ca9a3722db92e471a8de4c995cf812bc284a011494bc0637d44da8244567b) |
| **1.1.1 Beta** | `e57dd638c38ce0818044044a69387b78104df1638875d4a769ce5fbe1bf0d366` | [VirusTotal](https://www.virustotal.com/gui/file/e57dd638c38ce0818044044a69387b78104df1638875d4a769ce5fbe1bf0d366) |
| **1.1.0** | `dd2c93967c7040ed2e19ceeb0a63cc6f921551be4a87b0805e94adcaeb1a9ffa` | [VirusTotal](https://www.virustotal.com/gui/file/dd2c93967c7040ed2e19ceeb0a63cc6f921551be4a87b0805e94adcaeb1a9ffa) |

## Good to Know

- **Close Cultivation Watcher and Cauldron Keeper** before you start this app. Otherwise there are double alerts and double key presses.
- Tested only on Windows 11.
- Windows needs English to read the text of the game. If it is missing, add it under **Settings > Time & language > Language**.
- The **UI Scale** of the game can be anything from **80% to 120%**, and **Dialogue Text Size** any value. Below 80% the letters get so small that the app can leave out boosts, and Auto Pills then rests when it cannot read the whole list. For alchemy, 100% is the safest.
- For alchemy, keep the rings, the fire bar and the result free of other windows. That part sees only what is on the screen.
- An open menu or a boss fight with bright effects can hide the gains and cause an alert. What the app itself has opened, it closes again.
- With the camera far away the letters are tiny, and the app misses many of the gains.
- A gain, or the name or multiplier of a pill, can be wrong or missing, because it is read from a picture.
- The pill counts start over with each run.
- **Alt** locks the mouse in the game, also when you leave it with Alt+Tab. Then no button there can be pressed, so the app presses **Alt** once to free the mouse before it does something in the game.

## Fonts

The letters of the themes are made from free fonts under the [SIL Open Font License](licenses/OFL.txt): Marcellus and Philosopher (Moon), Yuji Syuku, Yuji Boku and Yuji Mai (Ink), Grenze (Blade), Cormorant Garamond (Incense), Kaisei Tokumin (Talisman) and Playfair Display (Lilies). They are cut down to the letters that the app needs, some are mixed or a little closer together, and they have names of their own. [Who made them](licenses/FONTS.md).

## Build from Source

Nothing to install. The script uses the C# compiler that comes with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

| Path | What it is |
|---|---|
| `src/Main.cs` | The start of the app |
| `src/Window.cs` | The window: what happens |
| `src/Window.Draw.cs`, `src/Ink.cs`, `src/Art.cs` | The window: how it is drawn, its colors and letters |
| `src/look/` | The themes, one file for each. `Look.cs` says what a theme has to bring |
| `src/theme/` | The pictures, letters and icons of the themes |
| `src/Info.cs` | The small **i** beside each function, and its bubble |
| `src/Window.Small.cs`, `src/Glide.cs` | The small window, and the soft transitions |
| `src/Glyph.cs` | The signs on the buttons **Cultivation**, **Alchemy** and **Macro** |
| `src/Emblem.cs`, `src/icon.ico` | The icon of each theme with its dot, and the icon of the file |
| `src/Discord.cs` | The pill card |
| `src/Shared.cs` | What the window, alchemy and the macros tell each other |
| `src/Player.cs` | Alchemy: decides when to press, hold and click |
| `src/Vision.cs`, `src/Read.cs` | Alchemy: finds the rings and the fire bar, and reads the text |
| `src/Timing.cs` | Alchemy: how long before the meeting to press |
| `src/Input.cs` | Alchemy: takes the pictures, and sends the keys, mouse moves and clicks |
| `src/macro/Macro.cs`, `src/macro/Shelf.cs`, `src/macro/Track.cs` | Macro: the part as a whole, the saved files, and what is in one |
| `src/macro/RawListener.cs`, `src/macro/Recorder.cs` | Macro: listens during a recording, and decides what gets in |
| `src/macro/Performer.cs`, `src/macro/Stage.cs` | Macro: plays, and sends the keys, mouse moves and clicks |
| `src/watch/Core.cs` | Cultivation: what counts as a gain, when to alert, when to click |
| `src/watch/Watcher.cs`, `src/watch/Runner.cs` | Cultivation: the watch itself and its alerts |
| `src/watch/IWatcher.cs` | What the window and the watch tell each other |
| `src/watch/Screen.cs` | Cultivation: takes and reads the pictures |
| `src/watch/Toolbar.cs` | Cultivation: finds Physique and Qi in the toolbar |
| `src/watch/Mouse.cs` | The clicks of Anti AFK, the status card, Auto Pills, the herb timer and the rewards |
| `src/watch/Trip.cs` | The way through the menus of the game for the status card |
| `src/watch/Pills.cs` | Which pill comes next, and when |
| `src/watch/Pouch.cs`, `src/watch/PillReader.cs` | The way to the pill page of the game, and what it says |
| `src/watch/GardenReader.cs` | What the garden page of the game says |
| `src/watch/Notices.cs` | The messages about pills and herbs, and the clock of the herb timer |
| `src/watch/Boosts.cs` | Reads the list of boosts |
| `src/watch/Report.cs`, `src/watch/ReportCard.cs` | When a status card is due, and what it says |
| `src/watch/Rewards.cs`, `src/watch/RewardTrip.cs` | When rewards can be claimed, and the way to them in the game |
| `src/watch/Totals.cs`, `src/watch/TotalsCard.cs` | The totals of each day, and their card |
| `src/watch/ProfileReader.cs`, `src/watch/Study.cs` | Reads Qi and Physique from the stats, and when |
| `src/watch/Pause.cs`, `src/Week.cs` | The pause and the boost signs, and the bars of the last seven days |
| `test/toolbar/`, `test/snow/` | Pictures of the toolbar and of gains on snow, for the tests |
| `test/water/` | Pictures of hard grounds, such as water and ice, for the tests |
| `docs/make.py` | Makes the pictures on this page (needs Python, Pillow and NumPy, and the pictures from the tests) |

<details>
<summary><b>Run the tests</b></summary>

<br>

Run these in the Command Prompt, from the folder of the project. The pipes do not work in Windows PowerShell 5.

```bat
for %t in (Player Watch Macro Window Emblem Reward Totals) do powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Main %tTest -Out test/%tTest.exe -Add test/%tTest.cs
test\PlayerTest.exe
test\WatchTest.exe
test\MacroTest.exe
test\WindowTest.exe
test\EmblemTest.exe
test\RewardTest.exe
test\TotalsTest.exe
```

`WatchTest.exe` alone checks only the rules. In Git Bash, `bash test/watch.sh` builds it and runs all its parts at once, with pretend games. The pictures of the menus of the game are private and not part of this repository, so the parts about boosts, pills, the garden and the status card fail without them.

The replay tests of alchemy need Python with NumPy and OpenCV:

```bat
python test\feed.py stills  | test\PlayerTest.exe stills
python test\feed.py samples | test\PlayerTest.exe samples
python test\feed.py video 1 | test\PlayerTest.exe replay
python test\feed.py video 2 | test\PlayerTest.exe replay
```

Their pictures and videos are private and not part of this repository. Without them, these tests are skipped. The environment variable `ALCHEMY_MACRO` sets the folder of the pictures, and the videos are read from `Videos\Roblox`.

</details>

---

<div align="center">
<sub>Questions or a bug? Find me on Discord: <b>loaf</b> (username <code>alipede</code>)</sub>

<sub>A fan project. Not affiliated with Roblox or Tale of Cultivation.</sub>
</div>
