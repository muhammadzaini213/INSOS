using System;
using System.IO;
using System.Linq;
using Slafurry.Utils.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Small data/scene changes that use art and audio already in the project:
/// extra music tracks, more SFX variety, and a settings (gear) button on the
/// activity menu. Each step is idempotent.
///
/// Batch mode: -executeMethod GameplayPolishBuilder.BuildAll
/// </summary>
public static class GameplayPolishBuilder
{
    private const string MusicDataPath = "Assets/_Game/01_Objects/Data/Music/MusicData.asset";
    private const string SfxDir = "Assets/_Game/01_Objects/Data/SFX";
    private const string MusicDir = "Assets/_Game/03_Audio/Music";
    private const string SfxAudioDir = "Assets/_Game/03_Audio/SFX";
    private const string ActivityMenu = "Assets/_Game/04_Scenes/Menu/03_ChooseActivityMenu.unity";
    private const string EditProfileScene = "02_ChooseGenderMenu";

    [MenuItem("Slafurry/Build/Gameplay Polish (audio + settings button)")]
    public static void BuildAllMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        BuildAll();
    }

    public static void BuildAll()
    {
        ApplyMusicVariety();
        ApplySfxVariety();
        AddSettingsButton();
        AssetDatabase.SaveAssets();
    }

    public static void BuildAllAndPreviewMenu()
    {
        BuildAll();
        RenderScenePreview(ActivityMenu, "activity_menu.png");
    }

    /// <summary>Builds everything, including the mission, then renders previews.</summary>
    public static void BuildEverythingAndPreview()
    {
        CleaningMissionBuilder.Build();
        BuildAll();
        CleaningMissionBuilder.RenderPreview();
        RenderScenePreview(ActivityMenu, "activity_menu.png");
    }

    // ── Music: the two tracks that were never played ─────────────

    private static void ApplyMusicVariety()
    {
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MusicDataPath);
        var so = new SerializedObject(data);

        AddTrack(so, "MorningRoutineMusic2", Clip(MusicDir, "KEGIATAN_PAGI_2", ".ogg"));
        AddTrack(so, "CleaningMusic2", Clip(MusicDir, "BERSIH_BERSIH_2", ".ogg"));

        // Exact scene names win over the "Section N" fallback in MusicData:
        // breakfast and getting ready for school get the second morning track,
        // the free-play cleaning mission gets the calm cleaning track.
        for (int i = 10; i <= 17; i++)
            AddSceneTrack(so, $"{i:00}_Section 1", "MorningRoutineMusic2");
        AddSceneTrack(so, "09_Section 2", "CleaningMusic2");

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }

    private static void AddTrack(SerializedObject so, string name, AudioClip clip)
    {
        SerializedProperty tracks = so.FindProperty("tracks");
        for (int i = 0; i < tracks.arraySize; i++)
            if (
                tracks.GetArrayElementAtIndex(i).FindPropertyRelative("trackName").stringValue
                == name
            )
                return;

        // Copy the first track so volume and any other settings match.
        tracks.InsertArrayElementAtIndex(tracks.arraySize - 1);
        tracks.MoveArrayElement(tracks.arraySize - 2, tracks.arraySize - 1);
        SerializedProperty el = tracks.GetArrayElementAtIndex(tracks.arraySize - 1);
        el.FindPropertyRelative("trackName").stringValue = name;
        el.FindPropertyRelative("clip").objectReferenceValue = clip;
    }

    private static void AddSceneTrack(SerializedObject so, string scene, string track)
    {
        SerializedProperty list = so.FindProperty("sceneTracks");
        for (int i = 0; i < list.arraySize; i++)
            if (
                list.GetArrayElementAtIndex(i).FindPropertyRelative("sceneName").stringValue
                == scene
            )
                return;

        list.arraySize++;
        SerializedProperty el = list.GetArrayElementAtIndex(list.arraySize - 1);
        el.FindPropertyRelative("sceneName").stringValue = scene;
        el.FindPropertyRelative("trackName").stringValue = track;
    }

    // ── SFX: alternate takes, picked at random by SFXPlayer ──────

    private static void ApplySfxVariety()
    {
        AddClip("Food", "Gigit", Clip(SfxAudioDir, "GIGIT_1", ".mp3"));
        AddClip(
            "Ambient",
            "BusSekolah",
            Clip(SfxAudioDir + "/SHORT", "buss-sekolah-SHORT-2", ".ogg")
        );
        AddClip("Activity", "LapKaca", Clip(SfxAudioDir, "LAP_KACA_tanweraman", ".mp3"));
        AddClip("Feedback", "Berhasil", Clip(SfxAudioDir + "/SHORT", "berhasil-SHORT-1", ".ogg"));
    }

    private static void AddClip(string category, string group, AudioClip clip)
    {
        string path = $"{SfxDir}/SFXCategory_{category}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
        var so = new SerializedObject(asset);
        SerializedProperty effects = so.FindProperty("effects");
        for (int i = 0; i < effects.arraySize; i++)
        {
            SerializedProperty effect = effects.GetArrayElementAtIndex(i);
            if (effect.FindPropertyRelative("groupID").stringValue != group)
                continue;

            SerializedProperty clips = effect.FindPropertyRelative("clips");
            for (int c = 0; c < clips.arraySize; c++)
                if (clips.GetArrayElementAtIndex(c).objectReferenceValue == clip)
                    return;

            clips.arraySize++;
            clips.GetArrayElementAtIndex(clips.arraySize - 1).objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return;
        }
        Debug.LogWarning($"[GameplayPolishBuilder] SFX group {category}/{group} not found");
    }

    private static AudioClip Clip(string dir, string prefix, string extension)
    {
        string guid = AssetDatabase
            .FindAssets("t:AudioClip", new[] { dir })
            .FirstOrDefault(g =>
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                return Path.GetDirectoryName(p).Replace('\\', '/') == dir
                    && Path.GetFileName(p).StartsWith(prefix, StringComparison.Ordinal)
                    && p.EndsWith(extension, StringComparison.OrdinalIgnoreCase);
            });
        if (guid == null)
            throw new Exception($"Audio '{prefix}*{extension}' not found in {dir}");
        return AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
    }

    // ── Settings: gear on the activity menu opens name/character editing ──

    private static void AddSettingsButton()
    {
        Scene scene = EditorSceneManager.OpenScene(ActivityMenu, OpenSceneMode.Single);
        Canvas canvas = scene
            .GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Canvas>(true))
            .FirstOrDefault(c => c.isRootCanvas);
        if (canvas == null)
            throw new Exception("No root canvas in " + ActivityMenu);

        Transform old = canvas.transform.Find("SettingsButton");
        if (old != null)
            UnityEngine.Object.DestroyImmediate(old.gameObject);

        Sprite gear = AssetDatabase
            .FindAssets("Pengaturan_ t:Texture2D", new[] { "Assets/_Game/02_Sprites" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .SelectMany(AssetDatabase.LoadAllAssetsAtPath)
            .OfType<Sprite>()
            .First();

        var go = new GameObject("SettingsButton", typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);
        rt.SetAsLastSibling();

        // The gear art is a full-screen layer: size the button to its visible part.
        Rect content = VisibleRect(gear);
        float h = 64f;
        float s = h / content.height;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-6f, -6f);
        rt.sizeDelta = new Vector2(content.width * s, h);
        var hit = go.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);

        var vis = new GameObject("Visual", typeof(RectTransform));
        vis.layer = go.layer;
        var vrt = (RectTransform)vis.transform;
        vrt.SetParent(rt, false);
        vrt.sizeDelta = gear.rect.size * s;
        vrt.anchoredPosition = (gear.rect.size * 0.5f - content.center) * s;
        var img = vis.AddComponent<Image>();
        img.sprite = gear;
        img.raycastTarget = false;

        var button = go.AddComponent<Button>();
        button.targetGraphic = img;
        go.AddComponent<UIButtonSFX>();
        var change = go.AddComponent<ChangeSceneTrigger>();
        var so = new SerializedObject(change);
        so.FindProperty("sceneName").stringValue = EditProfileScene;
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(button.onClick, change.ChangeScene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static Rect VisibleRect(Sprite sprite)
    {
        float ppu = sprite.pixelsPerUnit;
        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);
        foreach (Vector2 v in sprite.vertices)
        {
            Vector2 px = v * ppu + sprite.pivot;
            min = Vector2.Min(min, px);
            max = Vector2.Max(max, px);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // ── Preview ──────────────────────────────────────────────────

    public static void RenderScenePreview(string scenePath, string fileName)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Camera cam = scene
            .GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault();
        if (cam == null)
            return;
        foreach (
            var canvas in scene
                .GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<Canvas>(true))
                .Where(c => c.isRootCanvas)
        )
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
        }
        Canvas.ForceUpdateCanvases();

        string dir =
            Environment.GetEnvironmentVariable("MISSION_PREVIEW_DIR")
            ?? Path.Combine(Directory.GetCurrentDirectory(), "Library", "MissionPreview");
        Directory.CreateDirectory(dir);
        var rtex = new RenderTexture(1280, 720, 24);
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = rtex;
        cam.Render();
        RenderTexture.active = rtex;
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(dir, fileName), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
    }
}
