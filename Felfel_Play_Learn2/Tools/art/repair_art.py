#!/usr/bin/env python3
"""Recover alpha channels in the approved Felfel art library.

This tool NEVER draws, redraws, recolours or substitutes art. Every output pixel's
RGB comes from the approved source render. All it does is work out which pixels are
*background* and write an alpha channel that says so — the job a matte artist would
otherwise do by hand.

Three recovery modes, chosen per file (see repair_recipe.json):

  flood    The subject sits on a flat dark plate. Background = the dark region
           CONNECTED TO THE FRAME EDGE, so interior dark pixels (outlines, eyes,
           shadows, window holes) stay opaque. Threshold is derived from each
           file's own border statistics, because "black" ranges from RGB 0 to ~34
           across this library.

  checker  The subject was drawn over a PAINTED transparency checkerboard. The
           plate luminance is estimated from the light pixels, and alpha comes from
           how far each pixel departs from that plate.

  glow     Additive art (star glows, sparkles, the moon) genuinely composited over
           black. Alpha = luminance, RGB un-premultiplied. Only correct for art that
           really is emissive — on an opaque light-coloured subject this mode turns
           cream walls semi-transparent, so it is never the default.

  keep     Already has a usable alpha channel. Optionally cleaned/cropped.
  opaque   A full-frame backdrop. No alpha wanted.

Usage:
    python3 Tools/art/repair_art.py                 # repair in place
    python3 Tools/art/repair_art.py --dry-run       # report only
    python3 Tools/art/repair_art.py --contact-sheet # also write QA sheets
"""
from __future__ import annotations
import argparse, json, os, struct, sys
from pathlib import Path

from PIL import Image, ImageFile, ImageFilter, ImageDraw
import numpy as np
from scipy import ndimage

ImageFile.LOAD_TRUNCATED_IMAGES = True

ROOT = Path(__file__).resolve().parents[2]
SPRITES = ROOT / "Assets/Felfel/Art/Sprites"
RECIPE = Path(__file__).with_name("repair_recipe.json")


# ----------------------------------------------------------------- utilities
def png_is_truncated(path: Path) -> bool:
    with path.open("rb") as f:
        f.read(8)
        while True:
            hdr = f.read(8)
            if len(hdr) < 8:
                return True
            ln, typ = struct.unpack(">I4s", hdr)
            if len(f.read(ln)) != ln or len(f.read(4)) != 4:
                return True
            if typ == b"IEND":
                return False


def valid_rows(rgb: np.ndarray) -> int:
    """Rows before truncation turned the rest of the image to pure black."""
    black = (rgb.sum(axis=2) < 12).all(axis=1)
    idx = np.where(~black)[0]
    return int(idx.max()) + 1 if len(idx) else rgb.shape[0]


def feather(mask: np.ndarray, radius: float, knee=(0.35, 0.85)) -> np.ndarray:
    """Soften a hard 0/1 mask into an antialiased alpha edge."""
    img = Image.fromarray((mask * 255).astype(np.uint8))
    blurred = np.asarray(img.filter(ImageFilter.GaussianBlur(radius)), dtype=np.float32) / 255.0
    lo, hi = knee
    return np.clip((blurred - lo) / (hi - lo), 0.0, 1.0)


def content_bbox(a: np.ndarray, thr: float = 0.02, pad: int = 2):
    ys, xs = np.where(a > thr)
    if not len(xs):
        return None
    h, w = a.shape
    return (max(0, xs.min() - pad), max(0, ys.min() - pad),
            min(w, xs.max() + 1 + pad), min(h, ys.max() + 1 + pad))


# -------------------------------------------------------------------- modes
def mode_flood(rgb: np.ndarray, cfg: dict):
    """Background = dark region connected to the frame edge."""
    f = rgb.astype(np.float32) / 255.0
    lum = f.max(axis=2)

    thr = cfg.get("threshold")
    if thr is None:
        # Derive from this file's own border: the plate is whatever sits at the edge.
        border = np.concatenate([lum[0, :], lum[-1, :], lum[:, 0], lum[:, -1]])
        thr = float(np.percentile(border, 75)) + 0.030
        thr = min(max(thr, 0.035), 0.30)

    dark = lum <= thr
    labels, n = ndimage.label(dark)
    if n == 0:
        return f, np.ones(lum.shape, np.float32), thr

    edge_labels = set(np.unique(np.concatenate([
        labels[0, :], labels[-1, :], labels[:, 0], labels[:, -1]])).tolist()) - {0}
    if not edge_labels:
        return f, np.ones(lum.shape, np.float32), thr

    bg = np.isin(labels, list(edge_labels))

    # Interior holes fully enclosed by background (e.g. the cut-out shape windows in
    # prop_sh_house) are genuine holes and must stay transparent - ndimage already
    # keeps them separate, so only fill specks that are clearly matte noise.
    a = feather((~bg).astype(np.float32), cfg.get("feather", 1.1))

    # Dark fringe left by the plate bleeding into the antialiased edge: pull the
    # subject colour outward so semi-transparent pixels are not muddied.
    if cfg.get("decontaminate", True):
        a = np.clip((a - 0.06) / 0.94, 0, 1)
    return f, a, thr


