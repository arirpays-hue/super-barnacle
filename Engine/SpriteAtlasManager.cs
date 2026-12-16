using System;
using System.Collections.Generic;
using System.IO;
using Android.Content.Res;
using Android.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XnaColor = Microsoft.Xna.Framework.Color;
using XnaRect = Microsoft.Xna.Framework.Rectangle;

namespace MetalSlugCSharp.Engine;

/// <summary>
/// V5 Mega Modular Asset Engine (6 Brand-New 100+ Model Sheets = 650+ Sprites & Modular Parts!):
/// 1. modular_characters_spritesheet.png  (165 modular Hero & Rebel heads, torsos, legs, weapon-arms & full frames)
/// 2. modular_vehicles_fx_spritesheet.png (130+ modular Tank, Helicopter, Boss parts + Explosions, Fire, Crates, Flags, Dust)
/// 3. modular_weapons_pickups_spritesheet.png (168 weapons, flashes, projectiles, 40-frame POW, 1UP/Medkit, Bridges, Barrels)
/// 4. mega_expansion_spritesheet.png      (125 Paratroopers, Mech Walker, Drones, Bunkers, Palms, Tents, Gems, Fire/Smoke)
/// 5. parallax_layers_spritesheet.png     (3 True Independent Multi-Layer Parallax Bands)
/// 6. slug_vehicles_mega_spritesheet.png  (140+ Rideable Metal Slug Tank parts, Swiveling Vulcan, Trucks, Bombers, Wrenches)
/// </summary>
public sealed class SpriteAtlasManager : IDisposable
{
    public Texture2D Pixel { get; }

    public Texture2D? CharSheet { get; private set; }
    public List<List<XnaRect>> CharRows { get; private set; } = new();

    public Texture2D? VehFxSheet { get; private set; }
    public List<List<XnaRect>> VehFxRows { get; private set; } = new();
    public List<List<List<XnaRect>>> VehFxSubCells { get; private set; } = new();

    public Texture2D? WeaponsSheet { get; private set; }
    public List<List<XnaRect>> WeaponsRows { get; private set; } = new();

    public Texture2D? MegaSheet { get; private set; }
    public List<List<XnaRect>> MegaRows { get; private set; } = new();
    public List<List<List<XnaRect>>> MegaSubCells { get; private set; } = new();

    public Texture2D? ParallaxSheet { get; private set; }
    public List<XnaRect> ParallaxBands { get; private set; } = new();

    public Texture2D? SlugSheet { get; private set; }
    public List<List<XnaRect>> SlugRows { get; private set; } = new();
    public List<List<List<XnaRect>>> SlugSubCells { get; private set; } = new();

    public bool HasChars => CharSheet != null && CharRows.Count >= 10;
    public bool HasVehFx => VehFxSheet != null && VehFxRows.Count >= 6;
    public bool HasWeapons => WeaponsSheet != null && WeaponsRows.Count >= 9;
    public bool HasMega => MegaSheet != null && MegaRows.Count >= 7;
    public bool HasParallax => ParallaxSheet != null && ParallaxBands.Count >= 3;
    public bool HasSlug => SlugSheet != null && SlugRows.Count >= 5;

    public int TotalSpriteCount { get; private set; }
    public string LoadedSummary { get; private set; } = "";

    private readonly GraphicsDevice _gd;
    private readonly AssetManager? _androidAssets;
    private readonly List<Texture2D> _ownedTextures = new();

    public SpriteAtlasManager(GraphicsDevice gd, AssetManager? androidAssets)
    {
        _gd = gd;
        _androidAssets = androidAssets;
        Pixel = new Texture2D(gd, 1, 1);
        Pixel.SetData(new[] { XnaColor.White });
        _ownedTextures.Add(Pixel);

        LoadAllModularSheets();
    }

