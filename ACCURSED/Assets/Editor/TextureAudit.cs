using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

public static class TextureAudit
{
    const int UnloadEvery = 5;
    const long MaxAnalyzePixels = 120000000L;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly Regex GuidPattern = new Regex(@"guid: ([0-9a-f]{32})", RegexOptions.Compiled);

    class Row
    {
        public string Path;
        public string Folder;
        public bool InBuild;
        public string Atlas = "";
        public string Type;
        public string SpriteMode = "";
        public int SpriteCount;
        public float SpriteCoverage = -1f;
        public float Ppu;
        public int SrcW, SrcH, ImpW, ImpH;
        public int MaxSize;
        public string Compression;
        public string Override = "";
        public string Format;
        public GraphicsFormat Gf;
        public bool CompressionBlocked;
        public int Mips;
        public bool SpriteHasMips;
        public bool Readable;
        public string Filter;
        public string NpotScale;
        public bool Analyzed;
        public float TransparentPct = -1f;
        public int TrimL, TrimR, TrimT, TrimB;
        public long CurrentBytes, CpuBytes;
        public int PropW, PropH;
        public long PropBytes;

        public bool Mult4Src => SrcW % 4 == 0 && SrcH % 4 == 0;
        public bool Mult4Imp => ImpW % 4 == 0 && ImpH % 4 == 0;
        public bool Npot => !IsPow2(SrcW) || !IsPow2(SrcH);
        public bool Uncompressed => !GraphicsFormatUtility.IsCompressedFormat(Gf);
        public long Saving => Math.Max(0, CurrentBytes - PropBytes);
    }

    class AtlasInfo
    {
        public string Path;
        public HashSet<string> Members = new HashSet<string>();
        public bool Binary;
    }

