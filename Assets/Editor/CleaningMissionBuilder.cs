using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Slafurry.Game.Character;
using Slafurry.Game.Cleaning;
using Slafurry.Utils.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds the Section 2 cleaning mission scene (09_Section 2) from the last
/// tutorial scene, using only art already in the project. Safe to re-run: the
/// mission scene is rebuilt from scratch each time.
///
/// Menu: Slafurry > Build > Cleaning Mission. Batch mode:
///   -executeMethod CleaningMissionBuilder.Build
/// </summary>
public static class CleaningMissionBuilder
{
    private const string SceneDir = "Assets/_Game/04_Scenes/Game/Section 2";
    private const string TemplateScene = SceneDir + "/08_Section 2.unity";
    private const string MissionScene = SceneDir + "/09_Section 2.unity";
    private const string MissionSceneName = "09_Section 2";
    private const string AfterMissionScene = "03_ChooseActivityMenu";
    private const string DialogDir = "Assets/_Game/01_Objects/Data/Dialog/Section 2";
    private const string TemplateDialog = DialogDir + "/07_Broom.asset";
    private const string MissionDialog = DialogDir + "/08_Mission.asset";
    private const string FeedbackPrefab =
        "Assets/_Game/01_Objects/Prefabs/Tutorial/Feedback.prefab";
    private const float RefW = 1280f;
    private const float RefH = 720f;

    private static Dictionary<string, List<string>> _spritePaths;
    private static TMP_FontAsset _font;

    // ── Level layout: positions are fractions of the screen (x from left, y from top) ──

    private enum Kind
    {
        Glass,
        Web,
        WebMirrored,
        Leaves,
        Floor,
        Spill,
    }

    private struct SpotDef
    {
        public Kind kind;
        public float x,
            y,
            h;

        public SpotDef(Kind kind, float x, float y, float h)
        {
            this.kind = kind;
            this.x = x;
            this.y = y;
            this.h = h;
        }
    }

    private struct TrashDef
    {
        public string sprite;
        public TrashType type;
        public float x,
            y;

        public TrashDef(string sprite, TrashType type, float x, float y)
        {
            this.sprite = sprite;
            this.type = type;
            this.x = x;
            this.y = y;
        }
    }

    private class AreaDef
    {
        public string id,
            name,
            background;
        public SpotDef[] spots = new SpotDef[0];
        public TrashDef[] trash = new TrashDef[0];
    }

    private const TrashType O = TrashType.Organic;
    private const TrashType I = TrashType.Inorganic;
    private const TrashType B3 = TrashType.Hazardous;