def mode_checker(rgb: np.ndarray, cfg: dict):
    """Background = a painted light checkerboard plate."""
    f = rgb.astype(np.float32) / 255.0
    lum = f.mean(axis=2)
    light = lum[lum > 0.85]
    plate = float(np.median(light)) if light.size else 1.0
    d = np.abs(f - plate).max(axis=2)
    knee = cfg.get("knee", 0.22)
    a = np.clip((d - cfg.get("floor", 0.045)) / knee, 0.0, 1.0)

    # The checker's two greys differ by ~0.05 luma; anything that survived that far
    # and is still isolated is plate noise, not art.
    solid = ndimage.binary_opening(a > 0.5, structure=np.ones((3, 3)))
    labels, n = ndimage.label(solid)
    if n:
        sizes = ndimage.sum(solid, labels, range(1, n + 1))
        keep = {i + 1 for i, s in enumerate(sizes) if s >= cfg.get("min_blob", 64)}
        if keep:
            a = a * feather(np.isin(labels, list(keep)).astype(np.float32), 2.0, (0.05, 0.5))
    return f, np.clip(a, 0, 1), plate


def mode_glow(rgb: np.ndarray, cfg: dict):
    """Genuinely emissive art over black: alpha = luminance, RGB un-premultiplied."""
    f = rgb.astype(np.float32) / 255.0
    a = f.max(axis=2)
    floor = cfg.get("floor", 0.045)
    a = np.clip((a - floor) / (1.0 - floor), 0.0, 1.0)
    c = np.clip(np.divide(f, np.maximum(a[..., None], 1e-4)), 0.0, 1.0)
    return c, a, floor


def mode_vignette(rgb: np.ndarray, cfg: dict):
    """A soft dark halo bled into the matte (the Wonder Seed stages).

    No single threshold separates a smooth gradient - cutting at any level either
    leaves a blob or eats holes in the art. So instead of cutting, ramp: inside the
    edge-connected dark field, alpha falls off smoothly with luminance, which
    dissolves the halo while leaving the subject fully opaque.
    """
    f = rgb.astype(np.float32) / 255.0
    lum = f.max(axis=2)
    hi = cfg.get("solid_above", 0.50)   # at/above this the art is fully opaque
    lo = cfg.get("clear_below", 0.14)   # at/below this it is pure halo

    dark = lum <= hi
    labels, n = ndimage.label(dark)
    a = np.ones(lum.shape, np.float32)
    if n:
        edge_labels = set(np.unique(np.concatenate([
            labels[0, :], labels[-1, :], labels[:, 0], labels[:, -1]])).tolist()) - {0}
        if edge_labels:
            field = np.isin(labels, list(edge_labels))
            ramp = np.clip((lum - lo) / (hi - lo), 0.0, 1.0)
            ramp = ramp * ramp * (3 - 2 * ramp)          # smoothstep
            a = np.where(field, ramp, 1.0).astype(np.float32)
    return f, a, hi


def mode_keep(rgba: np.ndarray, cfg: dict):
    f = rgba[..., :3].astype(np.float32) / 255.0
    a = rgba[..., 3].astype(np.float32) / 255.0
    if cfg.get("strip_halo"):
        # Rough mattes left a dark surround (the Wonder Seed stages). Anything that is
        # both dark and only partly opaque is leftover plate, not art.
        lum = f.max(axis=2)
        plate = (lum < cfg.get("halo_luma", 0.42)) & (a < cfg.get("halo_alpha", 0.985))
        a = np.where(plate, 0.0, a)
        a = a * feather((a > 0.02).astype(np.float32), 1.0, (0.15, 0.7))
    return f, np.clip(a, 0, 1), None


MODES = {"flood": mode_flood, "checker": mode_checker, "glow": mode_glow,
         "vignette": mode_vignette}


# --------------------------------------------------------------------- main
def repair(path: Path, cfg: dict, dry: bool):
    name = path.stem
    mode = cfg.get("mode", "keep")
    note = []

    im = Image.open(path)
    if "pre_crop" in cfg:
        im = im.crop(tuple(cfg["pre_crop"]))
        note.append("trimmed neighbour-image bleed")
    if png_is_truncated(path):
        rgb_full = np.asarray(im.convert("RGB"))
        keep_rows = valid_rows(rgb_full)
        note.append(f"truncated: kept top {keep_rows}/{im.size[1]} valid rows")
        im = im.crop((0, 0, im.size[0], keep_rows))

    if mode == "opaque":
        out = im.convert("RGB")
        note.append("left opaque (full-frame backdrop)")
    else:
        if mode == "keep":
            c, a, _ = mode_keep(np.asarray(im.convert("RGBA")), cfg)
        else:
            c, a, dbg = MODES[mode](np.asarray(im.convert("RGB")), cfg)
            note.append(f"{mode} (plate={dbg:.3f})" if isinstance(dbg, float) else mode)
        out = Image.fromarray((np.dstack([c, a]) * 255).astype(np.uint8), "RGBA")

        crop = cfg.get("crop", "content")
        if crop == "content":
            bb = content_bbox(a)
            if bb and (bb[2] - bb[0]) > 8 and (bb[3] - bb[1]) > 8:
                if bb != (0, 0, out.width, out.height):
                    out = out.crop(bb)
                    note.append(f"cropped to content {out.width}x{out.height}")
        elif isinstance(crop, list):
            out = out.crop(tuple(crop))
            note.append(f"cropped to recipe box {out.width}x{out.height}")

    clear = 0.0 if out.mode == "RGB" else float(
        (np.asarray(out)[..., 3] < 8).mean() * 100)
    if not dry:
        out.save(path, "PNG", optimize=True)
    return dict(file=path.name, mode=mode, size=f"{out.width}x{out.height}",
                clear=round(clear, 1), notes="; ".join(note) or "-")


