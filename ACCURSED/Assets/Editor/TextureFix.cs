using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

public static class TextureFix
{
    const string Root = "Tools/Texture Pipeline/2 Compression/";
    const string ToggleMenu = Root + "Option - Also Compress Uncompressed";
    const string PrefKey = "TextureFix.CompressUncompressed";
    const string PointMenu = Root + "Option - Include Point Filter";
    const string PointPrefKey = "TextureFix.IncludePoint";
    const int MaxLoadable = 16384;
    const int MaxAttempts = 4;
    const int UnloadEvery = 10;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    enum Action { None, Pad, PadCompress, Compress, Skip }

    class Plan
    {
        public string Path;
        public string Mode;
        public string Filter;
        public int SrcW, SrcH, ImpW, ImpH, MaxSize;
        public bool Mips;
        public Action Action;
        public string Note = "";
        public List<Vector2Int> Candidates = new List<Vector2Int>();
        public long CurrentBytes;
        public string Status = "";
        public int FinalW, FinalH;
        public string FinalFormat = "";

        public Vector2Int Pad => Candidates.Count > 0 ? Candidates[0] : Vector2Int.zero;
        public bool Pads => Action == Action.Pad || Action == Action.PadCompress;
        public bool Compresses => Action == Action.Compress || Action == Action.PadCompress;
    }

    [MenuItem(Root + "Pad To 4 - Dry Run", false, 1)]
    static void DryRunBuild()
    {
        var plans = PlanAll(BuildPaths());
        Report(plans, "DryRun", false);
    }

    [MenuItem(Root + "Pad To 4 - Apply To Selection", false, 2)]
    static void ApplySelection() => Apply(SelectionPaths(), "ApplySelection");

    [MenuItem(Root + "Pad To 4 - Apply To All", false, 3)]
    static void ApplyBuild() => Apply(BuildPaths(), "Apply");

    [MenuItem(ToggleMenu, false, 20)]
    static void ToggleCompress() => EditorPrefs.SetBool(PrefKey, !EditorPrefs.GetBool(PrefKey, false));

    [MenuItem(ToggleMenu, true)]
    static bool ToggleCompressValidate()
    {
        Menu.SetChecked(ToggleMenu, EditorPrefs.GetBool(PrefKey, false));
        return true;
    }

    [MenuItem(PointMenu, false, 21)]
    static void TogglePoint() => EditorPrefs.SetBool(PointPrefKey, !EditorPrefs.GetBool(PointPrefKey, false));

    [MenuItem(PointMenu, true)]
    static bool TogglePointValidate()
    {
        Menu.SetChecked(PointMenu, EditorPrefs.GetBool(PointPrefKey, false));
        return true;
    }

    [MenuItem("Tools/Texture Pipeline/3 Atlases/Compress Atlas Pages", false, 4)]
    static void CompressAtlases()
    {
        var paths = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) && p.EndsWith(".spriteatlasv2", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var changed = new List<string>();

        foreach (var path in paths)
        {
            if (!(AssetImporter.GetAtPath(path) is SpriteAtlasImporter importer))
                continue;

            bool dirty = false;
            var main = importer.GetPlatformSettings("DefaultTexturePlatform");
            if (main != null && main.textureCompression == TextureImporterCompression.Uncompressed)
            {
                main.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformSettings(main);
                dirty = true;
            }

            var standalone = importer.GetPlatformSettings("Standalone");
            if (standalone != null && standalone.overridden)
            {
                bool raw = standalone.format == TextureImporterFormat.Automatic
                    ? standalone.textureCompression == TextureImporterCompression.Uncompressed
                    : !IsCompressedImporterFormat(standalone.format);
                if (raw)
                {
                    standalone.format = TextureImporterFormat.Automatic;
                    standalone.textureCompression = TextureImporterCompression.Compressed;
                    importer.SetPlatformSettings(standalone);
                    dirty = true;
                }
            }

            if (!dirty)
                continue;
            importer.SaveAndReimport();
            changed.Add(path);
        }

        string list = changed.Count == 0 ? "All sprite atlases were already compressed." : string.Join("\n", changed);
        Debug.Log($"[TextureFix] Atlases compressed: {changed.Count}\n{list}");
        EditorUtility.DisplayDialog("Compress Sprite Atlases", $"{changed.Count} atlas(es) switched to Compressed.\n\n{list}", "OK");
    }

