# SentinelBreach — QA Report (Track A)

Maintained during the one-week Track A implementation on branch
`implementation/track-a`. Update this file at the Task 17 release gate with
final build/device evidence.

## Environment

- Unity 2022.3.62f3, Built-in Render Pipeline, PPv2 3.4.0, Cinemachine 2.10.7,
  Input System 1.14.2, Test Framework 1.1.33.
- Unity MCP instance `SentinelBreach@10a58fba9824b915` driven against the live Editor.
- Android device `OP535DL1` (CPH2381) visible via Unity-bundled ADB; on-device
  verification is recorded at the release gate below.

## Test evidence (Unity MCP PlayMode)

| Fixture | Scope | Result |
|---|---|---|
| `InversionVisualTests` | InvertChip visual root, retrigger in both rolls, overlay cleanup | Pass |
| `MovementAndCameraTests` | Floor/ceiling support jumps, slide boost timing, ceiling velocity, camera bound | Pass |
| `ProgressionTests` | Fractional XP, idempotent commit/finalize, quit-to-menu, perks, EMP quest rules, terminal reward, shard save queue | Pass |
| `PoolResetTests` | Pickup/laser/terminal/drone recycle, exfil overlay activation, HitFlash material reuse, run audio reset, single PlayerHealth on prefab | Pass |
| `TimeScaleAndInputTests` | Channel overlap resolution, terminal non-pause + no-reward timeout, paused gadget block, Android slot independence, swipe/tap classification, fingerId UI test API | Pass |
| `HazardAndConfigTests` | Drone origin motion, drone range gate, turret aim gate, laser heights, swept projectile, JSON overrides, invalid-config bound | Pass |
| `TrackATests` | Seeded director sequence/anti-repeat/recovery, SENTINEL encounter telegraph/counter/completion, pickup pop baseline, milestone non-blocking, squared-dB mapping | Pass |

EditMode discovery: 0 tests (project tests are PlayMode). Console errors are
checked after every batch; expected warnings only from deliberate
idempotent-commit and invalid-config regression paths.

## Live Editor smoke (Game scene)

- Inversion: root Euler stays `(0,0,0)`, Cipher visual rolls to 180°, controller
  reports `Above`, camera target Y 1.8, camera Y 3.32 (< 3.65 limit).
- Expiry: visual returns to 0°, `Below` support restored, corridor visible.
- Captures: `Documentation/Captures/track-a-inversion-ceiling.png`,
  `track-a-inversion-recovered.png`.

## Known remaining checks for the release gate

- Fresh-profile and level-cap profile runs; real death/restart and quit-to-menu transitions.
- 30/60 FPS and induced-long-frame movement/camera matrix.
- Clean Windows build + interactive launch; Android build + install + on-device
  gameplay (touch/gyro fallback, safe area, performance) on `OP535DL1`.
- Visual scorecard captures at PC/Android quality tiers.
- Licence provenance completion (see `AssetManifest.json` open items).
