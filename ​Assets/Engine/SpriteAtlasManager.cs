using System;
using System.Collections.Generic;
using System.IO;
using Android.Content.Res;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MetalSlugCSharp.Engine;

/// <summary>
/// Android APK Hybrid Asset Engine:
/// 1. Reads Nano Banana sprite sheets packed inside the APK's Assets/ folder via Android AssetManager.
/// 2. Copies streams to a seekable MemoryStream before Texture2D.FromStream (prevents Android stream crash!).
/// 3. Missing files seamlessly fall back to built-in animated pixel-art sprites.
/// </summary>
public sealed class SpriteAtlasManager : IDisposable
{
    public Texture2D Pixel { get; }

    public Texture2D? HeroSheet { get; private set; }
    public List<List<Rectangle>> HeroRows { get; private set; } = new();

    public Texture2D? EnemySheet { get; private set; }
    public List<List<Rectangle>> EnemyRows { get; private set; } = new();

    public Texture2D? VehiclesSheet { get; private set; }
    public List<List<Rectangle>> VehicleRows { get; private set; } = new();

    public Texture2D? PowSheet { get; private set; }
    public List<List<Rectangle>> PowRows { get; private set; } = new();

    public Texture2D? BackgroundWarzone { get; private set; }

    public bool UsingNanoBananaHero => HeroSheet != null && HeroRows.Count >= 4;
    public bool UsingNanoBananaEnemy => EnemySheet != null && EnemyRows.Count >= 4;
    public bool UsingNanoBananaVehicles => VehiclesSheet != null && VehicleRows.Count >= 3;
    public bool UsingNanoBananaPow => PowSheet != null && PowRows.Count >= 2;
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
        Pixel.SetData(new[] { Color.White });
        _ownedTextures.Add(Pixel);

        LoadAllAssets();
    }

    private void LoadAllAssets()
    {
        int loadedSheets = 0;

        HeroSheet = TryLoadSheet(new[] { "hero_spritesheet.png", "hero_spritesheet.jpg" });
        if (HeroSheet != null) { HeroRows = SpriteSheetSlicer.SliceIntoRows(HeroSheet, 4); loadedSheets++; }

        EnemySheet = TryLoadSheet(new[] { "enemy_spritesheet.png", "enemy_spritesheet.jpg" });
        if (EnemySheet != null) { EnemyRows = SpriteSheetSlicer.SliceIntoRows(EnemySheet, 4); loadedSheets++; }

        VehiclesSheet = TryLoadSheet(new[] { "vehicles_boss_spritesheet.png", "vehicles_boss_spritesheet.jpg" });
        if (VehiclesSheet != null) { VehicleRows = SpriteSheetSlicer.SliceIntoRows(VehiclesSheet, 3); loadedSheets++; }

        PowSheet = TryLoadSheet(new[] { "pow_pickups_spritesheet.png", "pow_pickups_spritesheet.jpg" });
        if (PowSheet != null) { PowRows = SpriteSheetSlicer.SliceIntoRows(PowSheet, 2); loadedSheets++; }

        BackgroundWarzone = TryLoadRawTexture(new[] { "background_warzone.jpg", "background_warzone.jpeg", "background_warzone.png" });
        if (BackgroundWarzone != null) loadedSheets++;

        LoadedSummary = loadedSheets > 0
            ? $"NANO BANANA: {loadedSheets}/5"
            : "PIXEL-ART FALLBACK";
    }

    private Texture2D? TryLoadSheet(string[] names)
    {
        var raw = TryLoadRawTexture(names);
        if (raw == null) return null;
        var cleaned = SpriteSheetSlicer.CleanBackgroundIfOpaque(_gd, raw);
        if (cleaned != raw)
            _ownedTextures.Add(cleaned);
        return cleaned;
    }

    private Texture2D? TryLoadRawTexture(string[] names)
    {
        foreach (string name in names)
        {
            // 1. Primary path: Android APK Assets via AssetManager
            if (_androidAssets != null)
            {
                try
                {
                    using Stream assetStream = _androidAssets.Open(name);
                    using MemoryStream ms = new();
                    assetStream.CopyTo(ms);
                    ms.Position = 0;
                    var tex = Texture2D.FromStream(_gd, ms);
                    _ownedTextures.Add(tex);
                    return tex;
                }
                catch
                {
                    // Asset not present in APK yet; try next candidate
                }
            }

            // 2. Secondary path: MonoGame TitleContainer
            try
            {
                using Stream stream = TitleContainer.OpenStream(name);
                using MemoryStream ms = new();
                stream.CopyTo(ms);
                ms.Position = 0;
                var tex = Texture2D.FromStream(_gd, ms);
                _ownedTextures.Add(tex);
                return tex;
            }
            catch
            {
                // Ignore missing asset
            }
        }
        return null;
    }

    public static bool DrawSheetFrame(
        SpriteBatch sb,
        Texture2D? sheet,
        List<List<Rectangle>> rows,
        int rowIndex,
        int frameIndex,
        Vector2 footPos,
        float targetHeight,
        bool flipX,
        Color tint)
    {
        if (sheet == null || rowIndex < 0 || rowIndex >= rows.Count) return false;
        var row = rows[rowIndex];
        if (row.Count == 0) return false;

        Rectangle src = row[Math.Abs(frameIndex) % row.Count];
        float scale = targetHeight / Math.Max(1, src.Height);
        Vector2 origin = new(src.Width * 0.5f, src.Height);
        SpriteEffects fx = flipX ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        sb.Draw(sheet, footPos, src, tint, 0f, origin, scale, fx, 0f);
        return true;
    }

    public void Dispose()
    {
        foreach (var t in _ownedTextures)
            t.Dispose();
        _ownedTextures.Clear();
    }
}
