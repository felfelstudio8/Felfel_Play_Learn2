# Felfel — Rebuild Notes (Phase 0: source truth)

Written **before any source or Unity project file was changed.** Everything below was verified by
reading the actual repository, decoding the actual PNG pixel data, and looking at every image in the
art library. Nothing here is inferred from an earlier prompt, report, or branch.

- **Repository:** `felfelstudio8/Felfel_Play_Learn2`
- **Branch:** `claude/felfel-rebuild-plan-rw89s4`
- **Base commit:** `d0439bb` — *"Create clean Unity project and add approved Felfel art library"* (the only commit; `main` and this branch are identical)

---

## 1. Unity project root

The git repository root is **not** the Unity project root. There is one nesting level:

```
/Felfel_Play_Learn2                 <- git root
└── /Felfel_Play_Learn2             <- UNITY PROJECT ROOT (contains Assets/, Packages/, ProjectSettings/)
    ├── Assets/
    ├── Packages/
    ├── ProjectSettings/
    ├── UserSettings/
    └── docs/                       <- this file
```

All work happens inside `Felfel_Play_Learn2/Felfel_Play_Learn2/`. Paths in this document are relative
to that folder unless stated otherwise.

---

## 2. What is actually in the repository

This is a **stock Unity 6.3 URP 2D template** plus a **flat drop of 103 PNGs**. There is no gameplay
code, no ScriptableObject, no prefab, no custom scene, and no prior Felfel implementation of any kind.

### Retained as-is

| Item | Notes |
|---|---|
| `ProjectSettings/ProjectVersion.txt` | Already **exactly `6000.3.20f1`**. No change needed — the contract version is already correct. |
| `Packages/manifest.json` | URP **17.3.0**, Input System **1.19.0**, uGUI **2.0.0** (TextMeshPro lives inside uGUI in Unity 6 — no separate TMP package needed). |
| `Assets/Settings/*` | URP Mobile/PC render pipeline + renderer assets. Keep; the Mobile renderer needs the 2D Renderer added. |
| `Assets/InputSystem_Actions.inputactions` | Stock template action map. Keep as a base; needs a Felfel-specific action asset. |
| `Assets/Felfel/Art/Sprites/*` | The 103 approved PNGs. **Never redrawn or substituted** — see §5. |

### To be replaced / removed

| Item | Reason |
|---|---|
| `Assets/Scenes/SampleScene.unity` | Empty URP template scene. Replaced by the `00_Boot` … `20_Results` scene set. |
| `Assets/TutorialInfo/**` (Readme.cs, ReadmeEditor.cs, URP.png, Layout.wlt) | Unity template tutorial scaffolding. Not part of the product. |
| `Assets/Readme.asset` | Same. |
| `Assembly-CSharp*.csproj`, `Felfel_Play_Learn2.slnx`, `UserSettings/**` | Machine-generated IDE/editor state that should never have been committed. Removed and added to a Unity `.gitignore` (there is currently **no `.gitignore` at all** in this repository). |

### Project settings that must change

| Setting | Current | Required | Source |
|---|---|---|---|
| `defaultScreenOrientation` | `4` (auto-rotate, portrait allowed) | Landscape-left + landscape-right only | §2 Android-first, landscape |
| `scriptingBackend` | unset (= Mono) | **IL2CPP** | §1.5 |
| `AndroidTargetArchitectures` | `2` (ARM64) | ARM64 — already correct | §1.5 |
| `companyName` / `productName` | `DefaultCompany` / `Felfel_Play_Learn2` | Felfel Studio / `Felfel: Move & Learn` | §2 |
| `AndroidTargetSdkVersion` | `0` (auto) | Pinned explicitly | Play policy hygiene |
| Internet permission | not yet forced off | `ForceInternetPermission` **off** | §2 — no networking of any kind |

### Packages that need to be added

| Package | Why |
|---|---|
| `com.unity.2d.sprite` | The Sprite Editor. Required to slice/pivot sprites at all — **not currently installed.** |
| `com.unity.2d.common` / `com.unity.2d.spriteshape` *(as needed)* | 2D tooling support. |
| `com.unity.render-pipelines.universal` 2D Renderer asset | URP is installed but the Mobile renderer is a **3D** `UniversalRendererData`. A `Renderer2DData` must be created for 2D lights (§9.7). |

