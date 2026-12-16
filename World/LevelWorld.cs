using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;
using MetalSlugCSharp.Entities;

namespace MetalSlugCSharp.World;

public sealed class LevelWorld
{
    public const float GroundY = 620f;
    public const float LevelWidth = 5400f;
    public const float MidCheckpointX = 2420f;
    public const float BossArenaStartX = 4120f;

    public List<Platform> Platforms { get; } = new();
    public List<RebelSoldier> Rebels { get; } = new();
    public List<Prisoner> Prisoners { get; } = new();
    public List<EnemyTank> Tanks { get; } = new();
    public List<EnemyHelicopter> Helicopters { get; } = new();
    public List<EnemyMechWalker> Mechs { get; } = new();
    public List<EnemyDrone> Drones { get; } = new();
    public List<SupplyCrate> Crates { get; } = new();
    public List<ExplosiveBarrel> Barrels { get; } = new();
    public List<PickupItem> Pickups { get; } = new();
    public PlayerMetalSlug SlugTank { get; private set; }
    public EndStageBoss Boss { get; private set; }

    public LevelWorld()
    {
        SlugTank = new PlayerMetalSlug(new Vector2(1540, GroundY));
        Boss = new EndStageBoss(new Vector2(5060, GroundY));
        BuildMissionOne();
    }