    // Trash categories follow the sorting tutorial (04_Section 2).
    private static readonly AreaDef[] Areas =
    {
        new AreaDef
        {
            id = "halaman",
            name = "Halaman Depan",
            background = "Latar Belakang Area depan rumah",
            spots = new[]
            {
                new SpotDef(Kind.Glass, 0.22f, 0.35f, 0.22f),
                new SpotDef(Kind.Glass, 0.62f, 0.35f, 0.22f),
                new SpotDef(Kind.WebMirrored, 0.70f, 0.21f, 0.2f),
            },
            trash = new[]
            {
                new TrashDef("Sampah botol plastik", I, 0.12f, 0.72f),
                new TrashDef("Sampah kresek plastik_", I, 0.34f, 0.76f),
                new TrashDef("Sampah kulit pisang_", O, 0.28f, 0.92f),
                new TrashDef("Sampah batrai (b3)", B3, 0.12f, 0.88f),
            },
        },
        new AreaDef
        {
            id = "taman",
            name = "Taman",
            background = "Latar belakang taman 2",
            spots = new[]
            {
                new SpotDef(Kind.Leaves, 0.12f, 0.80f, 0.12f),
                new SpotDef(Kind.Leaves, 0.30f, 0.91f, 0.12f),
                new SpotDef(Kind.Leaves, 0.56f, 0.70f, 0.12f),
            },
            trash = new[]
            {
                new TrashDef("Sampah gelas platik_", I, 0.22f, 0.72f),
                new TrashDef("Sampah Koran_", O, 0.38f, 0.78f),
                new TrashDef("Sampah Semangka_", O, 0.07f, 0.93f),
                new TrashDef("Sampah piring pecah (b3)", B3, 0.71f, 0.66f),
            },
        },
        new AreaDef
        {
            id = "kamar",
            name = "Kamar Tidur",
            background = "latar kamar tidur",
            spots = new[]
            {
                new SpotDef(Kind.Glass, 0.40f, 0.39f, 0.22f),
                new SpotDef(Kind.WebMirrored, 0.69f, 0.12f, 0.22f),
                new SpotDef(Kind.Floor, 0.28f, 0.90f, 0.13f),
            },
            trash = new[]
            {
                new TrashDef("Sampah cermin_", B3, 0.10f, 0.78f),
                new TrashDef("Sampah bungkus permen_", I, 0.34f, 0.74f),
                new TrashDef("Sampah hanger rusak_", I, 0.71f, 0.66f),
                new TrashDef("Sampah kertas", O, 0.53f, 0.66f),
            },
        },
        new AreaDef
        {
            id = "ruangtamu",
            name = "Ruang Tamu",
            background = "Latar belakang ruang tamu_",
            spots = new[]
            {
                new SpotDef(Kind.WebMirrored, 0.69f, 0.11f, 0.2f),
                new SpotDef(Kind.Spill, 0.28f, 0.89f, 0.14f),
            },
            trash = new[]
            {
                new TrashDef("Sampah bungkus coklat", I, 0.14f, 0.86f),
                new TrashDef("Sampah kaleng minuman_", I, 0.62f, 0.64f),
                new TrashDef("Sampah roti_", O, 0.38f, 0.74f),
            },
        },
        new AreaDef
        {
            id = "dapur",
            name = "Dapur",
            background = "Latar belakang dapur",
            spots = new[]
            {
                new SpotDef(Kind.Glass, 0.38f, 0.40f, 0.22f),
                new SpotDef(Kind.WebMirrored, 0.70f, 0.10f, 0.20f),
                new SpotDef(Kind.Spill, 0.24f, 0.90f, 0.14f),
            },
            trash = new[]
            {
                new TrashDef("sampah Bungkus chiki_", I, 0.09f, 0.80f),
                new TrashDef("Sampah kulit jeruk", O, 0.33f, 0.79f),
                new TrashDef("Sampah tulang ikan_", O, 0.07f, 0.95f),
                new TrashDef("Roti basi_", O, 0.70f, 0.68f),
                new TrashDef("Sampah piring pecah (b3)", B3, 0.20f, 0.77f),
            },
        },
    };

    private static readonly string[] IntroLines =
    {
        "Hore, aku sudah belajar memakai semua alat kebersihan!",
        "Sekarang, ayo kita bersihkan seluruh rumah, dari halaman depan sampai dapur!",
        "Seret alat dari papan di kanan ke bagian yang kotor, lalu gosok sampai bersih.",
        "Sampah? Seret ke tong yang sesuai: hijau untuk organik, kuning untuk anorganik, merah untuk B3.",
        "Tekan panah biru di kiri atas untuk pindah ruangan. Bersihkan semuanya sampai 100%!",
    };

    // ── Entry points ──────────────────────────────────────────────