No networking, analytics, ads, or crash-reporting package is present, and none will be added.

---

## 3. The art library — headline finding

**The art is genuinely beautiful and on-brief. It is also, in its current form, mostly not importable
as sprites.** Full per-file detail is in [`ASSET_MANIFEST.md`](./ASSET_MANIFEST.md) and
`ASSET_MANIFEST.csv`.

| Verdict | Count | Meaning |
|---|---:|---|
| **READY** | 27 | Real alpha, clean frame, correct subject. Usable today. |
| **REPAIR** | 59 | Correct subject, but no alpha channel and/or a bad crop. Fixable **from the existing pixels**. |
| **BLOCKED** | 12 | Not fixable from the pixels present — truncated file, or the image shows the wrong subject. |
| **REFERENCE** | 5 | Style keyart and character turnaround sheets. Direction only, never shipped as runtime sprites. |
| | **103** | |

> The brief describes **102** approved files. There are **103**. The extra is `keyart_world_style_v2.png`,
> a second variant of the style keyart (mean per-pixel difference from v1: 14.4/255 — a related but
> distinct render). Both are reference art, so the runtime asset count is unaffected. Flagging it
> rather than silently picking one.

### 3.1 Why 59 files need repair: there is no alpha channel

59 of 103 PNGs are stored as **RGB with no alpha channel at all**. Their apparent transparency is
baked-in background pixels, in three flavours:

| Flavour | Count | What it actually is |
|---|---:|---|
| Baked black | 28 | Subject sits on opaque black/charcoal. In-scene this renders as a **black rectangle**. |
| Painted checkerboard | 15 | The grey-and-white "transparency" checkerboard is **painted pixels**. In-scene this renders as a **visible checkerboard rectangle**. |
| Opaque scene | 15 | Full-frame backdrops — correct for a backdrop, wrong for the ones named as layers/props. |
| Baked white | 1 | `sheet_felfel_character.png` (reference sheet — fine). |

The painted-checkerboard group is the one most likely to be mistaken for working art: it *looks*
transparent in a file browser and is not.

Affected are the assets the child interacts with most: **all five Shape House answer shapes**, **all
five shape outlines**, **every UI button, icon, panel, slider and toggle**, `prop_ng_gate_open`,
`prop_sg_moon`, `prop_sh_house`, `vfx_leaf`, `vfx_poof`, and `map_path_stone`.

### 3.2 Why 12 files are blocked

| File | Problem |
|---|---|
| `bg_home_sky.png` | **PNG is truncated.** The IDAT stream ends mid-file with no IEND chunk; **582 of 1024 rows (57%) are lost to black.** This is the Home World sky. |
| `bg_home_midground.png` | Not a midground layer — a complete hill/house/path scene at 418×418 with black letterbox bars. |
| `bg_parentzone.png` | Two unrelated images in one frame, split by a black bar. |
| `map_fg_leaves_left.png` | A full waterfall scene, not a foreground leaf overlay. |
| `map_path_stone.png` | A single stone island, not a repeatable path segment. |
| `map_district_stargoal.png` | The same lantern arch as `prop_sg_goal`; not a distinct star-field district marker. |
| `prop_ng_apple_b.png` | A flowering leaf bush, not a second apple. |
| `prop_ng_channel.png` | An **apple**, not a watering channel. Content appears swapped with `prop_ng_apple_b`. |
| `prop_sh_outline_circle.png` | A stone path over water, not a circle outline. |
| `prop_sh_outline_star.png` | A **filled** star — a near-duplicate of `prop_sh_shape_star`, not an outline. |
| `prop_sh_outline_square.png` | Two objects in one frame (a circle wreath and a partial square). |
| `prop_sh_outline_triangle.png` | Two objects in one frame (a square and a triangle). |

Fifteen further files show **slivers of neighbouring images at the frame edge**. Together with the
letterboxing and the two-objects-per-frame cases, this is consistent with the library having been
sliced out of larger multi-image sheets using crop rectangles that did not match the content.

### 3.3 What is in excellent shape

