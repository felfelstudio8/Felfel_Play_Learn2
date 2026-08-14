# Felfel — Asset Credits & Licences

Every third-party file in this project is listed here with its licence. No copyrighted web
image, no derivative of another company's character, and no asset-store package is used.

## Fonts

| Font | Files | Licence | Source |
|---|---|---|---|
| **Cairo** (child-facing display) | `Art/Fonts/Cairo-Variable.ttf` | SIL Open Font License 1.1 — `Art/Fonts/OFL-Cairo.txt` | [google/fonts `ofl/cairo`](https://github.com/google/fonts/tree/main/ofl/cairo) |
| **Noto Naskh Arabic** (fallback) | `Art/Fonts/NotoNaskhArabic-Variable.ttf` | SIL Open Font License 1.1 — `Art/Fonts/OFL-NotoNaskhArabic.txt` | [google/fonts `ofl/notonaskharabic`](https://github.com/google/fonts/tree/main/ofl/notonaskharabic) |

### Why not Baloo Bhaijaan 2

The master execution prompt named **Baloo Bhaijaan 2** as the display font. It was downloaded,
inspected, and **rejected on evidence**: its `cmap` contains only **9** glyphs in the Arabic
Presentation Forms-B block (U+FE70–FEFF).

TextMeshPro does not run OpenType GSUB, so Arabic must be shaped into presentation forms in C#
before it reaches the text component. With Baloo, almost every joined letter would therefore
render as a tofu box — the exact failure the definition of done forbids.

Coverage measured across candidate faces:

| Font | Presentation Forms-B glyphs |
|---|---:|
| Noto Naskh Arabic | 141 (complete block) |
| Almarai | 91 |
| **Cairo** | **89** |
| Tajawal / Changa / Alexandria / Lalezar | 89 |
| Scheherazade New / Harmattan | 1 |
| Rubik | 0 |
| Baloo Bhaijaan 2 | 9 |

Cairo maps *isolated* forms to the base code point (U+0628 rather than U+FE8F), which is normal
for a modern face — `ArabicShaper` emits base code points for isolated letters precisely for this
reason. Cairo carries all initial/medial/final forms plus the four lam-alef ligatures, and Noto
Naskh is wired as its fallback, so every code point the shaper can produce is covered.

Verified: every shaped code point across the full localization table resolves in Cairo. Zero fall
through to the fallback, and zero would render as tofu.

## Arabic shaping

**RTLTMPro is not vendored.** The master prompt asks for it (MIT, pnarimani/RTLTMPro), but this
environment's network policy blocks GitHub repositories outside the session's scope, so it could
not be fetched. `Runtime/Localization/ArabicShaper.cs` is an in-house implementation of the same
job — contextual shaping, lam-alef ligatures, RTL reordering — written from the Unicode
Presentation Forms-B tables. It has no third-party code and therefore no third-party licence.

## Art

All 103 PNGs in `Art/Sprites/` are the owner's approved library, supplied with the project. They
have been processed — never redrawn — by `Tools/art/repair_art.py` to recover alpha channels that
were missing from the source files. Every output pixel's colour comes from the approved render;
only the alpha channel and the crop rectangle were derived. See `docs/ASSET_MANIFEST.md` for the
per-file record and `Tools/art/repair_recipe.json` for exactly what was applied to each file.

## Audio

**There is no audio in this build.** No music loop, no sound effect and no voice line has been
authored or sourced. Every one of the 19 voice slots in `AudioBank.asset` is marked `Missing`,
which is the honest state, and the round engine uses each slot's authored fallback duration so
pacing is identical whether or not a recording exists.

No text-to-speech is used, and none will be: the product contract requires full natural phrase
recordings as the audio end state.

## What is deliberately absent

No analytics SDK, no advertising SDK, no crash reporter, no networking library, no account
system, no cloud sync, no remote config, and no asset-store package of any kind. The Android
`INTERNET` permission is explicitly forced **off** in `ProjectSettingsComposer`.
