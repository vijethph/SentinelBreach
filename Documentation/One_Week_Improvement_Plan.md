# SentinelBreach — One-Week Stabilization and Improvement Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `subagent-driven-development` or `executing-plans` to implement the approved plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. **This is a review draft: do not implement until the human partner selects one improvement track and approves the plan.**

**Goal:** Fix the InvertChip rendering/lifecycle failure and the highest-impact correctness defects, then spend one week turning the existing feature-rich runner into a coherent, memorable, well-tested game rather than adding more unfinished systems.

**Architecture:** Stabilize the player visual root, corridor camera, movement collision state, pooled-object lifecycle, progression, input, and time-scale ownership first. Build the selected improvement track on those boundaries, using data-driven segment direction and event-driven feedback instead of more global manager coupling. Keep the current Unity and rendering pipeline; validate every track with PlayMode tests, captured frames, and clean PC/Android builds.

**Tech Stack:** Unity 2022.3.62f3, C#, Built-in Render Pipeline, Post Processing Stack v2 3.4.0, Cinemachine 2.10.7, Input System 1.14.2, uGUI/TextMeshPro, Unity Test Framework, existing Blender source assets, existing SciFi/Kenney/audio packs.

**Spec:** This self-contained review document. The human partner's selected track and requested edits must be recorded in §13 before implementation.

---

## Global Constraints

- **Timebox:** seven calendar days, assumed as approximately six focused working hours per day (42 hours). Day 7 is reserved for verification and release, not new features.
- **One track only:** implement the common foundation, one of Tracks A/B/C, and the release gate. Do not combine tracks.
- **No engine/pipeline migration:** keep Unity 2022.3.62f3 and the Built-in Render Pipeline. No URP/HDRP migration, Unity major upgrade, multiplayer, backend, or new monetization work.
- **Preserve existing work:** do not overwrite the current uncommitted `Packages/manifest.json`, `Packages/packages-lock.json`, `.agents/`, or `skills-lock.json` changes. Commit only files owned by each approved task.
- **PC first, Android verified:** keyboard and current touch/sensor paths must both survive. A physical Android device is required for the final mobile sign-off; otherwise mark Android as unverified, not passing.
- **Existing identity stays:** CIPHER, AXIOM Corp, SENTINEL, three-lane runner movement, gadgets, pickups, quests, and persistent progression remain. The selected track changes how well they serve the fantasy, not the game's title or premise.
- **Readability before spectacle:** a player must be able to identify the safe response to every hazard at running speed. Bloom, shake, inversion, particles, and UI must never hide that response.
- **No broad content inflation:** no additional skill-tree tiers, quest pool expansion, online accounts, or large asset-pack replacement in this week.
- **Rights:** every shipped third-party or generated asset needs provenance compatible with `Documentation/references.txt` and the new asset manifest. Public source redistribution and shipping a compiled game are separate permission checks.

## Review Focus

1. **A second InvertChip arrives during either roll transition:** the player root must never rotate, the visual must finish at exactly 0° or 180°, and the overlay/camera must recover. Covered by Tasks 2, 3, and 12–16 as applicable.
2. **Pause, terminal choice, exfil slow-motion, Time-Slow, or hit-stop overlap:** each system must release only its own time-scale request and restore the correct remaining effect. Covered by Task 6 and the final interaction matrix in Task 17.
3. **A pooled segment returns after its pickup was collected or its obstacle was disabled:** every spawn must be playable and visually reset, with no stale coroutine, color, trigger, or inactive pickup. Covered by Task 5.
4. **Low frame rate or a long frame during jump/inversion:** movement must remain stable, grounded state must use collision flags, and the camera must remain inside the corridor. Covered by Tasks 3 and 17.
5. **Fresh profile, existing profile, and profile at level-cap:** XP must accumulate once, unlocks must match saved level, and game-over values must match the just-finished run. Covered by Tasks 4 and 17.

---

# 1. What the Review Established

## 1.1 Current strengths worth preserving

- A complete playable shell already exists: main menu, runner, hazards, pickups, gadgets, HUD, pause, game over, upgrades, quests, and persistent progression.
- The game has a useful technical base: reusable 30-unit segments, weighted configuration, pooling, custom `CharacterController` movement, Cinemachine, Input System actions, and event-driven UI in several systems.
- The cyber-heist premise is stronger than a generic runner. The best improvement is to make **hacking under pressure** and **escaping an adaptive security AI** visible in moment-to-moment play.
- The project already has original Blender sources and a coherent set of environment, UI, icon, font, and sound assets. A wholesale art replacement would waste the week.

## 1.2 Confirmed defects and high-value gaps

| Finding                                                                                                                              | Evidence                                                                                                                                                                                                | Consequence                                                                                                                                                                                              |
| ------------------------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `FlipRoll()` looks for `CIPHER`, but the active visual child is named `Cipher`; failed lookup falls back to rotating the player root | `Assets/Scripts/Player/GravityInversion.cs:101-106`; `Assets/Prefabs/PF_CIPHER2.prefab:223-226`                                                                                                         | The `CharacterController` and all root children rotate instead of only the model. This is a confirmed code defect.                                                                                       |
| The camera rises above the corridor during inversion                                                                                 | `Assets/Scripts/Player/CameraTarget.cs:68-74`; `Assets/Scenes/Game.unity:13576-13585`; `Assets/Prefabs/Segments/PF_Seg_Open.prefab:802-818`; live capture `Documentation/Captures/inversion-during.png` | Live reproduction placed the camera at `Y=5.60` above the ~4.1 m ceiling with collision filtering disabled and showed only the exterior roof/skybox. This is a confirmed cause of the missing-game view. |
| The overlay itself is translucent and the logged revert path runs                                                                    | `Assets/Scenes/Game.unity:8144-8218`; logged `Reverted — CIPHER back on floor` in the existing player log                                                                                               | A permanently opaque tint is not the best explanation. Diagnosis must inspect camera framing and root rotation, not only alpha.                                                                          |
| Distance XP truncates to zero on most frames; `CommitXP()` resets before returning                                                   | `Assets/Scripts/Core/ProgressionManager.cs:44-50,67-99`                                                                                                                                                 | Progression and game-over XP are wrong.                                                                                                                                                                  |
| Slide effective speed is assigned after `CharacterController.Move()` and then overwritten on the next call                           | `Assets/Scripts/Player/PlayerController.cs:194-240`                                                                                                                                                     | The advertised slide speed boost is not applied to the movement step.                                                                                                                                    |
| Pause, terminal, exfil, and Time-Slow each write `Time.timeScale` directly                                                           | `PauseManager.cs`, `NarrativeChoiceUI.cs`, `ExfilCheckpoint.cs`, `GadgetManager.cs`                                                                                                                     | One effect ending can incorrectly clear another effect still active.                                                                                                                                     |
| Terminal choice freezes the entire run for up to five seconds                                                                        | `Assets/Scripts/UI/NarrativeChoiceUI.cs:29-43`                                                                                                                                                          | It contradicts the distinctive “hack terminals on the run” fantasy.                                                                                                                                      |
| Gadget input exists in both action callbacks and legacy polling                                                                      | `PlayerController.cs:78-93`; `GadgetManager.cs:58-65`                                                                                                                                                   | Duplicate input paths make behavior harder to reason about and can cause platform-specific double activation.                                                                                            |
| Pooled lasers and collected pickups do not reset                                                                                     | `SegmentSpawner.cs:62-75`; `LaserGridController.cs:25-30,63-72`; `Collectible.cs:39-45`                                                                                                                 | Recycled lasers stay off and collected pickups never return, so long runs lose hazards and rewards.                                                                                                      |
| Paid/level perks include nonfunctional promises                                                                                      | `SkillTree.cs:46-63,86-90,102-106`; `PlayerHealth.cs:58-69`; `ProgressionManager.cs:136-143`                                                                                                            | Hack Range and Knockback Resistance have no gameplay call sites; level-7/10 flags do not deliver their stated content.                                                                                   |
| Android UI and touch paths contain concrete errors                                                                                   | `GadgetUI.cs:156-166`; `AndroidInputHandler.cs:87-99,129-170,231-260`                                                                                                                                   | Android updates desktop slots twice instead of mobile slots; non-gyro taps can also become swipes, and UI hit-testing uses the wrong pointer ID.                                                         |
| EMP quest and terminal rewards use incorrect event rules                                                                             | `GadgetManager.cs:108-115,140-156`; `QuestManager.cs:50-72,145-149`; `TerminalTrigger.cs:19-30`                                                                                                         | EMP can be offered while locked and completes without 3 affected enemies; ordinary terminals grant exfil quest progress and 100 XP.                                                                      |
| Scene/runtime ownership defects                                                                                                      | Live MCP component read; `PF_CIPHER2.prefab` and `Game.unity`; `ExfilCheckpoint.cs:25-32`; `AudioManager.cs:13-16,76-80`                                                                                | CIPHER has two PlayerHealth components, the exfil overlay lookup cannot find an inactive object, and persistent music pitch leaks into later runs.                                                       |
| Hazard tuning has ineffective values                                                                                                 | `DronePatrol.cs:73-88`; `TurretController.cs:96-126`; `DifficultyManager.cs:129-141`; `LaserGridController.cs:32-44`                                                                                    | Drone settings are overwritten, turret firing bypasses tracking alignment, and all negative laser heights clamp to the same value.                                                                       |
| Effects and projectiles allocate without bounds                                                                                      | `HitFlash.cs:51-54`; `CollectibleManager.cs:29-36`; `DronePatrol.cs:92-115`                                                                                                                             | Every hit creates new `Material` instances that are not destroyed, every shard triggers a disk `PlayerPrefs.Save()`, and off-range drones instantiate projectiles that players cannot see.               |
| No automated project tests exist yet                                                                                                 | No test files or `*.Tests.asmdef` under `Assets/`                                                                                                                                                       | Every correctness claim currently relies on manual PlayMode checks; Tasks 2–7 introduce the first test assemblies.                                                                                       |
| Android cannot use desktop file I/O for packaged StreamingAssets                                                                     | `SegmentSpawner.cs:121-129`                                                                                                                                                                             | Android falls back to different ScriptableObject balance rather than the shipped JSON overrides.                                                                                                         |
| Documentation and shipped behavior have drifted                                                                                      | `README.md` lists four collectible types while code/scene include InvertChip; several historical guides contain superseded instructions                                                                 | The historical documents should remain as history, not be treated as the current design authority.                                                                                                       |

