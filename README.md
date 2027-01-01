# KnotStar Phone

**18+ only.**

![Knot621, KnotTube and an open video. A preview, not a screenshot from the game.](gallery/1.jpg)

*A preview with safe posts, not a screenshot from the game. The art belongs to its artists on e621.*

Two apps on the phone in the game, both showing e621.net: **Knot621** for photos and **KnotTube** for videos.

> **If you have the icons zip of 0.1.8, take it out.** It can crash the game while a save loads. Delete the `knotstar-phone-icons` folder in `mods\loose`, or put in the one of 0.1.11, which replaces it.

Nobody has tried the apps with a controller yet.

**Both apps have their own icons now**, at the top of the app and next to its name. For the phone's home screen there's an extra zip, see below. Without it, the tiles use the game's gallery and camera icons.

Tested on VODKA 0.9.1. We plan to focus on Vodka Continued from here on, but haven't tested this mod there yet.

## How to use it

1. Double-click **Start the phone helper** in this mod's folder. Mods can't go online, so the helper does it. It stops by itself 10 minutes after the game.
2. Take out the phone in the game and pick one of the two new tiles with the key the phone shows for Select. That's Space on VODKA 0.9.1 and Shift on 0.9.0.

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

This part is new. So far we've only tried it on VODKA 0.9.0.

1. Look for `vicerpf_mods.dll` in your mods folder. If it isn't there, copy it over from the `vicerpf` folder in ViceHook's zip.
2. Drop `knotstar-phone-icons-0.1.11.zip` on ViceHook's `install.bat`.

If a tile stays empty, turn off **Our own icons on the home screen** on the mod's settings page. The game's own apps keep their icons either way. Ours borrow two picture names the home screen doesn't use (`app_icon_message` and `app_icon_social`). If you see one of our icons anywhere else in the game, please tell us.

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

- The icons for the phone's home screen work now. The extra zip of 0.1.8 could crash the game while a save loads.
- None of the game's own apps lose their icon.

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
