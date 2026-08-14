# Felfel — Deferred Decisions

Owner decisions that remain binding but whose subject is not in this slice. Recorded so they are
not re-litigated or lost when the relevant module is built.

## Deferred to Sound Forest (غابة الأصوات)

1. **Phoneme-first audio for early sound bands.** Sound work leads with the phoneme, not the
   letter name.
2. **Haraka order: fatha → damma → kasra.** Fixed teaching order.
3. **Fixed early letter pairs:** (ب،س) (د،ل) (م،ر) (ف،ن).

Technical note for whoever builds it: `ArabicShaper` carries harakat through shaping and
re-attaches them to their letter, but **this path is untested** — no child-facing string in this
slice contains a diacritic. Cairo ships no harakat presentation forms (U+FE70–FE7F); Noto Naskh
does, and is wired as the fallback. Verify rendering before authoring haraka content.

## Active in this slice

| Decision | Where it is enforced |
|---|---|
| Replay counts against independence only for promotion tracking | `TwoChoiceRound` — a repaired round increments `Participations` but not `IndependentCorrect` |
| High-contrast / Colour-Assist as an optional parent toggle | `Settings.HighContrast`, behind the parent gate |
| Full natural phrase recordings as the audio end state; no TTS as final educational audio | `AudioBank` status fields; every slot is `Missing`, none is TTS |
| Participation-based stars for the energetic module | `StarGoalController` awards on saves without any accuracy score; `Progression.CompleteStarGoalSession` records participation only |
| Session mode choice every session with equal-weight options | Home World: the sunflower entry and the three district markers are equally reachable |
| Discover-band distractor is an unseen item; practice may reuse a visible item | `ContentValidator` distractor rules |
| Parent recommendation shown as text + icon | `Progression.UpdateRecommendation` writes `recommendedNext`; the parent view renders it with a band icon, never a grade |

## Superseded

- **The M03/M04 premium entitlement split.** This build ships with no purchases and no
  entitlement gating. Monetization is a post-slice decision.
- **The layered-SVG art pipeline** (master prompt §4.2). Superseded by the owner's instruction to
  use the approved PNG library exactly. `Tools/art/` processes those PNGs and never generates art.