## 1.3 InvertChip diagnosis status

**Live-confirmed through Unity MCP:** `transform.Find("CIPHER")` returns null, the player root rotates to 180°, and the camera reaches `Y=5.60`. `Documentation/Captures/inversion-during.png` shows only the exterior roof and skybox. Four seconds after the three-second test effect, `Documentation/Captures/inversion-after.png` shows normal corridor rendering restored, the root at 0°, overlay off, and camera at `Y=2.80`.

**Still unverified:** the exact _permanent_ solid-color lock reported by the human partner did not occur in this short live run. Repeated pickup, pause, Time-Slow, terminal/exfil overlap, death/restart, and low-frame-rate tests remain mandatory. Do not claim the persistent variant is fixed until that matrix passes. Do not apply an untested post-processing workaround or replace the render pipeline.

**Two possible fix scopes:**

- **Minimal patch:** change the child-name lookup and lower the camera. Fast, but leaves repeated-pickup cleanup, inverted ceiling contact, and interruption behavior fragile.
- **Robust fix (recommended):** use an explicitly assigned visual root, guaranteed cleanup, collision-flag-based surface state, and a fixed-offset corridor-safe camera. This is the scope in Tasks 2–3.

---

# 2. Improvement Track Options

All options include the common foundation and release gate. Estimates are for the four days between foundation and release.

| Track                                                             | Player-facing result                                                                                                                                                                      | Main trade-off                                                                                                               | Effort/risk         | Best choice when                                                                             |
| ----------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- | ------------------- | -------------------------------------------------------------------------------------------- |
| **A — Polished Endless Heist + SENTINEL Set Piece (recommended)** | Preserves the GDD's endless structure; adds fair curated pacing, a visible gadget-gated SENTINEL encounter, strong game feel, visual coherence, onboarding, and better HUD/audio feedback | Strongest fit with the original design and final report, but the encounter must stay small enough to finish                  | 4 days; medium      | The best default, including when reliability and identity are both priorities                |
| **B — The Signature Heist Run**                                   | Replaces endless structure with a 3–5 minute phased mission: infiltration → vault breach → lockdown escape, on-the-run hack choices, and a real win state                                 | Potentially very cinematic, but deliberately changes the original “no last room” structure and carries more integration risk | 4 days; medium–high | A finite showcase mission is preferable to preserving endless play, and Day 1 passes cleanly |
| **C — Score-Attack Systems Remix**                                | Keeps endless play and adds flow/combo scoring, near-miss rewards, tactical pickups, seeded runs, and local score chasing                                                                 | Highest replayability and lowest art dependency, but can feel systems-heavy rather than cinematic                            | 4 days; medium      | Competitive replayability matters more than a visible SENTINEL encounter or finite mission   |

### Recommendation

Choose **Track A**. The original GDD explicitly describes an endless heist, while the final project report identifies a visible SENTINEL encounter as a major unrealized improvement. A small, telegraphed, gadget-gated set piece addresses both without replacing the game's structure or building a separate boss arena.

Choose **Track B** only if a finite showcase mission is the preferred product direction and the Day 1 exit gate passes. It reuses existing segments, hazards, gadgets, and UI, but it is a structural change rather than a polish pass.

Choose **Track C** only if score optimization is the experience you most want players to talk about. Do not add online leaderboards this week; use a local run history and a deterministic daily seed.

### Explicit non-goals for all tracks

- No open-world layout, full combat system, dialogue tree expansion, cinematic video generation, or new playable character.
- No full character-animation production or another Mixamo attempt; the final report confirms CIPHER is currently static. Use small procedural lean/landing/action motion where useful.
- No new backend, cloud save, achievements, ads, in-app purchases, or multiplayer.
- No large procedural-generation rewrite. Curate and validate the existing segment system.
- No “top game” claim based on feature count. Success means a reliable, legible, distinctive, well-presented vertical slice.

---

# 3. File and Responsibility Map

## Existing files to modify

- `Assets/Scripts/Player/GravityInversion.cs` — owns only inversion duration, visual roll, overlay, and guaranteed restoration.
- `Assets/Scripts/Player/PlayerController.cs` — owns movement velocity, active-surface contact, and input callback lifecycle; never rotates its root for a visual effect.
- `Assets/Scripts/Player/CameraTarget.cs` — supplies bounded normal/inverted follow positions.
- `Assets/Scenes/Game.unity` — explicit visual reference and Cinemachine configuration.
- `Assets/Scripts/Core/ProgressionManager.cs` and `GameManager.cs` — correct XP accumulation/commit and run-result display.
- `Assets/Scripts/Core/SegmentSpawner.cs`, `Collectible.cs`, and obstacle scripts — deterministic pool reset and, where selected, curated direction.
- `Assets/Scripts/Core/PauseManager.cs`, `GadgetManager.cs`, `Obstacles/ExfilCheckpoint.cs`, `UI/NarrativeChoiceUI.cs` — route time effects through one owner.
- `Assets/Scripts/UI/GadgetUI.cs` and `Core/AndroidInputHandler.cs` — correct mobile slot updates, gesture arbitration, and touch/UI separation.
- `Assets/Scripts/Obstacles/DronePatrol.cs`, `TurretController.cs`, `DroneProjectile.cs`, `LaserGridController.cs`, and `Core/DifficultyManager.cs` — make hazard tuning real, readable, and frame-rate safe.

## New shared files

- `Assets/Scripts/Core/TimeScaleManager.cs` — named, independently released time-scale requests; restores `fixedDeltaTime` from a captured baseline.
- `Assets/Scripts/Core/IPoolResettable.cs` — `OnPoolGet()` / `OnPoolRelease()` contract for spawned segment children.
- `Assets/Tests/PlayMode/SentinelBreach.PlayModeTests.asmdef` and focused test fixtures — regression coverage for the foundation and selected track.
- `Documentation/ArtBible.md` — one-page visual contract with semantic palette and readability rules.
- `Documentation/AssetManifest.json` — source, license, generation/edit history, and approval state for shipped assets.
- `Documentation/QA_Report.md` — commands, hardware, results, captures, unresolved issues, and build proof.

## Track-specific files (create only for the selected track)

- **A:** `SegmentDirector.cs`, `SentinelEncounterController.cs`, `RunFeedbackManager.cs`.
- **B:** `MissionDirector.cs`, `LockdownPursuit.cs`, `RunPhase.cs`.
- **C:** `ScoreManager.cs`, `RunSeedService.cs`, `RunModifierData.cs`.