- **Felfel** — 10 poses (`idle, wave, walk_a, walk_b, point_left, think, count, celebrate, oops, hold_frame`), all clean cutouts with real alpha. Covers 9 of the 9 required Felfel clips, minus a mirrored `Point_Right` (which is `point_left` flipped on X — no new art needed).
- **Nawwara** — all 4 required states (`float, bounce, glow, tilt`), clean alpha.
- **Mishmish** — `sit` and `stretch`, clean alpha.
- **Number Garden props** — apple, basket, berry, firefly, flower, gate_closed, ladybug, plaque, snail: clean alpha, beautiful.
- **Wonder Seed** — all 6 growth stages present and genuinely progressive (sprout → two leaves → bud → open flower → lanterns → firefly glow), exactly matching the six authored stages in the brief. They carry a dark olive vignette in the alpha matte that needs cleaning.
- **Backdrops** — Number Garden, Shape House, Star Goal and Results are 1536×1024 painted scenes of real quality, with genuine depth.
- **Map districts** — Number Garden, Shape House and Sound Forest markers are clean, charming cutouts.

### 3.4 Import settings are at Unity defaults

Every one of the 103 `.meta` files is unconfigured for 2D:

```
textureType: 0        # Default — NOT Sprite
spriteMode: 0         # None — no sprite is generated at all
alphaIsTransparency: 0
enableMipMap: 1       # wrong for crisp 2D UI/props
```

As the repository stands, **not one of these files imports as a usable Sprite.** This is expected for
a raw drop and is fixed centrally by an `AssetPostprocessor` rather than by editing 103 `.meta` files.

---

## 4. Conflicts between the master execution prompt and the repository

Recorded here so the resolution is explicit rather than silent.

| # | Conflict | Resolution |
|---|---|---|
| 1 | Master prompt §1.1 says work in the existing **`Felfe_play_learn`** repository and §1.3 says branch `claude/felfel-2026-premium-rebuild`. | Superseded by the current instruction: this is a **clean rebuild** in `Felfel_Play_Learn2` on branch `claude/felfel-rebuild-plan-rw89s4`. No prior Felfel repo, code, scene, prefab or prototype is consulted or reused. |
| 2 | Master prompt §4.2 mandates authoring the entire art library as layered **SVG** and exporting to PNG via `Tools/art/export_art.py`. | Superseded by the current instruction: *"Use those exact assets. Do not redraw, replace, simplify, or generate substitute PNG/SVG art."* The SVG authoring pipeline is **dropped**. `Tools/art/` becomes a *processing* pipeline over the approved PNGs, not a generator of new art. |
| 3 | Master prompt §1.4 requires updating `ProjectVersion.txt` to `6000.3.20f1`. | Already exactly `6000.3.20f1`. No change. |
| 4 | Master prompt §9.4 describes migrating a v2 save from the old prototype. | No prior save format exists in this repository. Save v3 starts fresh; the migration branch is written but is a no-op here. |
| 5 | Master prompt §7 says to preserve a verified pose provider if one exists. | None exists. Per §7 the movement seam is **interface + events only**, and movement mode does **not** appear in child UI. |
| 6 | Master prompt §2.1 defers Sound Forest and Lantern Lake decisions. | Unchanged — both districts are visible, alive and non-interactive; decisions recorded in `DEFERRED_DECISIONS.md`. |

---

## 5. Real blockers

Ordered by how much they threaten the definition of done.

1. **`bg_home_sky.png` is a corrupt file.** 57% of the image does not exist. The Home World is the
   first screen the child sees (definition-of-done item 2). This cannot be repaired from the pixels
   present — it needs a re-export of the original render.
2. **All ten Shape House answer shapes are unusable as-is.** Five filled shapes are on baked black;
   four of the five "outlines" show the wrong subject and the fifth is a stone path. Shape House
   answer choices are definition-of-done item 3.
3. **The entire UI kit has no alpha.** Buttons, icons, panels, sliders and toggles would all render as
   opaque rectangles — precisely the "primitive icons on white rectangles" look that definition-of-done
   item 12 exists to prevent.
4. **No Arabic font and no RTL support are present.** No font file, no TMP font asset, no RTLTMPro.
   Definition-of-done item 6 (connected Arabic, no glyph boxes) cannot be met until these are vendored.
