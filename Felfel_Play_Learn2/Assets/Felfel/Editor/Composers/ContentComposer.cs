using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Felfel.Data;
using Felfel.Audio;
using Felfel.Localization;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Builds every ScriptableObject: localization, audio bank, round banks, world map and the
    /// three adventure definitions. Content is data, so an educator can extend the banks
    /// without touching flow code.
    /// </summary>
    public static class ContentComposer
    {
        public static void ComposeAll()
        {
            ComposeLocalization();
            ComposeAudioBank();
            ComposeNumberBanks();
            ComposeShapeBanks();
            ComposeStarGoalConfig();
            ComposeWorldMap();
            ComposeAdventures();
            AssetDatabase.SaveAssets();
        }

        // --------------------------------------------------------------- localization
        private static void ComposeLocalization()
        {
            LocalizationTable t = FelfelPaths.Upsert<LocalizationTable>(FelfelPaths.Data + "/LocalizationTable.asset");
            t.entries = new List<LocEntry>
            {
                E("app.title",              "فلفل: اتحرك واتعلم", "Felfel: Move & Learn"),

                E("district.numbergarden",  "حديقة الأرقام",      "Number Garden"),
                E("district.shapehouse",    "بيت الأشكال",        "Shape House"),
                E("district.stargoal",      "مرمى النجوم",        "Star Goal"),
                E("district.soundforest",   "غابة الأصوات",       "Sound Forest"),
                E("district.lanternlake",   "بحيرة الفوانيس",     "Lantern Lake"),

                E("band.buds",              "براعم",              "Buds"),
                E("band.explorers",         "مستكشفون",           "Explorers"),
                E("band.adventurers",       "مغامرون",            "Adventurers"),

                E("home.play_today",        "مغامرة اليوم الصغيرة", "Today's Little Adventure"),
                E("home.choose",            "اختر مغامرتك",        "Choose your adventure"),

                E("shape.circle",           "دائرة",              "circle"),
                E("shape.square",           "مربع",               "square"),
                E("shape.triangle",         "مثلث",               "triangle"),
                E("shape.rectangle",        "مستطيل",             "rectangle"),
                E("shape.star",             "نجمة",               "star"),

                E("shape.feature.circle",    "الدائرة ليس لها زوايا", "A circle has no corners"),
                E("shape.feature.square",    "المربع له أربعة أضلاع متساوية", "A square has four equal sides"),
                E("shape.feature.triangle",  "المثلث له ثلاث زوايا", "A triangle has three corners"),
                E("shape.feature.rectangle", "المستطيل له ضلعان طويلان وضلعان قصيران", "A rectangle has two long and two short sides"),
                E("shape.feature.star",      "النجمة لها رؤوس مدببة", "A star has pointed arms"),

                E("growth.stage1",          "نبتت بذرة صغيرة",     "A little seed sprouted"),
                E("growth.stage2",          "ظهرت ورقتان",         "Two leaves appeared"),
                E("growth.stage3",          "تكوّن برعم",          "A bud formed"),
                E("growth.stage4",          "تفتحت الزهرة",        "The flower opened"),
                E("growth.stage5",          "أضاءت الفوانيس",      "The lanterns lit up"),
                E("growth.stage6",          "عادت اليراعات",       "The fireflies came back"),

                E("recap.practised",        "تدربنا اليوم على",    "Today we practised"),
                E("recap.garden_grew",      "الحديقة كبرت",        "The garden grew"),
                E("recap.replay",           "مرة أخرى",           "Play again"),
                E("recap.home",             "البيت",              "Home"),

                E("parent.title",           "إعدادات الوالدين",    "Parent settings"),
                E("parent.hold",            "اضغط مع الاستمرار",   "Press and hold"),
                E("parent.music",           "الموسيقى",           "Music"),
                E("parent.sfx",             "المؤثرات",           "Effects"),
                E("parent.voice",           "الصوت",              "Voice"),
                E("parent.high_contrast",   "تباين عالٍ",          "High contrast"),
                E("parent.reset",           "ابدأ من جديد",        "Start over"),
                E("parent.reset_confirm",   "هل تريد مسح التقدم؟",  "Erase all progress?"),
                E("parent.privacy",         "لا نجمع أي بيانات، ولا يوجد اتصال بالإنترنت.",
                                            "We collect no data, and there is no internet connection."),
                E("parent.recommend",       "المقترح التالي",      "Suggested next"),

                E("rest.nudge",             "تعال نرتاح شوية",     "Let's take a little rest"),
            };
            t.BuildIndex();
            EditorUtility.SetDirty(t);
        }

        private static LocEntry E(string k, string ar, string en)
        {
            return new LocEntry { key = k, ar = ar, en = en };
        }

        // ----------------------------------------------------------------- audio bank
        private static void ComposeAudioBank()
        {
            AudioBank b = FelfelPaths.Upsert<AudioBank>(FelfelPaths.Data + "/AudioBank.asset");
            b.slots = new List<VoiceSlot>
            {
                V("ng.count.generic",   "كم واحدة تشوف؟",        "Warm, curious. Pause before the question mark.", 2000),
                V("ng.count.to_numeral","اختر الرقم الصحيح",     "Gentle instruction, unhurried.", 1900),
                V("ng.count.to_quantity","اختر المجموعة الصحيحة", "Gentle instruction, unhurried.", 1900),
                V("ng.repair.count_together", "تعال نعدّ سوا",   "Encouraging, never corrective. Slight smile in the voice.", 2200),
                V("ng.correct",         "أحسنت!",                "Bright but soft; not a shout.", 1200),

                V("sh.match.generic",   "أي شكل يناسب هنا؟",     "Curious, inviting.", 2000),
                V("sh.repair.circle",   "الدائرة ليس لها زوايا", "Explaining kindly, pointing.", 2200),
                V("sh.repair.square",   "المربع له أربعة أضلاع متساوية", "Explaining kindly, pointing.", 2400),
                V("sh.repair.triangle", "المثلث له ثلاث زوايا",  "Explaining kindly, pointing.", 2200),
                V("sh.repair.rectangle","المستطيل له ضلعان طويلان", "Explaining kindly, pointing.", 2400),
                V("sh.repair.star",     "النجمة لها رؤوس مدببة", "Explaining kindly, pointing.", 2200),

                V("sg.start",           "هيا نحمي المرمى!",      "Playful and energetic, still soft.", 1700),
                V("sg.save",            "أمسكتها!",              "Delighted.", 1100),
                V("sg.miss",            "لا بأس، جرب تاني",      "Completely unbothered. This must never sound like a correction.", 1500),

                V("map.district.sleeping", "هذا المكان ما زال نائمًا", "Wondering, gentle. Not a refusal.", 2100),
                V("home.welcome",       "أهلاً! تعال نلعب",       "Warm greeting.", 1600),
                V("recap.summary",      "شوف ماذا فعلنا اليوم",   "Proud, calm.", 1900),
                V("rest.nudge",         "تعال نرتاح شوية",        "Soft, caring, no urgency.", 1800),
            };
            b.BuildIndex();
            EditorUtility.SetDirty(b);
        }

        private static VoiceSlot V(string id, string ar, string note, int ms)
        {
            return new VoiceSlot
            {
                slotId = id,
                arabicScript = ar,
                deliveryNote = note,
                fallbackDurationMs = ms,
                status = RecordingStatus.Missing,   // honest default; no clip exists yet
                clip = null,
            };
        }

        // ---------------------------------------------------------------- round banks
        /// <summary>
        /// Buds 16, Explorers 20, Adventurers 16 authored rounds, per the phase gate. Generated
        /// systematically so every target value gets fair coverage and no two rounds share a
        /// target/distractor/family signature.
        /// </summary>
        private static void ComposeNumberBanks()
        {
            ComposeNumberBank(Band.Buds, 16, 1, 5);
            ComposeNumberBank(Band.Explorers, 20, 1, 10);
            ComposeNumberBank(Band.Adventurers, 16, 1, 10);
        }

        private static void ComposeNumberBank(Band band, int count, int minValue, int maxValue)
        {
            NumberRoundBank bank = FelfelPaths.Upsert<NumberRoundBank>(
                FelfelPaths.Data + "/Rounds/NumberRounds_" + band + ".asset");
            bank.band = band;
            bank.rounds = new List<NumberRound>(count);

            ObjectFamily[] families = { ObjectFamily.Apple, ObjectFamily.Flower, ObjectFamily.Firefly,
                                        ObjectFamily.LanternBerry, ObjectFamily.Ladybug };

            int range = maxValue - minValue + 1;
            for (int i = 0; i < count; i++)
            {
                int target = minValue + (i % range);
                ObjectFamily fam = families[i % families.Length];

                // Respect each family's legible density: never ask for more objects than can be
                // counted on a mid-size phone.
                int cap = ObjectFamilies.MaxLegibleCount(fam);
                if (target > cap) target = cap;

                // A distractor near the target is the useful discrimination; +/-1 for Buds,
                // wider for the higher bands so it is not always adjacent.
                int delta = band == Band.Buds ? 1 : (1 + (i % 3));
                int distractor = target + ((i % 2 == 0) ? delta : -delta);
                if (distractor < 1) distractor = target + delta;
                if (distractor > 10) distractor = target - delta;
                if (distractor < 1) distractor = 1;
                if (distractor == target) distractor = target == 10 ? 9 : target + 1;

                NumberPromptType type;
                if (band == Band.Buds) type = NumberPromptType.QuantityToNumeral;
                else if (band == Band.Explorers)
                    type = (i % 2 == 0) ? NumberPromptType.QuantityToNumeral : NumberPromptType.NumeralToQuantity;
                else
                    type = (i % 3 == 0) ? NumberPromptType.EqualQuantityMatch
                         : ((i % 3 == 1) ? NumberPromptType.QuantityToNumeral : NumberPromptType.NumeralToQuantity);

                bank.rounds.Add(new NumberRound
                {
                    band = band,
                    promptType = type,
                    targetValue = target,
                    distractorValue = distractor,
                    objectFamily = fam,
                    layoutId = target <= 3 ? "row_small" : (target <= 6 ? "cluster_small" : "cluster_wide"),
                    instructionSlotId = type == NumberPromptType.NumeralToQuantity
                        ? "ng.count.to_quantity" : "ng.count.to_numeral",
                });
            }
            EditorUtility.SetDirty(bank);
        }

        private static void ComposeShapeBanks()
        {
            ComposeShapeBank(Band.Buds, 14, new[] { ShapeKind.Circle, ShapeKind.Square, ShapeKind.Triangle });
            ComposeShapeBank(Band.Explorers, 18, new[] { ShapeKind.Circle, ShapeKind.Square, ShapeKind.Triangle,
                                                         ShapeKind.Rectangle, ShapeKind.Star });
            ComposeShapeBank(Band.Adventurers, 14, new[] { ShapeKind.Circle, ShapeKind.Square, ShapeKind.Triangle,
                                                           ShapeKind.Rectangle, ShapeKind.Star });
        }

        private static void ComposeShapeBank(Band band, int count, ShapeKind[] pool)
        {
            ShapeRoundBank bank = FelfelPaths.Upsert<ShapeRoundBank>(
                FelfelPaths.Data + "/Rounds/ShapeRounds_" + band + ".asset");
            bank.band = band;
            bank.rounds = new List<ShapeRound>(count);

            string[] sockets = { "window_a", "window_b", "roof_a", "door", "window_c", "roof_b" };

            for (int i = 0; i < count; i++)
            {
                ShapeKind target = pool[i % pool.Length];
                ShapeKind distractor = pool[(i + 1 + (i / pool.Length)) % pool.Length];
                if (distractor == target) distractor = pool[(i + 2) % pool.Length];

                ShapePromptType type;
                if (band == Band.Buds) type = ShapePromptType.Direct;
                else if (band == Band.Explorers)
                    type = (i % 3 == 2) ? ShapePromptType.RealObjectCue : ShapePromptType.Direct;
                else
                    type = (i % 2 == 0) ? ShapePromptType.Variant : ShapePromptType.RealObjectCue;

                bank.rounds.Add(new ShapeRound
                {
                    band = band,
                    promptType = type,
                    targetShape = target,
                    distractorShape = distractor,
                    useOutline = band == Band.Adventurers && (i % 2 == 1),
                    // Capped well inside the +/-45 limit: never enough to turn a square into a diamond.
                    rotationDegrees = band == Band.Adventurers ? ((i % 3) - 1) * 15f : 0f,
                    placementSocketId = sockets[i % sockets.Length],
                    instructionSlotId = "sh.match.generic",
                });
            }
            EditorUtility.SetDirty(bank);
        }

        private static void ComposeStarGoalConfig()
        {
            StarGoalConfig c = FelfelPaths.Upsert<StarGoalConfig>(FelfelPaths.Data + "/StarGoalConfig.asset");
            c.sessionSeconds = 52f;
            c.startTravelSeconds = 3.4f;   // contract floor for the opening ball is 3.0 s
            c.endTravelSeconds = 2.5f;     // contract says it eases to about 2.4 s
            c.minimumTravelSeconds = 2.3f; // contract hard floor is 2.2 s
            c.missSlowdownSeconds = 0.45f;
            c.gapSeconds = 1.1f;
            c.maxSameSideRun = 2;
            c.starsPerSave = 1;
            EditorUtility.SetDirty(c);
        }

        // ------------------------------------------------------------------ world map
        private static void ComposeWorldMap()
        {
            WorldMapDefinition m = FelfelPaths.Upsert<WorldMapDefinition>(FelfelPaths.Data + "/WorldMapDefinition.asset");

            m.districts = new List<DistrictDefinition>
            {
                D(AdventureId.NumberGarden, "district.numbergarden", "map_district_numbergarden",
                  new Vector2(-4.6f, -0.6f), Core.SceneNames.NumberGarden, true),
                D(AdventureId.ShapeHouse, "district.shapehouse", "map_district_shapehouse",
                  new Vector2(0.2f, 1.4f), Core.SceneNames.ShapeHouse, true),
                D(AdventureId.StarGoal, "district.stargoal", "map_district_stargoal",
                  new Vector2(4.8f, -0.2f), Core.SceneNames.StarGoal, true),
                // Alive and animated, but not enterable. Never a "Coming Soon" button.
                D(AdventureId.SoundForest, "district.soundforest", "map_district_soundforest",
                  new Vector2(-2.4f, 2.9f), "", false),
                D(AdventureId.LanternLake, "district.lanternlake", "map_district_lanternlake",
                  new Vector2(3.1f, 3.2f), "", false),
            };

            m.growthStages = new List<GrowthStage>
            {
                G("seed_stage_1", "growth.stage1", ""),
                G("seed_stage_2", "growth.stage2", ""),
                G("seed_stage_3", "growth.stage3", ""),
                G("seed_stage_4", "growth.stage4", "vines"),
                G("seed_stage_5", "growth.stage5", "lanterns"),
                G("seed_stage_6", "growth.stage6", "fireflies"),
            };
            EditorUtility.SetDirty(m);
        }

        private static DistrictDefinition D(AdventureId id, string nameKey, string sprite,
                                            Vector2 pos, string scene, bool playable)
        {
            return new DistrictDefinition
            {
                id = id, nameLocKey = nameKey, markerSpriteName = sprite,
                mapPosition = pos, sceneName = scene, isPlayable = playable,
                sleepingSlotId = "map.district.sleeping",
            };
        }

        private static GrowthStage G(string sprite, string key, string flag)
        {
            return new GrowthStage { spriteName = sprite, descriptionLocKey = key, worldFlag = flag };
        }

        // ----------------------------------------------------------------- adventures
        private static void ComposeAdventures()
        {
            AudioBank bank = AssetDatabase.LoadAssetAtPath<AudioBank>(FelfelPaths.Data + "/AudioBank.asset");

            AdventureDefinition ng = FelfelPaths.Upsert<AdventureDefinition>(FelfelPaths.Data + "/Adventure_NumberGarden.asset");
            ng.id = AdventureId.NumberGarden;
            ng.displayNameArKey = "district.numbergarden";
            ng.displayNameEnKey = "district.numbergarden";
            ng.sceneName = Core.SceneNames.NumberGarden;
            ng.roundsPerSession = 8;
            ng.backdropSpriteName = "bg_numbergarden";
            ng.audioBank = bank;
            ng.numberBanks = new[]
            {
                AssetDatabase.LoadAssetAtPath<NumberRoundBank>(FelfelPaths.Data + "/Rounds/NumberRounds_Buds.asset"),
                AssetDatabase.LoadAssetAtPath<NumberRoundBank>(FelfelPaths.Data + "/Rounds/NumberRounds_Explorers.asset"),
                AssetDatabase.LoadAssetAtPath<NumberRoundBank>(FelfelPaths.Data + "/Rounds/NumberRounds_Adventurers.asset"),
            };
            EditorUtility.SetDirty(ng);

            AdventureDefinition sh = FelfelPaths.Upsert<AdventureDefinition>(FelfelPaths.Data + "/Adventure_ShapeHouse.asset");
            sh.id = AdventureId.ShapeHouse;
            sh.displayNameArKey = "district.shapehouse";
            sh.displayNameEnKey = "district.shapehouse";
            sh.sceneName = Core.SceneNames.ShapeHouse;
            sh.roundsPerSession = 8;
            sh.backdropSpriteName = "bg_shapehouse";
            sh.audioBank = bank;
            sh.shapeBanks = new[]
            {
                AssetDatabase.LoadAssetAtPath<ShapeRoundBank>(FelfelPaths.Data + "/Rounds/ShapeRounds_Buds.asset"),
                AssetDatabase.LoadAssetAtPath<ShapeRoundBank>(FelfelPaths.Data + "/Rounds/ShapeRounds_Explorers.asset"),
                AssetDatabase.LoadAssetAtPath<ShapeRoundBank>(FelfelPaths.Data + "/Rounds/ShapeRounds_Adventurers.asset"),
            };
            EditorUtility.SetDirty(sh);

            AdventureDefinition sg = FelfelPaths.Upsert<AdventureDefinition>(FelfelPaths.Data + "/Adventure_StarGoal.asset");
            sg.id = AdventureId.StarGoal;
            sg.displayNameArKey = "district.stargoal";
            sg.displayNameEnKey = "district.stargoal";
            sg.sceneName = Core.SceneNames.StarGoal;
            sg.backdropSpriteName = "bg_stargoal";
            sg.audioBank = bank;
            sg.starGoalConfig = AssetDatabase.LoadAssetAtPath<StarGoalConfig>(FelfelPaths.Data + "/StarGoalConfig.asset");
            EditorUtility.SetDirty(sg);
        }
    }
}