    private void LoadAllModularSheets()
    {
        List<string> discovered = DiscoverAssetImages();
        int loaded = 0;
        int totalParts = 0;

        var cRes = TryLoadSheet(discovered, new[] { "modular_characters_spritesheet", "modular_characters" }, needSubCells: false);
        if (cRes != null) { CharSheet = cRes.Value.tex; CharRows = cRes.Value.rows; loaded++; totalParts += CountSprites(CharRows); }

        var vRes = TryLoadSheet(discovered, new[] { "modular_vehicles_fx_spritesheet", "modular_vehicles" }, needSubCells: true);
        if (vRes != null) { VehFxSheet = vRes.Value.tex; VehFxRows = vRes.Value.rows; VehFxSubCells = vRes.Value.subCells!; loaded++; totalParts += CountSubSprites(VehFxSubCells); }

        var wRes = TryLoadSheet(discovered, new[] { "modular_weapons_pickups_spritesheet", "modular_weapons" }, needSubCells: false);
        if (wRes != null) { WeaponsSheet = wRes.Value.tex; WeaponsRows = wRes.Value.rows; loaded++; totalParts += CountSprites(WeaponsRows); }

        var mRes = TryLoadSheet(discovered, new[] { "mega_expansion_spritesheet", "mega_expansion" }, needSubCells: true);
        if (mRes != null) { MegaSheet = mRes.Value.tex; MegaRows = mRes.Value.rows; MegaSubCells = mRes.Value.subCells!; loaded++; totalParts += CountSubSprites(MegaSubCells); }

        var sRes = TryLoadSheet(discovered, new[] { "slug_vehicles_mega_spritesheet", "slug_vehicles" }, needSubCells: true);
        if (sRes != null) { SlugSheet = sRes.Value.tex; SlugRows = sRes.Value.rows; SlugSubCells = sRes.Value.subCells!; loaded++; totalParts += CountSubSprites(SlugSubCells); }

        // 3-Layer Parallax Background Sheet
        string? pMatch = FindMatch(discovered, new[] { "parallax_layers_spritesheet", "parallax_layers", "parallax" });
        if (pMatch != null)
        {
            var decoded = DecodeAndroidAsset(pMatch, cleanWhiteBg: false);
            if (decoded != null)
            {
                ParallaxSheet = decoded.Value.tex;
                ParallaxBands = SpriteSheetSlicer.SliceParallaxBands(decoded.Value.rawPixels, decoded.Value.w, decoded.Value.h);
                loaded++;
                totalParts += ParallaxBands.Count;
            }
        }

        TotalSpriteCount = totalParts;
        LoadedSummary = $"V5 MODULAR: {loaded}/6 ({totalParts} PARTS)";
    }

    private static int CountSprites(List<List<XnaRect>> rows)
    {
        int n = 0;
        foreach (var r in rows) n += r.Count;
        return n;
    }

    private static int CountSubSprites(List<List<List<XnaRect>>> cells)
    {
        int n = 0;
        foreach (var r in cells)
            foreach (var c in r) n += c.Count;
        return n;
    }

    private List<string> DiscoverAssetImages()
    {
        List<string> results = new();
        if (_androidAssets == null) return results;

        void Scan(string path, int depth)
        {
            if (depth > 2) return;
            try
            {
                string[]? entries = _androidAssets.List(path);
                if (entries == null) return;
                foreach (string entry in entries)
                {
                    string full = string.IsNullOrEmpty(path) ? entry : $"{path}/{entry}";
                    string lower = entry.ToLowerInvariant();
                    if (lower.EndsWith(".png") || lower.EndsWith(".jpg") || lower.EndsWith(".jpeg") || lower.EndsWith(".webp"))
                        results.Add(full);
                    else if (!entry.Contains('.') && lower != "webkit" && lower != "images" && lower != "sounds")
                        Scan(full, depth + 1);
                }
            }
            catch { }
        }
        Scan("", 0);
        return results;
    }

    private string? FindMatch(List<string> discovered, string[] keywords)
    {
        foreach (string kw in keywords)
            foreach (string path in discovered)
                if (System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant() == kw)
                    return path;

        foreach (string kw in keywords)
            foreach (string path in discovered)
                if (System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Contains(kw))
                    return path;

        return null;
    }

    private (Texture2D tex, List<List<XnaRect>> rows, List<List<List<XnaRect>>>? subCells)? TryLoadSheet(
        List<string> discovered, string[] keywords, bool needSubCells)
    {
        string? match = FindMatch(discovered, keywords);
        if (match == null) return null;

        var decoded = DecodeAndroidAsset(match, cleanWhiteBg: true);
        if (decoded == null) return null;

        var (tex, rawPixels, w, h) = decoded.Value;
        var rows = SpriteSheetSlicer.SliceIntoRows(rawPixels, w, h);
        List<List<List<XnaRect>>>? sub = needSubCells ? SpriteSheetSlicer.SliceIntoSubCells(rawPixels, w, h, rows) : null;
        return (tex, rows, sub);
    }