Do not create all of these files during implementation.

---

# 4. Common Foundation — Days 1–2, with Task 7 completed before track work on Day 3

## Task 1: Restore Point, Tooling, Baseline, and Reproduction

**Files:**

- Create: `Documentation/QA_Report.md`
- Modify only if needed: `.gitignore` for local capture output
- No game code changes

**Interfaces:**

- Produces: baseline captures, reproduction notes, initial test/build status, and a restorable branch/commit recorded in `QA_Report.md`.

- [x] **Step 1: Create a safe restore point**

  Created branch `implementation/track-a` from `fix/remaining-issues` at `b4b7851`; copied 219 source/scene/prefab/config files (~3.0 MB) to `Temp/restore/track-a-baseline`. Existing package/skill changes remain unstaged and untouched.

- [x] **Step 2: Establish a working inspection path**

  Unity MCP is connected and was used against Unity 2022.3.62f3. Unity CLI 1.4.0 is installed, but this project does not include `com.unity.pipeline`; no package changes were made to add another bridge. Blender MCP is connected; its current scene is an unsaved default cube and has not been modified.

- [ ] **Step 3: Capture the current baseline**

  Capture main menu, ordinary gameplay, busiest combat/UI, start of inversion, inverted ceiling run, immediately after reversion, and 10 seconds after reversion. Record camera/target/player positions and rotations, overlay active/alpha state, and console output. Use the same seed or a temporary reproducible pickup setup that is removed after diagnosis. Planning already produced `Documentation/Captures/inversion-before.png`, `inversion-during.png`, and `inversion-after.png`; reuse them as the initial camera/root evidence and add the missing menu/combat/permanent-lock cases.

- [ ] **Step 4: Run the existing project checks**

  Run EditMode and PlayMode test discovery, a clean Windows build, and an interactive launch. No project tests or test asmdef exist yet, so discovery is expected to be empty until Tasks 2–7 add `Assets/Tests/PlayMode`. Note that the automated launch attempted during planning exited early without an error; reproduce interactively before classifying it as a game defect. Run an Android smoke launch if a device is available.

- [ ] **Step 5: Score the visual baseline and commit the report**

  Score palette discipline, style uniformity, lighting depth, silhouette, UI intentionality, and feedback visibility from 1–5. Do not invent a score without captures. Commit only `Documentation/QA_Report.md` and any intentional ignore rule. The current `.gitignore` un-ignores only this plan; when a later task creates `QA_Report.md`, `ArtBible.md`, `AssetManifest.json`, or `StorePageDraft.md`, add an explicit negation for that file in the same commit while keeping local captures and build artifacts ignored.

**Exit gate:** the issue is reproducible or explicitly marked intermittent with evidence; a clean baseline build launches interactively; Track B remains eligible only if this takes no more than one day including Tasks 2–3.

## Task 2: Make Inversion Visual-State Restoration Deterministic

**Files:**

- Modify: `Assets/Scripts/Player/GravityInversion.cs`
- Modify: `Assets/Scenes/Game.unity`
- Create: `Assets/Tests/PlayMode/InversionVisualTests.cs`
- Create: `Assets/Tests/PlayMode/SentinelBreach.PlayModeTests.asmdef`

**Interfaces:**

- Add `[SerializeField] private Transform visualRoot` and assign the active `Cipher` child in the scene/prefab.
- Keep `public bool IsInverted { get; }` and `public void Activate()` for existing callers.
- Repeated `Activate()` calls extend the current inverted hold duration; they do not stop an in-progress roll.
- Restoration leaves the controller root at its original rotation, the visual at exactly 0°, `IsInverted == false`, and the overlay inactive.

- [x] **Step 1: Write failing tests**

  Add `Activate_RollsOnlyCipherVisualRoot`, `ReactivateDuringRoll_ExtendsInversionAndRestoresOverlay`, and `ReactivateDuringReturnRoll_ReentersInvertedStateWithoutRotatingRoot`. Assert exact final visual rotation, unchanged controller root, inactive overlay, and false inversion state.

- [x] **Step 2: Verify the tests fail against the current behavior**

  The old code failed all three cases: the root rotated and the `Cipher` child did not receive the intended roll on retrigger.

- [x] **Step 3: Implement explicit visual targeting and guaranteed cleanup**

  Removed the root fallback. The component caches the visual's original local rotation, uses one activation coroutine with an extendable expiry time, and restores gravity/visual/overlay in `finally` plus disable/destroy cleanup. A missing visual reference logs an error and never rotates the controller (missing-reference-specific test still pending).

- [x] **Step 4: Wire and harden the scene**

  Assigned `Cipher` to `visualRoot`. Set the inversion overlay `raycastTarget` off and preserved alpha ≤0.18. No post-processing workaround was added.

- [x] **Step 5: Verify and commit**

  Unity MCP PlayMode tests pass 3/3; live capture confirms corridor rendering during inversion and after expiry. Commit: `2d76651` (`GravityInversion.cs`, scene wiring, and inversion tests).

## Task 3: Repair Active-Surface Movement and the Corridor Camera

**Files:**

- Modify: `Assets/Scripts/Player/PlayerController.cs`
- Modify: `Assets/Scripts/Player/CameraTarget.cs`
- Modify: `Assets/Scenes/Game.unity`
- Create: `Assets/Tests/PlayMode/InversionMovementAndCameraTests.cs`

**Interfaces:**

- `CharacterController.Move()` supplies `CollisionFlags`; `Below` is normal support and `Above` is inverted support.
- `OnJump()` applies `+jumpForce` from normal support and `-jumpForce` from inverted support.
- `effectiveSpeed` is assigned to `move.z` before the movement call.
- Camera target exposes separate normal/inverted bounds; it no longer adds a blanket 1.5 m inversion offset.

- [x] **Step 1: Write failing movement tests**

  Added `NormalSupport_AllowsUpwardJump`, `InvertedSupport_AllowsDownwardJump`, `SlideBoost_AffectsImmediateMovementStep`, `Expire_DownwardVelocityIsNotAccumulatedAgainstCeiling`, and `CameraTarget_StaysBelowCorridorCeilingDuringInversion` in `MovementAndCameraTests.cs`.

- [x] **Step 2: Implement collision-flag surface handling**

  `CharacterController.Move()` flags now determine support (`Below` normal, `Above` inverted); jumps move away from the active surface, support contact keeps vertical velocity bounded, and the unreachable world-Y clamp is no longer the grounding source. The existing custom gravity model remains.

- [x] **Step 3: Replace the camera body with a bounded runner shot**

  Configured a **Transposer**, World Space binding, Follow Offset `(0, 1.6, -5.0)`, and damping `(0.15, 0.25, 0.1)`, Composer on `CameraTarget`, normal bounds `0.5–1.4`, inverted bounds `0.8–1.8`, FOV 58°, and Cinemachine Collider against Default/environment layer with Pull Camera Forward and radius 0.2. Live measurement while inverted: camera Y `3.32`, under the `3.65` ceiling limit.

- [ ] **Step 4: Run transition and frame-rate checks**

  Activation/retrigger/expiry and live ceiling contact were checked at the Editor's current frame rate. The planned 30 FPS, 60 FPS and induced-long-frame matrix, plus death/restart camera cases, remain to run.

- [x] **Step 5: Verify and commit**

  PlayMode regression suite passed and live before/during/recovery captures show the corridor remains visible; the permanent solid-background variant was not reproduced. Commit: `6dbe830` (`PlayerController.cs`, `CameraTarget.cs`, scene configuration, and tests).

## Task 4: Correct Progression and Run-Result Accounting

**Files:**

- Modify: `Assets/Scripts/Core/ProgressionManager.cs`
- Modify: `Assets/Scripts/Core/GameManager.cs`
- Inspect and correct only if still mismatched: `Assets/ScriptableObjects/Quests/Q_EMPEnemies.asset`
- Create: `Assets/Tests/PlayMode/ProgressionTests.cs`

**Interfaces:**

- `GetXPEarnedThisRun()` returns uncommitted run XP.
- `CommitXP()` returns the amount just committed; a second call in the same run commits nothing and returns 0.
- `GameManager.FinalizeRunProgress()` is idempotent, stores best distance and commits XP, and is used by death and quit-to-menu.
- `GameManager.HandleDeath()` reads earned XP once, finalizes once, and displays that same amount.
- `SkillTree.GetHackRangeBonus()` modifies pickup trigger range; `SkillTree.GetKnockbackResistance()` multiplies damage knockback force.
- `ProgressionManager.OnTerminalHacked()` grants a distinct 25 XP reward; only real exfil events grant 100 XP.