    [MenuItem("Tools/Texture Pipeline/1 Audit/Run Audit", false, 1)]
    static void Run()
    {
        var inBuild = CollectBuildDependencies(out int sceneCount, out int resourceCount);
        var atlases = CollectAtlases();
        var atlasMap = new Dictionary<string, string>();
        foreach (var atlas in atlases)
            foreach (var member in atlas.Members)
                atlasMap[member] = atlasMap.TryGetValue(member, out var existing)
                    ? existing + "|" + System.IO.Path.GetFileNameWithoutExtension(atlas.Path)
                    : System.IO.Path.GetFileNameWithoutExtension(atlas.Path);

        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        var rows = new List<Row>();
        bool cancelled = false;

        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (EditorUtility.DisplayCancelableProgressBar("Texture Audit", $"{i + 1}/{guids.Length}  {path}", (float)i / guids.Length))
                {
                    cancelled = true;
                    break;
                }

                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                    continue;

                try
                {
                    var row = BuildRow(path, importer, inBuild, atlasMap);
                    if (row != null)
                        rows.Add(row);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[TextureAudit] Failed on {path}: {e.Message}");
                }

                if (i % UnloadEvery == 0)
                {
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            EditorUtility.UnloadUnusedAssetsImmediate();
        }

        rows.Sort((a, b) => b.CurrentBytes.CompareTo(a.CurrentBytes));

        string dir = System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "TextureAudit");
        Directory.CreateDirectory(dir);
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv);
        string csvPath = System.IO.Path.Combine(dir, $"TextureAudit_{stamp}.csv");
        string summaryPath = System.IO.Path.Combine(dir, $"TextureAudit_{stamp}_summary.txt");

        File.WriteAllText(csvPath, BuildCsv(rows), Encoding.UTF8);
        File.WriteAllText(summaryPath, BuildSummary(rows, atlases, stamp, cancelled, sceneCount, resourceCount), Encoding.UTF8);

        Debug.Log($"[TextureAudit] {rows.Count} textures written to {csvPath}");
        EditorUtility.RevealInFinder(csvPath);
    }

    [MenuItem("Tools/Texture Pipeline/1 Audit/Open Reports Folder", false, 3)]
    static void OpenFolder()
    {
        string dir = System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "TextureAudit");
        Directory.CreateDirectory(dir);
        EditorUtility.RevealInFinder(dir + System.IO.Path.DirectorySeparatorChar);
    }

    static Row BuildRow(string path, TextureImporter importer, HashSet<string> inBuild, Dictionary<string, string> atlasMap)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null)
            return null;

        importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
        var standalone = importer.GetPlatformTextureSettings("Standalone");

        var row = new Row
        {
            Path = path,
            Folder = FolderOf(path),
            InBuild = inBuild.Contains(path),
            Atlas = atlasMap.TryGetValue(path, out var atlasName) ? atlasName : "",
            Type = importer.textureType.ToString(),
            Ppu = importer.spritePixelsPerUnit,
            SrcW = srcW,
            SrcH = srcH,
            ImpW = tex.width,
            ImpH = tex.height,
            MaxSize = standalone.overridden ? standalone.maxTextureSize : importer.maxTextureSize,
            Compression = importer.textureCompression.ToString(),
            Override = standalone.overridden ? standalone.format.ToString() : "",
            Format = tex.graphicsFormat.ToString(),
            Gf = tex.graphicsFormat,
            Mips = tex.mipmapCount,
            Readable = importer.isReadable,
            Filter = importer.filterMode.ToString(),
            NpotScale = importer.npotScale.ToString()
        };

        bool wantsCompression = standalone.overridden
            ? standalone.format == TextureImporterFormat.Automatic
                ? standalone.textureCompression != TextureImporterCompression.Uncompressed
                : IsCompressedImporterFormat(standalone.format)
            : importer.textureCompression != TextureImporterCompression.Uncompressed;
        row.CompressionBlocked = wantsCompression && !GraphicsFormatUtility.IsCompressedFormat(tex.graphicsFormat);

        if (importer.textureType == TextureImporterType.Sprite)
        {
            row.SpriteMode = importer.spriteImportMode.ToString();
            row.SpriteHasMips = importer.mipmapEnabled;
            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().ToArray();
            row.SpriteCount = sprites.Length;
            if (sprites.Length > 0 && tex.width > 0 && tex.height > 0)
            {
                double area = sprites.Sum(s => (double)s.rect.width * s.rect.height);
                row.SpriteCoverage = (float)(100.0 * area / ((double)tex.width * tex.height));
            }
        }

        row.CurrentBytes = MipChainBytes(tex.width, tex.height, tex.graphicsFormat, tex.mipmapCount);
        row.CpuBytes = row.Readable ? row.CurrentBytes : 0;

        row.Analyzed = row.InBuild && (long)srcW * srcH <= MaxAnalyzePixels && AnalyzeAlpha(path, row);

        int baseW = row.Analyzed ? Math.Max(1, srcW - row.TrimL - row.TrimR) : srcW;
        int baseH = row.Analyzed ? Math.Max(1, srcH - row.TrimT - row.TrimB) : srcH;
        float density = srcW > 0 ? (float)tex.width / srcW : 1f;
        row.PropW = Pad4(Math.Max(1, Mathf.RoundToInt(baseW * density)));
        row.PropH = Pad4(Math.Max(1, Mathf.RoundToInt(baseH * density)));

        bool keepMips = importer.textureType != TextureImporterType.Sprite && importer.mipmapEnabled;
        long proposed = (long)row.PropW * row.PropH;
        if (keepMips)
            proposed = proposed * 4 / 3;
        row.PropBytes = Math.Min(proposed, row.CurrentBytes);

        return row;
    }

    static bool AnalyzeAlpha(string path, Row row)
    {
        string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
        if (ext != ".png" && ext != ".jpg" && ext != ".jpeg")
            return false;

        var temp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!temp.LoadImage(File.ReadAllBytes(path), false))
                return false;

            int w = temp.width;
            int h = temp.height;
            int alphaIndex = temp.format == TextureFormat.RGBA32 ? 3 : temp.format == TextureFormat.ARGB32 ? 0 : -1;

            if (alphaIndex < 0)
            {
                row.TransparentPct = 0f;
                return true;
            }

            var data = temp.GetRawTextureData<byte>();
            int stride = w * 4;
            if (data.Length < (long)stride * h)
                return false;

            var buffer = new byte[stride];
            long transparent = 0;
            int minX = w, minY = h, maxX = -1, maxY = -1;

            for (int y = 0; y < h; y++)
            {
                NativeArray<byte>.Copy(data, y * stride, buffer, 0, stride);
                int rowMin = w, rowMax = -1;
                for (int x = 0, i = alphaIndex; x < w; x++, i += 4)
                {
                    if (buffer[i] == 0)
                    {
                        transparent++;
                        continue;
                    }
                    if (rowMin == w)
                        rowMin = x;
                    rowMax = x;
                }

                if (rowMax < 0)
                    continue;
                if (rowMin < minX) minX = rowMin;
                if (rowMax > maxX) maxX = rowMax;
                if (y < minY) minY = y;
                maxY = y;
            }

            row.TransparentPct = (float)(100.0 * transparent / ((double)w * h));

            if (maxX < 0)
            {
                row.TrimL = w;
                row.TrimR = 0;
                row.TrimT = h;
                row.TrimB = 0;
                return true;
            }

            row.TrimL = minX;
            row.TrimR = w - 1 - maxX;
            row.TrimB = minY;
            row.TrimT = h - 1 - maxY;
            return true;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temp);
        }
    }

    internal static HashSet<string> CollectBuildDependencies(out int sceneCount, out int resourceCount)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && !string.IsNullOrEmpty(s.path)).Select(s => s.path).ToList();
        var resources = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)
                && p.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0
                && p.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) < 0
                && !AssetDatabase.IsValidFolder(p))
            .ToList();

        sceneCount = scenes.Count;
        resourceCount = resources.Count;

        EditorUtility.DisplayProgressBar("Texture Audit", "Collecting build dependencies", 0f);
        try
        {
            var roots = scenes.Concat(resources).ToArray();
            return roots.Length == 0
                ? new HashSet<string>()
                : new HashSet<string>(AssetDatabase.GetDependencies(roots, true));
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static List<AtlasInfo> CollectAtlases()
    {
        var result = new List<AtlasInfo>();
        var paths = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)
                && (p.EndsWith(".spriteatlas", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".spriteatlasv2", StringComparison.OrdinalIgnoreCase)));

        foreach (var atlasPath in paths)
        {
            var info = new AtlasInfo { Path = atlasPath };
            string text = File.ReadAllText(atlasPath);

            if (!text.StartsWith("%YAML", StringComparison.Ordinal))
            {
                info.Binary = true;
                result.Add(info);
                continue;
            }

            foreach (Match match in GuidPattern.Matches(text))
            {
                string member = AssetDatabase.GUIDToAssetPath(match.Groups[1].Value);
                if (string.IsNullOrEmpty(member))
                    continue;

                if (AssetDatabase.IsValidFolder(member))
                {
                    foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { member }))
                        info.Members.Add(AssetDatabase.GUIDToAssetPath(g));
                }
                else if (AssetImporter.GetAtPath(member) is TextureImporter)
                {
                    info.Members.Add(member);
                }
            }

            result.Add(info);
        }

        return result;
    }

    static string BuildCsv(List<Row> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", new[]
        {
            "Path", "Folder", "InBuild", "Atlas", "Type", "SpriteMode", "SpriteCount", "SpriteCoveragePct", "PPU",
            "SrcW", "SrcH", "ImpW", "ImpH", "Mult4Src", "Mult4Imp", "NPOT", "MaxSize", "Compression", "StandaloneOverride",
            "Format", "CompressionBlocked", "Mips", "SpriteHasMips", "Readable", "Filter", "NpotScale",
            "TransparentPct", "TrimL", "TrimR", "TrimT", "TrimB", "TrimW", "TrimH",
            "CurrentMB", "CpuCopyMB", "PropW", "PropH", "ProposedMB", "SavingMB"
        }));

        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(r.Path), Csv(r.Folder), Bool(r.InBuild), Csv(r.Atlas), r.Type, r.SpriteMode, r.SpriteCount.ToString(Inv),
                r.SpriteCoverage < 0 ? "" : r.SpriteCoverage.ToString("0.0", Inv), r.Ppu.ToString("0.##", Inv),
                r.SrcW.ToString(Inv), r.SrcH.ToString(Inv), r.ImpW.ToString(Inv), r.ImpH.ToString(Inv),
                Bool(r.Mult4Src), Bool(r.Mult4Imp), Bool(r.Npot), r.MaxSize.ToString(Inv), r.Compression, r.Override,
                r.Format, Bool(r.CompressionBlocked), r.Mips.ToString(Inv), Bool(r.SpriteHasMips), Bool(r.Readable), r.Filter, r.NpotScale,
                r.Analyzed ? r.TransparentPct.ToString("0.0", Inv) : "",
                r.Analyzed ? r.TrimL.ToString(Inv) : "", r.Analyzed ? r.TrimR.ToString(Inv) : "",
                r.Analyzed ? r.TrimT.ToString(Inv) : "", r.Analyzed ? r.TrimB.ToString(Inv) : "",
                r.Analyzed ? Math.Max(0, r.SrcW - r.TrimL - r.TrimR).ToString(Inv) : "",
                r.Analyzed ? Math.Max(0, r.SrcH - r.TrimT - r.TrimB).ToString(Inv) : "",
                MB(r.CurrentBytes), MB(r.CpuBytes), r.PropW.ToString(Inv), r.PropH.ToString(Inv), MB(r.PropBytes), MB(r.Saving)
            }));
        }

        return sb.ToString();
    }

    static string BuildSummary(List<Row> rows, List<AtlasInfo> atlases, string stamp, bool cancelled, int sceneCount, int resourceCount)
    {
        var sb = new StringBuilder();
        var build = rows.Where(r => r.InBuild).ToList();
        var buildLoose = build.Where(r => r.Atlas.Length == 0).ToList();
        var buildAtlased = build.Where(r => r.Atlas.Length > 0).ToList();

        sb.AppendLine($"Texture Audit {stamp}");
        sb.AppendLine($"Unity {Application.unityVersion}  Target {EditorUserBuildSettings.activeBuildTarget}  Sprite packer {EditorSettings.spritePackerMode}");
        sb.AppendLine($"Cancelled: {(cancelled ? "yes, partial results" : "no")}");
        sb.AppendLine($"Build roots: {sceneCount} enabled scenes, {resourceCount} Resources assets");
        sb.AppendLine($"Textures scanned: {rows.Count}  In build: {build.Count}  In an atlas: {rows.Count(r => r.Atlas.Length > 0)}  Pixel-analyzed: {rows.Count(r => r.Analyzed)}");
        sb.AppendLine();

        sb.AppendLine("Totals, GPU MB current -> proposed (trim, pad to 4, BC7, no sprite mips)");
        sb.AppendLine(TotalLine("All textures", rows));
        sb.AppendLine(TotalLine("In build", build));
        sb.AppendLine(TotalLine("In build, not atlased", buildLoose));
        sb.AppendLine(TotalLine("In build, atlased sources", buildAtlased));
        sb.AppendLine($"  {"Readable CPU copies in build",-32}{MB(build.Sum(r => r.CpuBytes)),10}");
        sb.AppendLine();

        sb.AppendLine("Flags, in build (count, current MB)");
        sb.AppendLine(FlagLine("Imported size not multiple of 4", build.Where(r => !r.Mult4Imp)));
        sb.AppendLine(FlagLine("Compression fell back to raw", build.Where(r => r.CompressionBlocked)));
        sb.AppendLine(FlagLine("Uncompressed format", build.Where(r => r.Uncompressed)));
        sb.AppendLine(FlagLine("Sprites with mipmaps", build.Where(r => r.SpriteHasMips)));
        sb.AppendLine(FlagLine("Read/Write enabled", build.Where(r => r.Readable)));
        sb.AppendLine(FlagLine("NPOT source", build.Where(r => r.Npot)));
        sb.AppendLine(FlagLine("50%+ fully transparent", build.Where(r => r.TransparentPct >= 50f)));
        sb.AppendLine(FlagLine("Larger than 4096 imported", build.Where(r => Math.Max(r.ImpW, r.ImpH) > 4096)));
        sb.AppendLine();

        sb.AppendLine("By folder, in build (current MB -> proposed MB, count)");
        foreach (var g in build.GroupBy(r => r.Folder).OrderByDescending(g => g.Sum(r => r.CurrentBytes)))
            sb.AppendLine($"  {MB(g.Sum(r => r.CurrentBytes)),9} -> {MB(g.Sum(r => r.PropBytes)),9}  {g.Count(),5}  {g.Key}");
        sb.AppendLine();

        sb.AppendLine("Top 60 in build by current size");
        sb.AppendLine($"  {"CurMB",8} {"PropMB",8}  {"Imported",11}  {"Format",-26} {"Transp",6}  Flags  Path");
        foreach (var r in build.Take(60))
        {
            string flags = (r.Mult4Imp ? "" : "4") + (r.CompressionBlocked ? "B" : "") + (r.SpriteHasMips ? "M" : "") + (r.Readable ? "R" : "") + (r.Atlas.Length > 0 ? "A" : "");
            string transp = r.Analyzed ? r.TransparentPct.ToString("0", Inv) + "%" : "-";
            sb.AppendLine($"  {MB(r.CurrentBytes),8} {MB(r.PropBytes),8}  {r.ImpW + "x" + r.ImpH,11}  {r.Format,-26} {transp,6}  {flags,-5}  {r.Path}");
        }
        sb.AppendLine("  Flags: 4 = not multiple of 4, B = compression fell back, M = sprite mips, R = readable, A = atlased");
        sb.AppendLine();

        sb.AppendLine("Atlases (members, members in build, member source MB)");
        if (atlases.Count == 0)
            sb.AppendLine("  none found");
        foreach (var a in atlases)
        {
            if (a.Binary)
            {
                sb.AppendLine($"  binary, not parsed  {a.Path}");
                continue;
            }
            var members = rows.Where(r => a.Members.Contains(r.Path)).ToList();
            sb.AppendLine($"  {a.Members.Count,5} {members.Count(r => r.InBuild),5} {MB(members.Sum(r => r.CurrentBytes)),9}  {a.Path}");
        }

        return sb.ToString();
    }

    static string TotalLine(string label, List<Row> set) =>
        $"  {label,-32}{MB(set.Sum(r => r.CurrentBytes)),10} -> {MB(set.Sum(r => r.PropBytes)),10}  ({set.Count})";

    static string FlagLine(string label, IEnumerable<Row> set)
    {
        var list = set.ToList();
        return $"  {label,-34}{list.Count,6}{MB(list.Sum(r => r.CurrentBytes)),10}";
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

    static string FolderOf(string path)
    {
        var parts = path.Split('/');
        if (parts.Length <= 2)
            return "Assets";
        return parts.Length == 3 ? parts[1] : parts[1] + "/" + parts[2];
    }

    static int Pad4(int v) => (v + 3) & ~3;
    static bool IsPow2(int v) => v > 0 && (v & (v - 1)) == 0;
    static string MB(long bytes) => (bytes / 1048576.0).ToString("0.0", Inv);
    static string Bool(bool b) => b ? "1" : "0";
    static string Csv(string s) => s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
