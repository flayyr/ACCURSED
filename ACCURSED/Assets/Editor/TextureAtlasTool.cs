using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Collections;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.U2D;

public static class TextureAtlasTool
{
    const string Root = "Tools/Texture Pipeline/";
    const string AtlasFolder = "Assets/Atlases";
    const string Marker = "TextureAtlasTool";
    const float MinTransparentPct = 50f;
    const long MinSavingBytes = 4L * 1024 * 1024;
    const int PageSize = 8192;
    const int Padding = 4;
    const double PackEfficiency = 0.8;
    const double MaxGainRatio = 0.75;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly Regex GuidPattern = new Regex(@"guid: ([0-9a-f]{32})", RegexOptions.Compiled);
    static readonly string[] ExcludedPrefixes = { "Assets/Tilesets/", "Assets/Sprites/UI/", "Assets/Feel/", "Assets/TextMesh Pro/", "Assets/Plugins/", "Assets/Atlases/", "Assets/Sprites/World/" };

    class Item
    {
        public string Path;
        public string Group;
        public FilterMode Filter;
        public int SpriteCount;
        public int SrcW, SrcH, ImpW, ImpH;
        public long CurrentBytes;
        public long ContentPixels;
        public float TransparentPct = -1f;
        public string Note = "";
        public bool Eligible;
    }

    class Group
    {
        public string Folder;
        public string AtlasPath;
        public List<Item> Items = new List<Item>();
        public long Current;
        public long Estimate;
        public int Pages;
        public bool Eligible;
        public string Note = "";
        public string Result = "";
    }

    [MenuItem(Root + "3 Atlases/Dry Run", false, 1)]
    static void DryRun()
    {
        var groups = Plan();
        if (groups == null)
            return;
        Report(groups, "AtlasDryRun");
    }

