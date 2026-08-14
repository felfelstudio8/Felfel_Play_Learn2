using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using Felfel.Data;
using Felfel.Audio;
using Felfel.Localization;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Felfel -> Validate Content.
    ///
    /// One useful editor tool, not a test empire. It checks the rules that would otherwise fail
    /// silently in front of a child: a round with no correct answer, a quantity too dense to
    /// count, a missing Arabic string, an unreferenced audio slot, a sprite that never imported.
    /// Every failure is reported with its asset path.
    /// </summary>
    public static class ContentValidator
    {
        private class Report
        {
            public readonly List<string> Errors = new List<string>();
            public readonly List<string> Warnings = new List<string>();
            public void Error(string asset, string message) { Errors.Add(asset + "  ->  " + message); }
            public void Warn(string asset, string message) { Warnings.Add(asset + "  ->  " + message); }
        }

        [MenuItem("Felfel/Validate Content", priority = 10)]
        public static void Run()
        {
            Report r = new Report();

            ValidateNumberBanks(r);
            ValidateShapeBanks(r);
            ValidateStarGoal(r);
            ValidateLocalization(r);
            ValidateAudioBank(r);
            ValidateSprites(r);
            ValidateWorldMap(r);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Felfel content validation");
            sb.AppendLine("=========================");
            sb.AppendLine(r.Errors.Count + " error(s), " + r.Warnings.Count + " warning(s)");
            sb.AppendLine();

            if (r.Errors.Count > 0)
            {
                sb.AppendLine("ERRORS");
                for (int i = 0; i < r.Errors.Count; i++) sb.AppendLine("  " + r.Errors[i]);
                sb.AppendLine();
            }
            if (r.Warnings.Count > 0)
            {
                sb.AppendLine("WARNINGS");
                for (int i = 0; i < r.Warnings.Count; i++) sb.AppendLine("  " + r.Warnings[i]);
            }

            if (r.Errors.Count > 0) Debug.LogError(sb.ToString());
            else if (r.Warnings.Count > 0) Debug.LogWarning(sb.ToString());
            else Debug.Log(sb.ToString() + "\nAll content checks passed.");
        }

        // ------------------------------------------------------------- number rounds
        private static void ValidateNumberBanks(Report r)
        {
            string[] guids = AssetDatabase.FindAssets("t:NumberRoundBank");
            if (guids.Length == 0) r.Error("NumberRoundBank", "No number round banks found. Run Compose All.");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                NumberRoundBank bank = AssetDatabase.LoadAssetAtPath<NumberRoundBank>(path);
                if (bank == null) continue;

                // Phase gate minimums; the contract's absolute floor is 8 per band.
                int minimum = bank.band == Band.Explorers ? 20 : 16;
                if (bank.rounds.Count < 8)
                    r.Error(path, "Only " + bank.rounds.Count + " rounds; the contract floor is 8 per band.");
                else if (bank.rounds.Count < minimum)
                    r.Warn(path, "Has " + bank.rounds.Count + " rounds; the phase gate asks for " + minimum + ".");

                HashSet<string> signatures = new HashSet<string>();
                for (int i = 0; i < bank.rounds.Count; i++)
                {
                    NumberRound round = bank.rounds[i];
                    string id = path + " [round " + i + "]";

                    if (round.targetValue < 1 || round.targetValue > 10)
                        r.Error(id, "targetValue " + round.targetValue + " is outside 1-10.");

                    // Exactly one correct answer: the distractor must differ from the target.
                    if (round.distractorValue == round.targetValue)
                        r.Error(id, "distractor equals target, so both answers are correct.");

                    if (round.distractorValue < 1 || round.distractorValue > 10)
                        r.Error(id, "distractorValue " + round.distractorValue + " is outside 1-10.");

                    // Readable quantity: never ask for more objects than fit legibly.
                    int cap = ObjectFamilies.MaxLegibleCount(round.objectFamily);
                    if (round.targetValue > cap)
                        r.Error(id, "targetValue " + round.targetValue + " exceeds the legible density of " +
                                    round.objectFamily + " (" + cap + ").");

                    if (round.band != bank.band)
                        r.Warn(id, "round band " + round.band + " does not match bank band " + bank.band + ".");

                    if (string.IsNullOrEmpty(round.instructionSlotId))
                        r.Error(id, "no instruction audio slot.");

                    string sig = (int)round.promptType + ":" + round.targetValue + ":" +
                                 round.distractorValue + ":" + (int)round.objectFamily;
                    if (!signatures.Add(sig))
                        r.Warn(id, "duplicate target/type/distractor/family combination.");
                }

                if (bank.rounds.Count > 0 && signatures.Count < 8)
                    r.Error(path, "Only " + signatures.Count + " distinct rounds; a session of 8 would repeat.");
            }
        }

        // -------------------------------------------------------------- shape rounds
        private static void ValidateShapeBanks(Report r)
        {
            string[] guids = AssetDatabase.FindAssets("t:ShapeRoundBank");
            if (guids.Length == 0) r.Error("ShapeRoundBank", "No shape round banks found. Run Compose All.");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ShapeRoundBank bank = AssetDatabase.LoadAssetAtPath<ShapeRoundBank>(path);
                if (bank == null) continue;

                int minimum = bank.band == Band.Explorers ? 18 : 14;
                if (bank.rounds.Count < 8)
                    r.Error(path, "Only " + bank.rounds.Count + " rounds; the contract floor is 8 per band.");
                else if (bank.rounds.Count < minimum)
                    r.Warn(path, "Has " + bank.rounds.Count + " rounds; the phase gate asks for " + minimum + ".");

                HashSet<string> signatures = new HashSet<string>();
                for (int i = 0; i < bank.rounds.Count; i++)
                {
                    ShapeRound round = bank.rounds[i];
                    string id = path + " [round " + i + "]";

                    if (round.targetShape == round.distractorShape)
                        r.Error(id, "distractor equals target, so both answers are correct.");

                    // Buds sees only circle, square, triangle.
                    if (bank.band == Band.Buds &&
                        (round.targetShape == ShapeKind.Rectangle || round.targetShape == ShapeKind.Star))
                        r.Error(id, "Buds band must use only circle, square and triangle.");

                    // A rotation big enough to disguise a shape would be an optical trick.
                    if (Mathf.Abs(round.rotationDegrees) > 45f)
                        r.Error(id, "rotation " + round.rotationDegrees + " exceeds the safe +/-45 limit.");

                    // Square vs rectangle at 90 degrees is genuinely ambiguous for a 4-year-old.
                    if (Mathf.Abs(Mathf.Abs(round.rotationDegrees) - 90f) < 5f)
                        r.Error(id, "a 90 degree rotation makes square and rectangle ambiguous.");

                    if (string.IsNullOrEmpty(round.placementSocketId))
                        r.Error(id, "no placement socket.");

                    if (string.IsNullOrEmpty(round.instructionSlotId))
                        r.Error(id, "no instruction audio slot.");

                    string sig = (int)round.promptType + ":" + (int)round.targetShape + ":" +
                                 (int)round.distractorShape + ":" + (round.useOutline ? 1 : 0);
                    if (!signatures.Add(sig)) r.Warn(id, "duplicate shape round combination.");
                }

                if (bank.rounds.Count > 0 && signatures.Count < 8)
                    r.Error(path, "Only " + signatures.Count + " distinct rounds; a session of 8 would repeat.");
            }
        }

        private static void ValidateStarGoal(Report r)
        {
            string[] guids = AssetDatabase.FindAssets("t:StarGoalConfig");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                StarGoalConfig c = AssetDatabase.LoadAssetAtPath<StarGoalConfig>(path);
                if (c == null) continue;

                // Contract floors: opening ball >= 3.0 s, easing to about 2.4 s, never below 2.2 s.
                if (c.startTravelSeconds < 3.0f)
                    r.Error(path, "startTravelSeconds " + c.startTravelSeconds + " is below the 3.0 s contract floor.");
                if (c.minimumTravelSeconds < 2.2f)
                    r.Error(path, "minimumTravelSeconds " + c.minimumTravelSeconds + " is below the 2.2 s hard floor.");
                if (c.endTravelSeconds < c.minimumTravelSeconds)
                    r.Error(path, "endTravelSeconds is below minimumTravelSeconds.");
                if (c.sessionSeconds < 45f || c.sessionSeconds > 60f)
                    r.Warn(path, "sessionSeconds " + c.sessionSeconds + " is outside the 45-60 s contract range.");
                if (c.maxSameSideRun > 2)
                    r.Error(path, "maxSameSideRun " + c.maxSameSideRun + " allows three or more spawns on one side.");
            }
        }

        // ------------------------------------------------------------- localization
        private static void ValidateLocalization(Report r)
        {
            string[] guids = AssetDatabase.FindAssets("t:LocalizationTable");
            if (guids.Length == 0)
            {
                r.Error("LocalizationTable", "No localization table found. Run Compose All.");
                return;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            LocalizationTable t = AssetDatabase.LoadAssetAtPath<LocalizationTable>(path);
            if (t == null) return;

            HashSet<string> keys = new HashSet<string>();
            for (int i = 0; i < t.entries.Count; i++)
            {
                LocEntry e = t.entries[i];
                if (e == null || string.IsNullOrEmpty(e.key)) { r.Error(path, "entry " + i + " has no key."); continue; }
                if (!keys.Add(e.key)) r.Error(path, "duplicate key: " + e.key);

                // An empty Arabic string is the failure that shows a child a blank bubble.
                if (string.IsNullOrEmpty(e.ar)) r.Error(path, "key '" + e.key + "' has no Arabic value.");
                if (string.IsNullOrEmpty(e.en)) r.Warn(path, "key '" + e.key + "' has no English value.");

                // Bare diacritics inside parentheses are a known Arabic garbling case.
                if (!string.IsNullOrEmpty(e.ar) && e.ar.Contains("(") && ContainsHaraka(e.ar))
                    r.Warn(path, "key '" + e.key + "' mixes harakat and parentheses, a known garbling case.");
            }

            // Every key the shapes and bands reference must exist.
            string[] required =
            {
                "app.title", "district.numbergarden", "district.shapehouse", "district.stargoal",
                "district.soundforest", "district.lanternlake",
                "band.buds", "band.explorers", "band.adventurers",
                "shape.circle", "shape.square", "shape.triangle", "shape.rectangle", "shape.star",
                "recap.practised", "recap.garden_grew", "parent.title", "parent.privacy",
            };
            for (int i = 0; i < required.Length; i++)
                if (!keys.Contains(required[i])) r.Error(path, "missing required key: " + required[i]);

            for (int s = 0; s < 6; s++)
                if (!keys.Contains("growth.stage" + (s + 1)))
                    r.Error(path, "missing growth stage key: growth.stage" + (s + 1));
        }

        private static bool ContainsHaraka(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] >= 'ً' && s[i] <= 'ْ') return true;
            return false;
        }

        // ---------------------------------------------------------------- audio bank
        private static void ValidateAudioBank(Report r)
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioBank");
            if (guids.Length == 0)
            {
                r.Error("AudioBank", "No audio bank found. Run Compose All.");
                return;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            AudioBank bank = AssetDatabase.LoadAssetAtPath<AudioBank>(path);
            if (bank == null) return;

            HashSet<string> slots = new HashSet<string>();
            for (int i = 0; i < bank.slots.Count; i++)
            {
                VoiceSlot s = bank.slots[i];
                if (s == null || string.IsNullOrEmpty(s.slotId)) { r.Error(path, "slot " + i + " has no id."); continue; }
                if (!slots.Add(s.slotId)) r.Error(path, "duplicate slot id: " + s.slotId);

                if (string.IsNullOrEmpty(s.arabicScript))
                    r.Error(path, "slot '" + s.slotId + "' has no Arabic script.");

                // A missing clip is fine; a missing fallback duration is not, because the
                // animated instruction would then have no beat to hold for.
                if (s.fallbackDurationMs < 400)
                    r.Error(path, "slot '" + s.slotId + "' fallbackDurationMs is too short to read as a beat.");

                if (s.clip != null && s.status == RecordingStatus.Missing)
                    r.Warn(path, "slot '" + s.slotId + "' has a clip but is still marked Missing.");
                if (s.clip == null && s.status != RecordingStatus.Missing)
                    r.Error(path, "slot '" + s.slotId + "' claims status " + s.status + " but has no clip. " +
                                  "The status field is the honesty source of truth.");
            }

            // Every slot the round banks reference must exist.
            string[] bankGuids = AssetDatabase.FindAssets("t:NumberRoundBank t:ShapeRoundBank");
            foreach (string g in bankGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                NumberRoundBank nb = AssetDatabase.LoadAssetAtPath<NumberRoundBank>(p);
                if (nb != null)
                    for (int i = 0; i < nb.rounds.Count; i++)
                        if (!slots.Contains(nb.rounds[i].instructionSlotId))
                            r.Error(p, "round " + i + " references missing audio slot '" + nb.rounds[i].instructionSlotId + "'.");

                ShapeRoundBank sb = AssetDatabase.LoadAssetAtPath<ShapeRoundBank>(p);
                if (sb != null)
                    for (int i = 0; i < sb.rounds.Count; i++)
                        if (!slots.Contains(sb.rounds[i].instructionSlotId))
                            r.Error(p, "round " + i + " references missing audio slot '" + sb.rounds[i].instructionSlotId + "'.");
            }

            int missing, interim, human;
            bank.CountByStatus(out missing, out interim, out human);
            if (human == 0)
                r.Warn(path, "No human Arabic recordings yet: " + missing + " Missing, " + interim +
                             " Interim. This is reported honestly rather than hidden.");
        }

        // ------------------------------------------------------------------- sprites
        private static void ValidateSprites(Report r)
        {
            string[] required =
            {
                "char_felfel_idle", "char_felfel_wave", "char_felfel_walk_a", "char_felfel_walk_b",
                "char_felfel_point_left", "char_felfel_think", "char_felfel_count",
                "char_felfel_celebrate", "char_felfel_oops", "char_felfel_hold_frame",
                "char_nawwara_float", "char_nawwara_bounce", "char_nawwara_glow", "char_nawwara_tilt",
                "char_mishmish_sit", "char_mishmish_stretch",
                "prop_ng_gate_closed", "prop_ng_gate_open", "prop_ng_plaque", "prop_ng_ladybug",
                "prop_ng_apple_a", "prop_ng_flower", "prop_ng_firefly", "prop_ng_berry",
                "prop_sh_shape_circle", "prop_sh_shape_square", "prop_sh_shape_triangle",
                "prop_sh_shape_rect", "prop_sh_shape_star", "prop_sh_house",
                "prop_sg_goal", "prop_sg_savepad", "prop_sg_starball", "prop_sg_skystar_small",
                "ui_btn_play_sunflower", "ui_btn_home", "ui_btn_replay", "ui_panel_frame",
                "bg_numbergarden", "bg_shapehouse", "bg_stargoal", "bg_results",
                "seed_stage_1", "seed_stage_2", "seed_stage_3", "seed_stage_4", "seed_stage_5", "seed_stage_6",
            };

            for (int i = 0; i < required.Length; i++)
            {
                string path = FelfelPaths.Sprites + "/" + required[i] + ".png";
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s == null)
                {
                    r.Error(path, "required sprite missing, or the texture is not imported as a Sprite.");
                    continue;
                }

                // Everything that is placed over a scene must have real transparency. A sprite
                // that is fully opaque edge to edge will render as a rectangle.
                if (required[i].StartsWith("bg_")) continue;

                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && !imp.alphaIsTransparency)
                    r.Warn(path, "alphaIsTransparency is off; edges may fringe.");
            }
        }

        private static void ValidateWorldMap(Report r)
        {
            string[] guids = AssetDatabase.FindAssets("t:WorldMapDefinition");
            if (guids.Length == 0)
            {
                r.Error("WorldMapDefinition", "No world map found. Run Compose All.");
                return;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            WorldMapDefinition m = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(path);
            if (m == null) return;

            // All five districts must exist from day one, even the two that are not playable.
            if (m.districts.Count != 5)
                r.Error(path, "expected 5 districts (three playable, two alive but not enterable), found " + m.districts.Count + ".");

            int playable = 0;
            for (int i = 0; i < m.districts.Count; i++)
            {
                DistrictDefinition d = m.districts[i];
                if (d.isPlayable)
                {
                    playable++;
                    if (string.IsNullOrEmpty(d.sceneName))
                        r.Error(path, "district " + d.id + " is playable but has no scene.");
                }
                else if (string.IsNullOrEmpty(d.sleepingSlotId))
                {
                    r.Error(path, "district " + d.id + " is not playable and has no gentle 'sleeping' line, " +
                                  "which would leave a child at a dead end.");
                }

                if (AssetDatabase.LoadAssetAtPath<Sprite>(FelfelPaths.Sprites + "/" + d.markerSpriteName + ".png") == null)
                    r.Error(path, "district " + d.id + " marker sprite missing: " + d.markerSpriteName);
            }

            if (playable != 3) r.Error(path, "expected exactly 3 playable districts, found " + playable + ".");
            if (m.growthStages.Count != 6) r.Error(path, "expected 6 Wonder Seed stages, found " + m.growthStages.Count + ".");
        }
    }
}
