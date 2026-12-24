# SentinelBreach — Art Bible (Track A)

**Style statement:** Neon-noir corporate infiltration — deep navy megastructures, cyan interactive
light, and readable coral threats, with the environment always darker than anything that can
hurt or reward the player.

## Palette (single source of truth)

| Role | Hex | Use |
|---|---|---|
| Background / fog | `#07111F` | Fog colour, deep space, panel shadow |
| Panel / neutral dark | `#1B2638` | HUD panels, unlit structure |
| Neutral text | `#B7C6D9` | Body text, secondary labels |
| Interactive (cyan) | `#26D9E8` | Pickups, gadgets ready, safe prompts |
| Threat (coral) | `#FF4D5E` | Hazards, SENTINEL surge, damage |
| Reward (amber) | `#FFD166` | Shards, bonuses, exfil |
| Inversion (violet) | `#9B6CFF` | InvertChip overlay and cues |

## Rules

- Environment contrast stays **below** hazards/rewards. Shape, icon and motion reinforce
  every colour cue — colour is never the only signal.
- PPv2 Bloom: threshold `1.1`, intensity `0.35` (profile
  `Assets/Scenes/Game_Profiles/PostProcessVolume Profile.asset`). If readability or
  performance drops on the Android quality tier, disable Bloom there first.
- Key light: cool `#BFD2E6` at ~1.15 intensity; ambient navy `#1B2638`; ExponentialSquared
  fog in `#07111F` at density `0.012`.
- HUD: text ≥18 px at the 1920×1080 reference, panels use dark navy with cyan accents,
  high-frequency information (health, gadgets, threat) is largest and brightest.
- Feedback must never hide the safe response: pops, banners and onboarding prompts are
  additive overlays that fade, never blockers.
