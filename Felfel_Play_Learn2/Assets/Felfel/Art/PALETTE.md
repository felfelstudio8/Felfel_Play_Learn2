# Felfel — Palette

These tokens are **measured from the approved art**, not invented. Every value was sampled by
k-means over `keyart_world_style`, the four scene backdrops, and the character/prop cutouts
(`Tools/art/audit_art.py` records the method). Where the master execution prompt named a token, the
prompt's name is kept and its value is corrected to what the art actually is — the art is the source
of truth.

Use `FelfelPalette` (`Runtime/Core/FelfelPalette.cs`) in code. Never type a raw hex value into a
prefab or a material; the content validator flags stray hex in UI prefabs.

## Core tokens

| Token | Hex | Measured from | Role |
|---|---|---|---|
| `CreamSunrise` | `#F7EABE` | keyart sky, 12.9% of all pixels | Light base, sky, panel fill |
| `CreamDeep` | `#F9E0A2` | keyart lower sky, 10.3% | Warm light base, paper/frame fill |
| `GoldenLight` | `#E9C97A` | keyart light shafts, 7.5% | Stars, lanterns, celebration |
| `GoldenDeep` | `#D6B744` | keyart gold accents, 7.1% | Gold rims, star cores |
| `EmeraldLeaf` | `#52674B` | foliage mid-tone, 12.4% | Foliage, growth |
| `EmeraldDeep` | `#2F4A3A` | foliage shadow, 8.7% | Deep foliage, ground shadow |
| `OliveLight` | `#7D8359` | sunlit grass, 9.3% | Mid-ground grass |
| `TealSky` | `#6B93AB` | sky depth + water, 5.9% | Sky depth, water, Star Goal evening |
| `BerryRed` | `#D2361F` | Felfel's hoodie, 31.6% of his silhouette | Felfel accent, warm props |
| `BerryBright` | `#EB2F25` | apple body | Fruit, warm highlights |
| `AmberShape` | `#E57202` | Shape House answer shapes, 42.8% | Shape material, choice targets |
| `AmberGlow` | `#FAAE13` | shape highlight | Shape rim light |
| `NawwaraGold` | `#FADD3A` | Nawwara's body, 27.7% | Companion glow, count pulses |
| `FlowerViolet` | `#9B7EDB` | Wonder Seed bloom petals | Magic, night, future haraka accents |
| `EarthBrown` | `#47200F` | Felfel's hair/boots shadow | Wood, soil, outlines |

## Notes on deviations from the master prompt

| Prompt token | Prompt value | Measured | Why the change |
|---|---|---|---|
| `--emerald-leaf` | `#3E9B6E` | `#52674B` | The painted foliage is a deeper, more olive green than the spec's mint. Using the spec value would make UI foliage clash with every backdrop. |
| `--teal-sky` | `#7FC8C4` | `#6B93AB` | The art's sky is a dustier blue-grey. |
| `--golden-light` | `#FFC94D` | `#E9C97A` | The art's gold is softer and warmer. |
| `--berry-red` | `#E85D5D` | `#D2361F` | Felfel's hoodie is a deeper, more saturated red than the spec's rose. |
| `--cream-sunrise` | `#FFF3DC` | `#F7EABE` | Close; the art is very slightly warmer. |
| `--flower-violet` | `#9B7EDB` | `#9B7EDB` | Unchanged — the spec value matches the bloom. |

## Accessibility

- **Correctness is never encoded by colour alone.** Every correct/repair response also carries a
  shape change, a motion cue, and a character animation. This is checked by the content validator.
- **High-contrast mode** (parent toggle) raises choice-target luminance separation to ≥ 4.5:1 against
  their immediate backdrop and adds a `GoldenDeep` outline to the active choice. It changes only
  choice-relevant elements, never the whole scene.
- Reserve the highest contrast in a scene for the two answer choices. Decorative depth layers are
  desaturated toward `EmeraldDeep` / `TealSky` so they never compete with the learning target.
