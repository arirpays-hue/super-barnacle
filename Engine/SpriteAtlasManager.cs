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
/// Android APK Hybrid Asset Engine (v3):
/// Supports all 7 Nano Banana sheets:
/// 1. hero_spritesheet.png
/// 2. enemy_spritesheet.png
/// 3. vehicles_boss_spritesheet.png
/// 4. pow_pickups_spritesheet.png
/// 5. background_warzone.jpg
/// 6. weapons_projectiles_spritesheet.png (Row 0: Weapons+Flashes, Row 1: Projectiles, Row 2: Medkit/1UP/Heart/Parachute)
/// 7. props_platforms_spritesheet.png (Row 0: Wood Bridge, Row 1: Stone Bridge, Row 2: Sandbags/Barrel/Box/Campfire)
/// </summary>
public sealed class SpriteAtlasManager : IDisposable
{
    public Texture2D Pixel { get; }

    public Texture2D? HeroSheet { get; private set; }
    public List<List<XnaRect>> HeroRows { get; private set; } = new();

    public Texture2D? EnemySheet { get; private set; }
    public List<List<XnaRect>> EnemyRows { get; private set; } = new();

    public Texture2D? VehiclesSheet { get; private set; }
    public List<List<XnaRect>> VehicleRows { get; private set; } = new();

    public Texture2D? PowSheet { get; private set; }
    public List<List<XnaRect>> PowRows { get; private set; } = new();

    public Texture2D? WeaponsSheet { get; private set; }
    public List<List<XnaRect>> WeaponRows { get; private set; } = new();

    public Texture2D? PropsSheet { get; private set; }
    public List<List<XnaRect>> PropsRows { get; private set; } = new();

    public Texture2D? BackgroundWarzone { get; private set; }

    public bool UsingNanoBananaHero => HeroSheet != null && HeroRows.Count >= 4;
    public bool UsingNanoBananaEnemy => EnemySheet != null && EnemyRows.Count >= 4;
    public bool UsingNanoBananaVehicles => VehiclesSheet != null && VehicleRows.Count >= 3;
    public bool UsingNanoBananaPow => PowSheet != null && PowRows.Count >= 2;
    public bool UsingNanoBananaWeapons => WeaponsSheet != null && WeaponRows.Count >= 3;
    public bool UsingNanoBananaProps => PropsSheet != null && PropsRows.Count >= 3;
    public bool UsingNanoBananaBg => BackgroundWarzone != null;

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