- [x] **Step 1: Write failing tests**

  Added `DistanceXp_AccumulatesAcrossFrames`, `CommitXP_ReturnsEarnedAndIsIdempotent`, `QuitToMenu_CommitsExactlyOnce`, `ExistingProfile_UnlocksExpectedGadgetSlots`, `GameOver_DisplaysSameXpAsCommitted`, `ShardPickup_PersistsExactlyOnceImmediately`, `PaidPerksChangeGameplayValues`, `LockedEmpQuestCannotRoll`, `EmpQuest_RequiresThreeActiveEnemies`, `RunFinalization_CommitsExactlyOnceAndStoresBestDistance`, `RunFinalization_FlushesPendingShardSave`, and `TerminalIsNotAnExfilReward` in `ProgressionTests.cs`.

- [x] **Step 2: Correct XP, currency, and run finalization**

  `xpAccumulator` replaces per-frame truncation; the player reference is cached; `CommitXP()` captures and returns the committed amount; the commit guard remains. Shard totals use immediate `SetInt` with throttled `Save()` and run-finalization/pause/quit flush hooks. Death, restart, and both menu-exit paths use one idempotent finalizer.

- [x] **Step 3: Make purchases and quest/reward rules honest**

  Hack Range expands pickup triggers and Knockback Resistance scales `PlayerHealth` knockback. EMP quests are filtered before unlock and only count a use that reports at least three unique enemies. Terminal hacking awards 25 XP; only real exfil events award 100 XP. The unused level-7/10 Ghost reward flags/messages were removed; no replacement reward was added.

- [ ] **Step 4: Verify fresh, existing, and cap profiles**

  Existing-profile slot restoration, 100 m XP accumulation, and perk effects are tested. Fresh-profile initialization, max-level/no-overflow and complete death/restart/quit flows still need the final profile matrix.

- [x] **Step 5: Commit**

  Commit `6e53854` (`ProgressionManager`, `GameManager`, `CollectibleManager`, `QuestManager`, `GadgetManager`, `TerminalTrigger`, `PlayerHealth`, `Collectible`, `PauseManager`, and progression tests).

## Task 5: Make Pooled Segments Fresh on Every Spawn

**Files:**

- Create: `Assets/Scripts/Core/IPoolResettable.cs`
- Modify: `Assets/Scripts/Core/SegmentSpawner.cs`, `Assets/Scripts/Core/Collectible.cs`, `Assets/Scripts/Core/AudioManager.cs`
- Modify: affected obstacle/effect scripts, `Assets/Scripts/Player/HitFlash.cs`, `Assets/Scripts/Obstacles/ExfilCheckpoint.cs`, `Assets/Scenes/Game.unity`, and `Assets/Prefabs/PF_CIPHER2.prefab` as needed
- Create: `Assets/Tests/PlayMode/PoolResetTests.cs`

**Interfaces:**

- `IPoolResettable.OnPoolGet()` restores active state, transforms relevant to gameplay, trigger flags, material state, and timers.
- `IPoolResettable.OnPoolRelease()` stops owned coroutines and releases transient effects.
- `SegmentSpawner` forwards both callbacks to every resettable child on get/release.
- `ExfilCheckpoint` receives an explicit active-scene UI reference; it never uses `GameObject.Find()` for an inactive overlay.
- `AudioManager` resets run-scoped pitch/filter state on new-run entry while preserving user volume settings.

- [ ] **Step 1: Write failing recycle tests**

  Add `CollectedPickup_ReappearsOnLaterSpawn`, `RecycledLaser_RestartsTiming`, `TriggeredTerminal_CanTriggerOnLaterSpawn`, `DisabledObstacle_ReturnsWithAuthoredState`, `ExfilOverlay_ActivatesOnCheckpoint`, `PlayerHasSingleHealthComponent`, `HitFlash_ReusesMaterialsAcrossHits`, and `NewRunMusicPitchStartsAtBaseline`.

- [ ] **Step 2: Implement reset forwarding and per-system ownership**

  Reset through a segment-root contract, not name matching or global searches. Restart laser timing from `OnEnable()` after stopping old coroutines. Recompute collectible bob origin on spawn. Stop stale coroutines before restoring timers. Reuse cached flash materials in `HitFlash` and destroy runtime-created materials on teardown instead of allocating per hit. Preserve the existing pool dictionaries and public spawn configuration.

- [ ] **Step 3: Repair scene ownership without changing the architecture**

  Wire the exfil overlay explicitly, remove the duplicate scene-added `PlayerHealth` after checking references so exactly one remains, and reset persistent music pitch on run start. Keep the surviving health component's configured hit particles/knockback values.

- [ ] **Step 4: Run a long recycle test**

  Reuse each segment prefab at least 20 times. Expected: identical initial gameplay state each time, lasers restart, pickups return, no inactive overlays or increasing live coroutine/projectile/material counts, and no material-state leakage.

- [ ] **Step 5: Commit**

  Commit the reset contract, affected runtime/scene scripts and wiring, and recycle tests.

## Task 6: Centralize Time Effects and Remove Duplicate Input/Movement Paths

**Files:**

- Create: `Assets/Scripts/Core/TimeScaleManager.cs`
- Modify: `Assets/Scripts/Core/PauseManager.cs`, `Assets/Scripts/Core/GadgetManager.cs`, `Assets/Scripts/Obstacles/ExfilCheckpoint.cs`, `Assets/Scripts/UI/NarrativeChoiceUI.cs`
- Modify: `Assets/Scripts/Player/PlayerController.cs`, `Assets/Scripts/UI/GadgetUI.cs`, `Assets/Scripts/Core/AndroidInputHandler.cs`
- Create: `Assets/Tests/PlayMode/TimeScaleAndInputTests.cs`

**Interfaces:**

- `TimeScaleManager.Request(TimeScaleChannel channel, float scale)` and `Release(TimeScaleChannel channel)`.
- Channels: `Pause`, `Terminal`, `Exfil`, `HitStop`, `TimeSlow`. Active requests resolve deterministically; Pause wins, otherwise the lowest nonzero scale wins. Every release restores the remaining request or baseline 1.0 and the captured base fixed timestep.
- `NarrativeChoiceUI.ShowChoice()` opens a compact prompt, requests Terminal scale 0.35 for 1.25 real seconds, and resolves to **no hack** on timeout. A terminal never sets timeScale 0 in any track.

- [ ] **Step 1: Write failing overlap tests**

  Add `ResumeDuringTimeSlow_KeepsTimeSlow`, `TimeSlowEndingDuringPause_DoesNotUnpause`, `ExfilEndingDuringTerminalChoice_KeepsTerminalScale`, `ReleaseLastRequest_RestoresBaseFixedDeltaTime`, `TerminalDoesNotPauseRun`, `TerminalTimeoutHasNoFreeReward`, `GameplayGadgetBlockedWhilePaused`, `AndroidSlotsUpdateIndependently`, `SwipeDoesNotAlsoTap`, and `UiHitTestUsesTouchFingerId`.

- [ ] **Step 2: Route every time-scale writer through the manager**

  Real-time waits remain real-time for Time-Slow and unscaled UI. Gameplay inversion/roll timing remains scaled so pause freezes it consistently. Replace the full-screen five-second terminal pause with the shared 0.35-scale, 1.25-real-second compact choice and no-reward timeout. No system writes `Time.timeScale` or `Time.fixedDeltaTime` directly afterward.

- [ ] **Step 3: Remove duplicate gadget polling and clean up actions**

  Keep Input System action callbacks as the PC path and the existing Android public activation path. Unsubscribe callbacks and dispose `CipherInputActions` in `OnDisable()`. Block gameplay gadget/movement activation while paused, in a modal, or after game over. Align documented Pause bindings with actual behavior.

- [ ] **Step 4: Repair Android slot and gesture arbitration**

  Use `androidSlots[i]` in the Android loop and remove the duplicate desktop processing. Classify a touch as a tap only after it fails swipe thresholds; do not jump/slide on initial `TouchPhase.Began`. Use the touch's `fingerId` for UI hit-testing so UI touches never leak into gameplay.

- [ ] **Step 5: Verify and commit**

  Expected: overlap tests pass; one press/swipe causes one activation; mobile cooldown/lock UI matches the activated slot; pause/resume does not change gadget cooldown semantics. Commit the manager, migrated callers, input cleanup, Android fixes, and tests.