    public void BuildMissionOne()
    {
        Platforms.Clear();
        Rebels.Clear();
        Prisoners.Clear();
        Tanks.Clear();
        Helicopters.Clear();
        Mechs.Clear();
        Drones.Clear();
        Crates.Clear();
        Barrels.Clear();
        Pickups.Clear();

        Platforms.Add(new Platform(520, 488, 250, 26, isBridge: false));
        Platforms.Add(new Platform(1120, 468, 320, 28, isBridge: true));
        Platforms.Add(new Platform(1840, 482, 260, 26, isBridge: false));
        Platforms.Add(new Platform(2560, 460, 340, 28, isBridge: true));
        Platforms.Add(new Platform(3420, 482, 270, 26, isBridge: false));
        Platforms.Add(new Platform(4260, 486, 260, 26, isBridge: false));

        Crates.Add(new SupplyCrate { Pos = new Vector2(460, GroundY), DropKind = PickupKind.HeavyMachineGun });
        Crates.Add(new SupplyCrate { Pos = new Vector2(1260, 468), DropKind = PickupKind.Medkit });
        Crates.Add(new SupplyCrate { Pos = new Vector2(2150, GroundY), DropKind = PickupKind.Shotgun });
        Crates.Add(new SupplyCrate { Pos = new Vector2(2730, 460), DropKind = PickupKind.ExtraLife1Up });
        Crates.Add(new SupplyCrate { Pos = new Vector2(3320, GroundY), DropKind = PickupKind.RocketLauncher });
        Crates.Add(new SupplyCrate { Pos = new Vector2(3890, GroundY), DropKind = PickupKind.WrenchRepair });
        Crates.Add(new SupplyCrate { Pos = new Vector2(4030, GroundY), DropKind = PickupKind.Medkit });
        Crates.Add(new SupplyCrate { Pos = new Vector2(4380, 486), DropKind = PickupKind.RocketLauncher });

        // Bonus sparkling gems & gold along elevated platforms!
        Pickups.Add(new PickupItem { Pos = new Vector2(640, 488), Kind = PickupKind.RubyGem });
        Pickups.Add(new PickupItem { Pos = new Vector2(1960, 482), Kind = PickupKind.GoldCoin });
        Pickups.Add(new PickupItem { Pos = new Vector2(3540, 482), Kind = PickupKind.RubyGem });

        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(710, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(1490, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(2310, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(3090, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(3770, GroundY) });

        Prisoners.Add(new Prisoner(new Vector2(810, GroundY), PickupKind.HeavyMachineGun));
        Prisoners.Add(new Prisoner(new Vector2(1690, GroundY), PickupKind.Shotgun));
        Prisoners.Add(new Prisoner(new Vector2(2460, GroundY), PickupKind.Medkit));
        Prisoners.Add(new Prisoner(new Vector2(3190, GroundY), PickupKind.RocketLauncher));
        Prisoners.Add(new Prisoner(new Vector2(3930, GroundY), PickupKind.FlameShot));

        // Parked Rideable Metal Slug Tank!
        SlugTank = new PlayerMetalSlug(new Vector2(1540, GroundY));

        // Comedy Rebel Camps + Paratroopers!
        Rebels.Add(new RebelSoldier(new Vector2(655, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(755, GroundY), RebelIdleFlavor.ChattingOnCrate));
        Rebels.Add(new RebelSoldier(new Vector2(970, GroundY), RebelIdleFlavor.NappingZzz));

        Rebels.Add(new RebelSoldier(new Vector2(1280, GroundY), RebelIdleFlavor.BinocularsScout));
        Rebels.Add(new RebelSoldier(new Vector2(1435, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(1780, GroundY), RebelIdleFlavor.LeaningWithStraw, startParachute: true));

        Rebels.Add(new RebelSoldier(new Vector2(2040, GroundY), RebelIdleFlavor.NappingZzz));
        Rebels.Add(new RebelSoldier(new Vector2(2260, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(2370, GroundY), RebelIdleFlavor.BinocularsScout));

        Rebels.Add(new RebelSoldier(new Vector2(2880, GroundY), RebelIdleFlavor.ChattingOnCrate));
        Rebels.Add(new RebelSoldier(new Vector2(3040, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(3540, GroundY), RebelIdleFlavor.NappingZzz));
        Rebels.Add(new RebelSoldier(new Vector2(3720, GroundY), RebelIdleFlavor.LeaningWithStraw));
        Rebels.Add(new RebelSoldier(new Vector2(3830, GroundY), RebelIdleFlavor.ChattingOnCrate));

        // Modular Enemy Vehicles: Tanks, Helicopter, Mech Walker & Combat Drones!
        Tanks.Add(new EnemyTank(new Vector2(1950, GroundY)));
        Tanks.Add(new EnemyTank(new Vector2(3420, GroundY)));
        Helicopters.Add(new EnemyHelicopter(new Vector2(2780, 210)));
        Mechs.Add(new EnemyMechWalker(new Vector2(3150, GroundY)));
        Drones.Add(new EnemyDrone(new Vector2(1320, 290)));
        Drones.Add(new EnemyDrone(new Vector2(3620, 280)));

        Boss = new EndStageBoss(new Vector2(5060, GroundY));
    }

    /// <summary>
    /// TRUE 3-LAYER MULTI-DEPTH PARALLAX BACKGROUND!
    /// Uses parallax_layers_spritesheet.png (Band 0: Sky+Mountains @ 0.14x, Band 1: Ruined City @ 0.36x, Band 2: Near Bridges+Jeeps @ 0.65x).
    /// </summary>
    public void DrawParallaxBackground(SpriteBatch sb, SpriteAtlasManager atlas, float cameraX, int screenW, int screenH, float worldTime)
    {
        var px = atlas.Pixel;

        if (atlas.HasParallax && atlas.ParallaxSheet != null)
        {
            // Band 0: Sunset Sky & Burning Mountains (0.14x parallax)
            DrawTiledBand(sb, atlas.ParallaxSheet, atlas.ParallaxBands[0], cameraX * 0.14f, 0, screenW, 430);
            // Warm atmospheric horizon fill behind lower bands
            sb.Draw(px, new Rectangle(0, 415, screenW, screenH - 415), new Color(172, 118, 76));
            // Band 1: Mid-ground Ruined Sandstone City & Watchtowers (0.36x parallax)
            DrawTiledBand(sb, atlas.ParallaxSheet, atlas.ParallaxBands[1], cameraX * 0.36f, 225, screenW, 345);
            // Band 2: Near-ground Stone Arches, Sandbags & Wrecked Jeeps (0.65x parallax)
            DrawTiledBand(sb, atlas.ParallaxSheet, atlas.ParallaxBands[2], cameraX * 0.65f, 365, screenW, 295);
            return;
        }

        // Rich multi-layer procedural desert sunset fallback if parallax_layers_spritesheet.png hasn't been added yet
        for (int y = 0; y < screenH; y += 8)
        {
            float t = (float)y / screenH;
            Color sky = Color.Lerp(new Color(62, 26, 68), new Color(238, 128, 58), Math.Clamp(t * 1.25f, 0f, 1f));
            sb.Draw(px, new Rectangle(0, y, screenW, 8), sky);
        }
        float mScroll = -(cameraX * 0.16f) % 440f;
        for (float x = mScroll - 440; x < screenW + 440; x += 440)
        {
            for (int i = 0; i < 250; i += 8)
            {
                int w = (int)((float)i / 250f * 340f);
                sb.Draw(px, new Rectangle((int)x + 170 - w / 2, 430 - 250 + i, Math.Max(8, w), 8), new Color(112, 58, 66));
            }
        }
        float cScroll = -(cameraX * 0.42f) % 520f;
        for (float x = cScroll - 520; x < screenW + 520; x += 520)
        {
            sb.Draw(px, new Rectangle((int)x + 30, 320, 150, 300), new Color(158, 116, 76));
            sb.Draw(px, new Rectangle((int)x + 240, 370, 210, 250), new Color(138, 102, 68));
        }
    }

    private static void DrawTiledBand(SpriteBatch sb, Texture2D sheet, Rectangle src, float scrollOffset, int destY, int screenW, int destH)
    {
        float scale = (float)destH / Math.Max(1, src.Height);
        int drawW = Math.Max(1, (int)(src.Width * scale));
        float scroll = -(scrollOffset % drawW);
        if (scroll > 0) scroll -= drawW;
        for (float x = scroll; x < screenW + drawW; x += drawW)
            sb.Draw(sheet, new Rectangle((int)x, destY, drawW + 2, destH), src, Color.White);
    }

    public void DrawForegroundWorld(SpriteBatch sb, SpriteAtlasManager atlas, float cameraX, int screenW)
    {
        var px = atlas.Pixel;
        int startX = Math.Max(0, (int)cameraX - 120);
        int endX = Math.Min((int)LevelWidth, (int)cameraX + screenW + 120);

        sb.Draw(px, new Rectangle(startX, (int)GroundY, endX - startX, 110), new Color(76, 56, 40) * 0.94f);
        sb.Draw(px, new Rectangle(startX, (int)GroundY, endX - startX, 8), new Color(156, 132, 98) * 0.90f);
        sb.Draw(px, new Rectangle(startX, (int)GroundY + 8, endX - startX, 4), new Color(52, 38, 26) * 0.88f);

        for (int tx = (startX / 64) * 64; tx < endX; tx += 64)
        {
            sb.Draw(px, new Rectangle(tx, (int)GroundY + 12, 56, 8), new Color(96, 76, 56) * 0.72f);
            if (tx % 512 == 128 && atlas.HasWeapons)
            {
                SpriteAtlasManager.DrawFoot(sb, atlas.WeaponsSheet, SpriteAtlasManager.GetRect(atlas.WeaponsRows, 7, 9),
                    new Vector2(tx, GroundY + 2), 48f, false, Color.White * 0.95f);
            }
        }

        foreach (var p in Platforms) DrawPlatform(sb, atlas, p);

        foreach (var b in Barrels)
        {
            if (!b.Alive) continue;
            Color tint = b.HitFlash > 0f ? Color.Yellow : Color.White;
            if (atlas.HasWeapons)
                SpriteAtlasManager.DrawFoot(sb, atlas.WeaponsSheet, SpriteAtlasManager.GetRect(atlas.WeaponsRows, 8, 0), b.Pos, 66f, false, tint);
        }

        foreach (var c in Crates)
        {
            if (!c.Alive) continue;
            Color tint = c.HitFlash > 0f ? Color.Yellow : Color.White;
            if (atlas.HasWeapons)
                SpriteAtlasManager.DrawFoot(sb, atlas.WeaponsSheet, SpriteAtlasManager.GetRect(atlas.WeaponsRows, 4, 0), c.Pos, 58f, false, tint);
        }

        foreach (var item in Pickups)
        {
            if (!item.Alive) continue;
            DrawPickupItem(sb, atlas, item);
        }
    }

    private static void DrawPlatform(SpriteBatch sb, SpriteAtlasManager atlas, Platform p)
    {
        var px = atlas.Pixel;
        if (atlas.HasWeapons && atlas.WeaponsSheet != null)
        {
            // Modular tiled stone bridge (Row 7, col 0) or wood planks (Row 7, col 6) from modular_weapons_pickups!
            var tile = SpriteAtlasManager.GetRect(atlas.WeaponsRows, 7, p.IsBridge ? 0 : 6);
            if (tile.HasValue)
            {
                int tileW = 54;
                int tileH = p.IsBridge ? 52 : 46;
                sb.Draw(px, new Rectangle(p.Rect.X + 16, p.Rect.Bottom - 2, 14, (int)GroundY - p.Rect.Bottom + 4), new Color(72, 48, 30));
                sb.Draw(px, new Rectangle(p.Rect.Right - 30, p.Rect.Bottom - 2, 14, (int)GroundY - p.Rect.Bottom + 4), new Color(72, 48, 30));
                for (int tx = p.Rect.X; tx < p.Rect.Right; tx += tileW)
                {
                    int w = Math.Min(tileW, p.Rect.Right - tx);
                    sb.Draw(atlas.WeaponsSheet, new Rectangle(tx, p.Rect.Y - 4, w + 1, tileH), tile.Value, Color.White);
                }
                return;
            }
        }
        sb.Draw(px, p.Rect, p.IsBridge ? new Color(138, 126, 108) : new Color(142, 92, 48));
    }

    private static void DrawPickupItem(SpriteBatch sb, SpriteAtlasManager atlas, PickupItem item)
    {
        var px = atlas.Pixel;
        Vector2 bobPos = item.HasParachute
            ? item.Pos + new Vector2(MathF.Sin(item.BobTimer * 3.5f) * 14f, 0f)
            : item.Pos + new Vector2(0f, MathF.Sin(item.BobTimer * 6f) * 5f);

        if (item.HasParachute && atlas.HasWeapons)
        {
            int pFrame = 2 + ((int)(item.BobTimer * 6f) % 8); // 8-frame swaying parachute!
            SpriteAtlasManager.DrawFoot(sb, atlas.WeaponsSheet, SpriteAtlasManager.GetRect(atlas.WeaponsRows, 4, pFrame), bobPos, 96f, false, Color.White);
            string tag = item.Kind switch
            {
                PickupKind.Medkit => "+HP",
                PickupKind.ExtraLife1Up => "1UP",
                PickupKind.WrenchRepair => "FIX",
                PickupKind.RocketLauncher => "[R]",
                PickupKind.Shotgun => "[S]",
                _ => "[H]"
            };
            PixelFont.DrawCentered(sb, px, tag, bobPos.X, bobPos.Y - 108, Color.Yellow, 2, true);
            return;
        }

        // Wrench Repair Pickup (from slug_vehicles Row 7 or mega_expansion)
        if (item.Kind == PickupKind.WrenchRepair)
        {
            if (atlas.HasSlug)
            {
                int wf = (int)(item.BobTimer * 6f) % 4;
                SpriteAtlasManager.DrawFoot(sb, atlas.SlugSheet, SpriteAtlasManager.GetRect(atlas.SlugRows, atlas.SlugRows.Count - 1, wf), bobPos, 48f, false, Color.White);
                PixelFont.DrawCentered(sb, px, "REPAIR", bobPos.X, bobPos.Y - 62, Color.Cyan, 2, true);
                return;
            }
        }

        // Spinning Gems & 1UP Coin from mega_expansion Row 4!
        if (atlas.HasMega && (item.Kind == PickupKind.RubyGem || item.Kind == PickupKind.GoldCoin))
        {
            int col = item.Kind == PickupKind.RubyGem ? (4 + ((int)(item.BobTimer * 4f) % 3)) : ((int)(item.BobTimer * 9f) % 4);
            SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 4, col), bobPos, 44f, false, Color.White);
            return;
        }

        // Weapons Crates, Medkit, Heart, 1UP Helmet, Chicken from modular_weapons Row 3!
        if (atlas.HasWeapons)
        {
            int col = item.Kind switch
            {
                PickupKind.ExtraLife1Up => 0,
                PickupKind.Medkit => 2,
                PickupKind.HeartGem => 4,
                PickupKind.GoldCoin => 5 + ((int)(item.BobTimer * 6f) % 2),
                PickupKind.RoastChicken => 7,
                PickupKind.HeavyMachineGun => 14,
                PickupKind.Shotgun => 15,
                PickupKind.RocketLauncher => 16,
                PickupKind.FlameShot => 17,
                PickupKind.GrenadeBox => 18,
                _ => 14
            };
            SpriteAtlasManager.DrawFoot(sb, atlas.WeaponsSheet, SpriteAtlasManager.GetRect(atlas.WeaponsRows, 3, col), bobPos, 50f, false, Color.White);
            if (item.Kind == PickupKind.ExtraLife1Up)
                PixelFont.DrawCentered(sb, px, "1UP", bobPos.X, bobPos.Y - 64, Color.Gold, 2, true);
        }
    }
}
