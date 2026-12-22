using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SpriteResolutionProbe
{
    const string Root = "Tools/Texture Pipeline/4 Resolution/";
    const string RecordMenu = Root + "Record While Playing";
    const string Pref = "SpriteResolutionProbe.On";
    const int TargetScreenHeight = 2160;
    const int SampleEvery = 10;
    const float StretchLimit = 1.5f;
    const float ShrinkLimit = 0.5f;
    const int MinSamplesToLower = 10;
    const float ImplausibleScale = 4f;
    const int MaxRaise = 8192;
    const int Batch = 6;
    const float ReferenceOrthoSize = 8f;
    const string StaticTag = "static:";
    static readonly string[] Skip = { "Assets/Sprites/UI/", "Assets/Shader/", "Assets/TextMesh Pro/" };
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    class Info
    {
        public string Path;
        public float Ppu;
        public int SrcW, SrcH, ImpW, ImpH, MaxSize;
    }

    class Stat
    {
        public int Samples;
        public float Min = float.MaxValue;
        public float Max;
        public HashSet<string> Scenes = new HashSet<string>();
        public string Example = "";
    }

    static readonly Dictionary<string, Stat> stats = new Dictionary<string, Stat>();
    static readonly Dictionary<Sprite, Info> infoCache = new Dictionary<Sprite, Info>();
    static int frame;

    static SpriteResolutionProbe()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    static bool On => EditorPrefs.GetBool(Pref, false);

    [MenuItem(RecordMenu, false, 1)]
    static void Toggle() => EditorPrefs.SetBool(Pref, !On);

    [MenuItem(RecordMenu, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(RecordMenu, On);
        return true;
    }

    [MenuItem(Root + "Resize - Dry Run", false, 2)]
    static void DryRun() => ApplyRecordings(false);

    [MenuItem(Root + "Resize - Apply", false, 3)]
    static void Apply() => ApplyRecordings(true);

    [MenuItem(Root + "Measure Scenes (No Play)", false, 4)]
    static void MeasureScenes()
    {
        if (EditorApplication.isPlaying)
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var setup = EditorSceneManager.GetSceneManagerSetup();
        var found = new Dictionary<string, Stat>();
        float screenPerUnit = TargetScreenHeight / (2f * ReferenceOrthoSize);
        var scenes = EditorBuildSettings.scenes.Where(x => x.enabled && File.Exists(x.path)).Select(x => x.path).ToList();
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
        int total = scenes.Count + prefabs.Count;

        try
        {
            for (int i = 0; i < scenes.Count; i++)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Measure Scenes", Path.GetFileNameWithoutExtension(scenes[i]), (float)i / total))
                    return;
                var scene = EditorSceneManager.OpenScene(scenes[i], OpenSceneMode.Single);
                foreach (var root in scene.GetRootGameObjects())
                    MeasureHierarchy(root, scene.name, screenPerUnit, found);
                EditorUtility.UnloadUnusedAssetsImmediate();
                GC.Collect();
            }

            for (int i = 0; i < prefabs.Count; i++)
            {
                if (i % 20 == 0 && EditorUtility.DisplayCancelableProgressBar("Measure Scenes", "Prefabs", (float)(scenes.Count + i) / total))
                    return;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[i]);
                if (go != null && go.GetComponentInChildren<SpriteRenderer>(true) != null)
                    MeasureHierarchy(go, "Prefabs", screenPerUnit, found);
                if (i % 50 == 49)
                {
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (setup != null && setup.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        var map = Load();
        int added = 0, skipped = 0;
        foreach (var kv in found)
        {
            if (map.TryGetValue(kv.Key, out var old) && !old.example.StartsWith(StaticTag, StringComparison.Ordinal))
            {
                skipped++;
                continue;
            }
            var s = kv.Value;
            map[kv.Key] = (MinSamplesToLower, s.Min, s.Max, string.Join("|", s.Scenes), StaticTag + s.Example);
            added++;
        }
        Save(map);
        Debug.Log($"[Screen Resolution] Measured {found.Count} textures without playing. Added {added}, kept {skipped} that already had play recordings.");
        EditorUtility.DisplayDialog("Measure Scenes", $"Measured {found.Count} textures.\n{added} added from the scenes and prefabs.\n{skipped} already had play recordings and were left as they are.\n\nNext: Resize - Dry Run.", "OK");
    }

    static void MeasureHierarchy(GameObject root, string scene, float screenPerUnit, Dictionary<string, Stat> found)
    {
        foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            float scale = Mathf.Abs(r.transform.lossyScale.y);
            if (scale < 1e-5f)
                continue;
            if (r.sprite != null)
                AddStatic(found, r.sprite, screenPerUnit * scale, scene, r.name);
        }

        foreach (var animator in root.GetComponentsInChildren<Animator>(true))
        {
            var controller = animator.runtimeAnimatorController;
            if (controller == null)
                continue;
            foreach (var clip in controller.animationClips.Distinct())
            {
                if (clip == null)
                    continue;
                foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    if (binding.type != typeof(SpriteRenderer) || binding.propertyName != "m_Sprite")
                        continue;
                    var target = string.IsNullOrEmpty(binding.path) ? animator.transform : animator.transform.Find(binding.path);
                    if (target == null)
                        target = animator.transform;
                    float scale = Mathf.Abs(target.lossyScale.y);
                    if (scale < 1e-5f)
                        continue;
                    foreach (var key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                        if (key.value is Sprite sprite)
                            AddStatic(found, sprite, screenPerUnit * scale, scene, target.name + " (" + clip.name + ")");
                }
            }
        }
    }

    static void AddStatic(Dictionary<string, Stat> found, Sprite sprite, float need, string scene, string example)
    {
        string path = AssetDatabase.GetAssetPath(sprite);
        if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
            return;
        if (!found.TryGetValue(path, out var s))
            found[path] = s = new Stat { Example = example };
        s.Samples++;
        s.Min = Math.Min(s.Min, need);
        s.Max = Math.Max(s.Max, need);
        s.Scenes.Add(scene);
    }

    [MenuItem(Root + "Clear Recordings", false, 20)]
    static void Clear()
    {
        string file = CumulativePath();
        if (File.Exists(file) && EditorUtility.DisplayDialog("Screen Resolution", "Delete all recorded play sessions?", "Delete", "Cancel"))
            File.Delete(file);
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            stats.Clear();
            infoCache.Clear();
        }
        else if (state == PlayModeStateChange.ExitingPlayMode && stats.Count > 0)
        {
            Merge();
            stats.Clear();
        }
    }

    static void Tick()
    {
        if (!On || !EditorApplication.isPlaying || EditorApplication.isPaused)
            return;
        if (++frame % SampleEvery != 0)
            return;
        try
        {
            Sample();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Screen Resolution] " + e.Message);
        }
    }

    static void Sample()
    {
        var cam = Camera.main;
        string scene = SceneManager.GetActiveScene().name;

        if (cam != null && cam.orthographic)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            float screenPerUnit = TargetScreenHeight / (2f * cam.orthographicSize);
            foreach (var r in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.sprite == null || !r.gameObject.activeInHierarchy)
                    continue;
                if (!GeometryUtility.TestPlanesAABB(planes, r.bounds))
                    continue;
                var info = GetInfo(r.sprite);
                if (info == null)
                    continue;
                float texelsPerLocalUnit = info.Ppu * (info.SrcH > 0 ? (float)info.ImpH / info.SrcH : 1f);
                float scaleY = Mathf.Abs(r.transform.lossyScale.y);
                if (scaleY < 1e-5f || texelsPerLocalUnit <= 0)
                    continue;
                Record(info.Path, screenPerUnit * scaleY, scene, r.name);
            }
        }
    }

    static void Record(string path, float need, string scene, string example)
    {
        if (!stats.TryGetValue(path, out var s))
            stats[path] = s = new Stat { Example = example };
        s.Samples++;
        s.Min = Math.Min(s.Min, need);
        s.Max = Math.Max(s.Max, need);
        s.Scenes.Add(scene);
    }

    static Info GetInfo(Sprite sprite)
    {
        if (infoCache.TryGetValue(sprite, out var cached))
            return cached;
        Info info = null;
        string path = AssetDatabase.GetAssetPath(sprite);
        if (!string.IsNullOrEmpty(path) && path.StartsWith("Assets/", StringComparison.Ordinal) && AssetImporter.GetAtPath(path) is TextureImporter importer)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null)
            {
                importer.GetSourceTextureWidthAndHeight(out int sw, out int sh);
                var standalone = importer.GetPlatformTextureSettings("Standalone");
                info = new Info
                {
                    Path = path,
                    Ppu = importer.spritePixelsPerUnit,
                    SrcW = sw,
                    SrcH = sh,
                    ImpW = tex.width,
                    ImpH = tex.height,
                    MaxSize = standalone.overridden ? standalone.maxTextureSize : importer.maxTextureSize
                };
            }
        }
        infoCache[sprite] = info;
        return info;
    }

    static string Dir()
    {
        string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "TextureAudit");
        Directory.CreateDirectory(dir);
        return dir;
    }

    static string CumulativePath() => Path.Combine(Dir(), "ScreenResolution_Recorded.csv");

    static Dictionary<string, (int samples, float min, float max, string scenes, string example)> Load()
    {
        var map = new Dictionary<string, (int, float, float, string, string)>();
        string file = CumulativePath();
        if (!File.Exists(file))
            return map;
        foreach (var line in File.ReadAllLines(file).Skip(1))
        {
            var f = SplitCsv(line);
            if (f.Count < 6)
                continue;
            map[f[0]] = (int.Parse(f[1], Inv), float.Parse(f[2], Inv), float.Parse(f[3], Inv), f[4], f[5]);
        }
        return map;
    }

    static void Merge()
    {
        var map = Load();
        foreach (var kv in stats)
        {
            var s = kv.Value;
            if (map.TryGetValue(kv.Key, out var old))
            {
                var scenes = new HashSet<string>(old.scenes.Split('|').Where(x => x.Length > 0));
                scenes.UnionWith(s.Scenes);
                map[kv.Key] = (old.samples + s.Samples, Math.Min(old.min, s.Min), Math.Max(old.max, s.Max), string.Join("|", scenes), old.example);
            }
            else
            {
                map[kv.Key] = (s.Samples, s.Min, s.Max, string.Join("|", s.Scenes), s.Example);
            }
        }
        Save(map);
        Debug.Log($"[Screen Resolution] Recorded {stats.Count} textures this session, {map.Count} total. File: {CumulativePath()}");
    }

    static void Save(Dictionary<string, (int samples, float min, float max, string scenes, string example)> map)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Path,Samples,MinNeed,MaxNeed,Scenes,Example");
        foreach (var kv in map.OrderByDescending(k => k.Value.max))
            sb.AppendLine(string.Join(",", Csv(kv.Key), kv.Value.samples.ToString(Inv), kv.Value.min.ToString("0.000", Inv), kv.Value.max.ToString("0.000", Inv), Csv(kv.Value.scenes), Csv(kv.Value.example)));
        File.WriteAllText(CumulativePath(), sb.ToString(), Encoding.UTF8);
    }

    static void ApplyRecordings(bool apply)
    {
        var map = Load();
        if (map.Count == 0)
        {
            EditorUtility.DisplayDialog("Screen Resolution", "No recordings yet. Turn on Record While Playing and play through the game first.", "OK");
            return;
        }

        var rows = new List<string>();
        var work = new List<(string path, int newMax)>();
        long before = 0, after = 0;

        foreach (var kv in map)
        {
            string path = kv.Key;
            if (Skip.Any(x => path.StartsWith(x, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                continue;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
                continue;
            importer.GetSourceTextureWidthAndHeight(out int sw, out int sh);
            int imp = Math.Max(tex.width, tex.height);
            int src = Math.Max(sw, sh);
            float density = importer.spritePixelsPerUnit * (sh > 0 ? (float)tex.height / sh : 1f);
            if (density <= 0)
                continue;
            float maxScale = kv.Value.max / density;
            int wanted = Mathf.CeilToInt(imp * maxScale);
            int newMax = imp;
            string action = "Keep";

            if (maxScale > ImplausibleScale)
            {
                action = $"Skipped, {maxScale:0.0}x is a stretched fill or UI";
            }
            else if (maxScale > StretchLimit)
            {
                if (imp >= src)
                {
                    action = $"Stretched {maxScale:0.00}x, source art is the limit";
                }
                else
                {
                    int target = Mathf.NextPowerOfTwo(Math.Min(src, wanted));
                    if (target > MaxRaise)
                    {
                        newMax = Math.Max(imp, MaxRaise);
                        action = newMax > imp ? $"Raise to {MaxRaise} (needs {target}, re-export smaller frames or use video)" : $"Needs {target}, above {MaxRaise}: re-export smaller frames or use video";
                    }
                    else
                    {
                        newMax = target;
                        action = newMax > imp ? $"Raise to {newMax}" : "Keep";
                    }
                }
            }
            else if (maxScale < ShrinkLimit && kv.Value.samples >= MinSamplesToLower)
            {
                newMax = Math.Max(256, Mathf.NextPowerOfTwo(wanted));
                action = newMax < imp ? $"Lower to {newMax}" : "Keep";
            }

            float k = newMax >= src ? (float)src / imp : (float)newMax / imp;
            if (newMax == imp) k = 1f;
            long cur = (long)tex.width * tex.height;
            long next = (long)(tex.width * k) * (long)(tex.height * k);
            before += cur;
            after += next;
            rows.Add(string.Join(",", Csv(path), kv.Value.samples.ToString(Inv), (kv.Value.min / density).ToString("0.00", Inv), maxScale.ToString("0.00", Inv),
                tex.width.ToString(Inv), tex.height.ToString(Inv), sw.ToString(Inv), sh.ToString(Inv), Csv(action),
                (cur / 1048576.0).ToString("0.0", Inv), (next / 1048576.0).ToString("0.0", Inv), Csv(kv.Value.scenes)));
            if (newMax != imp)
                work.Add((path, newMax));
        }

        string label = apply ? "ResizeApply" : "ResizeDryRun";
        var sb = new StringBuilder();
        sb.AppendLine("Path,Samples,MinScale,MaxScale,ImpW,ImpH,SrcW,SrcH,Action,MBNow,MBAfter,Scenes");
        foreach (var r in rows)
            sb.AppendLine(r);
        string file = Path.Combine(Dir(), $"ScreenResolution_{label}_{DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv)}.csv");
        File.WriteAllText(file, sb.ToString(), Encoding.UTF8);

        if (apply && work.Count > 0)
        {
            if (!EditorUtility.DisplayDialog("Screen Resolution",
                    $"{work.Count} textures change Max Size so they draw at about 1:1 on a {TargetScreenHeight}p screen.\nEstimated {before / 1048576.0:0} MB -> {after / 1048576.0:0} MB (compressed, 1 byte per pixel).",
                    "Apply", "Cancel"))
                return;
            try
            {
                for (int i = 0; i < work.Count; i += Batch)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Screen Resolution", $"{i}/{work.Count}", (float)i / work.Count))
                        break;
                    AssetDatabase.StartAssetEditing();
                    try
                    {
                        foreach (var (path, newMax) in work.Skip(i).Take(Batch))
                        {
                            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                            importer.maxTextureSize = newMax;
                            var def = importer.GetDefaultPlatformTextureSettings();
                            def.maxTextureSize = newMax;
                            importer.SetPlatformTextureSettings(def);
                            var standalone = importer.GetPlatformTextureSettings("Standalone");
                            if (standalone.overridden)
                            {
                                standalone.maxTextureSize = newMax;
                                importer.SetPlatformTextureSettings(standalone);
                            }
                            importer.SaveAndReimport();
                        }
                    }
                    finally
                    {
                        AssetDatabase.StopAssetEditing();
                    }
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        Debug.Log($"[Screen Resolution] {label}: {work.Count} changes, {before / 1048576.0:0} MB -> {after / 1048576.0:0} MB. Report: {file}");
        EditorUtility.RevealInFinder(file);
    }

    static List<string> SplitCsv(string line)
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else sb.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { result.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        result.Add(sb.ToString());
        return result;
    }

    static string Csv(string s) => string.IsNullOrEmpty(s) ? "" : s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
