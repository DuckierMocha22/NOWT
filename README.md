# NOWT

Mod for Nuclear Option (BepInEx 5).

## Controls

All keys can be changed in the settings (`BepInEx\config\nowt.*.cfg`, or F1 in game with ConfigurationManager).

### Flight (NOWT-MouseFlight)
| Control | Action |
|---|---|
| Mouse | Move the aim point; the plane flies to it |
| F8 | Turn mouse aim on / off |
| Hold C | Free look (look around without moving the aim) |
| Hold Right Mouse | Zoom |
| Mouse Wheel | Throttle up / down in steps (each direction can be rebound to a key, a mouse button or the other wheel direction) |
| Hold Left Shift | Afterburner |
| Pitch / roll / yaw keys or stick | Fly manually while held; mouse aim takes over again on release |
| F10 | Start / stop recording flight telemetry |
| F11 | Show / hide the flight debug overlay |

### HUD (NOWT-UI)
| Control | Action |
|---|---|
| H | Show / hide objective markers |
| N | Cycle minimap zoom (2 / 4 / 8 / 16 km) |
| F9 | Write a HUD debug dump to the log |
| . (period) | Show your next missile in flight on the missile camera (after the last one, close it) |

### Weapons and menus (NOWT-Tweaks)
| Control | Action |
|---|---|
| Hold Left Ctrl + lock | Add a lock instead of replacing the current one |
| Hold lock button | Drop all locks |
| Esc | Go back one step in menus |
| Mouse Wheel / Left-drag on the big map | Zoom / pan the map (when the game's binds are missing) |

### Missile locks (NOWT-LockOverhaul)
Heat-seeking and radar missiles need a lock before they fire. Delete `NOWT.LockOverhaul.dll` to keep the game's own firing.

| Control | Action |
|---|---|
| Fire | Start a lock on a target inside the seeker circle (heat: the target you selected, else the one nearest the nose; radar: only the target you selected) |
| Fire again once locked | Launch (the lock stays for the next missile) |
| Hold 1 | Narrow the seeker circle to pick one plane out of a crowd |

Flares throw a heat lock off for a moment (firing then wastes the missile), low targets are harder to lock, and
enemy radar locks on you show on the missile radar.

## Missile camera

When you launch a missile, a live picture from it opens at the top of the screen, left of the target camera:
brackets on the missile's target, the range and time to impact, and the missile's speed. When it hits (HIT) or is
gone (SIGNAL LOST) the picture holds for 2 seconds, then shows your next missile in flight or closes. In
`nowt.ui.cfg` (or the NOWT settings page, Mods tab):

| Setting | What it does |
|---|---|
| Missile Camera Panel | Turns the panel on or off. |
| Missile Camera Key | Steps to your next missile in flight (default `.`). |
| Missile Camera Follows New Launches | Off: the panel opens only with the key. |
| Camera Panel Frame Rate | Most pictures a second the missile camera renders, default 30. |
| Missile Camera View | Seeker (out of the nose) or Chase (behind and above). |
| Missile Camera Field Of View / Resolution / Draw Distance | Picture zoom, size and how far it draws. Lower resolution and distance cost less. |

The picture looks like the cockpit's target screen: it is drawn like the game's target camera, with the same boxed
screen text. The camera renders only while the panel shows a missile in flight.

**Target Camera Hides Your Aircraft** (on by default) keeps your own wings and fuselage out of the target camera's
picture, on the HUD panel and the cockpit screen, so they can't block the target and turn the picture dark grey.

## Screen shapes (ultrawide, 16:10, 4:3)

The HUD is laid out on a 1920x1080 board and scaled so the whole board fits any screen: wider screens get extra
width, taller screens extra height, and every panel keeps its distance from the edge or centre it belongs to.
In `nowt.core.cfg` (or the NOWT settings page, "HUD Layout"):

| Setting | What it does |
|---|---|
| HUD Scale | Size of the HUD (1 = as designed). |
| Limit HUD Width | On ultrawide screens, keep the HUD in a centred area so the corner panels stay near the centre of view. |
| Max HUD Aspect | Widest shape of that area: 1.78 = 16:9, 2.39 = 21:9, 3.56 = 32:9. |

## Building

The mod builds against the game's own DLLs, so it needs a Nuclear Option install with BepInEx 5:

```
dotnet build NOWT.sln -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\\"
```

Add `-p:Deploy=false` to build without copying the DLLs into `BepInEx\plugins\NOWT`.

Logic that doesn't touch Unity or the game (layout maths and similar) lives in its own files and is unit
tested without the game; CI runs these tests on every pull request:

```
dotnet test tests/NOWT.Tests
```

## Credits

The missile camera panel builds on ideas from two other Nuclear Option mods:

- [Missile Cam](https://github.com/Talamander/no-missile-cam) by Talamander (MIT licence): finding your own
  missiles in flight by owner id and holding the view after an impact.
- Missile Screen by byt[0]rpilot ([source](https://github.com/the-cat-d/MissileScreen)): a camera riding the missile,
  shown on a screen with the target boxed over it. Missile Screen has no licence, so NOWT uses it as a design
  reference only and copies none of its code.