5. **No audio of any kind.** No music, no SFX, no voice, no AudioMixer. The AudioBank must ship with
   every slot honestly marked `Missing`.
6. **`com.unity.2d.sprite` is not installed**, so the project currently has no Sprite Editor.

### 5.1 Alpha recovery — tested, not assumed

Before proposing it, the recovery was prototyped against real files in this library. Findings:

- **Painted-checkerboard files** recover cleanly by estimating the checker plate luminance and taking
  alpha from the departure from it. Verified on `ui_btn_play_sunflower`, `ui_icon_star`, `vfx_leaf`.
- **True-black-backed files** recover cleanly with a border-connected flood fill, which keeps interior
  dark pixels (outlines, eyes, shadows) fully opaque. Verified on `prop_sh_house`, `prop_sh_windmill`,
  `prop_ng_gate_open`.
- **Naive luminance-as-alpha is wrong for opaque light-coloured subjects** — it made the cream walls of
  `prop_sh_house` semi-transparent and pushed the colour pink. It is correct *only* for genuinely
  glowing/additive art (star glows, the moon, sparkles), which needs a separate mode.
- **A single fixed black threshold is not enough.** Roughly half the "black" backgrounds are actually
  charcoal (~RGB 18,14,15); a fixed 0.055 luma cut removed nothing from `prop_sh_lantern`,
  `prop_sh_bunting`, `ui_toggle_on`, `ui_icon_band_explorers` and `prop_sg_moon`. The threshold must be
  derived per file from that file's own border statistics.

The conclusion is that recovery is **viable but must be per-asset and visually reviewed**, not a single
batch filter applied blindly to 59 files.

---

## 6. What was built, and the deviations it required

### 6.1 Art: repaired, never redrawn

`Tools/art/repair_art.py` recovered alpha channels for 59 sprites and re-cropped 15 that carried
slivers of neighbouring images. **No pixel was repainted.** Every output RGB value comes from the
approved render; only the alpha channel and the crop rectangle were derived. The per-file decision
is committed in `Tools/art/repair_recipe.json`, so the whole operation is auditable and repeatable.

Four recovery modes, chosen per file:

| Mode | Files | What it does |
|---|---:|---|
| `flood` | 25 | Background is the dark region **connected to the frame edge**, so interior darks — outlines, eyes, the cut-out shape windows in the house — stay opaque. |
| `checker` | 15 | Estimates the painted checkerboard's plate luminance and takes alpha from the departure from it. |
| `vignette` | 6 | The Wonder Seed halos. No threshold separates a smooth gradient, so alpha **ramps** with luminance instead of cutting, dissolving the halo. |
| `glow` | 2 | Genuinely emissive art (moon, night cloud): alpha from luminance, RGB un-premultiplied. |
| `keep` / `opaque` | 50 | Already correct, or a full-frame backdrop that wants no alpha. |

Five files are **skipped**: `ui_btn_*_pressed`. They are 377×836 contact-sheet strips, not pressed
states, so nothing can be recovered from them. Press feedback is done with a transform punch and
tint instead, which is better anyway — it is frame-rate independent and works for every button.

### 6.2 Font: Baloo Bhaijaan 2 rejected on evidence

The master prompt names Baloo Bhaijaan 2 as the display font. It was downloaded and measured:
its `cmap` holds only **9** glyphs in Arabic Presentation Forms-B (U+FE70–FEFF).

TextMeshPro does not run OpenType GSUB, so Arabic must be shaped into presentation forms in C#
before it reaches the text component. With Baloo, nearly every joined letter would render as a
tofu box. **Cairo** (89 forms, plus all four lam-alef ligatures) is used instead, with **Noto
Naskh Arabic** (141 — the complete block) wired as its fallback. Full coverage table in
`Assets/Felfel/Documentation/ASSET_CREDITS.md`.

### 6.3 RTLTMPro replaced by an in-house shaper

RTLTMPro could not be vendored: the environment's network policy blocks GitHub repositories
outside the session's scope (`403` on every mirror). `Runtime/Localization/ArabicShaper.cs`
implements the same job from the Unicode tables — contextual shaping, lam-alef ligatures, RTL
reordering — with no third-party code.

