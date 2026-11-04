# Grave Shift

A small top-down bullet-hell survival shooter built with Unity: hold a walled graveyard
against waves of the dead with twin-stick controls, dash through bullet patterns, pick an
upgrade between waves and face the Lich every fifth wave.

![Gameplay](docs/media/gameplay.gif)

![The Lich's spiral and rings while the gravekeeper fires back](docs/screenshots/boss.png)

| | |
|---|---|
| ![Title screen](docs/screenshots/title.png) | ![A pack of walkers and ghouls closing in](docs/screenshots/horde.png) |
| ![Bloater rings and spitter fans, dodged with a dash](docs/screenshots/patterns.png) | ![The shop between waves: three upgrades and a reroll](docs/screenshots/shop.png) |
| ![Results screen with the saved best score](docs/screenshots/gameover.png) | |

## Play it

- **In your browser:** [trysac.github.io/Bullet-Hell-Prototype](https://trysac.github.io/Bullet-Hell-Prototype/)
- **On itch.io:** [trysac.itch.io/grave-shift](https://trysac.itch.io/grave-shift)
- **Get the code:** fork this repository, or clone it:

  ```bash
  git clone https://github.com/Trysac/Bullet-Hell-Prototype.git
  ```

## Run it

1. Install **Unity 6000.3.27f1 (Unity 6 LTS)** with Unity Hub (add the Windows or Web build
   support module if you want to build players).
2. In Unity Hub choose **Add → Add project from disk** and select the repository folder.
3. Open `Assets/Scenes/Graveyard.unity` and press **Play**.

To build a player use **File → Build Profiles** (Windows or Web), or build from a terminal into
a folder outside the repository:

```bash
Unity -batchmode -quit -projectPath . -executeMethod GraveShift.EditorTools.ProjectBuilder.BuildWebGL -buildOutput ../build/web
```

(`BuildWindows` works the same way.) The WebGL build is uncompressed, so it runs from any
static host such as GitHub Pages.

The tests run from **Window → General → Test Runner** (EditMode and PlayMode), or from a terminal:

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults playmode.xml
```

The README screenshots come from an opt-in hook: run a built player with
`-screenshot <folder>` (optionally `-scenario title,horde,patterns,shop,boss,gameover`), or,
without a player,
`Unity -batchmode -projectPath . -executeMethod GraveShift.EditorTools.ProjectBuilder.CaptureScreenshots -screenshot <folder>`.
The scenario `soak` plays the game with a simple bot and logs how far it gets, for comparing
balance changes.

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Aim and shoot | Mouse + hold left button, or the arrow keys | Right stick (shoots while pushed) or right trigger |
| Dash (brief invulnerability, passes through bullets) | Space, Left Shift or right button | A, LB or LT |
| Pick an upgrade | Click a card, keys 1-3, or A/D and Enter | D-pad and A |
| Reroll the upgrades | R | Y |
| Pause | Esc or P | Start |
| Start / play again | Enter or Space | A |
| Restart from the pause menu / main menu | R / Q | Y / B |
| Mute | M | — |

## How it plays

- **Waves.** Each wave has a budget that grows faster than linearly; enemies come in small
  packs from one side of the wall, and packs arrive faster every wave. Clear the wave to open
  the shop; every fifth wave the Lich rises with half the usual crowd.
- **The dead.**

  | Enemy | Health | Moves | Attack | From wave |
  |---|---|---|---|---|
  | Walker | 30 | shambles straight at you | contact | 1 |
  | Ghoul | 16 | runs fast | contact | 2 |
  | Spitter | 42 | keeps 7 m away and circles | aimed fan of 3 bile shots | 3 |
  | Bloater | 95 (armour 6) | slow | ring of 12, bursts into 16 when it dies | 4 |
  | The Lich | 800 (armour 4) | hovers at 5.5 m | rotating 3-arm spiral plus rings of 18 | every 5th |

  Enemies get 9% more health every wave. Before each volley a shooter swells and glows, so
  you can read it coming. Armour absorbs half its value from each hit, but never more than
  three quarters of the damage.
- **You** have 6 hearts and 1.1 s of invulnerability after a hit. The dash lasts 0.17 s,
  protects you for 0.3 s and recharges in 0.85 s; bullets pass through you while dashing.
  Gravestones are cover: they stop bullets from both sides.
- **Score.** Kills within 2.4 s of each other build a combo: every 6 kills raise the
  multiplier, up to x5; getting hit drops it. Clearing a wave adds 100 points per wave number.
  The best score is saved on the device (PlayerPrefs).
- **Upgrades.** The dead drop soul coins (and sometimes a heart) that fly to you. Between waves
  pick one of three upgrades: Rapid Fire, Heavy Rounds, Twin Shot, Piercing Rounds, Swift Boots,
  Vitality, Quick Dash, Soul Magnet, or Mend when hurt. Coins reroll the offer (5, then 10, 15...).

## What I learned / technically interesting

- **Rules without the engine.** Bullet patterns, the enemy catalogue, the wave planner, armour,
  the arena and its cover, steering, health with i-frames, the dash and the trigger, upgrades,
  scoring and the screen flow live in `Assets/Scripts/Core`, a plain C# assembly with no Unity
  references, covered by 50 EditMode tests that read the shipped tuning values from one
  `Tuning` class. The Unity layer renders, plays effects and reads input.
- **Bullet patterns are small maths.** A ring is `count` angles around a circle, a fan is the
  aim rotated across an arc, a spiral is a ring turned a fixed step per volley, and alternate
  rings shift by half a gap so the safe lanes move. The player's multishot is the same fan.
- **No physics engine.** Every collision is circle-versus-circle maths in the core, the camera
  turns the mouse into a floor point with a plane, and no model has a collider, so the WebGL
  build carries no physics module at all. Bullets are pooled because a boss fight spawns
  hundreds per minute.
- **Timers that cannot leak.** Hit-stop and pause run on the game's own clock instead of
  `Time.timeScale`, and every delayed transition (wave cleared → shop, death → results) is a
  timer in `RunFlow` that any new phase resets. PlayMode tests restart during the death beat
  and leave for the title during the shop beat to prove no old screen pops up later.
- **Game feel.** Screen shake from a trauma value, recoil kick, hit-stop scaled by what died,
  white hit flashes through material property blocks, glowing telegraphs before every volley,
  floating scores, a damage vignette, and particles made in code.
- **Everything is generated.** The gravekeeper, the dead, the graves and the wall are built
  from primitive meshes and flat-shaded meshes in code; materials, the scene, the app icon and
  the player settings come from an editor script (`ProjectBuilder.cs`); the music and sound
  effects come from a tiny Python synthesizer (`tools/audio`). The UI is UI Toolkit and input
  goes through the Input System, so keyboard, mouse and gamepad all work.
- **Rescuing old work.** This started in 2021 as a Unity 2021.1 prototype: a gun turret that
  could only rotate, NavMesh zombies walking a fixed path through a graveyard, and placeholder
  UI buttons, all on Asset Store models that cannot be redistributed. It was upgraded to
  Unity 6, the store assets were removed, and the idea was grown into a complete game.

## Credits

Everything in the game was made for this project: models built in code, generated materials
and icon, synthesized audio, and Unity's default font. See [CREDITS.md](CREDITS.md).

## License

[MIT](LICENSE)