## Task 7: Repair Hazard Behavior and Cross-Platform Configuration

**Files:**

- Modify: `DronePatrol.cs`, `TurretController.cs`, `DroneProjectile.cs`, `LaserGridController.cs`, `DifficultyManager.cs`, `SegmentSpawner.cs`
- Create: `Assets/Tests/PlayMode/HazardAndConfigTests.cs`

**Interfaces:**

- Drone patrol uses one coherent local-space motion equation preserving origin X, amplitude, frequency, bob, and phase.
- Turret firing requires the tracking head to be within a small tested aim tolerance; slower tracking now has a real effect.
- Projectile movement sweeps from previous to proposed position and reports the first valid hit rather than relying only on discrete trigger overlap.
- Segment configuration loads asynchronously through Unity's StreamingAssets-aware request path on Android, with direct file I/O only where supported.

- [ ] **Step 1: Write failing tests**

  Add `DroneMotionPreservesPhaseFrequencyBobAndOrigin`, `DronesOutsideRangeDoNotFire`, `TurretDoesNotFireBeforeAimAlignment`, `LaserLevelsProduceDistinctReadableHeights`, `FastProjectileCannotSkipThinTarget`, `AndroidJsonMatchesPcJson`, and `InvalidSegmentConfigDoesNotInfiniteLoop`.

- [ ] **Step 2: Implement one correct behavior per hazard**

  Remove the second drone position assignment, gate turret fire on aim alignment, gate drone projectile instantiation by range and target visibility, use positive measured laser root offsets that produce distinct jump/slide responses, and sweep projectile movement. Audit every laser pattern at running speed rather than accepting arbitrary heights.

- [ ] **Step 3: Make configuration loading portable and bounded**

  Load JSON before initial spawn through `UnityWebRequest` on packaged platforms, retain direct file reading where supported, and use the same parsed data on PC/Android. If no valid config/prefab can be selected, log a useful error and advance or stop initialization—never leave `nextSpawnZ` unchanged inside a `while` loop.

- [ ] **Step 4: Verify and commit**

  Run hazard tests plus PC/Android config parity and a long-frame projectile check. Commit the hazard/config corrections and tests.

---

# 5. Track A — Polished Endless Heist + SENTINEL Set Piece (Recommended, Four Days)

## Task A1: Curate Fair, Varied Segment Direction

**Files:**

- Create: `Assets/Scripts/Core/SegmentDirector.cs`
- Modify: `SegmentSpawner.cs`, `SegmentConfig.cs`, `Assets/StreamingAssets/segment_config.json`
- Create: `Assets/Tests/PlayMode/SegmentDirectorTests.cs`

**Interfaces:**

- `SegmentDirector.NextSegment(distance, sentinelTier)` returns a `SegmentConfig`.
- `SegmentSpawner` asks the director instead of making an independent unseeded weighted roll.

- [ ] Add `SameSeed_ProducesSameSequence`, `NoUnfairImmediateRepeat`, and `EveryHazardSequenceHasRecoveryWindow` failing tests.
- [ ] Implement seeded shuffle bags, anti-repeat rules, authored difficulty bands, and recovery segments. Preserve weighted configs as inputs, not the whole decision.
- [ ] Audit prefab safe lanes and telegraph distances; record any impossible pattern rather than allowing it into the pool.
- [ ] Run 100 seeded sequences and commit the director, config, audit, and tests.

## Task A2: Give SENTINEL a Visible, Gadget-Gated Set Piece

**Files:**

- Create: `Assets/Scripts/Core/SentinelEncounterController.cs`
- Modify: `SegmentDirector.cs`, `SentinelManager.cs`, gadget/obstacle events, existing drone or terminal presentation
- Create/modify: lightweight telegraph VFX and `Assets/Tests/PlayMode/SentinelEncounterTests.cs`

**Interfaces:**

- `SentinelEncounterController.BeginEncounter()` runs one 45–60 second encounter at a guaranteed exfil milestone, not a separate arena.
- Telegraph → dodge window → counter window repeats a small number of times. EMP creates the main counter window; Time-Slow and Ghost remain useful alternatives.
- Completion escalates the endless run; failure uses normal health/death behavior. There is no separate boss-health currency or combat moveset.

- [ ] Write `EncounterStartsAtGuaranteedMilestone`, `EveryAttackHasMinimumTelegraph`, `EmpOpensCounterWindow`, and `EncounterEndRestoresNormalSpawning` failing tests.
- [ ] Reuse the existing drone/terminal silhouette, lasers, projectiles, lane prompts, and audio. Implement two attacks maximum and three counter cycles maximum; no new boss arena or combat system.
- [ ] Let Stealth/Brute Force alter the encounter visibly: safer timing vs greater reward/aggression. Guarantee that the first encounter occurs during an ordinary 15-minute demonstration, preferably around 500 m after measured pacing.
- [ ] Verify fresh and upgraded profiles, inversion/time-scale overlap, death/restart, and mobile readability; capture the encounter and commit.

## Task A3: Establish the Visual Contract and Upgrade Representative Segments

**Files:**

- Create: `Documentation/ArtBible.md`
- Modify: representative corridor prefabs/materials/lighting and PPv2 profile
- Optional: edit existing Blender assets only after one visual target is approved
- Create: `Documentation/AssetManifest.json`

**Visual starting contract:**

- Background: deep navy `#07111F`; neutral text `#B7C6D9`; interactive cyan `#26D9E8`; threat coral `#FF4D5E`; reward amber `#FFD166`; inversion violet `#9B6CFF`.
- Environment stays lower contrast than hazards/rewards. Shape + icon + motion reinforce every color cue.

- [ ] Capture one representative hero frame before changing assets; approve the palette, silhouette, material, lighting, and HUD fragment as the visual target.
- [ ] Apply the target to 2–3 high-frequency segment families: practical light strips, selective signage/decals, restrained fog, and readable hazard/reward accents.
- [ ] Tune PPv2 from the currently disabled Bloom state only after capture; begin near threshold 1.1/intensity 0.35 and disable it on tiers where readability or performance suffers. Do not migrate pipelines.
- [ ] Validate at PC and Android quality tiers, record provenance, and commit only approved assets/settings.

## Task A4: Simplify Onboarding, HUD, Feedback, and Audio

**Files:**

- Create: `Assets/Scripts/Core/RunFeedbackManager.cs`
- Modify: `Game.unity`, `MainMenu.unity`, HUD/menu scripts, `AudioManager.cs`, pickup/health/gadget/milestone call sites
- Create: one AudioMixer asset and minimal settings UI
- Optional: add a small set of licensed jump/slide/hack/UI/alarm clips

**Interfaces:**

- Existing gameplay events call `RunFeedbackManager`; it owns scale-pop, floating text, particles, sound, shake, and unscaled UI tweens rather than duplicating them per system.

- [ ] Add `PickupFeedback_ReturnsScaleBaseline` and `MilestoneFeedback_DoesNotBlockInput` failing tests; implement restrained lane lean, landing squash, pickup pop, gadget trail/ring, tier-up sting/banner, and hit feedback using existing effects where possible.
- [ ] Add a 20–30 second teach-through-play opening: lane prompt, jump/slide prompt, gadget prompt, then terminal/threat goal; no text wall.
- [ ] Prioritize health, distance/goal, threat, shards, and gadgets; move secondary quest detail behind a compact panel. Add safe-area fitting, keyboard/gamepad focus, and reduced-shake/reduced-flash options.
- [ ] Route Music/SFX/Ambience/UI buses, add squared-slider dB mapping, and vary repeated cues slightly. Use a threat stinger before adding adaptive music complexity.
- [ ] Verify 1280×720, 1920×1080, 2560×1080, and phone safe-area captures plus feedback baselines; commit UI/audio/feedback and evidence.

---

# 6. Track B — The Signature Heist Run (Four Days)

## Task B1: Add a Finite Mission Phase Owner and Real Win State

**Files:**

- Create: `Assets/Scripts/Core/RunPhase.cs`, `MissionDirector.cs`
- Modify: `GameManager.cs`, `SegmentSpawner.cs`, `SentinelManager.cs`, `ExfilCheckpoint.cs`
- Create: `Assets/Tests/PlayMode/MissionDirectorTests.cs`

**Interfaces:**

