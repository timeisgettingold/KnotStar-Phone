# KnotStar Phone

**18+ only.**

![Knot621, KnotTube and an open video. A preview, not a screenshot from the game.](gallery/1.jpg)

*A preview with safe posts, not a screenshot from the game. The art belongs to its artists on e621.*

Two apps on the phone in the game, both showing e621.net: **Knot621** for photos and **KnotTube** for videos.

> **Notice: 0.1.8 hasn't been tested in the real game yet.** Earlier versions of both apps ran there on our test PC. The new icons are the untested part. If something's off, go back to [0.1.6](https://github.com/timeisgettingold/KnotStar-Phone/raw/downloads/knotstar-phone-0.1.6.zip) and tell us what happened.

Nobody has tried the apps with a controller yet.

**Both apps have their own icons now**, at the top of the app and next to its name. For the phone's home screen there's an extra zip, see below. Without it, the tiles use the game's gallery and camera icons.

Tested on VODKA 0.9.1. We plan to focus on [Vodka Continued](https://codefloe.com/ClemEsBot1/vodka-continued) from here on, but haven't tested this mod there yet.

## How to use it

1. Double-click **Start the phone helper** in this mod's folder. Mods can't go online, so the helper does it. It stops by itself 10 minutes after the game.
2. Take out the phone in the game and pick one of the two new tiles with Space.

| Key | Pad | What it does |
| --- | --- | --- |
| Arrows | D-pad | Move around. Going past the end gets the next page |
| Space or Enter | A | Open a photo or video |
| Ctrl or Backspace | B | Back |
| T | Y | Search, with e621's own tags |
| O | RB | Hot, best ever or newest |
| F | X | Give it a heart |
| V | LB | Your hearts |
| B | Right stick | Big, over the whole screen |

## Icons on the home screen

This part is new, and nobody has tried it in the real game yet.

1. Look for `vicerpf_mods.dll` in your mods folder. If it isn't there, copy it over from the `vicerpf` folder in ViceHook's zip.
2. Drop `knotstar-phone-icons-0.1.8.zip` on ViceHook's `install.bat`.

If a tile stays empty, turn off **Our own icons on the home screen** on the mod's settings page. The game's own gallery and camera apps keep their icons either way.

## What shows up

- **Only art rated safe,** until you change it on the mod's settings page.
- **Anything tagged as underage never shows up,** whatever you pick. That's built in and there's no switch for it. Posts nobody has tagged yet don't show up either.
- The artist's name and the post's address are under every picture. All art belongs to its artists.

## What goes online

- The helper talks to e621.net and nobody else. It sends your search, without your name, an account or anything about your PC.
- Your hearts stay in `faves.txt` in this folder.
- Everything it downloaded is deleted when it closes. You can read all of it in `helper.cs`.

## Good to know

- Videos come in e621's small size, 640 pixels at most, so the game keeps its speed.
- Windows needs its own video player parts. The N editions need the Media Feature Pack.
- This mod isn't made or approved by e621.

## New in this version

- Knot621 and KnotTube have their own icons, at the top of the app and next to the name.
- An extra zip puts them on the phone's home screen too.

## Install

1. Get [ViceHook](https://github.com/0x000NULL/vicehook/releases) 0.31.0 or newer.
2. Put the `scripts` folder in your mods folder, the one with `ViceHook.dll` in it. KnotStar and BulgeStar already come with this mod, so you only need the zip without them.

Close the game before you add or remove a mod.


## Credits

- Mod by BredInViceCity
- ViceHook and its Lua tools: the ViceHook project (MIT)
- Art and videos: their artists, shown from e621.net with their names. None ship with this mod.

Parts of this mod were made by other people. If you made something in it and want it gone, ask and we'll take the mod down.

## License

MIT for our own code. See [LICENSE](LICENSE).