    [MenuItem(Root + "3 Atlases/Create Atlases", false, 2)]
    static void Apply()
    {
        var groups = Plan();
        if (groups == null)
            return;
        var work = groups.Where(g => g.Eligible).ToList();
        if (work.Count == 0)
        {
            EditorUtility.DisplayDialog("Atlases", "No folders qualify for atlasing.", "OK");
            Report(groups, "AtlasApply");
            return;
        }

        long cur = work.Sum(g => g.Current);
        long est = work.Sum(g => g.Estimate);
        if (!EditorUtility.DisplayDialog("Atlases",
                $"{work.Count} sprite atlases will be created in {AtlasFolder}, packing {work.Sum(g => g.Items.Count(i => i.Eligible))} textures.\n\nEstimated {MB(cur)} MB -> {MB(est)} MB.\n\nNo sprite or PNG is changed. Tools > Texture Audit > Atlases > Remove Generated Atlases undoes this.",
                "Create", "Cancel"))
            return;

        if (!AssetDatabase.IsValidFolder(AtlasFolder))
            AssetDatabase.CreateFolder("Assets", "Atlases");

        try
        {
            for (int i = 0; i < work.Count; i++)
            {
                var g = work[i];
                if (EditorUtility.DisplayCancelableProgressBar("Atlases", $"Creating {i + 1}/{work.Count}  {g.Folder}", (float)i / work.Count))
                    break;
                try
                {
                    CreateAtlas(g);
                }
                catch (Exception e)
                {
                    g.Result = "Error: " + e.Message;
                    Debug.LogError($"[Atlases] {g.Folder}: {e}");
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.SaveAssets();
        Measure(work);
        Report(groups, "AtlasApply");
    }

    [MenuItem(Root + "3 Atlases/Measure Atlases", false, 5)]
    static void MeasureMenu()
    {
        var groups = GeneratedAtlasPaths().Select(p => new Group { Folder = System.IO.Path.GetFileNameWithoutExtension(p), AtlasPath = p, Eligible = true }).ToList();
        Measure(groups);
        Report(groups, "AtlasMeasure");
    }

    [MenuItem(Root + "3 Atlases/Remove All Generated Atlases", false, 30)]
    static void RemoveGenerated()
    {
        var paths = GeneratedAtlasPaths();
        if (paths.Count == 0)
        {
            EditorUtility.DisplayDialog("Atlases", "No generated atlases found.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Atlases", $"Delete {paths.Count} generated sprite atlases? Sprites go back to drawing from their own textures.", "Delete", "Cancel"))
            return;
        foreach (var p in paths)
            AssetDatabase.DeleteAsset(p);
        AssetDatabase.Refresh();
        Debug.Log($"[Atlases] Removed {paths.Count} generated atlases");
    }

    [MenuItem(Root + "3 Atlases/Use Clean Sources (Uncompressed)", false, 3)]
    static void SourcesUncompressed()
    {
        var groups = new List<List<string>>();
        foreach (var atlasPath in GeneratedAtlasPaths())
        {
            var members = new List<string>();
            foreach (Match m in GuidPattern.Matches(File.ReadAllText(atlasPath)))
            {
                string p = AssetDatabase.GUIDToAssetPath(m.Groups[1].Value);
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp))
                    continue;
                var st = imp.GetPlatformTextureSettings("Standalone");
                if (imp.textureCompression != TextureImporterCompression.Uncompressed || st.overridden)
                    members.Add(p);
            }
            if (members.Count > 0)
                groups.Add(members.Distinct().ToList());
        }

        int total = groups.Sum(g => g.Count);
        if (total == 0)
        {
            EditorUtility.DisplayDialog("Atlases", "All atlas sources are already uncompressed.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Atlases",
                $"{total} sprite sheets in {groups.Count} atlases will be set to Uncompressed so each atlas packs from clean pixels and is compressed only once.\n\nWork runs one atlas at a time and frees memory in between. If it is interrupted, run it again and it continues where it stopped.",
                "Apply", "Cancel"))
            return;

        int done = 0;
        try
        {
            for (int g = 0; g < groups.Count; g++)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Atlases", $"Atlas {g + 1}/{groups.Count}  ({done}/{total} sheets)", (float)done / total))
                    break;
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var path in groups[g])
                    {
                        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                        imp.textureCompression = TextureImporterCompression.Uncompressed;
                        var st = imp.GetPlatformTextureSettings("Standalone");
                        if (st.overridden)
                        {
                            st.overridden = false;
                            imp.SetPlatformTextureSettings(st);
                        }
                        imp.SaveAndReimport();
                        done++;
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
        Debug.Log($"[Atlases] {done} atlas sources set to Uncompressed");
    }

    [MenuItem(Root + "5 Mipmaps/Dry Run", false, 1)]
    static void MipsDryRun() => Mips(false);

    [MenuItem(Root + "5 Mipmaps/Apply", false, 2)]
    static void MipsApply() => Mips(true);

    static void Mips(bool apply)
    {
        var inBuild = TextureAudit.CollectBuildDependencies(out _, out _);
        var atlased = ExistingAtlasMembers();
        string[] skip = { "Assets/Tilesets/", "Assets/Sprites/UI/", "Assets/TextMesh Pro/", "Assets/Feel/", "Assets/Plugins/" };
        var textures = new List<(string path, long bytes)>();

        foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
        {
            if (!inBuild.Contains(path) || atlased.Contains(path) || skip.Any(x => path.StartsWith(x, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled)
                continue;
            var size = ImportedSize(importer);
            if (!IsPow2(size.x) || !IsPow2(size.y))
                continue;
            textures.Add((path, (long)size.x * size.y));
        }

        var atlases = GeneratedAtlasPaths().Where(p =>
        {
            var imp = (SpriteAtlasImporter)AssetImporter.GetAtPath(p);
            return !imp.textureSettings.generateMipMaps || imp.packingSettings.padding < 8;
        }).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Kind,Path,CurrentMB,AddedMB");
        foreach (var t in textures)
            sb.AppendLine(string.Join(",", "Texture", Csv(t.path), MB(t.bytes), MB(t.bytes / 3)));
        foreach (var a in atlases)
            sb.AppendLine(string.Join(",", "Atlas", Csv(a), "", "about a third more, padding 4 -> 8"));
        string file = WritePath(apply ? "MipmapsApply.csv" : "MipmapsDryRun.csv");
        File.WriteAllText(file, sb.ToString(), Encoding.UTF8);

        if (apply && (textures.Count > 0 || atlases.Count > 0))
        {
            if (!EditorUtility.DisplayDialog("Mipmaps",
                    $"Turn on mipmaps for {textures.Count} sprite textures (+{MB(textures.Sum(t => t.bytes) / 3)} MB) and {atlases.Count} atlases (padding 4 -> 8 so shrunk levels do not bleed).\n\nTilesets and UI are left alone.",
                    "Apply", "Cancel"))
                return;
            try
            {
                var paths = textures.Select(t => t.path).ToList();
                for (int i = 0; i < paths.Count; i += 6)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Mipmaps", $"Textures {i}/{paths.Count}", (float)i / Math.Max(1, paths.Count + atlases.Count)))
                        return;
                    AssetDatabase.StartAssetEditing();
                    try
                    {
                        foreach (var path in paths.Skip(i).Take(6))
                        {
                            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                            imp.mipmapEnabled = true;
                            imp.SaveAndReimport();
                        }
                    }
                    finally
                    {
                        AssetDatabase.StopAssetEditing();
                    }
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                }
                for (int i = 0; i < atlases.Count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Mipmaps", $"Atlas {i + 1}/{atlases.Count}", (float)(paths.Count + i) / (paths.Count + atlases.Count)))
                        return;
                    var imp = (SpriteAtlasImporter)AssetImporter.GetAtPath(atlases[i]);
                    var ts = imp.textureSettings;
                    ts.generateMipMaps = true;
                    imp.textureSettings = ts;
                    var ps = imp.packingSettings;
                    ps.padding = Math.Max(8, ps.padding);
                    imp.packingSettings = ps;
                    imp.SaveAndReimport();
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        Debug.Log($"[Mipmaps] {textures.Count} textures, {atlases.Count} atlases. Report: {file}");
        EditorUtility.RevealInFinder(file);
    }

    [MenuItem(Root + "5 Mipmaps/Turn Off Where It Blocks Compression", false, 10)]
    static void MipsOffNpot()
    {
        var work = new List<string>();
        foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType != TextureImporterType.Sprite || !importer.mipmapEnabled)
                continue;
            if (path.Contains("/MAINMENU/Split/"))
                continue;
            var size = ImportedSize(importer);
            if (!IsPow2(size.x) || !IsPow2(size.y))
                work.Add(path);
        }
        if (work.Count == 0)
        {
            EditorUtility.DisplayDialog("Mipmaps", "No sprites have mipmaps blocking compression.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Mipmaps", $"{work.Count} sprites are not power-of-two sizes, so with mipmaps Unity stores them uncompressed. Turn their mipmaps off so they compress again?\n\nAtlases keep their mipmaps.", "Apply", "Cancel"))
            return;
        try
        {
            for (int i = 0; i < work.Count; i += 6)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Mipmaps", $"{i}/{work.Count}", (float)i / work.Count))
                    break;
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var path in work.Skip(i).Take(6))
                    {
                        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                        imp.mipmapEnabled = false;
                        imp.SaveAndReimport();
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
        Debug.Log($"[Mipmaps] Turned off on {work.Count} non-power-of-two sprites");
    }

    static bool IsPow2(int v) => v > 0 && (v & (v - 1)) == 0;

    static Vector2Int ImportedSize(TextureImporter importer)
    {
        importer.GetSourceTextureWidthAndHeight(out int w, out int h);
        var standalone = importer.GetPlatformTextureSettings("Standalone");
        int max = standalone.overridden ? standalone.maxTextureSize : importer.GetDefaultPlatformTextureSettings().maxTextureSize;
        int big = Math.Max(w, h);
        if (big <= max)
            return new Vector2Int(w, h);
        double s = (double)max / big;
        int sw = w >= h ? max : (int)Math.Round(w * s, MidpointRounding.AwayFromZero);
        int sh = h >= w ? max : (int)Math.Round(h * s, MidpointRounding.AwayFromZero);
        return new Vector2Int(Math.Max(1, sw), Math.Max(1, sh));
    }

    [MenuItem(Root + "6 Filtering/Point To Bilinear - Dry Run", false, 1)]
    static void SettingsDryRun() => SettingsRun(false);

    [MenuItem(Root + "6 Filtering/Point To Bilinear - Apply", false, 2)]
    static void SettingsApply() => SettingsRun(true);

    static List<Group> Plan()
    {
        if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
        {
            EditorUtility.DisplayDialog("Atlases", $"Sprite Packer mode is {EditorSettings.spritePackerMode}. Set Project Settings > Editor > Sprite Packer > Mode to Sprite Atlas V2 - Enabled first.", "OK");
            return null;
        }

        var inBuild = TextureAudit.CollectBuildDependencies(out _, out _);
        var atlased = ExistingAtlasMembers();
        var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => inBuild.Contains(p))
            .Distinct()
            .ToList();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var items = new List<Item>();

        try
        {
            for (int i = 0; i < paths.Count; i++)
            {
                string path = paths[i];
                if (EditorUtility.DisplayCancelableProgressBar("Atlases", $"Measuring {i + 1}/{paths.Count}  {path}", (float)i / paths.Count))
                    return null;
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType != TextureImporterType.Sprite)
                    continue;
                if (ExcludedPrefixes.Any(x => path.StartsWith(x, StringComparison.OrdinalIgnoreCase)))
                    continue;
                try
                {
                    var item = Measure(path, importer, factory, atlased);
                    if (item != null)
                        items.Add(item);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Atlases] {path}: {e.Message}");
                }
                if (i % 20 == 0)
                    EditorUtility.UnloadUnusedAssetsImmediate();
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            EditorUtility.UnloadUnusedAssetsImmediate();
        }

        var groups = items.GroupBy(i => i.Group).Select(g => new Group { Folder = g.Key, Items = g.ToList() }).ToList();
        foreach (var g in groups)
        {
            var members = g.Items.Where(i => i.Eligible).ToList();
            g.Current = members.Sum(i => i.CurrentBytes);
            long px = (long)(members.Sum(i => i.ContentPixels) / PackEfficiency);
            g.Pages = (int)Math.Max(1, Math.Ceiling(px / ((double)PageSize * PageSize)));
            g.Estimate = px;
            g.AtlasPath = $"{AtlasFolder}/{SafeName(g.Folder)}.spriteatlasv2";
            if (members.Count == 0)
                g.Note = "No eligible textures";
            else if (g.Current - g.Estimate < MinSavingBytes)
                g.Note = $"Saving under {MB(MinSavingBytes)} MB";
            else if (File.Exists(g.AtlasPath))
                g.Note = "Atlas already exists";
            else
                g.Eligible = true;
        }
        return groups.OrderByDescending(g => g.Current - g.Estimate).ToList();
    }

    static Item Measure(string path, TextureImporter importer, SpriteDataProviderFactories factory, HashSet<string> atlased)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null)
            return null;
        importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);

        var item = new Item
        {
            Path = path,
            Group = System.IO.Path.GetDirectoryName(path).Replace('\\', '/'),
            Filter = importer.filterMode,
            SrcW = srcW,
            SrcH = srcH,
            ImpW = tex.width,
            ImpH = tex.height,
            CurrentBytes = MipChainBytes(tex.width, tex.height, tex.graphicsFormat, tex.mipmapCount)
        };

        if (atlased.Contains(path))
        {
            item.Note = "Already in an atlas";
            return item;
        }

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        if (settings.spriteMeshType == SpriteMeshType.FullRect)
        {
            item.Note = "Full Rect mesh, tight packing would not help";
            return item;
        }

        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dp == null)
        {
            item.Note = "No sprite data provider";
            return item;
        }
        dp.InitSpriteEditorDataProvider();
        var secondary = dp.GetDataProvider<ISecondaryTextureDataProvider>();
        if (secondary?.textures != null && secondary.textures.Length > 0)
        {
            item.Note = "Has secondary textures";
            return item;
        }