        LoadAllAssets();
    }

    private void LoadAllAssets()
    {
        List<string> discoveredImages = DiscoverAssetImages();
        int loadedSheets = 0;

        var heroRes = TryLoadSheetByKeywords(discoveredImages, new[] { "hero_spritesheet", "hero", "commando" }, expectedRows: 4);
        if (heroRes.tex != null) { HeroSheet = heroRes.tex; HeroRows = heroRes.rows; loadedSheets++; }

        var enemyRes = TryLoadSheetByKeywords(discoveredImages, new[] { "enemy_spritesheet", "enemy", "rebel" }, expectedRows: 4);
        if (enemyRes.tex != null) { EnemySheet = enemyRes.tex; EnemyRows = enemyRes.rows; loadedSheets++; }

        var vehRes = TryLoadSheetByKeywords(discoveredImages, new[] { "vehicles_boss_spritesheet", "vehicles", "boss", "tank" }, expectedRows: 3);
        if (vehRes.tex != null) { VehiclesSheet = vehRes.tex; VehicleRows = vehRes.rows; loadedSheets++; }

        var powRes = TryLoadSheetByKeywords(discoveredImages, new[] { "pow_pickups_spritesheet", "pow", "prisoner" }, expectedRows: 2);
        if (powRes.tex != null) { PowSheet = powRes.tex; PowRows = powRes.rows; loadedSheets++; }

        var weapRes = TryLoadSheetByKeywords(discoveredImages, new[] { "weapons_projectiles_spritesheet", "weapons", "projectiles", "bullets" }, expectedRows: 3);
        if (weapRes.tex != null) { WeaponsSheet = weapRes.tex; WeaponRows = weapRes.rows; loadedSheets++; }

        var propsRes = TryLoadSheetByKeywords(discoveredImages, new[] { "props_platforms_spritesheet", "props", "platforms", "tileset" }, expectedRows: 3);
        if (propsRes.tex != null) { PropsSheet = propsRes.tex; PropsRows = propsRes.rows; loadedSheets++; }

        var bgRes = TryLoadRawByKeywords(discoveredImages, new[] { "background_warzone", "background", "warzone", "bg" });
        if (bgRes != null) { BackgroundWarzone = bgRes; loadedSheets++; }

        LoadedSummary = loadedSheets > 0
            ? $"NANO BANANA: {loadedSheets}/7"
            : $"FALLBACK ({discoveredImages.Count} IMGS)";
    }

    private List<string> DiscoverAssetImages()
    {
        List<string> results = new();
        if (_androidAssets == null) return results;

        void ScanFolder(string path, int depth)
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
                        ScanFolder(full, depth + 1);
                }
            }
            catch { }
        }

        ScanFolder("", 0);
        return results;
    }

    private string? FindMatchingAsset(List<string> discovered, string[] keywords)
    {
        foreach (string kw in keywords)
            foreach (string assetPath in discovered)
                if (System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant() == kw)
                    return assetPath;

        foreach (string kw in keywords)
            foreach (string assetPath in discovered)
                if (System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant().Contains(kw))
                    return assetPath;

        return null;
    }

    private (Texture2D? tex, List<List<XnaRect>> rows) TryLoadSheetByKeywords(List<string> discovered, string[] keywords, int expectedRows)
    {
        string? match = FindMatchingAsset(discovered, keywords);
        if (match == null) return (null, new List<List<XnaRect>>());

        var decoded = DecodeAndroidAsset(match, cleanWhiteBg: true);
        if (decoded == null) return (null, new List<List<XnaRect>>());

        var (tex, rawPixels, w, h) = decoded.Value;
        var rows = SpriteSheetSlicer.SliceIntoRows(rawPixels, w, h, expectedRows);
        return (tex, rows);
    }

    private Texture2D? TryLoadRawByKeywords(List<string> discovered, string[] keywords)
    {
        string? match = FindMatchingAsset(discovered, keywords);
        if (match == null) return null;
        return DecodeAndroidAsset(match, cleanWhiteBg: false)?.tex;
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

            XnaColor[] straightPixels = new XnaColor[w * h];
            for (int i = 0; i < argb.Length; i++)
            {
                int c = argb[i];
                straightPixels[i] = new XnaColor(
                    (byte)((c >> 16) & 0xFF),
                    (byte)((c >> 8) & 0xFF),
                    (byte)(c & 0xFF),
                    (byte)((c >> 24) & 0xFF));
            }

            if (cleanWhiteBg)
                SpriteSheetSlicer.CleanBackgroundInPlace(straightPixels, w, h);

            XnaColor[] premulPixels = new XnaColor[w * h];
            for (int i = 0; i < straightPixels.Length; i++)
            {
                XnaColor p = straightPixels[i];
                premulPixels[i] = XnaColor.FromNonPremultiplied(p.R, p.G, p.B, p.A);
            }

            Texture2D tex = new(_gd, w, h, false, SurfaceFormat.Color);
            tex.SetData(premulPixels);
            _ownedTextures.Add(tex);
            return (tex, straightPixels, w, h);
        }
        catch
        {
            return null;
        }
    }

    public static bool DrawSheetFrame(
        SpriteBatch sb,
        Texture2D? sheet,
        List<List<XnaRect>> rows,
        int rowIndex,
        int frameIndex,
        Vector2 footPos,
        float targetHeight,
        bool flipX,
        XnaColor tint,
        float scaleXMult = 1f,
        float scaleYMult = 1f)
    {
        if (sheet == null || rowIndex < 0 || rowIndex >= rows.Count) return false;
        var row = rows[rowIndex];
        if (row.Count == 0) return false;

        XnaRect src = row[Math.Abs(frameIndex) % row.Count];
        float baseScale = targetHeight / Math.Max(1, src.Height);
        Vector2 scaleVec = new(baseScale * scaleXMult, baseScale * scaleYMult);
        Vector2 origin = new(src.Width * 0.5f, src.Height);
        SpriteEffects fx = flipX ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        sb.Draw(sheet, footPos, src, tint, 0f, origin, scaleVec, fx, 0f);
        return true;
    }

    public static bool DrawSheetFrameCentered(
        SpriteBatch sb,
        Texture2D? sheet,
        List<List<XnaRect>> rows,
        int rowIndex,
        int frameIndex,
        Vector2 centerPos,
        float targetHeight,
        float rotation,
        bool flipX,
        bool flipY,
        XnaColor tint)
    {
        if (sheet == null || rowIndex < 0 || rowIndex >= rows.Count) return false;
        var row = rows[rowIndex];
        if (row.Count == 0) return false;

        XnaRect src = row[Math.Abs(frameIndex) % row.Count];
        float scale = targetHeight / Math.Max(1, src.Height);
        Vector2 origin = new(src.Width * 0.5f, src.Height * 0.5f);
        SpriteEffects fx = SpriteEffects.None;
        if (flipX) fx |= SpriteEffects.FlipHorizontally;
        if (flipY) fx |= SpriteEffects.FlipVertically;
        sb.Draw(sheet, centerPos, src, tint, rotation, origin, scale, fx, 0f);
        return true;
    }

    public void Dispose()
    {
        foreach (var t in _ownedTextures)
            t.Dispose();
        _ownedTextures.Clear();
    }
}
