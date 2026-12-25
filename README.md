<div align="center">

<img src="docs/banner.png" alt="Dao Protector" width="100%">

**Stands guard while you play Tale of Cultivation: it watches your training, plays the alchemy minigame, and repeats what you record.**

![Windows](https://img.shields.io/badge/Windows-11-3CE2A4?style=flat-square&labelColor=090D0E)
![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204-FFD262?style=flat-square&labelColor=090D0E)
![Dependencies](https://img.shields.io/badge/dependencies-none-EAF2EE?style=flat-square&labelColor=090D0E)

[**Download**](https://github.com/1alipede/Dao-Protector/releases/latest) · [Quick Start](#quick-start) · [Cultivation](#cultivation) · [Alchemy](#alchemy) · [Macro](#macro) · [Working Together](#working-together) · [Discord](#discord) · [Frame Rate and Ping](#frame-rate-and-ping) · [Privacy](#privacy-and-safety) · [Build](#build-from-source)

<img src="docs/preview.gif" alt="The window while it watches the training and plays a brew" width="352">

<sub>The numbers in all pictures on this page are examples, not results.</sub>

</div>

A **Dao Protector** (护道者) is the one who stands guard while someone else cultivates. This app combines [Cultivation Watcher](https://github.com/1alipede/Cultivation-Watcher) and [Cauldron Keeper](https://github.com/1alipede/Cauldron-Keeper) in one window, and adds a macro recorder.

> [!WARNING]
> Roblox or the game may not allow macros or automatic clicking. Check the rules first. You use this at your own risk.

## Features

### For Cultivation

| | |
|---|---|
| **Qi and Physique** | Reads the gains that float above your character |
| **In the background** | Works while other windows cover the game, as long as it is not minimized |
| **Discord alerts** | A ping with a picture of your game when your gains stop, or when Roblox is minimized, closed or disconnected |
| **Anti AFK** | An optional right-click before the 20-minute idle kick, also while Roblox is minimized |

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

### For All

| | |
|---|---|
| **Work together** | Alchemy pauses the watch, and Anti AFK does not click into a brew or a running macro |
| **Small window** | Shrinks the app to a small bar with the buttons and the status |
| **Performance Mode** | Turns off all animations to save power |
| **Living emblem** | Shows in the window and on the taskbar what happens |
| **Stay on top** | Pins the window above all others |

## Quick Start

> [!IMPORTANT]
> Close Cultivation Watcher and Cauldron Keeper first. If one of them runs next to this app, you get double alerts and double key presses.

1. [**Download the app**](https://github.com/1alipede/Dao-Protector/releases/latest) and put it in a folder of its own. There is nothing to install.
2. For messages on your phone, [create a webhook](#create-a-webhook) in Discord and paste its link into **Webhook Link** on the **Discord** page. To be pinged, also enter [your Discord ID](#get-your-discord-id) into **ID to Ping**.
3. **To watch your training:** start Roblox and begin to train. Choose **Cultivation** at the top of the app and press **Start**.
4. **To brew:** go to the cauldron. Choose **Alchemy** at the top of the app, then **Minigame Only** or **Repeat**. Press **F6** or **Start**, then start the brew in the game. Press **F6** again to stop.
5. **To record a macro:** choose **Macro** at the top of the app and press **F8**. Do in Roblox what you want to repeat, and press **F8** again. **F9** plays it.

> [!TIP]
> Make one cheap pill first. That shows you whether the app works on your PC. Better pills have faster rings and are harder to time. See [Frame Rate and Ping](#frame-rate-and-ping).

The app is not signed, so Windows may show a warning when you open it for the first time.

> [!WARNING]
> **Some antivirus programs flag version 1.1.0**, among them Microsoft Defender (`Trojan:Win32/Wacatac.C!ml`) and BitDefender. So Windows may block or delete the download. This looks like a false alarm. [Why, and what you can do](#why-antivirus-programs-flag-it).

## The Window

**Cultivation**, **Alchemy** and **Macro** at the top switch between the three parts. **Start** and **Stop** belong to the part that is open, and the others go on. The sign on each of the three buttons shows how it is doing: gray is off, in color is running, and red needs a look.

| Ring | For Cultivation | For Alchemy |
|---|---|---|
| **Blue** | Watches for Qi. The ring is full after a gain and drains until the alert goes out | |
| **Orange** | The same for Physique | Waits for the game, or stopped by itself |
| **Jade** | Pauses while alchemy is on | Looks for a brew, or plays the fire |
| **Gold** | Roblox is minimized | Plays a ring, or shows the result |
| **Red** | You stopped, or Roblox closed or disconnected | |

The bars below the ring show the newest look or the newest grade on the right. For Cultivation, a high bar is a look with a gain. For Alchemy, gold is Perfect, green is Good and red is a Miss. For a macro, each bar is one round, or shows how much you do while you record.

On the **Macro** tab the ring is violet. It shows how far the macro is, or the time of the recording.

While Cultivation watches, energy in the color of the ring turns inside it: blue for Qi, orange for Physique.

Cultivation has the pages **Watch** and **Discord**. Alchemy has **Play**, **Pills**, **Log** and **Discord**. Macro has **Play** and **Macros**. A big button shows its key next to its name. Rest the mouse on a button, a switch or a slider to read what it does.

### Small Window

<img src="docs/small.png" alt="The small window during cultivation, alchemy and a macro" width="340">

The button next to minimize shrinks the window to a small bar. It shows what the open part does and has its **Start** and **Stop**, for a macro also **Record**. A click on the small ring goes to the next part. The same button makes the window large again. Everything that runs goes on.

If the bar stays on top of the game, keep it away from the places where a macro clicks. The macro waits while something covers them.

### Settings

The gear next to the pin opens the settings:

- **Performance Mode** turns off all animations. The window then changes only when there is something new to show, so it needs less power. The parts themselves work the same.
- **Anti AFK Clicks Every** sets the time between two clicks of Anti AFK.
- **Log** switches the log of alchemy on or off.
- **Change** next to a key lets you choose another one.
- **About** shows the version, opens this page on GitHub, and copies my Discord username.

### The Emblem

The golden shield holds a living eye, with a flame on top. The eye stands for cultivation and the flame for alchemy, in the window and on the taskbar. When both are off, the shield is dull.

| <img src="docs/emblem/eye-asleep.png" width="72" alt="Closed eye"> | <img src="docs/emblem/eye-watching.png" width="72" alt="Open eye"> | <img src="docs/emblem/eye-alarm.png" width="72" alt="Red eye"> | <img src="docs/emblem/eye-blind.png" width="72" alt="Amber eye"> |
|:---:|:---:|:---:|:---:|
| **Closed** | **Blue and Orange** | **Red** | **Amber, Half Closed** |
| Not started | Watches, blinks and looks around | You stopped, or Roblox closed or disconnected | Roblox is minimized |

| <img src="docs/emblem/flame-warm.png" width="72" alt="Small jade flame"> | <img src="docs/emblem/flame-hot.png" width="72" alt="Large jade flame"> | <img src="docs/emblem/flame-gold.png" width="72" alt="Golden flame"> | <img src="docs/emblem/flame-halted.png" width="72" alt="Red flame"> |
|:---:|:---:|:---:|:---:|
| **Jade** | **Large Jade** | **Gold** | **Red** |
| Looks for a brew, or shows the result | The fire | The rings | Stopped by itself, or waits for the game |

## Cultivation

The app looks at the game about once a second. When it sees no gain for the time you choose at **Alert After**, from 15 to 300 seconds, it sends an alert. The last 5 looks must also show no gain, so on a busy PC the alert can come a few seconds later. To change the time, press **Stop** first.

Zoom in until you can easily read the gains yourself, and close the game's menus. The app reads the same picture that you see.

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

- It uses a **right-click**, because a left click could press a button in the game.
- The first click comes about a minute after it starts, because the app cannot know how long the game was idle before.
- The countdown starts over while you play, so it does not click then.
- When a click is due, it waits until you leave the mouse and keyboard alone for 2 seconds, for up to about 20 seconds. The switch counts that down, for example **WAITING 0:14**. After that it clicks anyway, and a key you press at that moment can go to the game.
- For the click, the game comes to the front for a moment. Then your window and mouse go back to where they were.
- **It also works while Roblox is minimized.** It opens the game, clicks once and minimizes it again, which takes about a second.
- After three tries that did not work, the switch says **CANNOT CLICK**, and the app tries again once a minute.
- It runs only while Cultivation is started.
- It cannot click in a game that is closed.

> [!NOTE]
> Anti AFK does not need the game to be open on your screen, but the watch does. The app cannot read the gains while Roblox is minimized, so you get the alert **I Cannot See the Game**. To train, leave the game open behind your other windows.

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

## Working Together

Start each part on its own. Cultivation can be on next to alchemy or next to a macro. Alchemy and a macro cannot run at the same time, because both need your mouse and keys.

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
| **F6** | Start / Stop: starts and stops alchemy, also from another window |
| **F7** | Check View: shows for 15 seconds what alchemy sees, and presses nothing |
| **F8** | Record: starts and stops the recording of a macro |
| **F9** | Play: starts and stops the chosen macro |

To change one, open **Settings** with the gear at the top, press **Change** and then the new key. While the app is open, other programs do not get these four keys. Roblox opens its developer console with F9, so choose another key for **Play** if you need that. Keys that you need in the game, such as W, A, S, D and Space, cannot be chosen. Letters and numbers need Ctrl or Alt.

## Discord

One webhook link serves both parts. Each part has the same **Discord** page. A saved link shows only as **Connected**, and **Change** lets you paste another one. Two switches decide what is sent:

- **Alerts** come from the watch. They can ping you.
- **Pill Cards** come from alchemy. They never ping you.

### Create a Webhook

A webhook is a link that lets the app post messages in one Discord channel. You need a server where you have the **Manage Webhooks** permission. Your own server always works: press **+** in the server list, then **Create My Own**.

1. Make a **private channel** that only you can see. The alerts hold a picture of your game, and that includes its chat.
2. Point at the channel and press the gear, **Edit Channel**.
3. Open **Integrations**, then **Webhooks**.
4. Press **New Webhook**. Click the new webhook to open it, and change its picture if you like.
5. Press **Copy Webhook URL**.
6. Paste it into **Webhook Link** in the app and press **Send a Test**. A test message appears in your channel. From Cultivation it is an alert with a picture of your game, and from Alchemy a small pill card. In Alchemy, the button is in the place of **Check View** while the **Discord** page is open.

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
| **Supreme** | About 200 pixels a second | About 115 ms before, as a starting point |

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
- **Pictures are not saved.** They stay in the memory of your PC. One leaves it only with an alert or a test, and only to your own webhook.
- **Keys are recorded only when you ask for it.** The app listens to your keyboard and mouse only during a recording, and only while Roblox is in front. Macros stay on your PC.
- **The log stays in memory.** It is gone when the app closes, unless you copy it.
- **Your webhook link is encrypted** in `settings.txt`, next to the app, for your Windows account. Never share that file.
- **No tracking.** The app contacts nothing but your own Discord webhook.

## Why Antivirus Programs Flag It

On VirusTotal, 10 of 68 engines flag version 1.1.0. The other 58 detected nothing, including Kaspersky, ESET, Malwarebytes, Avast and Sophos. Scanned on December 25, 2026.

| Engine | Label |
|---|---|
| BitDefender, ALYac, eScan, GData, VIPRE | `IL:Trojan.MSILZilla.277366` |
| Emsisoft | `IL:Trojan.MSILZilla.277366 (B)` |
| Arcabit | `IL:Trojan.MSILZilla.D43B76` |
| CTX | `Exe.trojan.msilzilla` |
| Microsoft | `Trojan:Win32/Wacatac.C!ml` |
| SecureAge | `Malicious` |

**Why this looks like a false alarm**

- Eight of the ten give almost the same label. Several of these programs use the engine of BitDefender, so this is mostly one opinion that is counted many times.
- The `!ml` in the label of Microsoft stands for machine learning: a model rated the file as suspicious. It is not a match with a known virus.
- `MSIL` is the kind of code that every C# program is made of. The label names a broad family, not something that this app does.
- The app is new and not signed. It also takes pictures of a window, sends them to Discord, presses keys and clicks, and records them for a macro. Harmful programs do such things too. Here they are the features of the app, and they only do what this page describes.

### What VirusTotal Lists Under Behavior

The [Behavior](https://www.virustotal.com/gui/file/dd2c93967c7040ed2e19ceeb0a63cc6f921551be4a87b0805e94adcaeb1a9ffa/behavior) page lists what a program is able to do, and describes it as if every program were harmful. All 18 entries have the lowest level, "info". This is what the ones that sound bad mean here:

| VirusTotal says | What it is in this app |
|---|---|
| **Keylogging, Input Capture**, register raw input devices | The macro recorder and the hotkeys. Keys are recorded only after you press **Record** or its key, and only while Roblox is in front. A macro stays in the `macros` folder on your PC and is never sent. |
| **Send Data, HTTP Communication, C2 Communication** | The alerts and pill cards, sent to your own Discord webhook. Without a webhook link the app sends nothing. |
| **Encrypt Data** (DPAPI), **Base64** | Your webhook link is stored encrypted in `settings.txt`. |
| **Obfuscated Files** | The same Base64. The code is not hidden or packed. |
| **Application Window and Process Discovery** | The app looks for the window of Roblox. |
| **System Owner/User Discovery, Account Discovery** | It reads your Windows name only to blank it out in its own log. |
| **Create Process** | The **GitHub** button opens this page in your browser. |
| **Clipboard Modification** | The buttons that copy the log and my Discord username. |
| **Create, Read, Write, Move and Delete File** | Your settings and your saved macros. |
| **Hide graphical window** | Anti AFK opens a minimized Roblox and minimizes it again. |
| **Analysis Tool Discovery** | A match with some text in the file. The app does not look for such tools. |

VirusTotal found no network traffic, no dropped files and no matches with its attack rules (IDS and Sigma). That says little, because the app closed with an error in the one sandbox that had finished on December 25, 2026.

**Is it safe?** Yes, for what this page describes. The app has no code that steals passwords or files, reads the memory of other programs, installs itself or starts with Windows. You do not have to take my word for it: everything is in the source.

**What you can do**

- **Check it.** The full source is in this repository, and you can [build the app yourself](#build-from-source).
- **Do not turn your antivirus off for it.** If you are not sure, do not use the app.

[Full report for version 1.1.0](https://www.virustotal.com/gui/file/dd2c93967c7040ed2e19ceeb0a63cc6f921551be4a87b0805e94adcaeb1a9ffa). Only a file with this SHA-256 is the original:

`dd2c93967c7040ed2e19ceeb0a63cc6f921551be4a87b0805e94adcaeb1a9ffa`

## Good to Know

- **Close Cultivation Watcher and Cauldron Keeper** before you start this app. Otherwise there are double alerts and double key presses.
- Tested only on Windows 11.
- Windows needs English to read the text of the game. If it is missing, add it under **Settings > Time & language > Language**.
- For alchemy, keep the rings, the fire bar and the result free of other windows. That part sees only what is on the screen.
- An open menu or a boss fight with bright effects can hide the gains and cause an alert.
- With the camera far away the letters are tiny, and the app misses many of the gains.
- A gain, or the name or multiplier of a pill, can be wrong or missing, because it is read from a picture.
- The pill counts start over with each run.

## Build from Source

Nothing to install. The script uses the C# compiler that comes with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

| Path | What it is |
|---|---|
| `src/Main.cs` | The start of the app |
| `src/Window.cs` | The window: what happens |
| `src/Window.Draw.cs`, `src/Ink.cs` | The window: how it looks |
| `src/Window.Small.cs`, `src/Glide.cs` | The small window, and the soft transitions |
| `src/Swirl.cs`, `src/swirl.png` | The energy that turns in the ring of Cultivation |
| `src/Glyph.cs` | The signs on the buttons **Cultivation**, **Alchemy** and **Macro** |
| `src/Emblem.cs`, `src/watch/Eye.cs` | The living emblem and the icon |
| `src/emblem.png`, `src/icon.ico` | The layers of the emblem, and the icon made from them |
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
| `src/watch/Mouse.cs` | The right-click for Anti AFK |
| `test/water/` | Pictures of hard grounds, such as water and ice, for the tests |
| `docs/emblem.py` | Draws those layers and `docs/art/emblem.png` (needs Python, Pillow and NumPy) |
| `docs/make.py` | Makes the pictures on this page (needs Python, Pillow and NumPy, and the pictures from the tests) |

<details>
<summary><b>Run the tests</b></summary>

<br>

Run these in the Command Prompt, from the folder of the project. The pipes do not work in Windows PowerShell 5.

```bat
for %t in (Player Watch Macro Window Emblem) do powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Main %tTest -Out test/%tTest.exe -Add test/%tTest.cs
test\PlayerTest.exe
test\WatchTest.exe
test\MacroTest.exe
test\WindowTest.exe
test\EmblemTest.exe
```

`WatchTest.exe` alone checks only the rules. In Git Bash, `bash test/watch.sh` builds it and runs all its parts at once, with pretend games.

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