    [MenuItem("Slafurry/Build/Cleaning Mission")]
    public static void BuildMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        Build();
    }

    public static void Build()
    {
        _spritePaths = null;
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/_Game/02_Sprites/Fonts/Comic Neue/ComicNeue-Bold.asset"
        );

        DialogBucket bucket = BuildDialog();

        AssetDatabase.DeleteAsset(MissionScene);
        if (!AssetDatabase.CopyAsset(TemplateScene, MissionScene))
            throw new Exception($"Could not copy {TemplateScene}");

        Scene scene = EditorSceneManager.OpenScene(MissionScene, OpenSceneMode.Single);
        BuildMissionScene(scene, bucket);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        LinkFromLastTutorial();
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[CleaningMissionBuilder] Built " + MissionScene);
    }

    /// <summary>Batch mode: build the scene, then render the layout preview.</summary>
    public static void BuildAndPreview()
    {
        Build();
        RenderPreview();
    }

    // ── Dialog ────────────────────────────────────────────────────

    private static DialogBucket BuildDialog()
    {
        var template = AssetDatabase.LoadAssetAtPath<DialogBucket>(TemplateDialog);
        var bucket = AssetDatabase.LoadAssetAtPath<DialogBucket>(MissionDialog);
        if (bucket == null)
        {
            bucket = ScriptableObject.CreateInstance<DialogBucket>();
            AssetDatabase.CreateAsset(bucket, MissionDialog);
        }

        Dialog first =
            template != null && template.dialogs != null && template.dialogs.Length > 0
                ? template.dialogs[0]
                : default;
        bucket.dialogs = IntroLines
            .Select(line => new Dialog
            {
                name = "Kamu",
                dialog = line,
                boySprite = first.boySprite,
                girlSprite = first.girlSprite,
            })
            .ToArray();
        EditorUtility.SetDirty(bucket);
        return bucket;
    }

    // ── Scene ─────────────────────────────────────────────────────

    private static void BuildMissionScene(Scene scene, DialogBucket bucket)
    {
        GameObject gameRoot = scene.GetRootGameObjects().First(g => g.name.Contains("GAME"));
        Transform gameplay = gameRoot.transform.Find("02_Gameplay");
        if (gameplay == null)
            throw new Exception("02_Gameplay not found in template scene");

        // Remove the broom tutorial; the dialog and gameplay fade wiring stays.
        foreach (Transform child in gameplay.Cast<Transform>().ToList())
            UnityEngine.Object.DestroyImmediate(child.gameObject);

        // The template's congratulation screen leads back to the menu; the
        // mission has its own completion screen.
        foreach (Transform child in gameRoot.transform.Cast<Transform>().ToList())
            if (child.name.StartsWith("Congratulations"))
                UnityEngine.Object.DestroyImmediate(child.gameObject);

        var oldBucket = AssetDatabase.LoadAssetAtPath<DialogBucket>(TemplateDialog);
        ReplaceReferences(scene, oldBucket, bucket);

        RectTransform root = NewRect("Mission", gameplay);
        Stretch(root);
        var mission = root.gameObject.AddComponent<CleaningMission>();

        RectTransform areasRoot = NewRect("Areas", root);
        Stretch(areasRoot);
        var areas = Areas.Select(def => BuildArea(def, areasRoot)).ToArray();

        RectTransform bins = BuildBins(root);
        var tools = BuildToolPanel(
            root,
            out RectTransform[] slots,
            out Image[] dots,
            out GameObject[] checks
        );
        BuildTopBar(
            root,
            out Button prev,
            out Button next,
            out TMP_Text areaName,
            out Image fill,
            out TMP_Text percent
        );
        GameObject complete = BuildCompletePanel(root);

        FeedbackManager feedback = null;
        var feedbackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FeedbackPrefab);
        if (feedbackPrefab != null)
        {
            var fb = (GameObject)
                PrefabUtility.InstantiatePrefab(feedbackPrefab, gameRoot.transform);
            feedback = fb.GetComponentInChildren<FeedbackManager>(true);
        }

        var so = new SerializedObject(mission);
        SetArray(so, "areas", areas);
        SetRef(so, "previousButton", prev);
        SetRef(so, "nextButton", next);
        SetRef(so, "areaNameText", areaName);
        SetArray(so, "areaDots", dots);
        SetArray(so, "areaChecks", checks);
        SetRef(so, "progressFill", fill);
        SetRef(so, "progressText", percent);
        SetArray(so, "tools", tools);
        SetArray(so, "toolSlots", slots);
        SetRef(so, "binsRoot", bins.gameObject);
        SetRef(so, "feedback", feedback);
        SetRef(so, "missionCompletePanel", complete);
        so.ApplyModifiedPropertiesWithoutUndo();

        Canvas.ForceUpdateCanvases();
    }

    private static MissionArea BuildArea(AreaDef def, RectTransform parent)
    {
        RectTransform rt = NewRect("Area_" + def.id, parent);
        Stretch(rt);
        var area = rt.gameObject.AddComponent<MissionArea>();
        var aso = new SerializedObject(area);
        aso.FindProperty("areaId").stringValue = def.id;
        aso.FindProperty("displayName").stringValue = def.name;
        aso.ApplyModifiedPropertiesWithoutUndo();

        RectTransform bg = NewRect("Background", rt);
        Stretch(bg);
        var bgImage = bg.gameObject.AddComponent<Image>();
        bgImage.sprite = Sprite(def.background);
        bgImage.raycastTarget = false;

        int n = 0;
        foreach (var spot in def.spots)
            BuildSpot(spot, rt, $"{spot.kind}_{n++}");

        n = 0;
        foreach (var trash in def.trash)
            BuildTrash(trash, rt, $"trash_{n++}");

        return area;
    }

    private static void BuildSpot(SpotDef def, RectTransform parent, string id)
    {
        string spriteName;
        var steps = new List<(CleaningTool tool, float rub, bool fades, string sfx)>();
        switch (def.kind)
        {
            case Kind.Glass:
                spriteName = "Debu jendela_";
                steps.Add((CleaningTool.Spray, 220f, false, "SemprotKaca"));
                steps.Add((CleaningTool.Spray, 650f, true, "LapKaca"));
                break;
            case Kind.Web:
            case Kind.WebMirrored:
                spriteName = "Sarang laba laba_";
                steps.Add((CleaningTool.Duster, 650f, true, "Kemoceng"));
                break;
            case Kind.Leaves:
                spriteName = "Daun gugur";
                steps.Add((CleaningTool.Rake, 650f, true, "SapuLidi"));
                break;
            case Kind.Floor:
                spriteName = "Kotoran sapu ijuk_";
                steps.Add((CleaningTool.Broom, 650f, true, "Menyapu"));
                break;
            default:
                spriteName = "Tumpahan air_";
                steps.Add((CleaningTool.Mop, 650f, true, "LapKaca"));
                break;
        }

        RectTransform rt = Place(
            id,
            parent,
            Sprite(spriteName),
            def.x,
            def.y,
            def.h,
            true,
            out Image visual
        );
        if (def.kind == Kind.WebMirrored)
            rt.localScale = new Vector3(-1f, 1f, 1f);

        GameObject drops = null;
        if (def.kind == Kind.Glass)
        {
            RectTransform d = Place(
                "Water",
                rt,
                Sprite("Tetes air_"),
                0.5f,
                0.5f,
                0f,
                false,
                out _,
                rt.sizeDelta.y * 0.8f
            );
            d.anchorMin = d.anchorMax = new Vector2(0.5f, 0.5f);
            d.anchoredPosition = Vector2.zero;
            drops = d.gameObject;
            drops.SetActive(false);
        }

        var spot = rt.gameObject.AddComponent<CleanableSpot>();
        var so = new SerializedObject(spot);
        so.FindProperty("taskId").stringValue = id;
        SetRef(so, "dirtImage", visual);
        SerializedProperty arr = so.FindProperty("steps");
        arr.arraySize = steps.Count;
        for (int i = 0; i < steps.Count; i++)
        {
            SerializedProperty el = arr.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("tool").enumValueIndex = (int)steps[i].tool;
            el.FindPropertyRelative("rubDistance").floatValue = steps[i].rub;
            el.FindPropertyRelative("fadesDirt").boolValue = steps[i].fades;
            el.FindPropertyRelative("showWhenDone").objectReferenceValue = i == 0 ? drops : null;
            el.FindPropertyRelative("sfxCategory").stringValue = "Activity";
            el.FindPropertyRelative("sfxEffect").stringValue = steps[i].sfx;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildTrash(TrashDef def, RectTransform parent, string id)
    {
        RectTransform rt = Place(id, parent, Sprite(def.sprite), def.x, def.y, 0.11f, true, out _);
        rt.gameObject.AddComponent<CanvasGroup>();
        rt.gameObject.AddComponent<DragItemTrigger>();
        var trash = rt.gameObject.AddComponent<TrashItem>();
        var so = new SerializedObject(trash);
        so.FindProperty("taskId").stringValue = id;
        so.FindProperty("type").enumValueIndex = (int)def.type;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform BuildBins(RectTransform parent)
    {
        RectTransform rt = NewRect("Bins", parent);
        Stretch(rt);
        (string sprite, TrashType type, float x)[] bins =
        {
            ("Tong sampah organik_", TrashType.Organic, 0.45f),
            ("Tong sampah non organik_", TrashType.Inorganic, 0.565f),
            ("Tong sampah B3", TrashType.Hazardous, 0.68f),
        };
        foreach (var (sprite, type, x) in bins)
        {
            RectTransform bin = Place(
                "Bin_" + type,
                rt,
                Sprite(sprite),
                x,
                0.85f,
                0.24f,
                true,
                out _
            );
            bin.gameObject.AddComponent<UIScalePunch>();
            var tb = bin.gameObject.AddComponent<TrashBin>();
            var so = new SerializedObject(tb);
            so.FindProperty("accepts").enumValueIndex = (int)type;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return rt;
    }

    private static MissionTool[] BuildToolPanel(
        RectTransform parent,
        out RectTransform[] slots,
        out Image[] dots,
        out GameObject[] checks
    )
    {
        RectTransform panel = NewRect("ToolPanel", parent);
        Stretch(panel);

        // The panel art is a full-screen layer with the board already on the right edge.
        RectTransform board = NewRect("Board", panel);
        Stretch(board);
        var boardImage = board.gameObject.AddComponent<Image>();
        boardImage.sprite = Sprite("Pilihan_");
        boardImage.raycastTarget = false;

        float[] slotY = { 0.32f, 0.55f, 0.78f };
        slots = new RectTransform[slotY.Length];
        for (int i = 0; i < slotY.Length; i++)
        {
            slots[i] = NewRect("Slot_" + i, panel);
            slots[i].anchorMin = slots[i].anchorMax = new Vector2(0.883f, 1f - slotY[i]);
            slots[i].sizeDelta = Vector2.zero;
        }

        (CleaningTool tool, string sprite)[] defs =
        {
            (CleaningTool.Spray, "Tombol bersihkan kaca_"),
            (CleaningTool.Duster, "Tombol bersihkan sarang laba laba_"),
            (CleaningTool.Broom, "Tombol sapu ijuk_"),
            (CleaningTool.Rake, "Tombol sapu_"),
            (CleaningTool.Mop, "Tombol pel"),
        };
        var tools = new List<MissionTool>();
        foreach (var (tool, sprite) in defs)
        {
            RectTransform rt = Place(
                "Tool_" + tool,
                panel,
                Sprite(sprite),
                0.883f,
                0.32f,
                0.19f,
                true,
                out Image visual
            );
            rt.gameObject.AddComponent<CanvasGroup>();
            rt.gameObject.AddComponent<DragItemTrigger>();
            rt.gameObject.AddComponent<UIScalePunch>();
            var mt = rt.gameObject.AddComponent<MissionTool>();
            var so = new SerializedObject(mt);
            so.FindProperty("tool").enumValueIndex = (int)tool;
            SetRef(so, "image", visual);
            so.ApplyModifiedPropertiesWithoutUndo();
            tools.Add(mt);
        }

        // Area indicator: one star per area at the top of the board, with a check when done.
        dots = new Image[Areas.Length];
        checks = new GameObject[Areas.Length];
        Sprite star = Sprite("Bintang ");
        Sprite check = Sprite("Centang_");
        for (int i = 0; i < Areas.Length; i++)
        {
            float x = 0.80f + i * (0.165f / Mathf.Max(1, Areas.Length - 1));
            RectTransform dot = Place(
                "AreaStar_" + i,
                panel,
                star,
                x,
                0.11f,
                0.065f,
                false,
                out Image starImage
            );
            RectTransform c = Place(
                "Done",
                dot,
                check,
                0.5f,
                0.5f,
                0f,
                false,
                out _,
                dot.sizeDelta.y * 0.8f
            );
            c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
            c.anchoredPosition = Vector2.zero;
            c.gameObject.SetActive(false);
            dots[i] = starImage;
            checks[i] = c.gameObject;
        }

        return tools.ToArray();
    }

    private static void BuildTopBar(
        RectTransform parent,
        out Button prev,
        out Button next,
        out TMP_Text areaName,
        out Image fill,
        out TMP_Text percent
    )
    {
        RectTransform bar = NewRect("TopBar", parent);
        Stretch(bar);

        Sprite arrow = Sprite("Tombol biru_");
        RectTransform p = Place("Previous", bar, arrow, 0.05f, 0.09f, 0.14f, true, out Image pImg);
        prev = p.gameObject.AddComponent<Button>();
        prev.targetGraphic = pImg;
        p.gameObject.AddComponent<UIButtonSFX>();

        RectTransform n = Place("Next", bar, arrow, 0.14f, 0.09f, 0.14f, true, out Image nImg);
        n.localScale = new Vector3(-1f, 1f, 1f);
        next = n.gameObject.AddComponent<Button>();
        next.targetGraphic = nImg;
        n.gameObject.AddComponent<UIButtonSFX>();

        // Yellow pill behind the room name and the progress bar.
        Sprite pill = Sprite("Tampilkan progres bersih setiap ruangan");
        Place("Backdrop", bar, pill, 0.40f, 0.10f, 0f, false, out _, 104f, 430f);
        areaName = Text("AreaName", bar, "Halaman Depan", 0.40f, 0.065f, 400f, 46f, 34f);
        areaName.color = new Color32(70, 40, 20, 255);

        RectTransform track = Place(
            "Progress",
            bar,
            pill,
            0.375f,
            0.14f,
            0f,
            false,
            out Image trackImg,
            24f,
            300f
        );
        trackImg.color = new Color(0.45f, 0.3f, 0.15f, 0.35f);
        // The script sets the fill's right anchor to the area's progress (0..1).
        RectTransform f = NewRect("Fill", track);
        f.anchorMin = Vector2.zero;
        f.anchorMax = new Vector2(0f, 1f);
        f.offsetMin = new Vector2(4f, 4f);
        f.offsetMax = new Vector2(-4f, -4f);
        fill = f.gameObject.AddComponent<Image>();
        fill.color = new Color(0.35f, 0.75f, 0.3f, 1f);
        fill.raycastTarget = false;

        percent = Text("Percent", bar, "0%", 0.53f, 0.14f, 80f, 36f, 26f);
        percent.color = new Color32(70, 40, 20, 255);
    }

    private static GameObject BuildCompletePanel(RectTransform parent)
    {
        RectTransform panel = NewRect("MissionComplete", parent);
        Stretch(panel);
        var dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);

        Place(
            "Character",
            panel,
            Sprite("Karakter cowok bahagia"),
            0.24f,
            0.56f,
            0.78f,
            false,
            out Image chImg
        );
        // CharacterSprite swaps the Image on its own object to match the player's gender.
        var cs = chImg.gameObject.AddComponent<CharacterSprite>();
        var cso = new SerializedObject(cs);
        cso.FindProperty("boySprite").objectReferenceValue = Sprite("Karakter cowok bahagia");
        cso.FindProperty("girlSprite").objectReferenceValue = Sprite("Karakter cewek bahagia");
        cso.ApplyModifiedPropertiesWithoutUndo();

        Sprite star = Sprite("Bintang ");
        (float x, float y, float h)[] stars =
        {
            (0.55f, 0.18f, 0.12f),
            (0.68f, 0.12f, 0.17f),
            (0.81f, 0.18f, 0.12f),
        };
        foreach (var (x, y, h) in stars)
        {
            RectTransform s = Place("Star", panel, star, x, y, h, false, out _);
            s.gameObject.AddComponent<UIRotator>();
            s.gameObject.AddComponent<UIPop>();
        }

        Text("Title", panel, "Misi Selesai!", 0.68f, 0.40f, 560f, 100f, 76f);
        Text(
            "Subtitle",
            panel,
            "Sekarang rumah jadi lebih bersih dan nyaman.",
            0.68f,
            0.54f,
            520f,
            110f,
            34f
        );

        RectTransform next = Place(
            "Continue",
            panel,
            Sprite("Tombol biru_"),
            0.68f,
            0.78f,
            0.18f,
            true,
            out Image nextImg
        );
        next.localScale = new Vector3(-1f, 1f, 1f);
        var button = next.gameObject.AddComponent<Button>();
        button.targetGraphic = nextImg;
        next.gameObject.AddComponent<UIButtonSFX>();
        var change = next.gameObject.AddComponent<ChangeSceneTrigger>();
        var chso = new SerializedObject(change);
        chso.FindProperty("sceneName").stringValue = AfterMissionScene;
        chso.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(button.onClick, change.ChangeScene);

        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }

    // ── Linking ───────────────────────────────────────────────────

    private static void LinkFromLastTutorial()
    {
        Scene scene = EditorSceneManager.OpenScene(TemplateScene, OpenSceneMode.Single);
        int changed = 0;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var trigger in root.GetComponentsInChildren<ChangeSceneTrigger>(true))
        {
            var so = new SerializedObject(trigger);
            SerializedProperty p = so.FindProperty("sceneName");
            if (p.stringValue != AfterMissionScene)
                continue;
            p.stringValue = MissionSceneName;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(trigger))
                PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            changed++;
        }

        if (changed == 0)
            Debug.LogWarning(
                "[CleaningMissionBuilder] 08_Section 2 already leads somewhere else; not relinked."
            );
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AddToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == MissionScene))
            return;
        int after = scenes.FindIndex(s => s.path == TemplateScene);
        scenes.Insert(
            after >= 0 ? after + 1 : scenes.Count,
            new EditorBuildSettingsScene(MissionScene, true)
        );
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ── Helpers ───────────────────────────────────────────────────

    private static Sprite Sprite(string fileName)
    {
        if (_spritePaths == null)
        {
            _spritePaths = new Dictionary<string, List<string>>();
            foreach (
                string guid in AssetDatabase.FindAssets(
                    "t:Texture2D",
                    new[] { "Assets/_Game/02_Sprites" }
                )
            )
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string key = Path.GetFileNameWithoutExtension(path).Trim();
                if (!_spritePaths.TryGetValue(key, out var list))
                    _spritePaths[key] = list = new List<string>();
                list.Add(path);
            }
        }

        if (!_spritePaths.TryGetValue(fileName.Trim(), out var paths))
            throw new Exception($"Sprite file '{fileName}' not found");

        string chosen = paths.FirstOrDefault(p => p.Contains("Section 2")) ?? paths[0];
        Sprite sprite = AssetDatabase
            .LoadAllAssetsAtPath(chosen)
            .OfType<Sprite>()
            .OrderByDescending(s => s.rect.width * s.rect.height)
            .FirstOrDefault();
        if (sprite == null)
            throw new Exception($"'{chosen}' has no sprite");
        return sprite;
    }

    /// <summary>
    /// Places a sprite so its visible (non-transparent) part is centered at
    /// (x, y) with the given height. Most art here is a full 1920x1080 layer with
    /// lots of transparent space, so the root is sized to the visible part (that
    /// is the hit area) and the image is a child offset to line up with it.
    /// </summary>
    private static RectTransform Place(
        string name,
        Transform parent,
        Sprite sprite,
        float x,
        float y,
        float heightFraction,
        bool raycast,
        out Image visual,
        float heightPixels = 0f,
        float widthPixels = 0f
    )
    {
        Rect content = ContentRect(sprite);
        float h = heightPixels > 0f ? heightPixels : heightFraction * RefH;
        // Uniform scale unless a width is given (then the art is stretched to fit).
        float sy = h / content.height;
        float sx = widthPixels > 0f ? widthPixels / content.width : sy;
        Vector2 scale = new(sx, sy);

        RectTransform root = NewRect(name, parent);
        root.anchorMin = root.anchorMax = new Vector2(x, 1f - y);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(content.width * sx, h);
        root.anchoredPosition = Vector2.zero;
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = raycast;

        RectTransform vis = NewRect("Visual", root);
        vis.anchorMin = vis.anchorMax = new Vector2(0.5f, 0.5f);
        vis.pivot = new Vector2(0.5f, 0.5f);
        vis.sizeDelta = Vector2.Scale(sprite.rect.size, scale);
        Vector2 spriteCenter = sprite.rect.size * 0.5f;
        vis.anchoredPosition = Vector2.Scale(spriteCenter - content.center, scale);
        visual = vis.gameObject.AddComponent<Image>();
        visual.sprite = sprite;
        visual.raycastTarget = false;
        return root;
    }

    /// <summary>Visible part of a sprite in pixels relative to its rect (from the tight mesh).</summary>
    private static Rect ContentRect(Sprite sprite)
    {
        Vector2[] verts = sprite.vertices;
        if (verts == null || verts.Length == 0)
            return new Rect(Vector2.zero, sprite.rect.size);

        float ppu = sprite.pixelsPerUnit;
        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);
        foreach (Vector2 v in verts)
        {
            Vector2 px = v * ppu + sprite.pivot;
            min = Vector2.Min(min, px);
            max = Vector2.Max(max, px);
        }
        min = Vector2.Max(min, Vector2.zero);
        max = Vector2.Min(max, sprite.rect.size);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static TMP_Text Text(
        string name,
        Transform parent,
        string text,
        float x,
        float y,
        float w,
        float h,
        float size
    )
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(x, 1f - y);
        rt.sizeDelta = new Vector2(w, h);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (_font != null)
            t.font = _font;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        t.enableWordWrapping = true;
        return t;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static void SetRef(SerializedObject so, string prop, UnityEngine.Object value) =>
        so.FindProperty(prop).objectReferenceValue = value;

    private static void SetArray<T>(SerializedObject so, string prop, IList<T> values)
        where T : UnityEngine.Object
    {
        SerializedProperty p = so.FindProperty(prop);
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void ReplaceReferences(
        Scene scene,
        UnityEngine.Object from,
        UnityEngine.Object to
    )
    {
        if (from == null)
            return;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var comp in root.GetComponentsInChildren<Component>(true))
        {
            if (comp == null)
                continue;
            var so = new SerializedObject(comp);
            SerializedProperty it = so.GetIterator();
            bool changed = false;
            while (it.Next(true))
                if (
                    it.propertyType == SerializedPropertyType.ObjectReference
                    && it.objectReferenceValue == from
                )
                {
                    it.objectReferenceValue = to;
                    changed = true;
                }
            if (changed)
                so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ── Preview (layout check without playing) ────────────────────

    /// <summary>Renders each area of the mission scene to PNGs in Temp/MissionPreview.</summary>
    public static void RenderPreview()
    {
        Scene scene = EditorSceneManager.OpenScene(MissionScene, OpenSceneMode.Single);
        GameObject gameRoot = scene.GetRootGameObjects().First(g => g.name.Contains("GAME"));
        Canvas canvas = gameRoot.GetComponent<Canvas>();
        Camera cam = scene
            .GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Camera>(true))
            .First();

        Transform dialog = gameRoot.transform.Find("01_Dialog");
        if (dialog != null)
            dialog.gameObject.SetActive(false);
        Transform overlay = gameRoot.transform.Find("Overlay");
        if (overlay != null)
            overlay.gameObject.SetActive(false);
        Transform gameplay = gameRoot.transform.Find("02_Gameplay");
        gameplay.gameObject.SetActive(true);
        var group = gameplay.GetComponent<CanvasGroup>();
        if (group != null)
            group.alpha = 1f;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;

        // Not Temp/: Unity clears it when a batch-mode run exits.
        string dir =
            Environment.GetEnvironmentVariable("MISSION_PREVIEW_DIR")
            ?? Path.Combine(Directory.GetCurrentDirectory(), "Library", "MissionPreview");
        Directory.CreateDirectory(dir);
        var rtex = new RenderTexture(1280, 720, 24);
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

        var mission = gameplay.GetComponentInChildren<CleaningMission>(true);
        var areas = mission.GetComponentsInChildren<MissionArea>(true);
        Transform complete = mission.transform.Find("MissionComplete");
        for (int i = 0; i <= areas.Length; i++)
        {
            Canvas.ForceUpdateCanvases();
            mission.PreviewArea(Mathf.Min(i, areas.Length - 1));
            if (complete != null)
                complete.gameObject.SetActive(i == areas.Length);

            Canvas.ForceUpdateCanvases();
            cam.targetTexture = rtex;
            cam.Render();
            RenderTexture.active = rtex;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, $"area_{i}.png"), tex.EncodeToPNG());
        }

        cam.targetTexture = null;
        RenderTexture.active = null;
        Debug.Log("[CleaningMissionBuilder] Preview written to " + dir);
        // Never saved: the scene is reopened fresh by anyone who uses it.
    }
}
