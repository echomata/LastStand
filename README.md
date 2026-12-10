# Last Stand

Last Stand is a first-person 3D survival game made in Unity for GAMEDEV. Inspired by Sekiro and Ghostrunner, it puts the player on a rainy city street against waves of snipers, melee enemies, and a final boss called the Warden.

Choose a class, time your defenses, and survive five rounds. Each class changes how you fight and which enemies you face.

## How to play

1. Select **Play** from the Main Menu.
2. Choose **Brawler**, **Balanced**, or **Parry God**.
3. Read the general controls and class instructions, selecting **I Understand** on each screen.
4. Survive the rounds and choose an upgrade after Round 2.
5. Defeat the Warden in Round 5 to win.

Rounds 1-4 have a 60-second survival phase, followed by any remaining enemy cleanup. The player has ten health points and returns to full health after completing a round. Losing all health ends the run. Defeating the Warden immediately wins the game, even if snipers remain.

## Controls

| Input | Action |
| --- | --- |
| W, A, S, D | Move |
| Mouse | Look around and aim |
| Left Mouse Button | Sword attack; normally disabled for Parry God |
| Right Mouse Button | Parry; hold to block sniper bullets as Brawler |
| Space | Jump with the Balanced Leap upgrade |
| R | Switch Parry God's deflection mode |
| Esc | Pause or resume gameplay |

Sniper warning circles shrink before a shot is fired. Face the incoming bullet and parry as it reaches you. Against melee enemies, parry their attack to break their guard, then strike while **GUARD BROKEN, STRIKE NOW** is displayed.

## Classes and upgrades

Upgrades are selected after Round 2. Choose one upgrade for the rest of the run.

| Class | Combat style | Upgrade choices |
| --- | --- | --- |
| **Brawler** | Sword swings can break several nearby enemies' guards, followed by another swing to damage them. Forced guard breaking has a three-second cooldown. Holding block stops sniper bullets without reflecting them. | **Lifesteal:** damaging sword hits restore health. **Elite Slayer:** increased sword damage against the Warden. |
| **Balanced** | Parried bullets return to their snipers. Melee enemies must have their guards broken by a parry before taking sword damage. | **Leap:** unlocks jumping and longer breaks between boss sniper formations. **Flow:** five sniper deflections during the boss fight temporarily double sword damage against the Warden and stop sniper attacks. |
| **Parry God** | Normal sword attacks are disabled. Switch between **Auto-Return** to kill the shooter and **Crosshair Aim** to redirect bullets toward ground enemies or the Warden. A crosshair-only deflection leaves its sniper alive. | **Ricochet:** redirected bullets bounce to nearby ground enemies, with melee enemies spawning in pairs. **Multitasker:** a parry sends one bullet back to the sniper and another toward the crosshair. |

Brawler fights melee enemies from Round 1, with snipers introduced in Round 2. Balanced and Parry God encounter melee waves in Rounds 3 and 4, and Parry God receives extra snipers. All classes face the Warden with sniper support in Round 5.

## Other features

- Individual, simultaneous, and staggered sniper attacks.
- An expanded arena during the boss fight.
- Nighttime rain, random lightning strikes, and temporary city illumination.
- A rare lightning power that replaces the sword with an orb. Left-click strikes all active enemies, defeating normal enemies instantly and dealing increased damage to the Warden.
- Main Menu, Pause, Settings, Exit Confirmation, Victory, and Defeat screens.
- Menu artwork with button regions that scale with the image.
- Separate menu, gameplay, victory, and defeat music, plus individual combat sound controls in the Inspector.

## Settings

Open **Settings** from the Main Menu or Pause Menu to adjust master volume, sound effects volume, music volume, mouse sensitivity, and fullscreen mode. Preferences are saved automatically using PlayerPrefs and restored when the game starts.

## Running the Windows build

Open **LastStand.exe** from the provided Windows build. Keep the executable together with `LastStand_Data`, `MonoBleedingEdge`, the accompanying DLLs, and the other runtime files. Distribute or move the complete build folder rather than the executable alone.

The final Windows build is included in `Build/`. After cloning or downloading this repository, open `Build/LastStand.exe` to play. Unity's `LastStand_BackUpThisFolder_ButDontShipItWithYourGame` debugging backup is excluded from version control. To rebuild the game, use the Unity project setup instructions below.

## Opening the Unity project

1. Install **Unity 6.6, editor version 6000.6.9f1**, through Unity Hub.
2. Clone or download this repository.
3. In Unity Hub, add the project folder containing `Assets`, `Packages`, and `ProjectSettings`.
4. Open the project and allow Unity to import the assets and resolve packages.
5. Open [Assets/Scenes/MainScene.unity](Assets/Scenes/MainScene.unity).
6. Press **Play** in the Unity Editor.

The project uses Universal Render Pipeline, Input System, Unity UI, and ProBuilder. Package versions are recorded in [Packages/manifest.json](Packages/manifest.json).

To create a Windows build, open **File > Build Profiles**, select Windows with Intel 64-bit architecture, and make sure `Assets/Scenes/MainScene.unity` is enabled in the scene list. Select **Build** and choose an output folder.

## Project structure

| Location | Contents |
| --- | --- |
| `Assets/Scenes/` | Editable MainScene |
| `Assets/Scripts/` | Game logic, combat, classes, menus, audio, and effects |
| `Assets/Prefabs/` | Reusable game objects and enemy models |
| `Assets/Sound/` | Music, ambience, and sound effects |
| `Packages/` | Unity package dependencies |
| `ProjectSettings/` | Unity project configuration |

The main controller uses C# partial classes: files such as `Combat.cs`, `KitSystem.cs`, `Interface.cs`, and `Sound.cs` contain different parts of `LastStandGame`.

## Developer shortcuts

These shortcuts are available for testing and capturing the environment.

| Key | Action |
| --- | --- |
| F5 | Toggle god mode |
| F6 | Finish the current round |
| F7 | Show or hide menu button hitboxes |
| F8 | Toggle screenshot mode, hiding enemies and the HUD while the environment continues |
| F9 | Trigger defeat |
| F10 | Trigger the lightning power strike on the player |