def build_default_recipe() -> dict:
    """Classify every file, so the recipe is generated from evidence, then hand-tuned."""
    from collections import OrderedDict
    rec = OrderedDict()
    for p in sorted(SPRITES.glob("*.png")):
        n = p.stem
        im = Image.open(p)
        has_a = im.mode in ("RGBA", "LA", "PA")
        rgb = np.asarray(im.convert("RGB")).astype(np.float32) / 255.0
        border = np.concatenate([rgb[0, :], rgb[-1, :], rgb[:, 0], rgb[:, -1]])
        bmean = float(border.mean())

        if n.startswith(("bg_", "keyart_", "sheet_")):
            cfg = {"mode": "opaque"}
        elif has_a:
            cfg = {"mode": "keep"}
            if n.startswith("seed_stage_"):
                cfg["strip_halo"] = True
            if n == "prop_ng_ladybug":
                cfg["strip_halo"] = True
        elif bmean > 0.90:
            cfg = {"mode": "checker"}
        elif n in GLOW_ASSETS:
            cfg = {"mode": "glow"}
        else:
            cfg = {"mode": "flood"}
        rec[n] = cfg
    return rec


# Art that is genuinely emissive and was composited over black. Everything else on a
# black plate is an opaque object and must use flood, not glow.
GLOW_ASSETS = {"prop_sg_moon", "prop_sg_cloud_night"}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--contact-sheet", action="store_true")
    ap.add_argument("--write-recipe", action="store_true",
                    help="regenerate repair_recipe.json from classification")
    ap.add_argument("--out", default=None, help="QA contact-sheet directory")
    args = ap.parse_args()

    if args.write_recipe or not RECIPE.exists():
        RECIPE.write_text(json.dumps(build_default_recipe(), indent=2) + "\n")
        print(f"wrote {RECIPE}")
        if args.write_recipe:
            return

    recipe = json.loads(RECIPE.read_text())
    rows = []
    for p in sorted(SPRITES.glob("*.png")):
        cfg = recipe.get(p.stem, {"mode": "keep"})
        if cfg.get("mode") == "skip":
            continue
        rows.append(repair(p, cfg, args.dry_run))

    w = max(len(r["file"]) for r in rows)
    print(f"{'file':{w}} {'mode':8} {'size':>11} {'clear%':>7}  notes")
    print("-" * (w + 40))
    for r in rows:
        print(f"{r['file']:{w}} {r['mode']:8} {r['size']:>11} {r['clear']:7}  {r['notes']}")
    print(f"\n{len(rows)} files processed" + (" (dry run, nothing written)" if args.dry_run else ""))

    if args.contact_sheet and args.out:
        make_sheets(Path(args.out))


def make_sheets(out: Path):
    """QA sheets over magenta so any surviving opaque plate is unmissable."""
    import math
    out.mkdir(parents=True, exist_ok=True)
    files = sorted(SPRITES.glob("*.png"))
    CELL, COLS = 200, 8
    for start in range(0, len(files), COLS * 5):
        chunk = files[start:start + COLS * 5]
        rows_n = math.ceil(len(chunk) / COLS)
        sheet = Image.new("RGB", (COLS * CELL, rows_n * (CELL + 18)), (255, 0, 255))
        d = ImageDraw.Draw(sheet)
        for i, f in enumerate(chunk):
            im = Image.open(f).convert("RGBA")
            im.thumbnail((CELL - 8, CELL - 8))
            cx, cy = (i % COLS) * CELL, (i // COLS) * (CELL + 18)
            cell = Image.new("RGBA", (CELL, CELL), (255, 0, 255, 255))
            cell.alpha_composite(im, ((CELL - im.width) // 2, (CELL - im.height) // 2))
            sheet.paste(cell.convert("RGB"), (cx, cy))
            d.text((cx + 3, cy + CELL + 3), f.stem[:30], fill=(0, 0, 0))
        sheet.save(out / f"repaired_{start // (COLS * 5):02d}.png")
    print(f"contact sheets -> {out}")


if __name__ == "__main__":
    main()