    private (Texture2D tex, XnaColor[] rawPixels, int w, int h)? DecodeAndroidAsset(string assetPath, bool cleanWhiteBg)
    {
        if (_androidAssets == null) return null;
        try
        {
            int sampleSize = 1;
            using (Stream boundsStream = _androidAssets.Open(assetPath))
            {
                var boundsOpts = new BitmapFactory.Options { InJustDecodeBounds = true };
                BitmapFactory.DecodeStream(boundsStream, null, boundsOpts);
                int maxDim = Math.Max(boundsOpts.OutWidth, boundsOpts.OutHeight);
                while (maxDim / sampleSize > 2048)
                    sampleSize *= 2;
            }

            Bitmap? bmp;
            using (Stream dataStream = _androidAssets.Open(assetPath))
            {
                var opts = new BitmapFactory.Options
                {
                    InScaled = false,
                    InSampleSize = sampleSize,
                    InPreferredConfig = Bitmap.Config.Argb8888,
                    InPremultiplied = false
                };
                bmp = BitmapFactory.DecodeStream(dataStream, null, opts);
            }
            if (bmp == null) return null;

            int w = bmp.Width;
            int h = bmp.Height;
            int[] argb = new int[w * h];
            bmp.GetPixels(argb, 0, w, 0, 0, w, h);
            bmp.Recycle();
            bmp.Dispose();

            XnaColor[] straight = new XnaColor[w * h];
            for (int i = 0; i < argb.Length; i++)
            {
                int c = argb[i];
                straight[i] = new XnaColor(
                    (byte)((c >> 16) & 0xFF),
                    (byte)((c >> 8) & 0xFF),
                    (byte)(c & 0xFF),
                    (byte)((c >> 24) & 0xFF));
            }

            if (cleanWhiteBg)
                SpriteSheetSlicer.CleanBackgroundInPlace(straight, w, h);

            XnaColor[] premul = new XnaColor[w * h];
            for (int i = 0; i < straight.Length; i++)
            {
                XnaColor p = straight[i];
                premul[i] = XnaColor.FromNonPremultiplied(p.R, p.G, p.B, p.A);
            }

            Texture2D tex = new(_gd, w, h, false, SurfaceFormat.Color);
            tex.SetData(premul);
            _ownedTextures.Add(tex);
            return (tex, straight, w, h);
        }
        catch
        {
            return null;
        }
    }

    public static XnaRect? GetRect(List<List<XnaRect>> rows, int rowIdx, int colIdx)
    {
        if (rowIdx < 0 || rowIdx >= rows.Count) return null;
        var row = rows[rowIdx];
        if (row.Count == 0) return null;
        return row[Math.Clamp(colIdx, 0, row.Count - 1)];
    }

    public static XnaRect? GetSubRect(List<List<List<XnaRect>>> cells, int rowIdx, int colIdx, int subIdx)
    {
        if (rowIdx < 0 || rowIdx >= cells.Count) return null;
        var row = cells[rowIdx];
        if (row.Count == 0) return null;
        var cell = row[Math.Clamp(colIdx, 0, row.Count - 1)];
        if (cell.Count == 0) return null;
        return cell[Math.Clamp(subIdx, 0, cell.Count - 1)];
    }

    public static bool DrawFoot(
        SpriteBatch sb, Texture2D? sheet, XnaRect? src, Vector2 footPos, float targetH,
        bool flipX, XnaColor tint, float scaleXMult = 1f, float scaleYMult = 1f)
    {
        if (sheet == null || !src.HasValue) return false;
        XnaRect r = src.Value;
        float s = targetH / Math.Max(1, r.Height);
        Vector2 origin = new(r.Width * 0.5f, r.Height);
        SpriteEffects fx = flipX ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        sb.Draw(sheet, footPos, r, tint, 0f, origin, new Vector2(s * scaleXMult, s * scaleYMult), fx, 0f);
        return true;
    }

    public static bool DrawCentered(
        SpriteBatch sb, Texture2D? sheet, XnaRect? src, Vector2 centerPos, float targetH,
        float rotation, bool flipX, bool flipY, XnaColor tint)
    {
        if (sheet == null || !src.HasValue) return false;
        XnaRect r = src.Value;
        float s = targetH / Math.Max(1, r.Height);
        Vector2 origin = new(r.Width * 0.5f, r.Height * 0.5f);
        SpriteEffects fx = SpriteEffects.None;
        if (flipX) fx |= SpriteEffects.FlipHorizontally;
        if (flipY) fx |= SpriteEffects.FlipVertically;
        sb.Draw(sheet, centerPos, r, tint, rotation, origin, s, fx, 0f);
        return true;
    }

    /// <summary>
    /// Draws a shoulder-pivoted modular arm/gun part so the shoulder joint stays locked onto the character's torso!
    /// pivotNormX/Y are normalized 0..1 coordinates inside the sprite (e.g. 0.16, 0.35 = shoulder socket on left edge).
    /// </summary>
    public static bool DrawPivoted(
        SpriteBatch sb, Texture2D? sheet, XnaRect? src, Vector2 pivotWorldPos, float targetH,
        float rotation, float pivotNormX, float pivotNormY, bool flipY, XnaColor tint)
    {
        if (sheet == null || !src.HasValue) return false;
        XnaRect r = src.Value;
        float s = targetH / Math.Max(1, r.Height);
        float oy = flipY ? (1f - pivotNormY) * r.Height : pivotNormY * r.Height;
        Vector2 origin = new(pivotNormX * r.Width, oy);
        SpriteEffects fx = flipY ? SpriteEffects.FlipVertically : SpriteEffects.None;
        sb.Draw(sheet, pivotWorldPos, r, tint, rotation, origin, s, fx, 0f);
        return true;
    }

    public void Dispose()
    {
        foreach (var t in _ownedTextures) t.Dispose();
        _ownedTextures.Clear();
    }
}