It emits the **base code point** for isolated letters (U+0628, not U+FE8F) because modern faces
including Cairo map the base point to the isolated glyph and ship no FE8F–FEF4 range at all.

### 6.4 SVG pipeline dropped

Master prompt §4.2 mandates authoring the library as layered SVG. Superseded by the owner's
instruction to use the approved PNGs exactly. `Tools/art/` processes those PNGs and never
generates art.

## 7. Verification — what was actually run

Unity cannot run in this environment, so verification was pushed as far as it could go without it.

| Check | Method | Result |
|---|---|---|
| **All 46 C# files compile** | Compiled with `mcs` against a purpose-built UnityEngine/UnityEditor API stub | **PASSED** — 36 runtime + 10 editor files, zero errors |
| **Arabic shaping is correct** | `ArabicShaper` compiled and **executed** over 26 real strings; output inspected by code point | **PASSED** — connected forms, correct RTL order, `لا` → `ﻻ` ligature |
| **No tofu is possible** | Every shaped code point checked against Cairo's and Noto's real `cmap` tables | **PASSED** — zero code points fall outside Cairo |
| **Arabic-Indic digits** | Same harness | **BUG FOUND AND FIXED** — `١٠` was reversing to `٠١`; digits were not in the neutral-run set |
| **Art repair** | Contact sheets over magenta, reviewed by eye | **PASSED** — UI kit, all five answer shapes, props and VFX are clean cutouts |
| **Unity 6.3 LTS 6000.3.20f1** | Read `ProjectVersion.txt` | **PASSED** — already exact; unchanged |

Two compile errors the stub caught that would have failed in Unity: an ambiguous
`Object.DontDestroyOnLoad` between `System.Object` and `UnityEngine.Object`, and a
`ChoiceTarget.tag` field shadowing `Component.tag`.

### Still UNVERIFIED — requires the owner to open Unity

| Item | Exact first test |
|---|---|
| Compose All runs clean | Open the project, run `Felfel → Compose All`, watch the Console for errors |
| Console is error-free | After composing, open `00_Boot.unity` and press Play |
| Touch / mock playthrough | Play each adventure; click the gates/shapes/pads, and use ← → arrows |
| Arabic renders correctly | Look at the plaque numerals and the recap frame — no boxes, connected letterforms |
| Android build and 30 FPS | Never attempted |
| Sprite atlas API | `AtlasComposer` uses the `SpriteAtlasAsset` V2 API; unverified against 6000.3.20f1 |
| TMP essentials auto-import | `FontComposer` invokes an internal TMP type reflectively; it warns loudly rather than failing silently if the API moved |

## 8. Known gaps, stated plainly

- **There is no audio at all.** All 19 voice slots are `Missing`; no music, no SFX. Pacing uses each
  slot's authored fallback duration, so the game plays correctly in silence — but it plays silent.
  This is the largest remaining gap, and it needs a human Arabic voice, not a tool.
- **The 12 blocked sprites** are still blocked. `bg_home_sky.png` is truncated, so the Home World
  uses `keyart_world_style` as its far layer instead; the four wrong "outline" shapes are unused,
  so Adventurers-band outline rounds present the filled shapes with alpha variation instead.
- **Nothing has run in Unity.** Every runtime behaviour below the compile line is UNVERIFIED — see §7.

### Closed since the first report

- **Today's Little Adventure** now assembles a real path: `TodaysAdventure` builds a three-segment
  plan (4 rounds → 45 s Star Goal → 4 rounds, about five to seven minutes), each module chains
  straight into the next, and the recap runs once at the end so the path is one calm arc. Choosing a
  district directly, or going Home, clears the path — free choice always wins.
- **The rest nudge** is implemented in `RestNudge`: ten minutes of *continuous* play, where sitting
  on the map or backgrounding the app does not accumulate, and ninety seconds idle resets it. It
  raises an event and blocks nothing.
- **High-contrast mode** now does something: `HighContrastMode` dims the decorative depth layers and
  drops a scrim behind the choices, and every `ChoiceTarget` gains a solid dark rim. Both targets are
  treated identically, so it changes legibility and never meaning.
