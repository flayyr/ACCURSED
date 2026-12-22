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
using UnityEngine.U2D;

public static class TextureReview
{
    const string Root = "Tools/Texture Pipeline/1 Audit/";
    const int TargetScreenHeight = 2160;
    const float GameplayOrtho = 7f;
    const float MenuOrtho = 5f;
    const float MagnifiedLimit = 1.15f;
    const int MaxRender = 4096;
    const long MaxComparePixels = 120000000L;
    const int UnloadEvery = 3;
    const int Tile = 256;
    const int CropCount = 80;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly Regex GuidPattern = new Regex(@"guid: ([0-9a-f]{32})", RegexOptions.Compiled);
    static Material material;

    class Row
    {
        public string Path;
        public string Atlas = "";
        public bool MenuOnly;
        public float Ppu;
        public int SrcW, SrcH, ImpW, ImpH;
        public float Density;
        public float Needed;
        public float Scale;
        public string Sprite = "";
        public double Psnr = -1;
        public int MaxErr = -1;
        public RectInt WorstTile;
        public double WorstTileErr;
        public string Crop = "";
        public string Note = "";
    }

    static Material Mat
    {
        get
        {
            if (material == null)
                material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent")) { hideFlags = HideFlags.HideAndDontSave };
            return material;
        }
    }

    [MenuItem(Root + "Compare With Originals", false, 2)]
    static void RunReview()
    {
        var rows = Collect(true);
        if (rows == null)
            return;
        Write(rows, "Review", true);
    }

    static List<Row> Collect(bool render)
    {
        pendingCrops.Clear();
        var inBuild = TextureAudit.CollectBuildDependencies(out _, out _);
        var menuOnly = MenuOnlyTextures();
        var atlasOf = AtlasMembership();
        var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(inBuild.Contains).Distinct().ToList();
        var rows = new List<Row>();
        var atlasCache = new Dictionary<string, SpriteAtlas>();

        try
        {
            for (int i = 0; i < paths.Count; i++)
            {
                string path = paths[i];
                if (EditorUtility.DisplayCancelableProgressBar("Texture Review", $"{i + 1}/{paths.Count}  {path}", (float)i / paths.Count))
                    return null;
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType != TextureImporterType.Sprite)
                    continue;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null)
                    continue;
                importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);

                var row = new Row
                {
                    Path = path,
                    Atlas = atlasOf.TryGetValue(path, out var a) ? a : "",
                    MenuOnly = menuOnly.Contains(path),
                    Ppu = importer.spritePixelsPerUnit,
                    SrcW = srcW,
                    SrcH = srcH,
                    ImpW = tex.width,
                    ImpH = tex.height
                };
                row.Density = row.Ppu * (srcW > 0 ? (float)tex.width / srcW : 1f);
                row.Needed = TargetScreenHeight / (2f * (row.MenuOnly ? MenuOrtho : GameplayOrtho));
                row.Scale = row.Density > 0 ? row.Needed / row.Density : 0f;

                if (render)
                {
                    try
                    {
                        Compare(row, tex, atlasCache);
                    }
                    catch (Exception e)
                    {
                        row.Note = "Compare failed: " + e.Message;
                    }
                }
                rows.Add(row);
                if (i % UnloadEvery == 0)
                {
                    atlasCache.Clear();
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
        return rows;
    }

    static void Compare(Row row, Texture2D tex, Dictionary<string, SpriteAtlas> atlasCache)
    {
        if (!row.Path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || row.SrcW > 16384 || row.SrcH > 16384 || (long)row.SrcW * row.SrcH > MaxComparePixels)
        {
            row.Note = "Not a PNG or source too large, not compared";
            return;
        }

        var sprite = AssetDatabase.LoadAllAssetRepresentationsAtPath(row.Path).OfType<Sprite>()
            .OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
        if (sprite == null)
        {
            row.Note = "No sprite";
            return;
        }
        row.Sprite = sprite.name;

        Texture shownTex = sprite.texture;
        Vector2[] shownUv = sprite.uv;
        Sprite packed = null;
        if (row.Atlas.Length > 0 && sprite.texture == tex)
        {
            if (!atlasCache.TryGetValue(row.Atlas, out var atlas))
                atlasCache[row.Atlas] = atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(row.Atlas);
            packed = atlas != null ? atlas.GetSprite(sprite.name) : null;
            if (packed != null && packed.texture != null && packed.texture != tex)
            {
                shownTex = packed.texture;
                shownUv = packed.uv;
            }
            else
            {
                row.Note = "Atlas not packed in editor, compared source texture";
            }
        }

        var verts = sprite.vertices;
        var frame = sprite.bounds;
        float texelsPerUnit = row.Ppu * (row.SrcH > 0 ? (float)row.ImpH / row.SrcH : 1f);
        float fw = frame.size.x * texelsPerUnit, fh = frame.size.y * texelsPerUnit;
        float fit = Math.Min(1f, MaxRender / Math.Max(1f, Math.Max(fw, fh)));
        int w = Math.Max(1, Mathf.RoundToInt(fw * fit));
        int h = Math.Max(1, Mathf.RoundToInt(fh * fit));

        float rectSpace = sprite.pixelsPerUnit / Math.Max(0.0001f, row.Ppu);
        var texSize = new Vector2(row.SrcW * rectSpace, row.SrcH * rectSpace);
        var refUv = new Vector2[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            var px = sprite.rect.position + verts[i] * sprite.pixelsPerUnit + sprite.pivot;
            refUv[i] = new Vector2(px.x / texSize.x, px.y / texSize.y);
        }

        Texture2D reference = null, game = null, refRender = null;
        try
        {
            reference = LoadReference(row.Path);
            refRender = Render(verts, sprite.triangles, refUv, reference, frame, w, h);
            game = Render(verts, sprite.triangles, shownUv, shownTex, frame, w, h);
            Score(row, refRender, game, w, h);
        }
        finally
        {
            if (reference != null) UnityEngine.Object.DestroyImmediate(reference);
            if (refRender != null) UnityEngine.Object.DestroyImmediate(refRender);
            if (game != null) UnityEngine.Object.DestroyImmediate(game);
            if (packed != null) UnityEngine.Object.DestroyImmediate(packed);
        }
    }