- `RunPhase { Infiltration, VaultBreach, LockdownEscape, Completed, Failed }`.
- `MissionDirector` is the single phase owner; `GameManager` presents state and does not independently advance mission phases.
- Starting targets: Infiltration 0–500 m, VaultBreach 500–1100 m, LockdownEscape 1100–1600 m, successful exfil at 1600 m. Tune from measured play, not feature expansion.

- [ ] Write `DistanceThresholds_AdvanceEachPhaseOnce`, `ExfilAtTarget_CompletesMission`, and `RestartAfterWin_StartsCleanInfiltration` failing tests.
- [ ] Implement phase transitions, phase-specific segment selection, a visible objective, and success/results screen. Keep death/restart on the existing GameManager path.
- [ ] Force milestone/exfil segments at phase boundaries rather than relying on random checkpoints.
- [ ] Complete and restart two full runs in PlayMode; commit the mission owner, tests, and UI.

## Task B2: Replace Terminal Pauses with On-the-Run Hacking

**Files:**

- Modify: `NarrativeChoiceUI.cs`, `NarrativeState.cs`, `TerminalTrigger.cs`, `ProgressionManager.cs`, `SegmentSpawner.cs`
- Modify: `CipherInputActions.inputactions` and generated wrapper only through normal Input System regeneration
- Create: `Assets/Tests/PlayMode/TerminalFlowTests.cs`

**Interfaces:**

- Left/right or swipe selects during the shared non-blocking terminal prompt from Task 6; timeout still means **no hack**, not free Stealth.
- `NarrativeState.CurrentRoute` affects the next three eligible segments through spawn-time configuration, not only currently active objects found by global search.

- [ ] Write `StealthChangesNextThreeSegments` and `BruteForceHasCostAndReward` failing tests.
- [ ] Implement compact prompt/input and spawn-time route effects. Stealth favors longer safe windows and fewer immediate rewards; Brute Force grants shards/EMP but raises trace/threat. Prevent unlimited stacking.
- [ ] Separate terminal XP/quest events from exfil events; terminal contact is not a 100 XP exfil reward.
- [ ] Verify keyboard, pointer, touch, pause overlap, and repeated terminal triggers; commit.

## Task B3: Stage the Lockdown Escape

**Files:**

- Create: `Assets/Scripts/Core/LockdownPursuit.cs`
- Modify: `MissionDirector.cs`, `GameManager.cs`, relevant HUD/VFX/audio
- Create: `Assets/Tests/PlayMode/LockdownPursuitTests.cs`

**Interfaces:**

- `LockdownPursuit.Begin(player)` starts only in LockdownEscape; `GapMeters` is read by HUD/audio; `CatchPlayer()` uses the normal death path.
- The pursuit is a readable security wall/trace behind the player, not an invisible random stat check.

- [ ] Write `PursuitOnlyStartsInEscape`, `DamageCostsGap`, `CleanPlayDoesNotRandomlyCatchPlayer`, and `CatchTriggersNormalFailure` failing tests.
- [ ] Implement a starting 12 m gap, bounded catch-up behavior, clear alarm/light telegraphing, and gap penalties for hits/failed hacks. Dash and clean route choices must matter.
- [ ] Reuse existing emissive/laser materials and alarm sounds; add speed lines and escalating music/filter only after the chase is proven fair.
- [ ] Playtest at all SENTINEL tiers and with fresh/upgraded profiles; commit the pursuit, tests, and presentation.

## Task B4: Deliver a Short Cinematic Presentation Pass

**Files:**

- Create: `Documentation/ArtBible.md`, `Documentation/AssetManifest.json`
- Modify: representative segment lighting/materials, mission intro/outro UI, AudioManager/mixer
- Optional: one existing Blender hero-prop cleanup, not a full asset catalog

- [ ] Establish the same semantic palette and representative hero-frame target described in Task A3.
- [ ] Give each phase a lightweight identity: cool infiltration, high-contrast vault, coral lockdown; change practical lights/profile blend without hiding hazards.
- [ ] Add a skippable ≤2 second mission title, phase stingers, and a ≤3 second successful-exfil beat. Do not lock the player into an unskippable cinematic.
- [ ] Add Music/SFX/Ambience/UI routing, reduced-shake/reduced-flash options, and capture all three phases at PC/Android quality tiers; commit approved presentation work.

---

# 7. Track C — Score-Attack Systems Remix (Four Days)

## Task C1: Add Readable Flow Scoring and Near-Miss Rewards

**Files:**

- Create: `Assets/Scripts/Core/ScoreManager.cs`
- Modify: GameManager and hazard/pickup/gadget events
- Create: `Assets/Tests/PlayMode/ScoreManagerTests.cs`

**Interfaces:**

- `ScoreManager.Notify(ScoreEventType type, int baseValue)`; expose `Score`, `FlowMultiplier`, and change events.
- Flow rises through clean movement/hacks/pickups, decays after a clearly shown grace period, and drops on damage.

- [ ] Write `CleanActionsIncreaseFlow`, `DamageDropsFlow`, `NearMissAwardsOncePerHazard`, and `RestartClearsRunScore` failing tests.
- [ ] Implement one authoritative score event stream and trigger-based near-miss detection; no physics overlap every frame for every hazard.
- [ ] Add compact multiplier animation and score breakdown on the result screen; do not add more currencies.
- [ ] Verify identical events cannot score twice and commit.

## Task C2: Rebalance Gadgets and Pickups Around Decisions

**Files:**

- Modify: `GadgetManager.cs`, `CollectibleManager.cs`, `GravityInversion.cs`, `GhostChipEffect.cs`, pickup configs/prefabs
- Create: `Assets/Tests/PlayMode/TacticalPickupTests.cs`

- [ ] Write `RepeatedGhostPickupDoesNotLeaveObstaclesDisabled`, `RepeatedInvertExtendsWithoutStateRestart`, and `PickupValueMatchesConfiguredReward` failing tests.
- [ ] Make repeated Ghost/Invert pickups deterministic; ensure Ghost applies to later spawns as well as currently active obstacles.
- [ ] Tune Dash/EMP/Time-Slow so each answers a different threat; preserve level unlocks and avoid adding a fourth gadget.
- [ ] Playtest and commit one documented balance table plus tests.

## Task C3: Add Seeded Runs and Small Run Modifiers

**Files:**

- Create: `RunSeedService.cs`, `RunModifierData.cs`
- Modify: `SegmentSpawner.cs`, `QuestManager.cs`, main menu/run setup
- Create: `Assets/Tests/PlayMode/RunSeedTests.cs`

**Interfaces:**

- `RunSeedService.CurrentSeed` controls segment and quest selection; a daily seed derives locally from the date, while Free Run can be random or entered.

- [ ] Write `SameSeedSameSegmentAndQuestSequence`, `RestartUsesIntendedSeedPolicy`, and `DailySeedChangesAcrossDates` failing tests.
- [ ] Implement deterministic selection and three small modifiers only: `GlassCourier` (1 HP, higher score), `SurplusData` (more shards, faster trace), and `SecurityAudit` (more terminals, stronger hacks).
- [ ] Show seed/modifier before and during the run; store local best per modifier, not an online leaderboard.
- [ ] Verify seeds across restart and fresh profiles; commit.

## Task C4: Make Score Chasing Legible and Attractive

**Files:**

- Create: `Documentation/ArtBible.md`, `Documentation/AssetManifest.json`
- Modify: HUD, result screen, local run history, AudioManager/mixer, representative environment/VFX

- [ ] Establish the semantic palette and visual target from Task A3.
- [ ] Add clear near-miss/flow feedback, personal-best comparison, and a five-entry local run history with seed/modifier labels.
- [ ] Apply the representative lighting/VFX/audio pass without adding another progression system.
- [ ] Capture the HUD during maximum flow and the result screen at all target aspect ratios; commit.

---

# 8. Task 17: Final Verification, Build, and Presentation Gate — Day 7

**Files:**

- Modify: `Documentation/QA_Report.md`, `Documentation/AssetManifest.json`, `README.md`
- Create: final captures under `Documentation/Captures/`
- Build: `Build/Review/SentinelBreach.exe` and Android APK/AAB if device/signing is available

- [ ] **Step 1: Run the full automated suite**

  Use Unity Test Runner for EditMode/PlayMode, or the installed Unity batch command with `-runTests`, `-testPlatform PlayMode`, `-testResults`, `-logFile`, and `-quit`. Expected: all tests discovered and passing, zero compile errors, no skipped selected-track fixtures.

- [ ] **Step 2: Run the interaction regression matrix**

