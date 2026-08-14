using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Felfel.Core;
using Felfel.Input;
using Felfel.Modules.Shared;
using Felfel.World;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Saves the character rigs, choice targets and VFX as real prefab assets.
    ///
    /// Felfel and Nawwara are pose-swap rigs rather than cut-out bone rigs: the approved art is
    /// whole-figure renders, and slicing them into limbs would mean redrawing, which the art
    /// direction forbids. Motion comes from sprite swapping plus transform animation.
    /// </summary>
    public static class PrefabComposer
    {
        public static void ComposeAll()
        {
            ComposeFelfel();
            ComposeNawwara();
            ComposeMishmish();
            ComposeChoiceTarget();
            ComposeCountable();
            ComposeLadybug();
            ComposeStarBall();
            ComposeSkyStar();
            ComposeVfxParticle();
            AssetDatabase.SaveAssets();
        }

        private static GameObject BeginPrefab(string path, string name, out bool existed)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            existed = asset != null;
            return existed ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
        }

        private static void SavePrefab(GameObject go, string path, bool existed)
        {
            FelfelPaths.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(go, path);
            if (existed) PrefabUtility.UnloadPrefabContents(go);
            else Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ characters
        private static void ComposeFelfel()
        {
            const string path = FelfelPaths.Prefabs + "/Characters/Felfel.prefab";
            bool existed;
            GameObject root = BeginPrefab(path, "Felfel", out existed);

            GameObject bodyGo = FelfelPaths.Child(root, "Body");
            SpriteRenderer sr = FelfelPaths.Ensure<SpriteRenderer>(bodyGo);
            sr.sprite = FelfelPaths.Sprite("char_felfel_idle");
            sr.sortingOrder = 30;

            CharacterRig rig = FelfelPaths.Ensure<CharacterRig>(root);
            SerializedObject so = new SerializedObject(rig);
            so.FindProperty("body").objectReferenceValue = sr;
            so.FindProperty("idlePoseId").stringValue = "idle";

            // Every pose the approved library ships. Point_Right is point_left mirrored at
            // runtime via flipX, so no extra art is needed.
            SetPoses(so, new[]
            {
                Pose("idle",      "char_felfel_idle"),
                Pose("wave",      "char_felfel_wave"),
                Pose("walk_a",    "char_felfel_walk_a"),
                Pose("walk_b",    "char_felfel_walk_b"),
                Pose("point",     "char_felfel_point_left"),
                Pose("think",     "char_felfel_think"),
                Pose("count",     "char_felfel_count"),
                Pose("celebrate", "char_felfel_celebrate"),
                Pose("oops",      "char_felfel_oops"),
                Pose("hold_frame","char_felfel_hold_frame"),
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, path, existed);
        }

        private static void ComposeNawwara()
        {
            const string path = FelfelPaths.Prefabs + "/Characters/Nawwara.prefab";
            bool existed;
            GameObject root = BeginPrefab(path, "Nawwara", out existed);

            GameObject bodyGo = FelfelPaths.Child(root, "Body");
            SpriteRenderer sr = FelfelPaths.Ensure<SpriteRenderer>(bodyGo);
            sr.sprite = FelfelPaths.Sprite("char_nawwara_float");
            sr.sortingOrder = 31;

            CharacterRig rig = FelfelPaths.Ensure<CharacterRig>(root);
            SerializedObject so = new SerializedObject(rig);
            so.FindProperty("body").objectReferenceValue = sr;
            so.FindProperty("idlePoseId").stringValue = "float";
            so.FindProperty("breatheAmplitude").floatValue = 0.05f;   // she floats more than she breathes
            so.FindProperty("breathePeriod").floatValue = 2.0f;
            SetPoses(so, new[]
            {
                Pose("float",  "char_nawwara_float"),
                Pose("bounce", "char_nawwara_bounce"),
                Pose("glow",   "char_nawwara_glow"),
                Pose("tilt",   "char_nawwara_tilt"),
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, path, existed);
        }

        private static void ComposeMishmish()
        {
            const string path = FelfelPaths.Prefabs + "/Characters/Mishmish.prefab";
            bool existed;
            GameObject root = BeginPrefab(path, "Mishmish", out existed);

            GameObject bodyGo = FelfelPaths.Child(root, "Body");
            SpriteRenderer sr = FelfelPaths.Ensure<SpriteRenderer>(bodyGo);
            sr.sprite = FelfelPaths.Sprite("char_mishmish_sit");
            sr.sortingOrder = 25;

            CharacterRig rig = FelfelPaths.Ensure<CharacterRig>(root);
            SerializedObject so = new SerializedObject(rig);
            so.FindProperty("body").objectReferenceValue = sr;
            so.FindProperty("idlePoseId").stringValue = "sit";
            SetPoses(so, new[]
            {
                Pose("sit",     "char_mishmish_sit"),
                Pose("stretch", "char_mishmish_stretch"),
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, path, existed);
        }

        private struct PoseDef { public string Id; public string Sprite; }
        private static PoseDef Pose(string id, string sprite) { PoseDef p; p.Id = id; p.Sprite = sprite; return p; }

        private static void SetPoses(SerializedObject so, PoseDef[] poses)
        {
            SerializedProperty list = so.FindProperty("poses");
            list.arraySize = poses.Length;
            for (int i = 0; i < poses.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("id").stringValue = poses[i].Id;
                e.FindPropertyRelative("sprite").objectReferenceValue = FelfelPaths.Sprite(poses[i].Sprite);
            }
        }

        // --------------------------------------------------------------- choice target
        private static void ComposeChoiceTarget()
        {
            const string path = FelfelPaths.Prefabs + "/ChoiceTargets/ChoiceTarget.prefab";
            bool existed;
            GameObject root = BeginPrefab(path, "ChoiceTarget", out existed);

            GameObject visualGo = FelfelPaths.Child(root, "Visual");
            SpriteRenderer visual = FelfelPaths.Ensure<SpriteRenderer>(visualGo);
            visual.sortingOrder = 20;

            GameObject ringGo = FelfelPaths.Child(root, "HighlightRing");
            SpriteRenderer ring = FelfelPaths.Ensure<SpriteRenderer>(ringGo);
            ring.sprite = FelfelPaths.Sprite("vfx_glow_ring");
            ring.sortingOrder = 19;
            ringGo.SetActive(false);

            GameObject rimGo = FelfelPaths.Child(root, "ContrastRim");
            SpriteRenderer rim = FelfelPaths.Ensure<SpriteRenderer>(rimGo);
            rim.sprite = FelfelPaths.Sprite("vfx_glow_ring");
            rim.sortingOrder = 18;
            rimGo.transform.localScale = Vector3.one * 1.16f;
            rimGo.SetActive(false);

            BoxCollider2D hit = FelfelPaths.Ensure<BoxCollider2D>(root);
            // Generous default; ChoiceTarget.FitColliderToVisual resizes it to the real art.
            hit.size = new Vector2(2.4f, 2.4f);

            ChoiceTargetTag tag = FelfelPaths.Ensure<ChoiceTargetTag>(root);
            ChoiceTarget target = FelfelPaths.Ensure<ChoiceTarget>(root);

            SerializedObject so = new SerializedObject(target);
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("hit").objectReferenceValue = hit;
            so.FindProperty("sideTag").objectReferenceValue = tag;
            so.FindProperty("highlightRing").objectReferenceValue = ring;
            so.FindProperty("contrastRim").objectReferenceValue = rim;
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, path, existed);
        }

        // ----------------------------------------------------------- simple sprite prefabs
        private static void ComposeSimple(string path, string name, string sprite, int sortingOrder, float scale)
        {
            bool existed;
            GameObject root = BeginPrefab(path, name, out existed);
            SpriteRenderer sr = FelfelPaths.Ensure<SpriteRenderer>(root);
            sr.sprite = FelfelPaths.Sprite(sprite);
            sr.sortingOrder = sortingOrder;
            root.transform.localScale = Vector3.one * scale;
            SavePrefab(root, path, existed);
        }

        private static void ComposeCountable()
        {
            ComposeSimple(FelfelPaths.Prefabs + "/World/Countable.prefab", "Countable", "prop_ng_apple_a", 10, 0.85f);
        }

        private static void ComposeLadybug()
        {
            ComposeSimple(FelfelPaths.Prefabs + "/World/Ladybug.prefab", "Ladybug", "prop_ng_ladybug", 40, 0.42f);
        }

        private static void ComposeStarBall()
        {
            ComposeSimple(FelfelPaths.Prefabs + "/World/StarBall.prefab", "StarBall", "prop_sg_starball", 50, 0.9f);
        }

        private static void ComposeSkyStar()
        {
            ComposeSimple(FelfelPaths.Prefabs + "/World/SkyStar.prefab", "SkyStar", "prop_sg_skystar_small", 5, 0.5f);
        }

        private static void ComposeVfxParticle()
        {
            ComposeSimple(FelfelPaths.Prefabs + "/VFX/Petal.prefab", "Petal", "vfx_petal", 45, 0.5f);
        }
    }
}
