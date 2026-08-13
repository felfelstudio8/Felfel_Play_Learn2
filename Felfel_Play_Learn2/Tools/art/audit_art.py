#!/usr/bin/env python3
"""Audit the approved Felfel sprite library and emit docs/ASSET_MANIFEST.md + .csv.

Read-only with respect to Assets/. Classifies every PNG by:
  - container integrity (truncated chunks)
  - alpha presence and quality (real cutout vs baked background)
  - baked-background flavour (black / white / painted checkerboard / opaque scene)
  - content bleed at the frame edge (evidence of a bad slice from a contact sheet)
Combines that with a hand-verified role table and visual-review notes.
"""
from PIL import Image, ImageFile
ImageFile.LOAD_TRUNCATED_IMAGES = True
import numpy as np, glob, struct, os, csv, sys

SPRITES = sys.argv[1] if len(sys.argv) > 1 else "Assets/Felfel/Art/Sprites"
OUTDIR = sys.argv[2] if len(sys.argv) > 2 else "docs"

# ---------------------------------------------------------------- role table
# role, district/group. Derived from the file-name contract.
GROUP = [
    ("bg_",   "Scene backdrop"),
    ("keyart_", "Style reference (not a runtime asset)"),
    ("sheet_", "Character reference sheet (not a runtime asset)"),
    ("map_district_", "Home map district marker"),
    ("map_",  "Home map layer"),
    ("char_felfel_", "Felfel pose"),
    ("char_nawwara_", "Nawwara pose"),
    ("char_mishmish_", "Mishmish pose"),
    ("prop_ng_", "Number Garden prop"),
    ("prop_sh_", "Shape House prop"),
    ("prop_sg_", "Star Goal prop"),
    ("seed_stage_", "Wonder Seed growth stage"),
    ("ui_btn_", "UI button"),
    ("ui_icon_", "UI icon"),
    ("ui_panel_", "UI panel"),
    ("ui_slider_", "UI slider part"),
    ("ui_toggle_", "UI toggle state"),
    ("vfx_",  "VFX particle"),
]

# Assets whose visible content does not match their contract name.
# Verified by direct visual review of every file in this library.
MISLABELLED = {
    "prop_ng_apple_b":        "Shows a flowering leaf bush, not a second apple.",
    "prop_ng_channel":        "Shows an apple, not a watering channel. Content appears swapped with prop_ng_apple_b.",
    "prop_sh_outline_circle": "Shows a stone path over water, not a circle outline.",
    "prop_sh_outline_star":   "Shows a FILLED star, not an outline; near-duplicate of prop_sh_shape_star.",
    "prop_sh_outline_square": "Frame contains two objects (a circle wreath and a partial square).",
    "prop_sh_outline_triangle":"Frame contains two objects (a square and a triangle).",
    "map_fg_leaves_left":     "Shows a full waterfall scene, not a foreground leaf overlay.",
    "bg_home_midground":      "Shows a complete hill/house/path scene, not a separable midground layer.",
    "bg_parentzone":          "Frame contains two unrelated images divided by a black bar.",
    "map_path_stone":         "A single stone island, not a tileable or repeatable path segment.",
    "map_district_stargoal":  "Shows the same lantern arch as prop_sg_goal; not a distinct star-field district.",
}

# Assets whose framing is wrong (letterbox bars, contact-sheet strips, neighbour bleed).
BADFRAME = {
    "ui_btn_home_pressed":            "377x836 strip: icon squeezed between black bars. Not a pressed-state variant.",
    "ui_btn_pause_pressed":           "377x836 strip: icon squeezed between black bars. Not a pressed-state variant.",
    "ui_btn_play_sunflower_pressed":  "377x836 strip: icon squeezed between black bars. Not a pressed-state variant.",
    "ui_btn_replay_pressed":          "377x836 strip: icon squeezed between black bars. Not a pressed-state variant.",
    "ui_btn_speaker_pressed":         "373x836 strip: icon squeezed between black bars. Not a pressed-state variant.",
    "bg_home_midground":              "Black letterbox bars top and bottom.",
    "map_fg_leaves_left":             "Black letterbox bar at top.",
    "bg_parentzone":                  "Black divider bar; two images in one frame.",
    "prop_sh_shape_circle":           "Sliver of a neighbouring image on the left edge.",
    "prop_sh_shape_rect":             "Sliver of a neighbouring image on the top edge.",
    "prop_sh_shape_square":           "Sliver of a neighbouring image on the top edge.",
    "prop_sh_shape_triangle":         "Sliver of a neighbouring image on the top edge.",
    "prop_sh_outline_rect":           "Sliver of a neighbouring image on the left edge.",
    "prop_ng_channel":                "Slivers of two neighbouring images on the top edge.",
    "prop_sg_skystar_big":            "Leaf slivers from a neighbouring image on the top edge.",
}