        var rects = dp.GetSpriteRects();
        if (rects == null || rects.Length == 0)
        {
            item.Note = "No sprites";
            return item;
        }
        item.SpriteCount = rects.Length;

        if (srcW > 16384 || srcH > 16384 || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            item.Note = "Cannot measure (not a PNG or over 16384)";
            return item;
        }

        double density = srcW > 0 ? (double)tex.width / srcW : 1.0;
        long content = ContentPixels(path, rects, density, out float transparentPct, out int maxSide);
        item.ContentPixels = content;
        item.TransparentPct = transparentPct;

        if (transparentPct < MinTransparentPct)
        {
            item.Note = $"Only {transparentPct:0}% transparent";
            return item;
        }

        if (maxSide > PageSize - Padding * 2)
        {
            item.Note = $"A sprite is {maxSide} px, larger than an atlas page";
            return item;
        }

        if (content / PackEfficiency > MaxGainRatio * item.CurrentBytes)
        {
            item.Note = "Little gain, the art already fills the texture";
            return item;
        }

        item.Eligible = true;
        return item;
    }

    static long ContentPixels(string path, SpriteRect[] rects, double density, out float transparentPct, out int maxSide)
    {
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Texture2D conv = null;
        try
        {
            if (!src.LoadImage(File.ReadAllBytes(path), false))
                throw new Exception("Could not decode PNG");
            if (src.format != TextureFormat.RGBA32)
            {
                conv = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                conv.SetPixels32(src.GetPixels32());
                UnityEngine.Object.DestroyImmediate(src);
                src = conv;
                conv = null;
            }

            int w = src.width, h = src.height, stride = w * 4;
            var data = src.GetRawTextureData<byte>();
            var row = new byte[stride];
            long opaque = 0;
            for (int y = 0; y < h; y++)
            {
                NativeArray<byte>.Copy(data, y * stride, row, 0, stride);
                for (int i = 3; i < stride; i += 4)
                    if (row[i] != 0)
                        opaque++;
            }
            transparentPct = (float)(100.0 * (1.0 - opaque / ((double)w * h)));

            double total = 0;
            maxSide = 0;
            foreach (var r in rects)
            {
                int x0 = Mathf.Clamp(Mathf.FloorToInt(r.rect.xMin), 0, w);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(r.rect.xMax), 0, w);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(r.rect.yMin), 0, h);
                int y1 = Mathf.Clamp(Mathf.CeilToInt(r.rect.yMax), 0, h);
                int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
                for (int y = y0; y < y1; y++)
                {
                    NativeArray<byte>.Copy(data, y * stride, row, 0, stride);
                    bool any = false;
                    for (int x = x0; x < x1; x++)
                    {
                        if (row[x * 4 + 3] == 0)
                            continue;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        any = true;
                    }
                    if (!any)
                        continue;
                    if (y < minY) minY = y;
                    maxY = y;
                }
                if (maxX < 0)
                    continue;
                maxSide = Math.Max(maxSide, (int)Math.Ceiling(Math.Max(maxX - minX + 1, maxY - minY + 1) * density));
                double bw = (maxX - minX + 1) * density + Padding;
                double bh = (maxY - minY + 1) * density + Padding;
                total += bw * bh;
            }
            return (long)total;
        }
        finally
        {
            if (src != null) UnityEngine.Object.DestroyImmediate(src);
            if (conv != null) UnityEngine.Object.DestroyImmediate(conv);
        }
    }

    static void CreateAtlas(Group g)
    {
        var members = g.Items.Where(i => i.Eligible).Select(i => (UnityEngine.Object)AssetDatabase.LoadAssetAtPath<Texture2D>(i.Path)).Where(o => o != null).ToArray();
        var asset = new SpriteAtlasAsset();
        asset.Add(members);
        SpriteAtlasAsset.Save(asset, g.AtlasPath);
        AssetDatabase.ImportAsset(g.AtlasPath, ImportAssetOptions.ForceUpdate);

        var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(g.AtlasPath);
        bool allPoint = g.Items.Where(i => i.Eligible).All(i => i.Filter == FilterMode.Point);
        importer.includeInBuild = true;
        importer.packingSettings = new SpriteAtlasPackingSettings
        {
            blockOffset = 1,
            padding = Padding,
            enableRotation = false,
            enableTightPacking = true
        };
        importer.textureSettings = new SpriteAtlasTextureSettings
        {
            readable = false,
            generateMipMaps = false,
            sRGB = true,
            filterMode = allPoint ? FilterMode.Point : FilterMode.Bilinear,
            anisoLevel = 1
        };
        var ps = importer.GetPlatformSettings("DefaultTexturePlatform");
        ps.maxTextureSize = PageSize;
        ps.format = TextureImporterFormat.Automatic;
        ps.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SetPlatformSettings(ps);
        importer.userData = Marker;
        importer.SaveAndReimport();
        g.Result = "Created";
    }

    static void Measure(List<Group> groups)
    {
        var getPreview = typeof(SpriteAtlasExtensions).GetMethod("GetPreviewTextures", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var target = EditorUserBuildSettings.activeBuildTarget;

        for (int i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            if (string.IsNullOrEmpty(g.AtlasPath) || !File.Exists(g.AtlasPath))
                continue;
            EditorUtility.DisplayProgressBar("Atlases", $"Measuring atlas {i + 1}/{groups.Count}", (float)i / groups.Count);
            try
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(g.AtlasPath);
                if (atlas == null)
                {
                    g.Result += " | could not load atlas";
                    continue;
                }
                try { SpriteAtlasUtility.PackAtlases(new[] { atlas }, target); } catch { }
                var pages = getPreview?.Invoke(null, new object[] { atlas }) as Texture2D[];
                if (pages == null || pages.Length == 0)
                {
                    g.Result += " | no preview, open the atlas and click Pack Preview";
                    continue;
                }
                long bytes = pages.Sum(p => MipChainBytes(p.width, p.height, p.graphicsFormat, p.mipmapCount));
                g.Pages = pages.Length;
                g.Estimate = bytes;
                g.Result += $" | {pages.Length} page(s): {string.Join(" ", pages.Select(p => $"{p.width}x{p.height} {p.graphicsFormat}"))}, {MB(bytes)} MB";
            }
            catch (Exception e)
            {
                g.Result += " | measure failed: " + e.Message;
            }
        }
        EditorUtility.ClearProgressBar();
    }

    static void SettingsRun(bool apply)
    {
        bool hq = false;
        var inBuild = TextureAudit.CollectBuildDependencies(out _, out _);
        var atlased = ExistingAtlasMembers();
        var rows = new List<string[]>();
        var work = new List<(string path, bool filter, bool quality)>();

        foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
        {
            if (!inBuild.Contains(path) || path.StartsWith("Assets/Tilesets/", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType != TextureImporterType.Sprite)
                continue;
            var standalone = importer.GetPlatformTextureSettings("Standalone");
            bool inAtlas = atlased.Contains(path);
            bool filter = importer.filterMode == FilterMode.Point && !inAtlas;
            bool quality = hq && !inAtlas && !standalone.overridden && importer.textureCompression == TextureImporterCompression.Compressed;
            if (!filter && !quality)
                continue;
            work.Add((path, filter, quality));
            rows.Add(new[] { Csv(path), filter ? "Point -> Bilinear" : "", quality ? "Compressed -> High Quality (BC7)" : "" });
        }

        string label = apply ? "SpriteSettingsApply" : "SpriteSettingsDryRun";
        if (apply && work.Count > 0)
        {
            int q = work.Count(w => w.quality);
            if (!EditorUtility.DisplayDialog("Sprite Settings",
                    $"{work.Count(w => w.filter)} sprites: Point -> Bilinear\n{q} sprites: Compressed -> High Quality (BC7)\n\nBC7 uses the same memory but takes much longer to import, so a large batch can run for a long time.",
                    "Apply", "Cancel"))
                return;
            try
            {
                for (int i = 0; i < work.Count; i++)
                {
                    var w = work[i];
                    if (EditorUtility.DisplayCancelableProgressBar("Sprite Settings", $"{i + 1}/{work.Count}  {w.path}", (float)i / work.Count))
                        break;
                    var importer = (TextureImporter)AssetImporter.GetAtPath(w.path);
                    if (w.filter)
                        importer.filterMode = FilterMode.Bilinear;
                    if (w.quality)
                        importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                    if (i % 10 == 0)
                        EditorUtility.UnloadUnusedAssetsImmediate();
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine("Path,Filter,Quality");
        foreach (var r in rows)
            sb.AppendLine(string.Join(",", r));
        string file = WritePath($"{label}.csv");
        File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
        Debug.Log($"[Sprite Settings] {(apply ? "Applied" : "Listed")} {work.Count} sprites. Report: {file}");
        EditorUtility.RevealInFinder(file);
    }

    static HashSet<string> ExistingAtlasMembers()
    {
        var members = new HashSet<string>();
        var atlases = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)
            && (p.EndsWith(".spriteatlas", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".spriteatlasv2", StringComparison.OrdinalIgnoreCase)));
        foreach (var atlas in atlases)
        {
            string text = File.ReadAllText(atlas);
            if (!text.StartsWith("%YAML", StringComparison.Ordinal))
                continue;
            foreach (Match m in GuidPattern.Matches(text))
            {
                string p = AssetDatabase.GUIDToAssetPath(m.Groups[1].Value);
                if (string.IsNullOrEmpty(p))
                    continue;
                if (AssetDatabase.IsValidFolder(p))
                    foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { p }))
                        members.Add(AssetDatabase.GUIDToAssetPath(g));
                else
                    members.Add(p);
            }
        }
        return members;
    }

    static List<string> GeneratedAtlasPaths()
    {
        if (!AssetDatabase.IsValidFolder(AtlasFolder))
            return new List<string>();
        return AssetDatabase.FindAssets("", new[] { AtlasFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".spriteatlasv2", StringComparison.OrdinalIgnoreCase)
                && AssetImporter.GetAtPath(p) is SpriteAtlasImporter imp && imp.userData == Marker)
            .ToList();
    }

    static void Report(List<Group> groups, string label)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Group,Atlas,Eligible,Textures,EligibleTextures,CurrentMB,EstimateMB,SavingMB,Pages,Note,Result");
        foreach (var g in groups)
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(g.Folder), Csv(g.AtlasPath), g.Eligible ? "1" : "0", g.Items.Count.ToString(Inv), g.Items.Count(i => i.Eligible).ToString(Inv),
                MB(g.Current), MB(g.Estimate), MB(Math.Max(0, g.Current - g.Estimate)), g.Pages.ToString(Inv), Csv(g.Note), Csv(g.Result)
            }));
        string groupFile = WritePath($"{label}_groups.csv");
        File.WriteAllText(groupFile, sb.ToString(), Encoding.UTF8);

        var tb = new StringBuilder();
        tb.AppendLine("Path,Group,Eligible,Sprites,SrcW,SrcH,ImpW,ImpH,Filter,TransparentPct,CurrentMB,ContentMB,Note");
        foreach (var g in groups)
            foreach (var i in g.Items)
                tb.AppendLine(string.Join(",", new[]
                {
                    Csv(i.Path), Csv(i.Group), i.Eligible ? "1" : "0", i.SpriteCount.ToString(Inv), i.SrcW.ToString(Inv), i.SrcH.ToString(Inv),
                    i.ImpW.ToString(Inv), i.ImpH.ToString(Inv), i.Filter.ToString(), i.TransparentPct < 0 ? "" : i.TransparentPct.ToString("0.0", Inv),
                    MB(i.CurrentBytes), MB(i.ContentPixels), Csv(i.Note)
                }));
        File.WriteAllText(WritePath($"{label}_textures.csv"), tb.ToString(), Encoding.UTF8);

        var el = groups.Where(g => g.Eligible).ToList();
        Debug.Log($"[Atlases] {label}: {el.Count} atlases, {MB(el.Sum(g => g.Current))} MB -> {MB(el.Sum(g => g.Estimate))} MB. Report: {groupFile}");
        EditorUtility.RevealInFinder(groupFile);
    }

    static string WritePath(string name)
    {
        string dir = System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "TextureAudit");
        Directory.CreateDirectory(dir);
        return System.IO.Path.Combine(dir, $"{System.IO.Path.GetFileNameWithoutExtension(name)}_{DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv)}{System.IO.Path.GetExtension(name)}");
    }

    static string SafeName(string folder)
    {
        string rel = folder.StartsWith("Assets/Sprites/", StringComparison.Ordinal) ? folder.Substring("Assets/Sprites/".Length)
            : folder.StartsWith("Assets/", StringComparison.Ordinal) ? folder.Substring("Assets/".Length) : folder;
        var sb = new StringBuilder();
        foreach (char c in rel)
            sb.Append(char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '.' ? c : '_');
        return "Atlas_" + sb.ToString().Replace(' ', '_');
    }

    static long MipChainBytes(int width, int height, GraphicsFormat format, int mips)
    {
        long total = 0;
        for (int i = 0; i < Math.Max(1, mips); i++)
            total += GraphicsFormatUtility.ComputeMipmapSize(Math.Max(1, width >> i), Math.Max(1, height >> i), format);
        return total;
    }

    static string MB(long bytes) => (bytes / 1048576.0).ToString("0.0", Inv);
    static string Csv(string s) => string.IsNullOrEmpty(s) ? "" : s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
