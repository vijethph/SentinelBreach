<!-- Improved compatibility of back to top link: See: https://github.com/othneildrew/Best-README-Template/pull/73 -->
<a id="readme-top"></a>
<!--
*** Thanks for checking out the Best-README-Template. If you have a suggestion
*** that would make this better, please fork the repo and create a pull request
*** or simply open an issue with the tag "enhancement".
*** Don't forget to give the project a star!
*** Thanks again! Now go create something AMAZING! :D
-->

<!-- PROJECT SHIELDS -->
<!--
*** I'm using markdown "reference style" links for readability.
*** Reference links are enclosed in brackets [ ] instead of parentheses ( ).
*** See the bottom of this document for the declaration of the reference variables
*** for contributors-url, forks-url, etc. This is an optional, concise syntax you may use.
*** https://www.markdownguide.org/basic-syntax/#reference-style-links
-->
[![Contributors][contributors-shield]][contributors-url]
[![Forks][forks-shield]][forks-url]
[![Stargazers][stars-shield]][stars-url]
[![Issues][issues-shield]][issues-url]
[![Apache-2.0 License][license-shield]][license-url]

<!-- PROJECT LOGO -->
<br />
<div align="center">
  <a href="https://github.com/vijethph/SentinelBreach">
    <img src="Assets/Art/security-breach.png" alt="SentinelBreach Logo" width="120" height="120">
  </a>

  <h3 align="center">SentinelBreach</h3>

  <p align="center">
    A cyberpunk corridor runner: infiltrate AXIOM Corp, hack terminals on the run, and outrun the SENTINEL security AI.
    <br />
    <a href="#about-the-project"><strong>Explore the docs »</strong></a>
    <br />
    <br />
    <a href="#screenshots">View Screenshots</a>
    &middot;
    <a href="https://github.com/vijethph/SentinelBreach/issues/new?labels=bug&template=bug-report---.md">Report Bug</a>
    &middot;
    <a href="https://github.com/vijethph/SentinelBreach/issues/new?labels=enhancement&template=feature-request---.md">Request Feature</a>
  </p>
</div>

<!-- TABLE OF CONTENTS -->
<details>
  <summary>Table of Contents</summary>
  <ol>
    <li>
      <a href="#about-the-project">About The Project</a>
      <ul>
        <li><a href="#built-with">Built With</a></li>
      </ul>
    </li>
    <li><a href="#screenshots">Screenshots</a></li>
    <li><a href="#getting-started">Getting Started</a>
      <ul>
        <li><a href="#prerequisites">Prerequisites</a></li>
        <li><a href="#installation">Installation</a></li>
      </ul>
    </li>
    <li><a href="#usage">Usage</a></li>
    <li><a href="#features">Features</a></li>
    <li><a href="#controls">Controls</a></li>
    <li><a href="#roadmap">Roadmap</a></li>
    <li><a href="#contributing">Contributing</a></li>
    <li><a href="#license">License</a></li>
    <li><a href="#contact">Contact</a></li>
    <li><a href="#acknowledgments">Acknowledgments</a></li>
  </ol>
</details>

<!-- ABOUT THE PROJECT -->
## About The Project