    [MenuItem(Root + "Tilesets - Uncompress Off-Grid - Dry Run", false, 10)]
    static void TilesDryRun() => TilesOffGrid(false);

    [MenuItem(Root + "Tilesets - Uncompress Off-Grid - Apply", false, 11)]
    static void TilesApply() => TilesOffGrid(true);

    [MenuItem(Root + "Selection - Set Uncompressed", false, 40)]
    static void SelectionUncompressed() => SetSelection(TextureImporterCompression.Uncompressed);

    [MenuItem(Root + "Selection - Set High Quality (BC7)", false, 41)]
    static void SelectionHighQuality() => SetSelection(TextureImporterCompression.CompressedHQ);

    static void TilesOffGrid(bool apply)
    {
        var inBuild = TextureAudit.CollectBuildDependencies(out _, out _);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var found = new List<(string path, string note, long bytes, long raw)>();

        foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Tilesets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
        {
            if (!inBuild.Contains(path))
                continue;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Multiple)
                continue;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null || !GraphicsFormatUtility.IsCompressedFormat(tex.graphicsFormat))
                continue;
            importer.GetSourceTextureWidthAndHeight(out int srcW, out _);
            string note = SliceAlignmentNote(importer, factory, srcW, tex.width);
            if (!note.Contains("off 4 px grid"))
                continue;
            found.Add((path, note, MipChainBytes(tex.width, tex.height, tex.graphicsFormat, tex.mipmapCount), (long)tex.width * tex.height * 4));
        }

        var sb = new StringBuilder();
        sb.AppendLine("Path,Slices,CurrentMB,UncompressedMB");
        foreach (var f in found)
            sb.AppendLine(string.Join(",", Csv(f.path), Csv(f.note), MB(f.bytes), MB(f.raw)));
        string file = System.IO.Path.Combine(ProjectRoot(), "Logs", "TextureAudit", $"TilesetsOffGrid_{(apply ? "Apply" : "DryRun")}_{DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv)}.csv");
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
        File.WriteAllText(file, sb.ToString(), Encoding.UTF8);

        if (apply && found.Count > 0)
        {
            if (!EditorUtility.DisplayDialog("Tilesets",
                    $"{found.Count} compressed tilesets have tile edges that cross the 4x4 compression blocks, which bleeds colour between neighbouring tiles.\n\nSet them to Uncompressed: {MB(found.Sum(f => f.bytes))} MB -> {MB(found.Sum(f => f.raw))} MB.",
                    "Apply", "Cancel"))
                return;
            Batch(found.Select(f => f.path).ToList(), importer => importer.textureCompression = TextureImporterCompression.Uncompressed);
        }

        Debug.Log($"[Tilesets] {found.Count} off-grid compressed tilesets. Report: {file}");
        EditorUtility.RevealInFinder(file);
    }

    static void SetSelection(TextureImporterCompression compression)
    {
        var paths = SelectionPaths();
        if (paths.Count == 0)
        {
            EditorUtility.DisplayDialog("Selection", "Select one or more textures in the Project window first.", "OK");
            return;
        }
        Batch(paths, importer => importer.textureCompression = compression);
        Debug.Log($"[Selection] {paths.Count} textures set to {compression}");
    }

    static void Batch(List<string> paths, System.Action<TextureImporter> change)
    {
        try
        {
            for (int i = 0; i < paths.Count; i += 6)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Texture Pipeline", $"{i}/{paths.Count}", (float)i / paths.Count))
                    break;
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var path in paths.Skip(i).Take(6))
                    {
                        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                            continue;
                        change(importer);
                        var standalone = importer.GetPlatformTextureSettings("Standalone");
                        if (standalone.overridden)
                        {
                            standalone.overridden = false;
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

    static List<string> BuildPaths()
    {
        var inBuild = TextureAudit.CollectBuildDependencies(out _, out _);
        return AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(inBuild.Contains)
            .Distinct()
            .ToList();
    }

    static List<string> SelectionPaths() =>
        Selection.objects.OfType<Texture2D>()
            .Select(AssetDatabase.GetAssetPath)
            .Where(p => !string.IsNullOrEmpty(p))
            .Distinct()
            .ToList();

    static List<Plan> PlanAll(List<string> paths)
    {
        var plans = new List<Plan>();
        bool compressUncompressed = EditorPrefs.GetBool(PrefKey, false);
        atlasMembers = null;
        bool includePoint = EditorPrefs.GetBool(PointPrefKey, false);
        var factory = new SpriteDataProviderFactories();
        factory.Init();

        try
        {
            for (int i = 0; i < paths.Count; i++)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Texture Fix", $"Planning {i + 1}/{paths.Count}  {paths[i]}", (float)i / paths.Count))
                    break;
                var plan = PlanOne(paths[i], factory, compressUncompressed, includePoint);
                if (plan != null && plan.Action != Action.None)
                    plans.Add(plan);
                if (i % 5 == 0)
                {
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        return plans;
    }

    static HashSet<string> atlasMembers;

    static bool KeepUncompressed(string path)
    {
        if (path.Contains("/MAINMENU/Split/"))
            return true;
        if (atlasMembers == null)
        {
            atlasMembers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var guid in AssetDatabase.FindAssets("t:SpriteAtlas"))
                foreach (var dep in AssetDatabase.GetDependencies(AssetDatabase.GUIDToAssetPath(guid), false))
                    atlasMembers.Add(dep);
        }
        return atlasMembers.Contains(path);
    }

    static Plan PlanOne(string path, SpriteDataProviderFactories factory, bool compressUncompressed, bool includePoint)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            return null;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null)
            return null;

        importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
        var standalone = importer.GetPlatformTextureSettings("Standalone");

        var plan = new Plan
        {
            Path = path,
            Mode = importer.textureType == TextureImporterType.Sprite ? importer.spriteImportMode.ToString() : importer.textureType.ToString(),
            Filter = importer.filterMode.ToString(),
            SrcW = srcW,
            SrcH = srcH,
            ImpW = tex.width,
            ImpH = tex.height,
            MaxSize = standalone.overridden ? standalone.maxTextureSize : importer.maxTextureSize,
            Mips = importer.mipmapEnabled,
            CurrentBytes = MipChainBytes(tex.width, tex.height, tex.graphicsFormat, tex.mipmapCount)
        };

        bool intends = standalone.overridden
            ? standalone.format == TextureImporterFormat.Automatic
                ? standalone.textureCompression != TextureImporterCompression.Uncompressed
                : IsCompressedImporterFormat(standalone.format)
            : importer.textureCompression != TextureImporterCompression.Uncompressed;

        bool isUncompressedSetting = !standalone.overridden && importer.textureCompression == TextureImporterCompression.Uncompressed;
        bool switchCompression = false;

        if (isUncompressedSetting)
        {
            if (!compressUncompressed || KeepUncompressed(path))
                return null;
            if (importer.filterMode == FilterMode.Point && !includePoint)
            {
                plan.Action = Action.Skip;
                plan.Note = "Uncompressed point filter, left as is";
                return plan;
            }
            switchCompression = true;
            plan.Note = SliceAlignmentNote(importer, factory, srcW, tex.width);
        }
        else if (!intends)
        {
            return null;
        }

        bool needsPad = tex.width % 4 != 0 || tex.height % 4 != 0;
        if (!needsPad)
        {
            if (!switchCompression)
                return null;
            plan.Action = Action.Compress;
            return plan;
        }

        string reason = PadBlocker(path, importer, srcW, srcH, factory);
        if (reason != null)
        {
            plan.Action = Action.Skip;
            plan.Note = reason;
            return plan;
        }

        plan.Candidates = PadCandidates(srcW, srcH, plan.MaxSize);
        if (plan.Candidates.Count == 0)
        {
            plan.Action = Action.Skip;
            plan.Note = "No padding found within 63 px";
            return plan;
        }

        plan.Action = switchCompression ? Action.PadCompress : Action.Pad;
        return plan;
    }

    static string PadBlocker(string path, TextureImporter importer, int srcW, int srcH, SpriteDataProviderFactories factory)
    {
        if (importer.textureType != TextureImporterType.Sprite)
            return "Not a sprite, padding would shift UVs";
        if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            return "Not a PNG";
        if (srcW > MaxLoadable || srcH > MaxLoadable)
            return $"Source larger than {MaxLoadable}, needs manual resize";

        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dp == null)
            return "No sprite data provider";
        dp.InitSpriteEditorDataProvider();

        var secondary = dp.GetDataProvider<ISecondaryTextureDataProvider>();
        if (secondary != null && secondary.textures != null && secondary.textures.Length > 0)
            return "Has secondary textures (normal or mask maps)";

        if (importer.spriteImportMode != SpriteImportMode.Single)
            return null;

        var rects = dp.GetSpriteRects();
        if (rects == null || rects.Length == 0)
            return null;
        var id = rects[0].spriteID;

        var outline = dp.GetDataProvider<ISpriteOutlineDataProvider>();
        if (outline != null && outline.GetOutlines(id)?.Count > 0)
            return "Single sprite with custom outline";
        var physics = dp.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
        if (physics != null && physics.GetOutlines(id)?.Count > 0)
            return "Single sprite with custom physics shape";
        var mesh = dp.GetDataProvider<ISpriteMeshDataProvider>();
        if (mesh != null && mesh.GetVertices(id)?.Length > 0)
            return "Single sprite with skinning mesh";
        var bones = dp.GetDataProvider<ISpriteBoneDataProvider>();
        if (bones != null && bones.GetBones(id)?.Count > 0)
            return "Single sprite with bones";

        return null;
    }

    static string SliceAlignmentNote(TextureImporter importer, SpriteDataProviderFactories factory, int srcW, int impW)
    {
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Multiple)
            return "";
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dp == null)
            return "";
        dp.InitSpriteEditorDataProvider();
        var rects = dp.GetSpriteRects();
        if (rects == null || rects.Length == 0)
            return "";

        double scale = srcW > 0 ? (double)impW / srcW : 1.0;
        int off = 0;
        foreach (var r in rects)
        {
            var rc = r.rect;
            if (!OnGrid(rc.x * scale) || !OnGrid(rc.y * scale) || !OnGrid(rc.width * scale) || !OnGrid(rc.height * scale))
                off++;
        }
        return off == 0 ? "Slices on 4 px grid" : $"{off}/{rects.Length} slices off 4 px grid, check edges for bleed";
    }

    static bool OnGrid(double v)
    {
        double r = Math.Round(v);
        return Math.Abs(v - r) < 0.01 && ((long)r) % 4 == 0;
    }

    static List<Vector2Int> PadCandidates(int w, int h, int maxSize)
    {
        var result = new List<Vector2Int>();
        for (int total = 0; total <= 126 && result.Count < MaxAttempts; total++)
        {
            for (int pw = Math.Max(0, total - 63); pw <= Math.Min(total, 63) && result.Count < MaxAttempts; pw++)
            {
                int ph = total - pw;
                var imp = PredictImported(w + pw, h + ph, maxSize);
                if (imp.x % 4 == 0 && imp.y % 4 == 0)
                    result.Add(new Vector2Int(pw, ph));
            }
        }
        return result;
    }

    static Vector2Int PredictImported(int w, int h, int maxSize)
    {
        int big = Math.Max(w, h);
        if (big <= maxSize)
            return new Vector2Int(w, h);
        double s = (double)maxSize / big;
        int sw = w >= h ? maxSize : (int)Math.Round(w * s, MidpointRounding.AwayFromZero);
        int sh = h >= w ? maxSize : (int)Math.Round(h * s, MidpointRounding.AwayFromZero);
        return new Vector2Int(Math.Max(1, sw), Math.Max(1, sh));
    }

    static void Apply(List<string> paths, string label)
    {
        var plans = PlanAll(paths);
        var work = plans.Where(p => p.Action == Action.Pad || p.Action == Action.PadCompress || p.Action == Action.Compress).ToList();

        if (work.Count == 0)
        {
            EditorUtility.DisplayDialog("Texture Fix", "Nothing to fix.", "OK");
            Report(plans, label, true);
            return;
        }

        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv);
        string backupRoot = System.IO.Path.Combine(ProjectRoot(), "Logs", "TextureFixBackup", stamp);
        int pads = work.Count(p => p.Pads);

        if (!EditorUtility.DisplayDialog("Texture Fix",
                $"{work.Count} textures will be changed.\n{pads} PNGs will be rewritten with transparent padding on the right and top.\n\nOriginals and .meta files are backed up to:\nLogs/TextureFixBackup/{stamp}",
                "Apply", "Cancel"))
            return;

        var factory = new SpriteDataProviderFactories();
        factory.Init();

        try
        {
            for (int i = 0; i < work.Count; i++)
            {
                var plan = work[i];
                if (EditorUtility.DisplayCancelableProgressBar("Texture Fix", $"{i + 1}/{work.Count}  {plan.Path}", (float)i / work.Count))
                {
                    foreach (var rest in work.Skip(i))
                        rest.Status = "Cancelled";
                    break;
                }

                try
                {
                    Backup(plan.Path, backupRoot);
                    ApplyOne(plan);
                }
                catch (Exception e)
                {
                    plan.Status = "Error: " + e.Message;
                    Debug.LogError($"[TextureFix] {plan.Path}: {e}");
                }

                EditorUtility.UnloadUnusedAssetsImmediate();
                GC.Collect();
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            EditorUtility.UnloadUnusedAssetsImmediate();
        }

        Report(plans, label, true);
    }

    static void ApplyOne(Plan plan)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(plan.Path);
        var original = new TextureImporterSettings();
        importer.ReadTextureSettings(original);
        var originalCompression = importer.textureCompression;
        byte[] originalPng = plan.Pads ? File.ReadAllBytes(plan.Path) : null;

        if (!plan.Pads)
        {
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            Verify(plan);
            return;
        }

        foreach (var pad in plan.Candidates)
        {
            WritePadded(originalPng, plan.Path, pad.x, pad.y);

            var settings = new TextureImporterSettings();
            original.CopyTo(settings);
            if (importer.spriteImportMode == SpriteImportMode.Single)
                AdjustSingle(settings, plan.SrcW, plan.SrcH, pad.x, pad.y);
            importer.SetTextureSettings(settings);
            if (plan.Compresses)
                importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();

            if (Verify(plan))
            {
                plan.Note = (string.IsNullOrEmpty(plan.Note) ? "" : plan.Note + "; ") + $"Padded {pad.x} right, {pad.y} top";
                return;
            }
        }

        File.WriteAllBytes(plan.Path, originalPng);
        importer.SetTextureSettings(original);
        importer.textureCompression = originalCompression;
        importer.SaveAndReimport();
        plan.Status = "Failed, restored";
    }

    static bool Verify(Plan plan)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(plan.Path);
        plan.FinalW = tex.width;
        plan.FinalH = tex.height;
        plan.FinalFormat = tex.graphicsFormat.ToString();
        bool ok = tex.width % 4 == 0 && tex.height % 4 == 0 && GraphicsFormatUtility.IsCompressedFormat(tex.graphicsFormat);
        plan.Status = ok ? "OK" : "Not compressed after import";
        return ok;
    }

    static void AdjustSingle(TextureImporterSettings settings, int w, int h, int padW, int padH)
    {
        Vector2 pivot = AlignmentPivot((SpriteAlignment)settings.spriteAlignment, settings.spritePivot);
        int nw = w + padW;
        int nh = h + padH;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(pivot.x * w / nw, pivot.y * h / nh);

        var border = settings.spriteBorder;
        if (border != Vector4.zero)
            settings.spriteBorder = new Vector4(border.x, border.y, border.z + padW, border.w + padH);
    }

    static Vector2 AlignmentPivot(SpriteAlignment alignment, Vector2 custom)
    {
        switch (alignment)
        {
            case SpriteAlignment.Center: return new Vector2(0.5f, 0.5f);
            case SpriteAlignment.TopLeft: return new Vector2(0f, 1f);
            case SpriteAlignment.TopCenter: return new Vector2(0.5f, 1f);
            case SpriteAlignment.TopRight: return new Vector2(1f, 1f);
            case SpriteAlignment.LeftCenter: return new Vector2(0f, 0.5f);
            case SpriteAlignment.RightCenter: return new Vector2(1f, 0.5f);
            case SpriteAlignment.BottomLeft: return new Vector2(0f, 0f);
            case SpriteAlignment.BottomCenter: return new Vector2(0.5f, 0f);
            case SpriteAlignment.BottomRight: return new Vector2(1f, 0f);
            default: return custom;
        }
    }

    static void WritePadded(byte[] png, string path, int padW, int padH)
    {
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Texture2D converted = null;
        Texture2D dst = null;

        try
        {
            if (!src.LoadImage(png, false))
                throw new Exception("Could not decode PNG");

            if (src.format != TextureFormat.RGBA32)
            {
                converted = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                converted.SetPixels32(src.GetPixels32());
                UnityEngine.Object.DestroyImmediate(src);
                src = converted;
                converted = null;
            }

            int sw = src.width;
            int sh = src.height;
            int nw = sw + padW;
            int nh = sh + padH;
            int srcStride = sw * 4;
            int dstStride = nw * 4;

            dst = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
            var from = src.GetRawTextureData<byte>();
            var to = dst.GetRawTextureData<byte>();
            var zeros = new byte[dstStride];

            for (int y = 0; y < nh; y++)
            {
                if (y < sh)
                {
                    NativeArray<byte>.Copy(from, y * srcStride, to, y * dstStride, srcStride);
                    if (padW > 0)
                        NativeArray<byte>.Copy(zeros, 0, to, y * dstStride + srcStride, padW * 4);
                }
                else
                {
                    NativeArray<byte>.Copy(zeros, 0, to, y * dstStride, dstStride);
                }
            }

            File.WriteAllBytes(path, dst.EncodeToPNG());
        }
        finally
        {
            if (src != null) UnityEngine.Object.DestroyImmediate(src);
            if (converted != null) UnityEngine.Object.DestroyImmediate(converted);
            if (dst != null) UnityEngine.Object.DestroyImmediate(dst);
        }
    }

    static void Backup(string assetPath, string backupRoot)
    {
        string full = System.IO.Path.Combine(ProjectRoot(), assetPath);
        string target = System.IO.Path.Combine(backupRoot, assetPath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target));
        File.Copy(full, target, true);
        if (File.Exists(full + ".meta"))
            File.Copy(full + ".meta", target + ".meta", true);
    }

    static void Report(List<Plan> plans, string label, bool applied)
    {
        string dir = System.IO.Path.Combine(ProjectRoot(), "Logs", "TextureAudit");
        Directory.CreateDirectory(dir);
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv);
        string csvPath = System.IO.Path.Combine(dir, $"TextureFix_{label}_{stamp}.csv");
        string summaryPath = System.IO.Path.Combine(dir, $"TextureFix_{label}_{stamp}_summary.txt");

        var sb = new StringBuilder();
        sb.AppendLine("Path,Mode,Filter,SrcW,SrcH,ImpW,ImpH,MaxSize,Action,Note,PadRight,PadTop,NewSrcW,NewSrcH,PredImpW,PredImpH,CurrentMB,AfterMB,Status,FinalW,FinalH,FinalFormat");
        foreach (var p in plans.OrderByDescending(p => p.CurrentBytes))
        {
            var pad = p.Pads ? p.Pad : Vector2Int.zero;
            var pred = p.Pads ? PredictImported(p.SrcW + pad.x, p.SrcH + pad.y, p.MaxSize) : new Vector2Int(p.ImpW, p.ImpH);
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(p.Path), p.Mode, p.Filter, I(p.SrcW), I(p.SrcH), I(p.ImpW), I(p.ImpH), I(p.MaxSize),
                p.Action.ToString(), Csv(p.Note), I(pad.x), I(pad.y), I(p.SrcW + pad.x), I(p.SrcH + pad.y),
                I(pred.x), I(pred.y), MB(p.CurrentBytes), MB(AfterBytes(p, pred)),
                Csv(p.Status), p.FinalW > 0 ? I(p.FinalW) : "", p.FinalH > 0 ? I(p.FinalH) : "", p.FinalFormat
            }));
        }
        File.WriteAllText(csvPath, sb.ToString(), Encoding.UTF8);

        var s = new StringBuilder();
        s.AppendLine($"Texture Fix {label} {stamp}");
        s.AppendLine($"Compress uncompressed: {(EditorPrefs.GetBool(PrefKey, false) ? "on" : "off")}  Include Point filter: {(EditorPrefs.GetBool(PointPrefKey, false) ? "on" : "off")}");
        s.AppendLine();
        s.AppendLine("By action (count, current MB -> after MB)");
        foreach (var g in plans.GroupBy(p => p.Action).OrderBy(g => g.Key))
        {
            long cur = g.Sum(p => p.CurrentBytes);
            long after = g.Sum(p => p.Action == Action.Skip ? p.CurrentBytes : AfterBytes(p, p.Pads ? PredictImported(p.SrcW + p.Pad.x, p.SrcH + p.Pad.y, p.MaxSize) : new Vector2Int(p.ImpW, p.ImpH)));
            s.AppendLine($"  {g.Key,-12}{g.Count(),6}{MB(cur),10} -> {MB(after),10}");
        }
        s.AppendLine();
        s.AppendLine("Skipped, by reason (count, current MB)");
        foreach (var g in plans.Where(p => p.Action == Action.Skip).GroupBy(p => p.Note).OrderByDescending(g => g.Sum(p => p.CurrentBytes)))
            s.AppendLine($"  {g.Count(),5}{MB(g.Sum(p => p.CurrentBytes)),10}  {g.Key}");

        if (applied)
        {
            s.AppendLine();
            s.AppendLine("Results");
            foreach (var g in plans.Where(p => p.Action != Action.Skip).GroupBy(p => string.IsNullOrEmpty(p.Status) ? "Not run" : p.Status.StartsWith("Error") ? "Error" : p.Status))
                s.AppendLine($"  {g.Count(),5}  {g.Key}");
            foreach (var p in plans.Where(p => p.Status.StartsWith("Error") || p.Status.StartsWith("Failed") || p.Status.StartsWith("Not compressed")))
                s.AppendLine($"    {p.Status}  {p.Path}");
        }

        File.WriteAllText(summaryPath, s.ToString(), Encoding.UTF8);
        Debug.Log($"[TextureFix] {label}: {plans.Count} textures listed, report at {csvPath}");
        EditorUtility.RevealInFinder(csvPath);
    }

    static long AfterBytes(Plan p, Vector2Int dims)
    {
        if (p.Action == Action.Skip)
            return p.CurrentBytes;
        long bytes = (long)dims.x * dims.y;
        return p.Mips ? bytes * 4 / 3 : bytes;
    }

    static long MipChainBytes(int width, int height, GraphicsFormat format, int mips)
    {
        long total = 0;
        for (int i = 0; i < Math.Max(1, mips); i++)
            total += GraphicsFormatUtility.ComputeMipmapSize(Math.Max(1, width >> i), Math.Max(1, height >> i), format);
        return total;
    }

    static bool IsCompressedImporterFormat(TextureImporterFormat format)
    {
        string name = format.ToString();
        return name.Contains("DXT") || name.Contains("BC") || name.Contains("ASTC") || name.Contains("ETC") || name.Contains("PVRTC") || name.Contains("Crunched");
    }

    static string ProjectRoot() => Directory.GetParent(Application.dataPath).FullName;
    static string I(int v) => v.ToString(Inv);
    static string MB(long bytes) => (bytes / 1048576.0).ToString("0.0", Inv);
    static string Csv(string s) => string.IsNullOrEmpty(s) ? "" : s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