    static Texture2D LoadReference(string path)
    {
        var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
        try
        {
            if (!tmp.LoadImage(File.ReadAllBytes(path), false))
                throw new Exception("Could not decode PNG");
            var tex = new Texture2D(tmp.width, tmp.height, TextureFormat.RGBA32, true, false);
            if (tmp.format == TextureFormat.RGBA32)
                tex.SetPixelData(tmp.GetRawTextureData<byte>(), 0);
            else
                tex.SetPixels32(tmp.GetPixels32());
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(true, false);
            return tex;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tmp);
        }
    }

    static Texture2D Render(Vector2[] verts, ushort[] tris, Vector2[] uv, Texture tex, Bounds frame, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prev = RenderTexture.active;
        try
        {
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            Mat.mainTexture = tex;
            Mat.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, w, 0, h);
            GL.Begin(GL.TRIANGLES);
            GL.Color(Color.white);
            float minX = frame.min.x, minY = frame.min.y;
            float sx = w / Math.Max(1e-6f, frame.size.x);
            float sy = h / Math.Max(1e-6f, frame.size.y);
            for (int i = 0; i < tris.Length; i++)
            {
                int k = tris[i];
                GL.TexCoord2(uv[k].x, uv[k].y);
                GL.Vertex3((verts[k].x - minX) * sx, (verts[k].y - minY) * sy, 0f);
            }
            GL.End();
            GL.PopMatrix();
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            outTex.Apply(false);
            return outTex;
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    static void Score(Row row, Texture2D a, Texture2D b, int w, int h)
    {
        var pa = a.GetRawTextureData<byte>();
        var pb = b.GetRawTextureData<byte>();
        int tw = (w + Tile - 1) / Tile, th = (h + Tile - 1) / Tile;
        var tileErr = new double[tw * th];
        double sum = 0;
        long count = 0;
        int max = 0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4;
                if (pa[i + 3] < 8 && pb[i + 3] < 8)
                    continue;
                double e = 0;
                for (int c = 0; c < 3; c++)
                {
                    int d = pa[i + c] - pb[i + c];
                    e += d * d;
                    int ad = d < 0 ? -d : d;
                    if (ad > max) max = ad;
                }
                int da = pa[i + 3] - pb[i + 3];
                e += da * da;
                sum += e;
                count += 4;
                tileErr[(y / Tile) * tw + x / Tile] += e;
            }
        }

        row.MaxErr = max;
        if (count == 0)
        {
            row.Psnr = 99;
            return;
        }
        double mse = sum / count;
        row.Psnr = mse <= 1e-9 ? 99 : 10 * Math.Log10(255.0 * 255.0 / mse);

        int best = 0;
        for (int i = 1; i < tileErr.Length; i++)
            if (tileErr[i] > tileErr[best])
                best = i;
        row.WorstTile = new RectInt((best % tw) * Tile, (best / tw) * Tile, Math.Min(Tile, w - (best % tw) * Tile), Math.Min(Tile, h - (best / tw) * Tile));
        row.WorstTileErr = tileErr[best];
        row.Crop = SaveCropLater(row, a, b, w);
    }

    static readonly List<(Row row, byte[] png)> pendingCrops = new List<(Row, byte[])>();

    static string SaveCropLater(Row row, Texture2D a, Texture2D b, int w)
    {
        var t = row.WorstTile;
        int scale = 2;
        int cw = t.width * scale, ch = t.height * scale;
        var sheet = new Texture2D(cw * 3 + 8, ch, TextureFormat.RGBA32, false, false);
        var pa = a.GetRawTextureData<byte>();
        var pb = b.GetRawTextureData<byte>();
        var outData = new Color32[(cw * 3 + 8) * ch];
        for (int y = 0; y < ch; y++)
        {
            for (int x = 0; x < cw; x++)
            {
                int sxp = t.x + x / scale, syp = t.y + y / scale;
                int i = (syp * w + sxp) * 4;
                var ca = Flatten(pa, i);
                var cb = Flatten(pb, i);
                var cd = new Color32(
                    (byte)Math.Min(255, Math.Abs(ca.r - cb.r) * 4),
                    (byte)Math.Min(255, Math.Abs(ca.g - cb.g) * 4),
                    (byte)Math.Min(255, Math.Abs(ca.b - cb.b) * 4), 255);
                outData[y * (cw * 3 + 8) + x] = ca;
                outData[y * (cw * 3 + 8) + cw + 4 + x] = cb;
                outData[y * (cw * 3 + 8) + cw * 2 + 8 + x] = cd;
            }
        }
        sheet.SetPixels32(outData);
        sheet.Apply(false);
        pendingCrops.Add((row, sheet.EncodeToPNG()));
        if (pendingCrops.Count > CropCount * 2)
        {
            var keep = pendingCrops.OrderBy(c => c.row.Psnr).Take(CropCount).ToList();
            foreach (var c in pendingCrops.Except(keep))
                c.row.Crop = "";
            pendingCrops.Clear();
            pendingCrops.AddRange(keep);
        }
        UnityEngine.Object.DestroyImmediate(sheet);
        return "pending";
    }

    static Color32 Flatten(NativeArray<byte> p, int i)
    {
        byte bg = 96;
        int a = p[i + 3];
        return new Color32(
            (byte)Math.Min(255, p[i] + bg * (255 - a) / 255),
            (byte)Math.Min(255, p[i + 1] + bg * (255 - a) / 255),
            (byte)Math.Min(255, p[i + 2] + bg * (255 - a) / 255), 255);
    }

    static HashSet<string> MenuOnlyTextures()
    {
        var menu = new HashSet<string>();
        var game = new HashSet<string>();
        foreach (var s in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            bool isMenu = s.path.Replace('\\', '/').Contains("/Menus/");
            foreach (var d in AssetDatabase.GetDependencies(s.path, true))
                (isMenu ? menu : game).Add(d);
        }
        var resources = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/") && !AssetDatabase.IsValidFolder(p)).ToArray();
        if (resources.Length > 0)
            foreach (var d in AssetDatabase.GetDependencies(resources, true))
                game.Add(d);
        menu.ExceptWith(game);
        return menu;
    }

    static Dictionary<string, string> AtlasMembership()
    {
        var map = new Dictionary<string, string>();
        foreach (var atlas in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && (p.EndsWith(".spriteatlas") || p.EndsWith(".spriteatlasv2"))))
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
                        map[AssetDatabase.GUIDToAssetPath(g)] = atlas;
                else
                    map[p] = atlas;
            }
        }
        return map;
    }

    static void Write(List<Row> rows, string label, bool rendered)
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv);
        string dir = System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "TextureAudit", $"{label}_{stamp}");
        Directory.CreateDirectory(dir);

        if (rendered)
        {
            var worst = pendingCrops.OrderBy(c => c.row.Psnr).Take(CropCount).ToList();
            int n = 0;
            foreach (var (row, png) in worst)
            {
                n++;
                string name = $"{n:000}_{System.IO.Path.GetFileNameWithoutExtension(row.Path)}.png";
                File.WriteAllBytes(System.IO.Path.Combine(dir, name), png);
                row.Crop = name;
            }
            foreach (var r in rows.Where(r => r.Crop == "pending"))
                r.Crop = "";
            pendingCrops.Clear();
        }

        var sb = new StringBuilder();
        sb.AppendLine("Path,Atlas,MenuOnly,PPU,SrcW,SrcH,ImpW,ImpH,TexelsPerUnit,Sprite,PSNR,MaxErr,Crop,Note");
        foreach (var r in rows.OrderBy(r => r.Psnr < 0 ? 999 : r.Psnr))
        {
            sb.AppendLine(string.Join(",", new[]
            {
                Csv(r.Path), Csv(System.IO.Path.GetFileNameWithoutExtension(r.Atlas)), r.MenuOnly ? "1" : "0", r.Ppu.ToString("0.###", Inv),
                r.SrcW.ToString(Inv), r.SrcH.ToString(Inv), r.ImpW.ToString(Inv), r.ImpH.ToString(Inv),
                r.Density.ToString("0.0", Inv), Csv(r.Sprite),
                r.Psnr < 0 ? "" : r.Psnr.ToString("0.0", Inv), r.MaxErr < 0 ? "" : r.MaxErr.ToString(Inv), Csv(r.Crop), Csv(r.Note)
            }));
        }
        string csv = System.IO.Path.Combine(dir, $"{label}.csv");
        File.WriteAllText(csv, sb.ToString(), Encoding.UTF8);
        Debug.Log($"[Texture Review] {rows.Count} textures. Report: {csv}");
        EditorUtility.RevealInFinder(csv);
    }

    static string Csv(string s) => string.IsNullOrEmpty(s) ? "" : s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