[![SentinelBreach Main Menu][product-screenshot]](https://github.com/vijethph/SentinelBreach)

SentinelBreach is a 3D endless runner set inside a futuristic corporate facility.
You play as CIPHER, a data courier with neural-hacking implants, breaking into
AXIOM Corp's server vaults. SENTINEL, the facility's security AI, gets faster and
nastier the further you run, and periodically charges a surge you have to counter
with your gadgets.

Alongside the running there is terminal hacking (choose Stealth or Brute Force
without stopping), gadgets, quests and persistent progression. Movement and
gravity are custom code, segments come from a seeded director, and the corridor
streams in from a pool. It runs on PC with a keyboard and on Android with touch
and tilt.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

### Built With

* [![Unity][Unity-shield]][Unity-url]
* [![CSharp][CSharp-shield]][CSharp-url]
* [![Cinemachine][Cinemachine-shield]][Cinemachine-url]

Core stack: **Unity 2022.3.62f3 (LTS)** · C# · Built-in Render Pipeline · Post Processing Stack v2 · Cinemachine 2.10.7 · Input System 1.14.2 · TextMeshPro / uGUI · Unity Test Framework

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- SCREENSHOTS -->
## Screenshots

| Screenshot | Description |
| :---: | :--- |
| <img src="Assets/Images/mainmenu.png" alt="SentinelBreach main menu" width="480"> | Main menu: title screen with level/XP progress, and Start Game, Upgrades, and Abort Mission options. |
| <img src="Assets/Images/hudgameplay.jpg" alt="PC gameplay with HUD" width="480"> | Gameplay (PC): CIPHER sprinting the corridor at 739 m with the health bar, shard counter, SENTINEL threat level, gadget slots, and quest tracker. |
| <img src="Assets/Images/androidplay.jpg" alt="Android gameplay" width="480"> | Gameplay (Android): on-device run at 875 m with touch gadget buttons, tilt calibration, and on-screen control hints. |
| <img src="Assets/Images/terminalbranch.jpg" alt="Terminal hack choice prompt" width="480"> | Terminal hack choice: pick a Stealth or Brute Force approach mid-run while the corridor keeps moving in slow motion. |
| <img src="Assets/Images/upgradesscreen.png" alt="Upgrades skill tree screen" width="480"> | Upgrades screen: five skill nodes (Neural Speed, Nano Shield, Hack Range, Gadget Efficiency, Knockback Resistance) bought with collected shards. |
| <img src="Assets/Images/gameover.png" alt="Game over results screen" width="480"> | Captured (game over): run results with distance, best distance, score, shards, gadgets used, and XP earned. |

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- GETTING STARTED -->
## Getting Started

### Prerequisites

* **Unity Editor 2022.3.62f3 (LTS)** — install via Unity Hub, with:
  * Android Build Support module (only needed for Android builds)
  * A C# IDE (Visual Studio or Rider)
* **Git** for version control
* **Android SDK 26+**, NDK, and JDK (bundled with Unity's Android module) for device builds

### Installation

1. Clone the repo
   ```sh
   git clone https://github.com/vijethph/SentinelBreach.git
   ```
2. Open the project in Unity Hub and select the cloned `SentinelBreach` folder
3. Let Unity import the project (first load can take a few minutes). Check the Console (Window → General → Console) for errors.
4. Open the main scene in the Project window: `Assets/Scenes/Game.unity`
5. Press **Play** (Ctrl+P on Windows) to run the game in the Editor

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- USAGE -->
## Usage

Dodge laser grids, turrets and drones by switching lanes, jumping and sliding.
Pick up shards and other items along the way, hack terminals in passing, and
spend shards on permanent upgrades between runs. Every 500 m SENTINEL charges a
surge: watch for the signal, then counter it with EMP, Time-Slow or a Ghost Chip.
Runs end when your health does. Your best distance is saved either way.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- FEATURES -->
## Features

### Gameplay

- **Endless corridor** — infinite streaming of pooled 30-unit segments, directed by a seeded `SegmentDirector`
- **Fair pacing** — shuffle-bag selection with anti-repeat rules and a recovery segment after hazard streaks
- **SENTINEL surges** — a visible, gadget-gated encounter every 500 m+(600 m thereafter): telegraph → counter window (EMP / Time-Slow / Ghost), with a missed window retrying the telegraph instead of soft-locking the run
- **On-the-run hacking** — terminal choices (Stealth vs Brute Force) resolve in slow motion without pausing the run
- **Hazards** — timed laser grids, aim-tracking turrets, patrolling drones that fire projectiles, terminals and exfil checkpoints
- **Collectibles** — Data Shards, Shield Cells, Surge Tokens, Ghost Chips, and Invert Chips (gravity-flip runs on the ceiling)
- **Gadgets** — Dash, EMP and Time-Slow with cooldowns, level unlocks and skill modifiers
- **Quests** — 3 active quests per run from a pool of 8, tracked live in the HUD
- **Persistent progression** — character levels 1–10, a 5-node skill tree, shard bank and best-distance record

### Technical Highlights

- **Custom physics** — gravity, jumping, sliding, knockback and ceiling-running implemented with manual velocity math and `CharacterController` collision flags
- **Single time-scale owner** — pause, terminal slow-mo, exfil, hit-stop and Time-Slow compose through one manager instead of fighting over `Time.timeScale`
- **Pooled lifecycle** — every recycled segment fully resets pickups, both laser types, terminals and disabled obstacles
- **Lifecycle hardening** — time-scale requests release on disable and destroy, singletons clear themselves on teardown, the surge encounter aborts cleanly if it is interrupted, and Android touches that start on UI (or are claimed by a two-finger gesture) never also drive the player
- **Data-driven tuning** — segment weights/distances in `Assets/StreamingAssets/segment_config.json` (loaded asynchronously on Android), gadget/quest/skill ScriptableObjects
- **Tested** — 60 PlayMode regression tests covering inversion, movement/camera, progression, pooling, time/input, hazards, Track A systems and the review-fix lifecycle cases
- **Multi-platform** — PC keyboard/mouse plus Android touch swipes, taps and accelerometer tilt, verified on a real device

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- CONTROLS -->
## Controls

### PC

| Action | Input |
| :--- | :--- |
| Move left / right | `A` / `D` or `←` / `→` |
| Jump | `Space` or `↑` |
| Slide | `Left Ctrl` or `↓` |
| Dash / EMP / Time-Slow | `Q` / `E` / `R` |
| Pause | `Esc` |

### Android

| Action | Input |
| :--- | :--- |
| Move left / right | Swipe horizontally, or tilt the device |
| Jump | Swipe up |
| Slide | Swipe down |
| Gadgets | On-screen buttons (double-tap left/right halves, two-finger tap for Time-Slow) |
| Pause | On-screen pause button |

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- ROADMAP -->
## Roadmap

- [x] Core endless runner loop (lanes, jump/slide, hazards, pickups, gadgets, quests)
- [x] Persistent progression (levels, skill tree, best distance)
- [x] InvertChip gravity running and corridor-safe camera
- [x] Fairness pass: seeded segment director, hazard resets, correct XP/perks/quest rules
- [x] SENTINEL surge encounter and on-the-run terminal hacking
- [x] PC + Android builds verified on a real device
- [x] Whole-branch code-review fix pass (pooled LaserToggle, time-scale and singleton leaks, encounter abort/timeout, Android double-triggers, wrong-pool release)
- [ ] Release-gate polish: fresh-profile/level-cap runs, FPS matrix, death/restart transition recordings
- [ ] Audio mixer buses and settings UI
- [ ] Difficulty/segment audit at running speed and store-page assets

See the [open issues](https://github.com/vijethph/SentinelBreach/issues) for a full list of proposed features (and known issues).

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- CONTRIBUTING -->
## Contributing

Contributions are welcome. If you spot a bug or have an idea for a feature, open
an issue first so we don't duplicate work. To contribute code:

1. Fork the Project
2. Create your Feature Branch (`git checkout -b feature/AmazingFeature`)
3. Commit your Changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the Branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- LICENSE -->
## License

Distributed under the Apache License 2.0. See `LICENSE` for more information.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- CONTACT -->
## Contact

Vijeth — [github.com/vijethph](https://github.com/vijethph)

Project Link: [https://github.com/vijethph/SentinelBreach](https://github.com/vijethph/SentinelBreach)

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- ACKNOWLEDGMENTS -->
## Acknowledgments

* [Best-README-Template](https://github.com/othneildrew/Best-README-Template) — README structure and layout
* [Unity](https://unity.com/) — game engine, Cinemachine, Input System and Post Processing Stack
* Kenney and Sci-Fi environment/UI asset packs used in-game (see `Documentation/references.txt`)
* Project icon (`Assets/Art/security-breach.png`) via [Flaticon](https://www.flaticon.com/) — see `Documentation/references.txt` for attribution details
* Orbitron / Electrolize fonts under the SIL Open Font License (notices retained with the project)

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- MARKDOWN LINKS & IMAGES -->
<!-- https://www.markdownguide.org/basic-syntax/#reference-style-links -->
[contributors-shield]: https://img.shields.io/github/contributors/vijethph/SentinelBreach.svg?style=for-the-badge
[contributors-url]: https://github.com/vijethph/SentinelBreach/graphs/contributors
[forks-shield]: https://img.shields.io/github/forks/vijethph/SentinelBreach.svg?style=for-the-badge
[forks-url]: https://github.com/vijethph/SentinelBreach/network/members
[stars-shield]: https://img.shields.io/github/stars/vijethph/SentinelBreach.svg?style=for-the-badge
[stars-url]: https://github.com/vijethph/SentinelBreach/stargazers
[issues-shield]: https://img.shields.io/github/issues/vijethph/SentinelBreach.svg?style=for-the-badge
[issues-url]: https://github.com/vijethph/SentinelBreach/issues
[license-shield]: https://img.shields.io/github/license/vijethph/SentinelBreach.svg?style=for-the-badge&logo=apache
[license-url]: LICENSE
[Unity-shield]: https://img.shields.io/badge/Unity-2022.3.62f3-000000?style=for-the-badge&logo=unity&logoColor=white
[Unity-url]: https://unity.com/
[CSharp-shield]: https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white
[CSharp-url]: https://learn.microsoft.com/dotnet/csharp/
[Cinemachine-shield]: https://img.shields.io/badge/Cinemachine-2.10.7-000000?style=for-the-badge
[Cinemachine-url]: https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/index.html
[product-screenshot]: Assets/Images/mainmenu.png