| Scenario                                              | Required result                                                                         |
| ----------------------------------------------------- | --------------------------------------------------------------------------------------- |
| Invert → expire → wait 10 s                           | Corridor, avatar, and HUD visible; root upright; overlay off                            |
| Invert → retrigger during both transitions            | Duration extends once; no intermediate/restored-state lock                              |
| Invert → Pause → resume → Time-Slow                   | Correct remaining scale and visual state at every step                                  |
| Invert → terminal/exfil overlap                       | Camera and time scale recover; no free duplicate reward                                 |
| Death/restart during inversion or pursuit             | Clean new run; no stale static, coroutine, overlay, or chase                            |
| Pool each segment 20 times                            | Pickups/triggers/obstacles return fresh; stable object counts                           |
| 30/60 FPS and induced long frame                      | No tunnelling, stuck vertical velocity, or camera escape                                |
| Fresh/existing/level-cap profiles                     | Correct XP, unlocks, shards, best score, result text, and real perk effects             |
| Quit to menu / mobile process suspension              | Run XP and shards commit once, never zero or duplicated                                 |
| Non-gyro Android and UI touches                       | No tap+swipe double action; correct slot cooldowns; no gameplay through UI; JSON parity |
| Fast projectile / low FPS                             | Swept collision registers once without skipping the target                              |
| Keyboard, pointer, touch, and gamepad where supported | One action per input; all menus have a usable focus/back path                           |

- [ ] **Step 3: Capture and score the final presentation**

  Capture standard gameplay, character/hero view, busiest feedback moment, all selected-track phases/features, and post-inversion recovery. Every visual-scorecard axis must be ≥3/5; anything lower gets one focused fix and recapture. Include the lowest Android quality tier, not only the Editor's Ultra tier.

- [ ] **Step 4: Profile and inspect lifecycle/performance**

  Record a five-minute representative run and a 20-cycle segment recycle. Target 60 FPS on the development PC and at least stable 30 FPS on the named Android test device, with no recurring >50 ms gameplay hitch and no continuing memory/object-count/material growth after warmup. Investigate before changing budgets.

- [ ] **Step 5: Produce clean player builds**

  Build Windows and Android from the final commit, launch each interactively, complete one run/restart, and confirm the artifact exists with nonzero size and no build errors. Do not treat an Editor PlayMode run as build proof.

- [ ] **Step 6: Finish release hygiene**

  Update README controls/features to match shipped behavior, including InvertChip. Complete asset provenance and attribution: retain Orbitron/Electrolize OFL notices, qubodup/TRBRY CC-BY 3.0 credits, Flaticon attribution, Unity Asset Store terms, and package notices; archive the exact Delthor licence or replace that content; identify the actual BGM and every clip rather than assuming all Freesound audio is CC0. Verify public-source rights separately from compiled-build rights and document any AI-generated content for future store disclosure. Remove player-facing debug/reset/cheat controls and retain the existing Apache-2.0 project licence plus consolidated notices. Commit documentation and captures separately from build artifacts.

- [ ] **Step 7: Hold the release decision**

  Release only with zero console errors, passing tests, no open Critical/High defect, completed visual/performance gates, and a clean build. Otherwise ship the best stable checkpoint with explicit known issues; do not spend Day 7 adding replacement features.

- [ ] **Step 8: If all gates pass, prepare the recognition package**

  Create `Documentation/StorePageDraft.md` with a one-sentence hook, three real differentiators, controls, and credits. Record a 60–90 second ordinary-capture gameplay reel showing the InvertChip recovery, terminal decision, and selected track's signature moment. Do not use generated video or claim features not present in the build.

---

# 9. Seven-Day Schedule and Cut Line

| Day   | Deliverable                                                                                                 | Hard cut if behind                                                                                                                                                 |
| ----- | ----------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| **1** | Task 1 baseline; Tasks 2–3 inversion/camera fix and evidence                                                | If not fixed by end of day, select Track A and cut optional camera polish, never regression tests                                                                  |
| **2** | Tasks 4–6 progression/perks, pooling/scene ownership, time scale, PC/Android input; stable foundation build | Cut optional visual assets and defer economy retuning; do not skip paid-perk, Android UI, or time-state corrections                                                |
| **3** | Finish Task 7 hazard/config corrections, then selected track Tasks A1/B1/C1 and first playable deliverable  | Cut modifiers/content variants before cutting the main track mechanic; if Task 7 needs more time, reduce the selected track rather than deferring fairness defects |
| **4** | A2/B2/C2 playable and tested                                                                                | Reduce presentation variants; keep the core mechanic                                                                                                               |
| **5** | A3/B3/C3 complete; representative visual target approved                                                    | Limit Blender work to zero or one existing hero prop                                                                                                               |
| **6** | A4/B4/C4 complete; feature freeze; full regression start                                                    | Cut adaptive-music ambitions, extra modifiers, extra segment variants, and nonessential transitions                                                                |
| **7** | Task 17 only: fixes for observed failures, QA, captures, builds, documentation                              | No new features. Mark unverified platform checks honestly                                                                                                          |

**Scope rule:** every task must end with a testable game and a commit. If a task cannot be completed and reviewed in its allotted time, revert its unfinished feature rather than stacking a partial system onto the stable checkpoint.

---

# 10. Definition of Done

The week is successful only if all applicable items are true:

- [ ] InvertChip has a reproduced-before/verified-after fix; the solid-color failure is gone in the full interaction matrix.
- [ ] The player root never rotates for inversion, inverted support/jump works, and the camera stays in the corridor.
- [ ] Distance XP, commit/finalize results, paid perks, EMP/terminal reward rules, pooled reuse, slide speed, and overlapping time effects pass regression tests.
- [ ] Android cooldown slots, touch/swipe arbitration, touch finger IDs, and JSON overrides match intended behavior; drone/turret/laser/projectile correctness checks pass, and flash materials/drone projectiles stay bounded over a long run.
- [ ] One selected track is complete and playable from start to restart; the other two tracks are absent.
- [ ] The main fantasy is visible in play: clean runner readability plus either a polished endless loop (A), a complete heist/escape (B), or meaningful score mastery (C).
- [ ] Visual scorecard axes are all ≥3/5 in real captures, with hazards readable in the busiest frame.
- [ ] All automated tests pass, console/build errors are zero, and clean Windows/Android builds are interactively checked where hardware permits.
- [ ] README, controls, credits, asset provenance, and QA evidence match the final game.

---

# 11. Risks and Current Blockers

| Item                                                                                                                     | Status / mitigation                                                                                                                                                                                                        |
| ------------------------------------------------------------------------------------------------------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Camera/roof failure is live-confirmed; the permanent lock was not reproduced in the short test                           | Fix the proven root/camera defects, then require the full repeated/interruption/frame-rate matrix before claiming the user's persistent variant is fixed. Baseline captures already exist under `Documentation/Captures/`. |
| Unity MCP was enabled during planning and used for live captures; the harness shell still cannot resolve `unity` on PATH | MCP is the working inspection path. For CLI use, expose the installed executable to the harness shell or provide its full path. No additional Unity package installation is needed for the plan.                           |
| Blender MCP server was not reachable at `localhost:9876`                                                                 | No Blender work is required for the foundation. Start it only for an approved visual target; do not make the week depend on asset generation.                                                                              |
| Existing Windows build exited early in an automated launch                                                               | Reproduce interactively in Task 1. Treat it as an environment/build verification item until evidence shows a game defect.                                                                                                  |
| Physical Android device and performance headroom unknown                                                                 | Final Android sign-off requires a named device. If absent, ship PC evidence and mark Android unverified.                                                                                                                   |
| Asset licences are not fully recorded                                                                                    | Task 17 completes provenance. Do not assume “free” permits every form of public source redistribution.                                                                                                                     |
| Historical docs conflict in places                                                                                       | This approved plan becomes the implementation authority; older guides remain reference/history.                                                                                                                            |

---

# 12. Technical References Consulted

- Unity 2022.3 — `Transform.Find`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Transform.Find.html
- Unity 2022.3 — Character Controller: https://docs.unity3d.com/2022.3/Documentation/Manual/class-CharacterController.html
- Unity 2022.3 — `CharacterController.Move` and `CollisionFlags`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/CharacterController.Move.html and https://docs.unity3d.com/2022.3/Documentation/ScriptReference/CollisionFlags.html
- Cinemachine 2.10 — Virtual Camera, Transposer, Collider: https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineVirtualCamera.html , https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineBodyTransposer.html , https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineCollider.html
- Post Processing Stack 3.4 — overview: https://docs.unity3d.com/Packages/com.unity.postprocessing@3.4/manual/index.html
- Input System 1.14 — UI support and UI/game input ambiguity: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/UISupport.html
- Project history and asset credits: `Documentation/summary.txt`, `Documentation/references.txt`, and the implementation guides in `Documentation/`.

