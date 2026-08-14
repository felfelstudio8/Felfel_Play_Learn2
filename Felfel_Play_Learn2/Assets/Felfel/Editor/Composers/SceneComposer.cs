using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Felfel.Core;
using Felfel.Input;
using Felfel.Audio;
using Felfel.Data;
using Felfel.Localization;
using Felfel.Modules.Shared;
using Felfel.Modules.NumberGarden;
using Felfel.Modules.ShapeHouse;
using Felfel.Modules.StarGoal;
using Felfel.World;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Builds and saves every scene as a real asset. Nothing here runs at runtime, and no
    /// persistent screen is ever constructed at play time - the contract allows design-time
    /// composers precisely so that runtime UI construction is unnecessary.
    /// </summary>
    public static class SceneComposer
    {
        private const float LandscapeOrthoSize = 5.4f;

        public static void ComposeAll()
        {
            ComposeBoot();
            ComposeHomeWorld();
            ComposeNumberGarden();
            ComposeShapeHouse();
            ComposeStarGoal();
            ComposeResults();
            RegisterBuildSettings();
        }

        // ------------------------------------------------------------------ helpers
        private static Scene NewScene(string name, out string path)
        {
            FelfelPaths.EnsureFolder(FelfelPaths.Scenes);
            path = FelfelPaths.Scenes + "/" + name + ".unity";
            Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return s;
        }

        private static void Save(Scene s, string path)
        {
            EditorSceneManager.SaveScene(s, path);
        }

        /// <summary>
        /// Orthographic camera framed for 16:9 landscape. Everything is authored against this
        /// size, and SafeAreaFitter widens the ortho size on taller aspect ratios so the
        /// learning target is never cropped.
        /// </summary>
        private static Camera AddCamera(Color background)
        {
            GameObject go = new GameObject("Main Camera");
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = LandscapeOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.tag = "MainCamera";
            go.AddComponent<SafeAreaCamera>();
            return cam;
        }

        private static GameObject AddBackdrop(string spriteName, int sortingOrder = -100)
        {
            GameObject go = new GameObject("Backdrop");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FelfelPaths.Sprite(spriteName);
            sr.sortingOrder = sortingOrder;

            // Scale the 1536x1024 backdrop to fill the 16:9 frame at the authored ortho size.
            if (sr.sprite != null)
            {
                float targetHeight = LandscapeOrthoSize * 2f;
                float spriteHeight = sr.sprite.bounds.size.y;
                if (spriteHeight > 0.001f)
                {
                    float k = targetHeight / spriteHeight;
                    go.transform.localScale = new Vector3(k, k, 1f);
                }
            }
            return go;
        }

        private static GameObject AddCharacter(string prefabName, Vector3 pos, float scale, string goName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                FelfelPaths.Prefabs + "/Characters/" + prefabName + ".prefab");
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = goName;
            inst.transform.position = pos;
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        private static ChoiceTarget AddChoiceTarget(string name, Vector3 pos, ChoiceSide side, string spriteName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                FelfelPaths.Prefabs + "/ChoiceTargets/ChoiceTarget.prefab");
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.position = pos;

            ChoiceTarget t = inst.GetComponent<ChoiceTarget>();
            if (t != null)
            {
                t.Side = side;
                if (!string.IsNullOrEmpty(spriteName)) t.SetSprite(FelfelPaths.Sprite(spriteName));
            }
            return t;
        }

        /// <summary>The persistent services object. Only the Boot scene owns one.</summary>
        private static GameObject AddServices()
        {
            GameObject services = new GameObject("FelfelServices");

            LocalizationTable loc = AssetDatabase.LoadAssetAtPath<LocalizationTable>(
                FelfelPaths.Data + "/LocalizationTable.asset");
            WorldMapDefinition map = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(
                FelfelPaths.Data + "/WorldMapDefinition.asset");

            GameBootstrap boot = services.AddComponent<GameBootstrap>();
            SerializedObject bso = new SerializedObject(boot);
            bso.FindProperty("localization").objectReferenceValue = loc;
            bso.FindProperty("worldMap").objectReferenceValue = map;
            bso.ApplyModifiedPropertiesWithoutUndo();

            // Fade overlay used by every scene transition.
            GameObject canvasGo = new GameObject("TransitionCanvas");
            canvasGo.transform.SetParent(services.transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            CanvasGroup group = canvasGo.AddComponent<CanvasGroup>();

            GameObject fadeGo = new GameObject("Fade");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            UnityEngine.UI.Image img = fadeGo.AddComponent<UnityEngine.UI.Image>();
            img.color = FelfelPalette.EarthBrown;
            RectTransform rt = fadeGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            SceneFlow flow = services.AddComponent<SceneFlow>();
            SerializedObject fso = new SerializedObject(flow);
            fso.FindProperty("fadeOverlay").objectReferenceValue = group;
            fso.ApplyModifiedPropertiesWithoutUndo();

            AddAudio(services);
            return services;
        }

        private static void AddAudio(GameObject parent)
        {
            GameObject go = new GameObject("Audio");
            go.transform.SetParent(parent.transform, false);

            AudioSource music = go.AddComponent<AudioSource>();
            music.loop = true; music.playOnAwake = false;
            AudioSource sfx = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            AudioSource voice = go.AddComponent<AudioSource>();
            voice.playOnAwake = false;

            AudioService svc = go.AddComponent<AudioService>();
            SerializedObject so = new SerializedObject(svc);
            so.FindProperty("musicSource").objectReferenceValue = music;
            so.FindProperty("sfxSource").objectReferenceValue = sfx;
            so.FindProperty("voiceSource").objectReferenceValue = voice;
            so.FindProperty("bank").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioBank>(FelfelPaths.Data + "/AudioBank.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Input stack shared by every playable scene. Touch registered first.</summary>
        private static ChoiceInputRouter AddInput(Camera cam)
        {
            GameObject go = new GameObject("Input");
            ChoiceInputRouter router = go.AddComponent<ChoiceInputRouter>();
            TouchChoiceInput touch = go.AddComponent<TouchChoiceInput>();
            go.AddComponent<MockChoiceInput>();

            SerializedObject so = new SerializedObject(touch);
            so.FindProperty("worldCamera").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();
            return router;
        }

        // --------------------------------------------------------------------- Boot
        private static void ComposeBoot()
        {
            string path;
            Scene s = NewScene(SceneNames.Boot, out path);
            AddCamera(FelfelPalette.CreamSunrise);
            AddServices();
            Save(s, path);
        }

        // ---------------------------------------------------------------- Home World
        private static void ComposeHomeWorld()
        {
            string path;
            Scene s = NewScene(SceneNames.HomeWorld, out path);
            Camera cam = AddCamera(FelfelPalette.CreamSunrise);

            // Three depth layers minimum: sky, mid-ground landscape, foreground detail.
            GameObject far = AddBackdrop("keyart_world_style", -100);
            far.name = "Layer_Far";
            ParallaxLayer farPx = far.AddComponent<ParallaxLayer>();
            farPx.depthFactor = 0.15f;
            farPx.driftPerSecond = new Vector2(0.012f, 0f);

            GameObject mid = new GameObject("Layer_Mid");
            ParallaxLayer midPx = mid.AddComponent<ParallaxLayer>();
            midPx.depthFactor = 0.55f;

            GameObject near = new GameObject("Layer_Near");
            ParallaxLayer nearPx = near.AddComponent<ParallaxLayer>();
            nearPx.depthFactor = 0.95f;
            FelfelPaths.SpriteChild(near, "Leaf_L", "vfx_leaf", 80, new Vector3(-8.2f, -3.9f, 0f), 2.2f);
            FelfelPaths.SpriteChild(near, "Leaf_R", "vfx_leaf", 80, new Vector3(8.4f, -4.1f, 0f), 2.4f);

            // Districts as real places on the map.
            GameObject districtRoot = new GameObject("Districts");
            districtRoot.transform.SetParent(mid.transform, false);

            WorldMapDefinition map = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(
                FelfelPaths.Data + "/WorldMapDefinition.asset");

            if (map != null)
            {
                for (int i = 0; i < map.districts.Count; i++)
                {
                    DistrictDefinition d = map.districts[i];
                    GameObject go = new GameObject("District_" + d.id);
                    go.transform.SetParent(districtRoot.transform, false);
                    go.transform.localPosition = new Vector3(d.mapPosition.x, d.mapPosition.y, 0f);

                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = FelfelPaths.Sprite(d.markerSpriteName);
                    sr.sortingOrder = 10 + i;
                    go.transform.localScale = Vector3.one * 0.85f;

                    BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                    if (sr.sprite != null) col.size = sr.sprite.bounds.size;

                    DistrictMarker marker = go.AddComponent<DistrictMarker>();
                    SerializedObject mso = new SerializedObject(marker);
                    mso.FindProperty("id").enumValueIndex = (int)d.id;
                    mso.FindProperty("visual").objectReferenceValue = sr;
                    mso.FindProperty("hit").objectReferenceValue = col;
                    mso.FindProperty("playable").boolValue = d.isPlayable;
                    mso.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // The Wonder Seed at the centre of the garden.
            GameObject seedGo = new GameObject("WonderSeed");
            seedGo.transform.SetParent(mid.transform, false);
            seedGo.transform.localPosition = new Vector3(0f, -2.3f, 0f);
            SpriteRenderer seedSr = seedGo.AddComponent<SpriteRenderer>();
            seedSr.sprite = FelfelPaths.Sprite("seed_stage_1");
            seedSr.sortingOrder = 22;
            seedGo.transform.localScale = Vector3.one * 0.8f;

            WonderSeed seed = seedGo.AddComponent<WonderSeed>();
            SerializedObject sso = new SerializedObject(seed);
            sso.FindProperty("visual").objectReferenceValue = seedSr;
            SerializedProperty stages = sso.FindProperty("stageSprites");
            stages.arraySize = 6;
            for (int i = 0; i < 6; i++)
                stages.GetArrayElementAtIndex(i).objectReferenceValue = FelfelPaths.Sprite("seed_stage_" + (i + 1));
            sso.ApplyModifiedPropertiesWithoutUndo();

            // The one huge entry point: a sunflower Felfel physically walks to on first run.
            GameObject playGo = new GameObject("PlayButton_Sunflower");
            playGo.transform.SetParent(near.transform, false);
            playGo.transform.localPosition = new Vector3(0f, -3.4f, 0f);
            SpriteRenderer playSr = playGo.AddComponent<SpriteRenderer>();
            playSr.sprite = FelfelPaths.Sprite("ui_btn_play_sunflower");
            playSr.sortingOrder = 90;
            playGo.transform.localScale = Vector3.one * 1.5f;
            BoxCollider2D playCol = playGo.AddComponent<BoxCollider2D>();
            if (playSr.sprite != null) playCol.size = playSr.sprite.bounds.size;

            GameObject felfel = AddCharacter("Felfel", new Vector3(-5.2f, -3.0f, 0f), 0.9f, "Felfel");
            GameObject nawwara = AddCharacter("Nawwara", new Vector3(-4.2f, -2.2f, 0f), 0.45f, "Nawwara");

            GameObject startPoint = new GameObject("FelfelStartPoint");
            startPoint.transform.position = new Vector3(-5.2f, -3.0f, 0f);

            GameObject controllerGo = new GameObject("WorldMapController");
            WorldMapController controller = controllerGo.AddComponent<WorldMapController>();
            SerializedObject cso = new SerializedObject(controller);
            cso.FindProperty("map").objectReferenceValue = map;
            cso.FindProperty("districtRoot").objectReferenceValue = districtRoot.transform;
            cso.FindProperty("wonderSeed").objectReferenceValue = seed;
            cso.FindProperty("playButton").objectReferenceValue = playGo.transform;
            cso.FindProperty("felfelStartPoint").objectReferenceValue = startPoint.transform;
            if (felfel != null) cso.FindProperty("felfel").objectReferenceValue = felfel.GetComponent<CharacterRig>();
            if (nawwara != null) cso.FindProperty("nawwara").objectReferenceValue = nawwara.GetComponent<CharacterRig>();
            SerializedProperty px = cso.FindProperty("parallaxLayers");
            px.arraySize = 3;
            px.GetArrayElementAtIndex(0).objectReferenceValue = farPx;
            px.GetArrayElementAtIndex(1).objectReferenceValue = midPx;
            px.GetArrayElementAtIndex(2).objectReferenceValue = nearPx;
            cso.ApplyModifiedPropertiesWithoutUndo();

            controllerGo.AddComponent<MapTapRouter>();
            AddParentZone(cam.gameObject, cam);

            Save(s, path);
        }


        /// <summary>
        /// The parent zone, composed into the Home World. Reached only by a press-and-hold on a
        /// small lock in a corner - deliberately unremarkable, so a child has no reason to try it.
        /// </summary>
        private static void AddParentZone(GameObject parent, Camera cam)
        {
            GameObject root = new GameObject("ParentZone");
            root.transform.SetParent(parent.transform, false);

            GameObject lockGo = new GameObject("LockButton");
            lockGo.transform.SetParent(root.transform, false);
            lockGo.transform.localPosition = new Vector3(8.2f, 4.1f, 0f);
            SpriteRenderer lockSr = lockGo.AddComponent<SpriteRenderer>();
            lockSr.sprite = FelfelPaths.Sprite("ui_btn_parent_lock");
            lockSr.sortingOrder = 200;
            lockGo.transform.localScale = Vector3.one * 0.42f;
            BoxCollider2D lockCol = lockGo.AddComponent<BoxCollider2D>();
            if (lockSr.sprite != null) lockCol.size = lockSr.sprite.bounds.size;

            GameObject ring = new GameObject("HoldRing");
            ring.transform.SetParent(lockGo.transform, false);
            SpriteRenderer ringSr = ring.AddComponent<SpriteRenderer>();
            ringSr.sprite = FelfelPaths.Sprite("vfx_glow_ring");
            ringSr.sortingOrder = 201;
            ring.SetActive(false);

            GameObject question = MakePanel(root, "QuestionPanel", new Vector3(0f, 0.6f, 0f), 2.4f);
            ArabicText qText = MakePanelText(question, "Question", new Vector3(0f, 0.55f, -0.1f), 2.4f);
            ArabicText[] optTexts = new ArabicText[3];
            BoxCollider2D[] optCols = new BoxCollider2D[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject opt = new GameObject("Option" + i);
                opt.transform.SetParent(question.transform, false);
                opt.transform.localPosition = new Vector3((i - 1) * 0.9f, -0.35f, -0.1f);
                SpriteRenderer os = opt.AddComponent<SpriteRenderer>();
                os.sprite = FelfelPaths.Sprite("ui_panel_small");
                os.sortingOrder = 205;
                opt.transform.localScale = Vector3.one * 0.32f;
                optCols[i] = opt.AddComponent<BoxCollider2D>();
                if (os.sprite != null) optCols[i].size = os.sprite.bounds.size;
                optTexts[i] = MakePanelText(opt, "Value", new Vector3(0f, 0f, -0.1f), 5f);
            }
            question.SetActive(false);

            GameObject settings = MakePanel(root, "SettingsPanel", new Vector3(0f, 0.3f, 0f), 3.4f);
            ArabicText privacy = MakePanelText(settings, "Privacy", new Vector3(0f, -0.28f, -0.1f), 1.1f);
            ArabicText recommend = MakePanelText(settings, "Recommendation", new Vector3(0f, 0.12f, -0.1f), 1.3f);
            GameObject close = new GameObject("CloseButton");
            close.transform.SetParent(settings.transform, false);
            close.transform.localPosition = new Vector3(1.28f, 0.72f, -0.1f);
            SpriteRenderer cs = close.AddComponent<SpriteRenderer>();
            cs.sprite = FelfelPaths.Sprite("ui_btn_close");
            cs.sortingOrder = 210;
            close.transform.localScale = Vector3.one * 0.16f;
            BoxCollider2D closeCol = close.AddComponent<BoxCollider2D>();
            if (cs.sprite != null) closeCol.size = cs.sprite.bounds.size;
            settings.SetActive(false);

            ParentGate gate = root.AddComponent<ParentGate>();
            ParentZoneView view = root.AddComponent<ParentZoneView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("gate").objectReferenceValue = gate;
            so.FindProperty("lockButton").objectReferenceValue = lockCol;
            so.FindProperty("holdRing").objectReferenceValue = ringSr;
            so.FindProperty("questionPanel").objectReferenceValue = question;
            so.FindProperty("questionText").objectReferenceValue = qText;
            so.FindProperty("settingsPanel").objectReferenceValue = settings;
            so.FindProperty("privacyText").objectReferenceValue = privacy;
            so.FindProperty("recommendationText").objectReferenceValue = recommend;
            so.FindProperty("closeButton").objectReferenceValue = closeCol;
            so.FindProperty("worldCamera").objectReferenceValue = cam;
            SerializedProperty ot = so.FindProperty("optionTexts");
            SerializedProperty ob = so.FindProperty("optionButtons");
            ot.arraySize = 3; ob.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                ot.GetArrayElementAtIndex(i).objectReferenceValue = optTexts[i];
                ob.GetArrayElementAtIndex(i).objectReferenceValue = optCols[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject MakePanel(GameObject parent, string name, Vector3 pos, float scale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FelfelPaths.Sprite("ui_panel_frame");
            sr.sortingOrder = 202;
            return go;
        }

        private static ArabicText MakePanelText(GameObject parent, string name, Vector3 pos, float fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            TMPro.TextMeshPro tmp = go.AddComponent<TMPro.TextMeshPro>();
            tmp.fontSize = fontSize;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = FelfelPalette.EarthBrown;
            tmp.enableWordWrapping = true;
            return go.AddComponent<ArabicText>();
        }

        // ------------------------------------------------------------- Number Garden
        private static void ComposeNumberGarden()
        {
            string path;
            Scene s = NewScene(SceneNames.NumberGarden, out path);
            Camera cam = AddCamera(FelfelPalette.CreamSunrise);
            AddBackdrop("bg_numbergarden");

            GameObject countArea = new GameObject("CountArea");
            countArea.transform.position = new Vector3(0f, 1.4f, 0f);

            ChoiceTarget left = AddChoiceTarget("Gate_Left", new Vector3(-3.6f, -2.2f, 0f),
                                                ChoiceSide.Left, "prop_ng_gate_closed");
            ChoiceTarget right = AddChoiceTarget("Gate_Right", new Vector3(3.6f, -2.2f, 0f),
                                                 ChoiceSide.Right, "prop_ng_gate_closed");

            SpriteRenderer leftPlaque = MakePlaque("Plaque_Left", new Vector3(-3.6f, -0.7f, 0f));
            SpriteRenderer rightPlaque = MakePlaque("Plaque_Right", new Vector3(3.6f, -0.7f, 0f));

            GameObject felfel = AddCharacter("Felfel", new Vector3(-6.4f, -2.6f, 0f), 0.85f, "Felfel");
            GameObject nawwara = AddCharacter("Nawwara", new Vector3(-5.3f, -1.4f, 0f), 0.4f, "Nawwara");

            ChoiceInputRouter router = AddInput(cam);

            GameObject skinGo = new GameObject("NumberGardenSkin");
            NumberGardenSkin skin = skinGo.AddComponent<NumberGardenSkin>();
            SerializedObject so = new SerializedObject(skin);
            if (felfel != null) so.FindProperty("felfel").objectReferenceValue = felfel.GetComponent<CharacterRig>();
            if (nawwara != null) so.FindProperty("nawwara").objectReferenceValue = nawwara.GetComponent<CharacterRig>();
            so.FindProperty("countArea").objectReferenceValue = countArea.transform;
            so.FindProperty("leftGate").objectReferenceValue = left;
            so.FindProperty("rightGate").objectReferenceValue = right;
            so.FindProperty("leftPlaque").objectReferenceValue = leftPlaque;
            so.FindProperty("rightPlaque").objectReferenceValue = rightPlaque;
            so.FindProperty("gateClosedSprite").objectReferenceValue = FelfelPaths.Sprite("prop_ng_gate_closed");
            so.FindProperty("gateOpenSprite").objectReferenceValue = FelfelPaths.Sprite("prop_ng_gate_open");
            so.FindProperty("countablePrefab").objectReferenceValue = LoadRenderer("World/Countable");
            so.FindProperty("ladybugPrefab").objectReferenceValue = LoadRenderer("World/Ladybug");
            so.FindProperty("dragonflyPrefab").objectReferenceValue = LoadRenderer("World/Ladybug");

            SerializedProperty fam = so.FindProperty("familySprites");
            string[] famSprites = { "prop_ng_apple_a", "prop_ng_flower", "prop_ng_firefly",
                                    "prop_ng_berry", "prop_ng_ladybug" };
            fam.arraySize = famSprites.Length;
            for (int i = 0; i < famSprites.Length; i++)
            {
                SerializedProperty e = fam.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("family").enumValueIndex = i;
                e.FindPropertyRelative("sprite").objectReferenceValue = FelfelPaths.Sprite(famSprites[i]);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            AddAdventureController(skin, router, "Adventure_NumberGarden");
            Save(s, path);
        }

        private static SpriteRenderer MakePlaque(string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FelfelPaths.Sprite("prop_ng_plaque");
            sr.sortingOrder = 24;
            go.transform.localScale = Vector3.one * 0.7f;

            // The numeral itself, as world-space TMP routed through the Arabic pipeline.
            GameObject textGo = new GameObject("Numeral");
            textGo.transform.SetParent(go.transform, false);
            TMPro.TextMeshPro tmp = textGo.AddComponent<TMPro.TextMeshPro>();
            tmp.fontSize = 6f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = FelfelPalette.EarthBrown;
            textGo.AddComponent<ArabicText>();
            return sr;
        }

        private static SpriteRenderer LoadRenderer(string relativePath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                FelfelPaths.Prefabs + "/" + relativePath + ".prefab");
            return prefab != null ? prefab.GetComponent<SpriteRenderer>() : null;
        }

        private static void AddAdventureController(MonoBehaviour skin, ChoiceInputRouter router, string definitionAsset)
        {
            GameObject go = new GameObject("AdventureController");
            TwoChoiceRound engine = go.AddComponent<TwoChoiceRound>();
            AdventureController controller = go.AddComponent<AdventureController>();

            SerializedObject eso = new SerializedObject(engine);
            eso.FindProperty("input").objectReferenceValue = router;
            eso.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("definition").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AdventureDefinition>(FelfelPaths.Data + "/" + definitionAsset + ".asset");
            so.FindProperty("engine").objectReferenceValue = engine;
            so.FindProperty("input").objectReferenceValue = router;
            so.FindProperty("touch").objectReferenceValue = router.GetComponent<TouchChoiceInput>();
            so.FindProperty("mock").objectReferenceValue = router.GetComponent<MockChoiceInput>();
            so.FindProperty("skinBehaviour").objectReferenceValue = skin;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // --------------------------------------------------------------- Shape House
        private static void ComposeShapeHouse()
        {
            string path;
            Scene s = NewScene(SceneNames.ShapeHouse, out path);
            Camera cam = AddCamera(FelfelPalette.CreamDeep);
            AddBackdrop("bg_shapehouse");

            GameObject houseGo = new GameObject("House");
            houseGo.transform.position = new Vector3(0f, 0.3f, 0f);
            SpriteRenderer house = houseGo.AddComponent<SpriteRenderer>();
            house.sprite = FelfelPaths.Sprite("prop_sh_house");
            house.sortingOrder = 5;
            houseGo.transform.localScale = Vector3.one * 2.4f;

            // Sockets the repaired shapes travel into.
            string[] socketIds = { "window_a", "window_b", "roof_a", "door", "window_c", "roof_b" };
            Vector3[] socketPos =
            {
                new Vector3(-0.9f, 0.5f, 0f), new Vector3(0.9f, 0.5f, 0f), new Vector3(0f, 2.1f, 0f),
                new Vector3(0f, -1.1f, 0f),   new Vector3(-1.6f, 1.4f, 0f), new Vector3(1.6f, 1.4f, 0f),
            };
            List<Transform> anchors = new List<Transform>();
            List<SpriteRenderer> filled = new List<SpriteRenderer>();
            for (int i = 0; i < socketIds.Length; i++)
            {
                GameObject a = new GameObject("Socket_" + socketIds[i]);
                a.transform.SetParent(houseGo.transform, false);
                a.transform.localPosition = socketPos[i] / 2.4f;
                anchors.Add(a.transform);

                GameObject f = new GameObject("Filled");
                f.transform.SetParent(a.transform, false);
                SpriteRenderer fr = f.AddComponent<SpriteRenderer>();
                fr.sprite = FelfelPaths.Sprite("vfx_glowdot");
                fr.sortingOrder = 8;
                f.SetActive(false);
                filled.Add(fr);
            }

            GameObject windmillGo = new GameObject("Windmill");
            windmillGo.transform.position = new Vector3(2.6f, 2.6f, 0f);
            SpriteRenderer windmill = windmillGo.AddComponent<SpriteRenderer>();
            windmill.sprite = FelfelPaths.Sprite("prop_sh_windmill");
            windmill.sortingOrder = 7;
            windmillGo.transform.localScale = Vector3.one * 0.6f;

            GameObject lanternGo = new GameObject("Lantern");
            lanternGo.transform.position = new Vector3(-2.9f, 1.1f, 0f);
            SpriteRenderer lantern = lanternGo.AddComponent<SpriteRenderer>();
            lantern.sprite = FelfelPaths.Sprite("prop_sh_lantern");
            lantern.sortingOrder = 7;
            lanternGo.transform.localScale = Vector3.one * 0.6f;
            Color lc = lantern.color; lc.a = 0.25f; lantern.color = lc;

            ChoiceTarget left = AddChoiceTarget("Shape_Left", new Vector3(-4.3f, -2.5f, 0f), ChoiceSide.Left, "prop_sh_shape_circle");
            ChoiceTarget right = AddChoiceTarget("Shape_Right", new Vector3(4.3f, -2.5f, 0f), ChoiceSide.Right, "prop_sh_shape_square");
            if (left != null) left.transform.localScale = Vector3.one * 0.75f;
            if (right != null) right.transform.localScale = Vector3.one * 0.75f;

            GameObject felfel = AddCharacter("Felfel", new Vector3(-6.3f, -2.7f, 0f), 0.85f, "Felfel");
            GameObject nawwara = AddCharacter("Nawwara", new Vector3(-5.2f, -1.5f, 0f), 0.4f, "Nawwara");
            GameObject mishmish = AddCharacter("Mishmish", new Vector3(1.6f, 1.4f, 0f), 0.45f, "Mishmish");
            if (mishmish != null) mishmish.SetActive(false);

            ChoiceInputRouter router = AddInput(cam);

            GameObject skinGo = new GameObject("ShapeHouseSkin");
            ShapeHouseSkin skin = skinGo.AddComponent<ShapeHouseSkin>();
            SerializedObject so = new SerializedObject(skin);
            if (felfel != null) so.FindProperty("felfel").objectReferenceValue = felfel.GetComponent<CharacterRig>();
            if (nawwara != null) so.FindProperty("nawwara").objectReferenceValue = nawwara.GetComponent<CharacterRig>();
            if (mishmish != null) so.FindProperty("mishmish").objectReferenceValue = mishmish.GetComponent<CharacterRig>();
            so.FindProperty("house").objectReferenceValue = house;
            so.FindProperty("leftSlot").objectReferenceValue = left;
            so.FindProperty("rightSlot").objectReferenceValue = right;
            so.FindProperty("windmill").objectReferenceValue = windmill;
            so.FindProperty("lantern").objectReferenceValue = lantern;
            so.FindProperty("mishmishWindow").objectReferenceValue = anchors[4];

            SerializedProperty sockets = so.FindProperty("sockets");
            sockets.arraySize = socketIds.Length;
            for (int i = 0; i < socketIds.Length; i++)
            {
                SerializedProperty e = sockets.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("socketId").stringValue = socketIds[i];
                e.FindPropertyRelative("anchor").objectReferenceValue = anchors[i];
                e.FindPropertyRelative("filled").objectReferenceValue = filled[i];
            }

            SerializedProperty shapes = so.FindProperty("shapeSprites");
            string[] shapeSprites = { "prop_sh_shape_circle", "prop_sh_shape_square", "prop_sh_shape_triangle",
                                      "prop_sh_shape_rect", "prop_sh_shape_star" };
            shapes.arraySize = shapeSprites.Length;
            for (int i = 0; i < shapeSprites.Length; i++)
            {
                SerializedProperty e = shapes.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("kind").enumValueIndex = i;
                e.FindPropertyRelative("sprite").objectReferenceValue = FelfelPaths.Sprite(shapeSprites[i]);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            AddAdventureController(skin, router, "Adventure_ShapeHouse");
            Save(s, path);
        }

        // ----------------------------------------------------------------- Star Goal
        private static void ComposeStarGoal()
        {
            string path;
            Scene s = NewScene(SceneNames.StarGoal, out path);
            Camera cam = AddCamera(FelfelPalette.TealSky);
            AddBackdrop("bg_stargoal");

            FelfelPaths.SpriteChild(GameObject.Find("Backdrop"), "Moon", "prop_sg_moon", -90,
                                    new Vector3(3.0f, 2.2f, 0f), 0.35f);

            GameObject skyRoot = new GameObject("SkyRoot");
            skyRoot.transform.position = new Vector3(0f, 0f, 0f);

            GameObject goalGo = new GameObject("Goal");
            goalGo.transform.position = new Vector3(0f, -1.2f, 0f);
            SpriteRenderer goal = goalGo.AddComponent<SpriteRenderer>();
            goal.sprite = FelfelPaths.Sprite("prop_sg_goal");
            goal.sortingOrder = 10;
            goalGo.transform.localScale = Vector3.one * 1.6f;

            GameObject leftSpawn = new GameObject("Spawn_Left");
            leftSpawn.transform.position = new Vector3(-8.5f, 1.6f, 0f);
            GameObject rightSpawn = new GameObject("Spawn_Right");
            rightSpawn.transform.position = new Vector3(8.5f, 1.6f, 0f);

            ChoiceTarget leftPad = AddChoiceTarget("Pad_Left", new Vector3(-3.4f, -3.1f, 0f), ChoiceSide.Left, "prop_sg_savepad");
            ChoiceTarget rightPad = AddChoiceTarget("Pad_Right", new Vector3(3.4f, -3.1f, 0f), ChoiceSide.Right, "prop_sg_savepad");

            GameObject felfel = AddCharacter("Felfel", new Vector3(0f, -3.0f, 0f), 0.9f, "Felfel");
            ChoiceInputRouter router = AddInput(cam);

            GameObject ctrlGo = new GameObject("StarGoalController");
            StarGoalController ctrl = ctrlGo.AddComponent<StarGoalController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("config").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<StarGoalConfig>(FelfelPaths.Data + "/StarGoalConfig.asset");
            if (felfel != null) so.FindProperty("felfel").objectReferenceValue = felfel.GetComponent<CharacterRig>();
            so.FindProperty("input").objectReferenceValue = router;
            so.FindProperty("leftSpawn").objectReferenceValue = leftSpawn.transform;
            so.FindProperty("rightSpawn").objectReferenceValue = rightSpawn.transform;
            so.FindProperty("goalCentre").objectReferenceValue = goalGo.transform;
            so.FindProperty("leftPad").objectReferenceValue = leftPad;
            so.FindProperty("rightPad").objectReferenceValue = rightPad;
            so.FindProperty("skyRoot").objectReferenceValue = skyRoot.transform;
            so.FindProperty("starBallPrefab").objectReferenceValue = LoadRenderer("World/StarBall");
            so.FindProperty("skyStarPrefab").objectReferenceValue = LoadRenderer("World/SkyStar");
            so.ApplyModifiedPropertiesWithoutUndo();

            ctrlGo.AddComponent<StarGoalSessionRunner>();
            Save(s, path);
        }

        // ------------------------------------------------------------------- Results
        private static void ComposeResults()
        {
            string path;
            Scene s = NewScene(SceneNames.Results, out path);
            AddCamera(FelfelPalette.CreamDeep);
            AddBackdrop("bg_results");

            GameObject felfel = AddCharacter("Felfel", new Vector3(-3.4f, -1.6f, 0f), 1.0f, "Felfel");

            // The picture frame Felfel holds up showing what was practised.
            GameObject frameGo = new GameObject("RecapFrame");
            frameGo.transform.position = new Vector3(1.4f, 0.4f, 0f);
            SpriteRenderer frame = frameGo.AddComponent<SpriteRenderer>();
            frame.sprite = FelfelPaths.Sprite("ui_panel_frame");
            frame.sortingOrder = 40;
            frameGo.transform.localScale = Vector3.one * 2.2f;

            GameObject textGo = new GameObject("RecapText");
            textGo.transform.SetParent(frameGo.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0.05f, -0.1f);
            TMPro.TextMeshPro tmp = textGo.AddComponent<TMPro.TextMeshPro>();
            tmp.fontSize = 2.2f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = FelfelPalette.EarthBrown;
            ArabicText recapText = textGo.AddComponent<ArabicText>();

            GameObject seedGo = new GameObject("GardenSeed");
            seedGo.transform.position = new Vector3(5.0f, -1.4f, 0f);
            SpriteRenderer seedSr = seedGo.AddComponent<SpriteRenderer>();
            seedSr.sortingOrder = 30;
            seedGo.transform.localScale = Vector3.one * 0.75f;
            WonderSeed seed = seedGo.AddComponent<WonderSeed>();
            SerializedObject sso = new SerializedObject(seed);
            sso.FindProperty("visual").objectReferenceValue = seedSr;
            SerializedProperty stages = sso.FindProperty("stageSprites");
            stages.arraySize = 6;
            for (int i = 0; i < 6; i++)
                stages.GetArrayElementAtIndex(i).objectReferenceValue = FelfelPaths.Sprite("seed_stage_" + (i + 1));
            sso.ApplyModifiedPropertiesWithoutUndo();

            // Two large buttons only: play again, and home.
            SpriteRenderer replay = MakeWorldButton("Button_Replay", new Vector3(-1.8f, -3.4f, 0f), "ui_btn_replay");
            SpriteRenderer home = MakeWorldButton("Button_Home", new Vector3(1.8f, -3.4f, 0f), "ui_btn_home");

            GameObject ctrlGo = new GameObject("ResultsController");
            ResultsController ctrl = ctrlGo.AddComponent<ResultsController>();
            SerializedObject so = new SerializedObject(ctrl);
            if (felfel != null) so.FindProperty("felfel").objectReferenceValue = felfel.GetComponent<CharacterRig>();
            so.FindProperty("frame").objectReferenceValue = frameGo.transform;
            so.FindProperty("recapText").objectReferenceValue = recapText;
            so.FindProperty("seed").objectReferenceValue = seed;
            so.FindProperty("replayButton").objectReferenceValue = replay != null ? replay.GetComponent<BoxCollider2D>() : null;
            so.FindProperty("homeButton").objectReferenceValue = home != null ? home.GetComponent<BoxCollider2D>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();

            Save(s, path);
        }

        private static SpriteRenderer MakeWorldButton(string name, Vector3 pos, string sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FelfelPaths.Sprite(sprite);
            sr.sortingOrder = 60;
            go.transform.localScale = Vector3.one * 0.9f;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            if (sr.sprite != null) col.size = sr.sprite.bounds.size;
            return sr;
        }

        // ------------------------------------------------------------ build settings
        private static void RegisterBuildSettings()
        {
            string[] names =
            {
                SceneNames.Boot, SceneNames.HomeWorld, SceneNames.NumberGarden,
                SceneNames.ShapeHouse, SceneNames.StarGoal, SceneNames.Results,
            };
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(names.Length);
            for (int i = 0; i < names.Length; i++)
                list.Add(new EditorBuildSettingsScene(FelfelPaths.Scenes + "/" + names[i] + ".unity", true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