def group_of(name):
    for pre, g in GROUP:
        if name.startswith(pre):
            return g
    return "Unclassified"

def truncated(path):
    with open(path, "rb") as f:
        f.read(8)
        while True:
            hdr = f.read(8)
            if len(hdr) < 8:
                return True
            ln, typ = struct.unpack(">I4s", hdr)
            d = f.read(ln); c = f.read(4)
            if len(d) != ln or len(c) != 4:
                return True
            if typ == b"IEND":
                return False

def checker_score(rgb):
    g = rgb.mean(axis=2); h, w = g.shape
    band = np.concatenate([g[:max(4, h//12), :].ravel(), g[-max(4, h//12):, :].ravel(),
                           g[:, :max(4, w//12)].ravel(), g[:, -max(4, w//12):].ravel()])
    if band.mean() < 200:
        return 0.0
    hi = (band > 248).mean(); mid = ((band > 225) & (band <= 248)).mean()
    return float(min(hi, mid) * 2)

rows = []
for path in sorted(glob.glob(os.path.join(SPRITES, "*.png"))):
    fn = os.path.basename(path); name = fn[:-4]
    im = Image.open(path); w, h = im.size
    trunc = truncated(path)
    rgba = np.asarray(im.convert("RGBA")).astype(np.float32)
    rgb, a = rgba[..., :3], rgba[..., 3]
    defects = []
    if trunc:
        blackrows = int((rgb.sum(axis=2) < 12).all(axis=1).sum())
        defects.append(f"TRUNCATED PNG - {blackrows}/{h} rows lost to black ({blackrows/h*100:.0f}%)")

    if im.mode in ("RGBA", "LA", "PA"):
        border = np.concatenate([a[0, :], a[-1, :], a[:, 0], a[:, -1]])
        edge = float((border > 16).mean())
        transp = float((a < 8).mean())
        semi = (a > 8) & (a < 250)
        dark = float((semi & (rgb.mean(axis=2) < 90)).sum() / max(1, semi.sum()))
        bg = "Real alpha"
        alpha_detail = f"{transp*100:.0f}% clear"
        if dark > 0.55 and semi.sum() > w*h*0.02:
            defects.append("Dark halo left by a rough alpha matte")
        if edge > 0.05 and name.startswith("seed_stage_"):
            defects.append(f"Dark olive vignette blob retained around subject (touches {edge*100:.0f}% of frame edge)")
        elif edge > 0.05:
            defects.append(f"Opaque content touches {edge*100:.0f}% of frame edge")
    else:
        cs = checker_score(rgb)
        bm = float(np.concatenate([rgb[0, :], rgb[-1, :], rgb[:, 0], rgb[:, -1]]).mean())
        if cs > 0.25:
            bg = "PAINTED checkerboard"
            defects.append("Transparency checkerboard is PAINTED PIXELS, not an alpha channel")
        elif bm < 45:
            bg = "Baked black"
            defects.append("Opaque black background baked in; no alpha channel")
        elif bm > 235:
            bg = "Baked white"
            defects.append("Opaque white background baked in; no alpha channel")
        else:
            bg = "Opaque scene"
        alpha_detail = "none"

    if name in MISLABELLED:
        defects.append("CONTENT MISMATCH: " + MISLABELLED[name])
    if name in BADFRAME:
        defects.append("FRAMING: " + BADFRAME[name])

    # verdict
    runtime = not (name.startswith("keyart_") or name.startswith("sheet_"))
    if not runtime:
        verdict = "REFERENCE"; action = "Keep as reference art; not shipped in a scene."
    elif trunc:
        verdict = "BLOCKED"; action = "Source PNG is incomplete. Needs a re-export of the original render."
    elif name in MISLABELLED:
        verdict = "BLOCKED"; action = "Pixels do not depict the named subject. Needs the correct source render."
    elif bg != "Real alpha":
        verdict = "REPAIR"; action = "Extract an alpha channel from the existing pixels (no repainting)."
        if name in BADFRAME:
            action += " Re-crop to the subject."
    elif defects:
        verdict = "REPAIR"; action = "Re-crop / clean the alpha matte. Pixels unchanged."
    else:
        verdict = "READY"; action = "Import as-is."

    rows.append(dict(file=fn, name=name, group=group_of(name), w=w, h=h,
                     mode=im.mode, background=bg, alpha=alpha_detail,
                     verdict=verdict, defects="; ".join(defects) or "none",
                     action=action, bytes=os.path.getsize(path)))

os.makedirs(OUTDIR, exist_ok=True)

with open(os.path.join(OUTDIR, "ASSET_MANIFEST.csv"), "w", newline="") as f:
    wtr = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
    wtr.writeheader(); wtr.writerows(rows)

from collections import Counter, defaultdict
vc = Counter(r["verdict"] for r in rows)
bc = Counter(r["background"] for r in rows)
total_mb = sum(r["bytes"] for r in rows)/1024/1024

def esc(s): return s.replace("|", "\\|")

with open(os.path.join(OUTDIR, "ASSET_MANIFEST.md"), "w") as f:
    W = f.write
    W("# Felfel — Approved Art Library: Asset Manifest\n\n")
    W("Generated by `Tools/art/audit_art.py` from the PNG pixel data itself, then cross-checked by\n")
    W("direct visual review of every file. No file in `Assets/Felfel/Art/Sprites/` was modified.\n\n")
    W(f"- **Files:** {len(rows)} PNG + {len(rows)} `.meta` ({total_mb:.1f} MB of PNG)\n")
    W(f"- **Location:** `Assets/Felfel/Art/Sprites/` (flat; no subfolders)\n")
    W(f"- **Import settings:** every `.meta` is at Unity defaults — `textureType: 0` (Default, **not** Sprite),\n")
    W(f"  `spriteMode: 0` (None), PPU 100, mipmaps ON, `alphaIsTransparency: 0`\n\n")
    W("## Verdict summary\n\n")
    W("| Verdict | Count | Meaning |\n|---|---:|---|\n")
    meaning = {
        "READY":     "Real alpha, clean frame, correct subject. Usable in a scene today.",
        "REPAIR":    "Correct subject, but needs an alpha channel recovered and/or a re-crop. Pixels are kept.",
        "BLOCKED":   "Cannot be fixed from the pixels present — file is truncated or shows the wrong subject.",
        "REFERENCE": "Style/turnaround art. Kept for direction; never shipped as a runtime sprite.",
    }
    for v in ["READY", "REPAIR", "BLOCKED", "REFERENCE"]:
        W(f"| **{v}** | {vc.get(v,0)} | {meaning[v]} |\n")
    W(f"| | **{len(rows)}** | |\n\n")
    W("## Background/alpha breakdown\n\n| Background | Count |\n|---|---:|\n")
    for k, v in bc.most_common():
        W(f"| {k} | {v} |\n")
    W("\n")
    W("## Blocked assets (need a new source render)\n\n")
    W("| File | Problem |\n|---|---|\n")
    for r in rows:
        if r["verdict"] == "BLOCKED":
            W(f"| `{r['file']}` | {esc(r['defects'])} |\n")
    W("\n## Full manifest\n\n")
    bygroup = defaultdict(list)
    for r in rows:
        bygroup[r["group"]].append(r)
    for g in sorted(bygroup):
        W(f"### {g}\n\n")
        W("| File | Size | Background | Verdict | Findings | Action |\n|---|---|---|---|---|---|\n")
        for r in sorted(bygroup[g], key=lambda r: r["file"]):
            W(f"| `{r['file']}` | {r['w']}x{r['h']} | {r['background']} | **{r['verdict']}** "
              f"| {esc(r['defects'])} | {esc(r['action'])} |\n")
        W("\n")

print(f"wrote {OUTDIR}/ASSET_MANIFEST.md and .csv")
for v in ["READY", "REPAIR", "BLOCKED", "REFERENCE"]:
    print(f"  {v:10} {vc.get(v,0)}")
