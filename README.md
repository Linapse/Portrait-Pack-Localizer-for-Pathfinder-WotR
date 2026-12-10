# Portrait Pack Localizer

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](https://www.gnu.org/licenses/gpl-3.0)
[![Game: Pathfinder WotR](https://img.shields.io/badge/Game-Pathfinder%20WotR-informational)](https://www.nexusmods.com/pathfinderwrathoftherighteous)
[![Mod Manager: Unity Mod Manager](https://img.shields.io/badge/Mod%20Manager-Unity%20Mod%20Manager-orange)](https://www.nexusmods.com/site/mods/21)
[![Version: 1.0.0](https://img.shields.io/badge/Version-1.0.0-blue)](../../releases)

> Use **ANY English portrait pack** made for
> [Custom NPC Portraits](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/346)
> on **ANY game language** — with one button.
> An add-on for Unity Mod Manager for **Pathfinder: Wrath of the Righteous**.

📦 **Nexus Mods:** [Portrait Pack Localizer](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/1306)

## 🐛 The Problem
Portrait packs use **English folder names**, but Custom NPC Portraits creates folders
named **in your game language** — so on any non-English game the portraits never show
up. Without this mod, you'd rename hundreds of folders by hand.

## ✅ The Solution
**One button** copies every portrait from the English folders into the folders your
language uses, creating them if needed. Names are taken from the running game and
checked against real characters, so they always match — even with fan translations —
and portraits never land on the wrong character. **Nothing is deleted.**

The mod UI follows your game language (9 languages). Tested on all game languages.

## 📋 Requirements
- [Unity Mod Manager](https://www.nexusmods.com/site/mods/21)
- [Custom NPC Portraits](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/346)
- Any English portrait pack made for its folder structure — for example
  [NPC Portrayed](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/415)

⚠️ Portraits are **not included** and not distributed. This is not a universal
localizer — the Custom NPC Portraits structure is required.

## 📥 Installation
1. Download the zip from **[Releases](../../releases)** — it contains the
   `PortraitPackLocalizer` folder (`Info.json` + `PortraitPackLocalizer.dll`).
2. Drag the zip into **Unity Mod Manager**, or extract it into the game's `Mods`
   folder. Default Steam location:
```text
C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Second Adventure\Mods
```
   Game elsewhere? Steam → right-click the game → **Manage** → **Browse local files**.
   Vortex works too.

## 🎮 Usage
1. Extract your pack so the character folders lie **directly** in the matching folder
   under:
```text
%userprofile%\AppData\LocalLow\Owlcat Games\Pathfinder Wrath Of The Righteous
```
   - `Portraits` — companions
   - `Portraits - Npc` — NPCs
   - `Portraits - Army` — army
   - `Portraits - Tactical` — tactical

   💡 Paste the path into the Explorer address bar — `%userprofile%` opens the right
   folder on any PC.
2. Launch the game, press `Ctrl+F10`.
3. In Portrait Pack Localizer tick **overwrite** → press the **localize** button.
4. Reload portraits in **Custom NPC Portraits**. Done — portraits are in your language.

🔧 Folders shown as "no match" are skipped — that's normal: some pack-only names and
your own custom folders have no exact counterpart in the game.

## 🔨 Build from source
Run `build.bat` — it finds the game automatically and compiles against the game's
own DLLs. No NuGet, no extra downloads.

## 📄 License
This mod is distributed under the **[GNU GPL-3.0 License](https://www.gnu.org/licenses/gpl-3.0.en.html)**.

🤖 **AI disclosure:** this mod was developed with the help of an AI assistant (Qwen4-Max).