---

# 13. Decisions Required Before Implementation

- [x] **Selected track:** **A (recommended)** / B / C - user decision: go with track A
- [x] **Invert fix scope:** minimal / **robust (recommended)** - user decision: go with robust
- [x] **Weekly effort assumption:** confirm approximately six focused hours/day, or provide the real budget so the track can be reduced. - user decision: confirmed
- [x] **Android device:** device/model available for final testing, or Android remains unverified - user decision: android device is now connected for testing.
- [x] **Tooling approval:** permission to use the already installed Unity MCP package; whether installing Unity CLI is allowed if needed - user decision: Unity MCP can be used. Unity CLI is already installed.
- [x] **Art scope:** existing assets only / up to one existing Blender hero-prop cleanup - user decision: create new assets in Blender if needed along with using existing assets.

The user approved Track A and implementation; the execution checklist is active. The current implementation checkpoint follows.

---

# 14. Implementation Progress

**Last updated:** 2026-12-24 (Track A implementation complete through Task 7/A1-A4; Task 17 device/build verification done, remaining items listed)  
**Branch:** `implementation/track-a`, created from `fix/remaining-issues` at `b4b7851`  
**Working tree:** Unity MCP is connected to this checkout. Task commits contain only implementation-owned files. The existing uncommitted package/skill files remain unstaged and untouched.

## Completed implementation

- **Task 2 — InvertChip visual restoration** — commit `2d76651` (`fix deterministic gravity inversion visuals`). `GravityInversion` now uses an explicitly assigned `Cipher` visual root, a single expiry-driven coroutine, duration extension on retrigger, and restoration on disable/expiry. `Game.unity` assigns the visual and disables the overlay raycast target. Tests cover root immobility, retrigger during both roll directions, overlay cleanup, and final visual rotations.
- **Task 3 — movement and camera bounds** — commit `6dbe830` (`fix inverted surface movement and camera bounds`). `PlayerController` now uses `CharacterController.Move` collision flags for floor/ceiling support and jumping, and applies the slide boost before `Move`. `CameraTarget` uses separate normal/inverted Y bounds. `Game.unity` uses Cinemachine Transposer (World Space, offset `(0, 1.6, -5)`, damping `(0.15, 0.25, 0.1)`), Composer, 58° FOV, and a 0.2 m Pull Camera Forward collider against the Default/environment layer. Tests cover both jump directions, slide speed, vertical velocity at ceiling contact, and the camera-height bound.
- **Task 4 — progression and reward accounting** — commit `6e53854` (`fix progression and reward accounting`). Distance XP is fractional/accumulated; `CommitXP()` returns the amount committed and remains idempotent; `GameManager.FinalizeRunProgress()` is shared by death, restart, and menu exit; the game-over XP string uses the committed amount. Shard PlayerPrefs writes are queued/throttled, with flush/acknowledgement on run finalization, pause, or quit. Hack Range expands pickup radius, Knockback Resistance scales knockback, EMP quests are unavailable before level 2 and require at least three unique affected enemies, terminal contact awards 25 XP rather than exfil rewards, and placeholder level-7/10 Ghost promises are no longer issued.

## Verification so far

- **PlayMode:** 20/20 tests passed after Tasks 2–4 (Unity MCP test job `4650dc09dda84110932cae69f6e41505`). The Task 4 progression fixture passed 12/12; the suite includes XP accumulation/commit, profile slot restoration, perks, EMP eligibility/count, terminal rewards, quit finalization, shard persistence, and save-queue flush.
- **EditMode:** 0 tests discovered, 0 failed. The project had no existing EditMode tests; the new regression suite is PlayMode.
- **Console:** 0 errors at the last check. One warning is expected from the idempotent double-commit test. Existing unused-field warnings in `GameManager`/`AndroidInputHandler` were observed earlier.
- **Live inversion smoke in `Game.unity`:** during inversion, `IsInverted=true`, player-root Euler `(0,0,0)`, Cipher visual Z `180°`, `CollisionFlags.Above`, target Y `1.8`, and camera Y `3.32` (below the 3.65 m limit). After forced expiry, `IsInverted=false`, root/visual Z `0°`, `CollisionFlags.Below`, and camera Y about `2.02`; corridor rendering remained visible.
- Captures: `Documentation/Captures/track-a-inversion-ceiling.png`, `track-a-inversion-recovered.png`, plus earlier before/during/after baseline captures. Additional preview captures from the live run are `track-a-inversion-live.png` and `track-a-inversion-mid.png`.

## Current environment and safeguards

- Unity **2022.3.62f3**, Built-in Render Pipeline, Cinemachine **2.10.7**, Input System **1.14.2**; active scene `Assets/Scenes/Game.unity` is saved and Play Mode is stopped.
- Unity MCP instance: `SentinelBreach@10a58fba9824b915`. Unity CLI **1.4.0** is installed, but the project's `com.unity.pipeline` CLI bridge is not; use the working Unity MCP rather than changing the user's package setup.
- Android device `OP535DL1` is visible through the Unity-bundled ADB at `D:\Programs\Unity\2022.3.62f3\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe`. No Android build or on-device gameplay test has been run yet.
- Blender **4.5.3** is connected but currently has an unsaved default scene; no asset has been made. Existing game art will be preferred unless Track A reveals a specific gap.
- Restore copy: `Temp/restore/track-a-baseline`. During prior Unity test runs, Unity auto-reserialized `ProjectSettings/EditorSettings.asset`; that generated change was restored rather than included.

## Remaining work and verification gaps

- **Task 1 is partial:** baseline captures/test discovery and the live reproduction are recorded, but no fresh pre-change Windows build/interactive launch was made before implementation. The existing automated Windows launch had exited early. Task 17 still requires clean final Windows/Android builds and interactive checks.
- **Task 2–3 validation gap:** 30/60 FPS and induced-long-frame camera/movement tests are not yet run. The permanent solid-color lock from the original report was not reproduced; the proven roof/camera failure was addressed, and the broader interaction matrix remains required.
- **Task 4 validation gap:** fresh-profile and level-cap profile cases, a real end-to-end death/result UI check, and a real quit-to-menu scene transition are still pending. The current tests verify the shared finalizer and the XP display formatter.
- **Next:** begin Task 5 with failing pool-recycle tests; then Task 6 (time-scale ownership and Android input/UI), Task 7 (hazard/config fixes), Track A1–A4, and Task 17. Track A visual/UI/onboarding work has not started.

## Final implementation addendum (2026-12-24)

Implementation on branch `implementation/track-a` is complete for Tasks 5, 6, 7
and Track A1-A4, plus the spawn-timing fix found during live verification:

- `ccb7078` — pooling lifecycle (IPoolResettable), single TimeScaleManager owner,
  non-pausing terminal prompt, input cleanup, GadgetUI/Android input fixes.
- `b3588ff` — drone/turret/projectile/laser hazard fixes and portable,
  bounded segment-config loading.
- `af06859` — SegmentDirector, SENTINEL encounter controller, RunFeedbackManager,
  config flags, ArtBible/AssetManifest/QA docs.
- `a8fe2ea` — PPv2 Bloom tuning.
- `975ce11` — synchronous first-frame segment spawn on desktop (mobile spawns
  with defaults, then applies streamed JSON overrides).

Verification: PlayMode suite **55/55 passed**; Windows build succeeded
(`Build/Review/SentinelBreach.exe`, 243 MB); Android APK built
(`Build/Review/SentinelBreach.apk`, 63.5 MB), installed on device `OP535DL1`,
launched to the main menu, entered gameplay, lane swipe and quest completion
verified, Android JSON overrides applied at runtime, no fatal errors in
sampled logcat. Evidence captures are under `Documentation/Captures/`.

Still open for the release gate: fresh-profile/level-cap explicit runs,
30/60 FPS + long-frame matrix, death/restart/menu transition run, visual
scorecard, licence provenance completion, README sync. The AudioMixer asset
itself was not created (Unity 2022 cannot create one from runtime code);
AudioManager exposes optional mixer groups and squared-dB volume setters.
