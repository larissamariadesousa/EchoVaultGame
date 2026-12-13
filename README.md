# ECHO VAULT

<p align="center">
  <img src="docs/images/cover.png" alt="ECHO VAULT cover" width="480">
</p>

<p align="center"><b>Leave a ghost behind. Find the way out.</b><br>
A 2D top-down logic puzzle game made in Unity.</p>

<p align="center">🎮 <b><a href="https://larmari.itch.io/echo-vault">Play it on itch.io (Windows)</a></b></p>

---

## About the game
You play as **Pip**, a small maintenance robot trapped inside a security vault.
Every step drains your battery. Leave an **Echo**, a hologram copy of yourself,
to hold pressure plates and block laser beams, then recall it and use it again.
Reach the exit before the battery runs out.

- 3 playable vaults: **First Steps**, **Echo Chamber** and **Crossfire**
- 3 stars per vault: escape, finish within par, collect the data chip
- Progress and stars are saved between sessions

<p align="center">
  <img src="docs/images/vault_room.png" alt="Vault room tileset" width="640">
</p>

## Controls
| Key | Action |
|---|---|
| WASD / Arrow keys | Move (walk into a crate to push it) |
| Space | Deploy / recall the Echo |
| R | Restart the vault |
| Esc | Pause |
| Enter | Play / next vault |

<p align="center">
  <img src="docs/images/how_to_play.png" alt="How to Play screen" width="720">
</p>

## How to open the project
1. Install **Unity 6 (6000.7.0f1)** with Unity Hub.
2. Clone or download this repository.
3. In Unity Hub: **Add → Add project from disk** and select the project folder.
4. Open `Assets/EchoVault/Scenes/MainMenu.unity` and press **Play**.

## Project structure
```
Assets/EchoVault/
├── Editor/      Scene and UI builder, sprite import settings
├── Fonts/       Press Start 2P, Silkscreen, Space Grotesk (OFL)
├── Resources/   Sprites and sprite material
├── Scenes/      MainMenu, Game
└── Scripts/     Game rules, HUD, menus, levels, input, save progress
docs/images/     Images used in this README
```

## Credits
- Game direction, UI design (Figma) and testing: **Larissa Maria de Sousa (77803)**
- Fonts under the SIL Open Font License 1.1: Press Start 2P (CodeMan38), Silkscreen (Jason Kottke), Space Grotesk (Florian Karsten)
- AI use: Claude (Anthropic) was used as a coding assistant for parts of the C# scripts and project setup.

---
Larissa Maria de Sousa · Dorset College Dublin · 2026
