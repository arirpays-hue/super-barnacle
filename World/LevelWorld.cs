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
    public List<SupplyCrate> Crates { get; } = new();
    public List<ExplosiveBarrel> Barrels { get; } = new();
    public List<PickupItem> Pickups { get; } = new();
    public EndStageBoss Boss { get; private set; }

    public LevelWorld()
    {
        Boss = new EndStageBoss(new Vector2(5060, GroundY));
        BuildMissionOne();
    }

    public void BuildMissionOne()
    {
        Platforms.Clear();
        Rebels.Clear();
        Prisoners.Clear();
        Tanks.Clear();
        Crates.Clear();
        Barrels.Clear();
        Pickups.Clear();

        // Elevated wooden scaffolds & ruined stone bridge decks (including Boss Arena tactical cover!)
        Platforms.Add(new Platform(520, 488, 250, 26, isBridge: false));
        Platforms.Add(new Platform(1120, 468, 320, 28, isBridge: true));
        Platforms.Add(new Platform(1840, 482, 260, 26, isBridge: false));
        Platforms.Add(new Platform(2560, 460, 340, 28, isBridge: true));
        Platforms.Add(new Platform(3420, 482, 270, 26, isBridge: false));
        // Boss Arena left tactical platform (dodge ground shells + shoot Boss!)
        Platforms.Add(new Platform(4260, 486, 260, 26, isBridge: false));

        // Destructible Wooden Crates hiding Weapons, Medkits & 1UP Extra Life!
        Crates.Add(new SupplyCrate { Pos = new Vector2(460, GroundY), DropKind = PickupKind.HeavyMachineGun });
        Crates.Add(new SupplyCrate { Pos = new Vector2(1260, 468), DropKind = PickupKind.Medkit });
        Crates.Add(new SupplyCrate { Pos = new Vector2(2150, GroundY), DropKind = PickupKind.Shotgun });
        Crates.Add(new SupplyCrate { Pos = new Vector2(2730, 460), DropKind = PickupKind.ExtraLife1Up });
        Crates.Add(new SupplyCrate { Pos = new Vector2(3320, GroundY), DropKind = PickupKind.RocketLauncher });
        Crates.Add(new SupplyCrate { Pos = new Vector2(4020, GroundY), DropKind = PickupKind.Medkit });
        Crates.Add(new SupplyCrate { Pos = new Vector2(4380, 486), DropKind = PickupKind.RocketLauncher });

        // Explosive Red Oil Barrels near rebel camps & tanks!
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(710, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(1490, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(2310, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(3090, GroundY) });
        Barrels.Add(new ExplosiveBarrel { Pos = new Vector2(3770, GroundY) });

        // Tied-up POWs (including Medkit & Extra Life rewards!)
        Prisoners.Add(new Prisoner(new Vector2(810, GroundY), PickupKind.HeavyMachineGun));
        Prisoners.Add(new Prisoner(new Vector2(1690, GroundY), PickupKind.Shotgun));
        Prisoners.Add(new Prisoner(new Vector2(2460, GroundY), PickupKind.Medkit));
        Prisoners.Add(new Prisoner(new Vector2(3190, GroundY), PickupKind.RocketLauncher));
        Prisoners.Add(new Prisoner(new Vector2(3930, GroundY), PickupKind.FlameShot));

        // Funny Rebel Soldier Camps across the warzone
        Rebels.Add(new RebelSoldier(new Vector2(655, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(755, GroundY), RebelIdleFlavor.ChattingOnCrate));
        Rebels.Add(new RebelSoldier(new Vector2(970, GroundY), RebelIdleFlavor.NappingZzz));

        Rebels.Add(new RebelSoldier(new Vector2(1280, GroundY), RebelIdleFlavor.LeaningWithStraw));
        Rebels.Add(new RebelSoldier(new Vector2(1435, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(1590, GroundY), RebelIdleFlavor.ChattingOnCrate));

        Rebels.Add(new RebelSoldier(new Vector2(2040, GroundY), RebelIdleFlavor.NappingZzz));
        Rebels.Add(new RebelSoldier(new Vector2(2260, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(2370, GroundY), RebelIdleFlavor.LeaningWithStraw));

        Rebels.Add(new RebelSoldier(new Vector2(2880, GroundY), RebelIdleFlavor.ChattingOnCrate));
        Rebels.Add(new RebelSoldier(new Vector2(3040, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(3540, GroundY), RebelIdleFlavor.NappingZzz));
        Rebels.Add(new RebelSoldier(new Vector2(3720, GroundY), RebelIdleFlavor.LeaningWithStraw));
        Rebels.Add(new RebelSoldier(new Vector2(3830, GroundY), RebelIdleFlavor.ChattingOnCrate));

        // Enemy Armored Tanks (drop guaranteed 1UP / Medkit on destruction!)
        Tanks.Add(new EnemyTank(new Vector2(1950, GroundY)));
        Tanks.Add(new EnemyTank(new Vector2(3420, GroundY)));

        Boss = new EndStageBoss(new Vector2(5060, GroundY));
    }

    public void DrawParallaxBackground(SpriteBatch sb, SpriteAtlasManager atlas, float cameraX, int screenW, int screenH)
    {
        var px = atlas.Pixel;

        // 1. SEAMLESS MIRRORED PARALLAX! Odd tiles flip horizontally so there is ZERO vertical cut!
        if (atlas.UsingNanoBananaBg && atlas.BackgroundWarzone != null)
        {
            var bg = atlas.BackgroundWarzone;
            float scale = (float)screenH / bg.Height;
            int drawW = Math.Max(1, (int)(bg.Width * scale));
            float rawOffset = cameraX * 0.42f;
            int firstTile = (int)MathF.Floor(rawOffset / drawW);
            float startScreenX = -(rawOffset - firstTile * drawW);

            for (int i = 0; startScreenX + i * drawW < screenW + drawW; i++)
            {
                int tileIdx = firstTile + i;
                bool mirrored = (tileIdx & 1) != 0;
                SpriteEffects fx = mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                int dx = (int)(startScreenX + i * drawW);
                sb.Draw(bg, new Rectangle(dx, 0, drawW + 2, screenH), null, Color.White, 0f, Vector2.Zero, fx, 0f);
            }
            return;
        }

        // Fallback gradient sunset sky
        for (int y = 0; y < screenH; y += 8)
        {
            float t = (float)y / screenH;
            Color sky = Color.Lerp(new Color(72, 34, 72), new Color(235, 128, 62), Math.Clamp(t * 1.3f, 0f, 1f));
            sb.Draw(px, new Rectangle(0, y, screenW, 8), sky);
        }
    }

    public void DrawForegroundWorld(SpriteBatch sb, SpriteAtlasManager atlas, float cameraX, int screenW)
    {
        var px = atlas.Pixel;
        int startX = Math.Max(0, (int)cameraX - 120);
        int endX = Math.Min((int)LevelWidth, (int)cameraX + screenW + 120);

        // Ground strip that blends cleanly with the desert road (no ugly harsh grey bar)
        sb.Draw(px, new Rectangle(startX, (int)GroundY, endX - startX, 110), new Color(76, 56, 40) * 0.92f);
        sb.Draw(px, new Rectangle(startX, (int)GroundY, endX - startX, 8), new Color(152, 128, 96) * 0.85f);
        sb.Draw(px, new Rectangle(startX, (int)GroundY + 8, endX - startX, 4), new Color(52, 38, 26) * 0.85f);

        // Subtle cobblestone grooves + sandbag cover props
        for (int tx = (startX / 64) * 64; tx < endX; tx += 64)
        {
            sb.Draw(px, new Rectangle(tx, (int)GroundY + 12, 56, 8), new Color(96, 76, 56) * 0.7f);
            if (tx % 512 == 128 && atlas.UsingNanoBananaProps && atlas.PropsRows[2].Count >= 1)
            {
                SpriteAtlasManager.DrawSheetFrame(sb, atlas.PropsSheet, atlas.PropsRows, 2, 0, new Vector2(tx, GroundY + 2), 46f, false, Color.White * 0.92f);
            }
        }

        // Detailed Platforms (Nano Banana Wood/Stone Bridges OR textured plank/stone fallback!)
        foreach (var p in Platforms)
        {
            DrawPlatform(sb, atlas, p);
        }

        // Explosive Red Oil Barrels
        foreach (var b in Barrels)
        {
            if (!b.Alive) continue;
            Color tint = b.HitFlash > 0f ? Color.Yellow : Color.White;
            bool drew = false;
            if (atlas.UsingNanoBananaProps && atlas.PropsRows[2].Count >= 2)
                drew = SpriteAtlasManager.DrawSheetFrame(sb, atlas.PropsSheet, atlas.PropsRows, 2, 1, b.Pos, 64f, false, tint);

            if (!drew)
            {
                var r = b.Bounds;
                sb.Draw(px, r, b.HitFlash > 0f ? Color.Yellow : new Color(175, 42, 34));
                sb.Draw(px, new Rectangle(r.X + 4, r.Y + 6, r.Width - 8, 6), new Color(220, 175, 48));
                sb.Draw(px, new Rectangle(r.X + 4, r.Bottom - 12, r.Width - 8, 6), new Color(220, 175, 48));
                PixelFont.DrawCentered(sb, px, "!", r.Center.X, r.Center.Y - 7, Color.Yellow, 2, true);
            }
        }

        // Wooden Supply Crates
        foreach (var c in Crates)
        {
            if (!c.Alive) continue;
            Color tint = c.HitFlash > 0f ? Color.Yellow : Color.White;
            bool drew = false;
            if (atlas.UsingNanoBananaPow && atlas.PowRows.Count >= 2 && atlas.PowRows[1].Count > 4)
                drew = SpriteAtlasManager.DrawSheetFrame(sb, atlas.PowSheet, atlas.PowRows, 1, 4, c.Pos, 58f, false, tint);
            else if (atlas.UsingNanoBananaProps && atlas.PropsRows[2].Count >= 3)
                drew = SpriteAtlasManager.DrawSheetFrame(sb, atlas.PropsSheet, atlas.PropsRows, 2, 2, c.Pos, 58f, false, tint);

            if (!drew)
            {
                var r = c.Bounds;
                sb.Draw(px, r, new Color(115, 72, 36));
                sb.Draw(px, new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8), new Color(178, 118, 58));
                sb.Draw(px, new Rectangle(r.X + 4, r.Y + r.Height / 2 - 2, r.Width - 8, 4), new Color(96, 58, 26));
            }
        }

        // Pickups (including Parachute Supply Drops, Medkits, Heart Gems & 1UP Golden Helmets!)
        foreach (var item in Pickups)
        {
            if (!item.Alive) continue;
            DrawPickupItem(sb, atlas, item);
        }
    }

    private static void DrawPlatform(SpriteBatch sb, SpriteAtlasManager atlas, Platform p)
    {
        var px = atlas.Pixel;

        if (atlas.UsingNanoBananaProps && atlas.PropsSheet != null)
        {
            int rowIdx = p.IsBridge ? 1 : 0;
            if (rowIdx < atlas.PropsRows.Count && atlas.PropsRows[rowIdx].Count > 0)
            {
                Rectangle src = atlas.PropsRows[rowIdx][0];
                int drawH = p.IsBridge ? 74 : 92;
                // Draw Nano Banana wooden scaffold / ruined stone bridge stretched neatly across the platform rect
                sb.Draw(atlas.PropsSheet, new Rectangle(p.Rect.X - 8, p.Rect.Y - 12, p.Rect.Width + 16, drawH), src, Color.White);
                return;
            }
        }

        // Detailed textured fallback (wooden planks with bolts or cracked desert stone blocks)
        Color dark = p.IsBridge ? new Color(84, 76, 66) : new Color(78, 48, 26);
        Color main = p.IsBridge ? new Color(138, 126, 108) : new Color(142, 92, 48);
        Color hi = p.IsBridge ? new Color(188, 174, 150) : new Color(186, 128, 68);

        // Pillars with shadow
        sb.Draw(px, new Rectangle(p.Rect.X + 14, p.Rect.Bottom - 2, 16, (int)GroundY - p.Rect.Bottom + 4), dark);
        sb.Draw(px, new Rectangle(p.Rect.Right - 30, p.Rect.Bottom - 2, 16, (int)GroundY - p.Rect.Bottom + 4), dark);
        sb.Draw(px, new Rectangle(p.Rect.X + 17, p.Rect.Bottom - 2, 8, (int)GroundY - p.Rect.Bottom + 4), main * 0.85f);
        sb.Draw(px, new Rectangle(p.Rect.Right - 27, p.Rect.Bottom - 2, 8, (int)GroundY - p.Rect.Bottom + 4), main * 0.85f);

        // Main deck with plank/brick segmentation and iron rivets
        sb.Draw(px, new Rectangle(p.Rect.X - 2, p.Rect.Y - 2, p.Rect.Width + 4, p.Rect.Height + 4), dark);
        sb.Draw(px, p.Rect, main);
        sb.Draw(px, new Rectangle(p.Rect.X, p.Rect.Y, p.Rect.Width, 6), hi);
        for (int sx = p.Rect.X + 24; sx < p.Rect.Right - 8; sx += 28)
        {
            sb.Draw(px, new Rectangle(sx, p.Rect.Y + 2, 2, p.Rect.Height - 4), dark * 0.7f);
            sb.Draw(px, new Rectangle(sx + 6, p.Rect.Y + 8, 4, 4), new Color(62, 66, 72));
        }
    }

    private static void DrawPickupItem(SpriteBatch sb, SpriteAtlasManager atlas, PickupItem item)
    {
        var px = atlas.Pixel;
        Vector2 bobPos = item.HasParachute
            ? item.Pos + new Vector2(MathF.Sin(item.BobTimer * 3.5f) * 14f, 0f)
            : item.Pos + new Vector2(0f, MathF.Sin(item.BobTimer * 6f) * 5f);

        // Parachute canopy if floating down from the sky!
        if (item.HasParachute)
        {
            if (atlas.UsingNanoBananaWeapons && atlas.WeaponRows[2].Count >= 4)
            {
                SpriteAtlasManager.DrawSheetFrame(sb, atlas.WeaponsSheet, atlas.WeaponRows, 2, 3, bobPos, 92f, false, Color.White);
                // Small glowing badge showing what's inside the parachute crate
                string tag = item.Kind switch
                {
                    PickupKind.Medkit => "+HP",
                    PickupKind.ExtraLife1Up => "1UP",
                    PickupKind.RocketLauncher => "[R]",
                    PickupKind.Shotgun => "[S]",
                    _ => "[H]"
                };
                PixelFont.DrawCentered(sb, px, tag, bobPos.X, bobPos.Y - 104, Color.Yellow, 2, true);
                return;
            }
            // Fallback white parachute strings & dome
            sb.Draw(px, new Rectangle((int)bobPos.X - 28, (int)bobPos.Y - 84, 56, 22), Color.WhiteSmoke);
            sb.Draw(px, new Rectangle((int)bobPos.X - 18, (int)bobPos.Y - 62, 2, 26), Color.LightGray);
            sb.Draw(px, new Rectangle((int)bobPos.X + 16, (int)bobPos.Y - 62, 2, 26), Color.LightGray);
        }

        // Dedicated Nano Banana Health / 1UP sprites (Row 2 of weapons_projectiles_spritesheet.png)
        if (atlas.UsingNanoBananaWeapons && atlas.WeaponRows[2].Count >= 3)
        {
            int? rewardIdx = item.Kind switch
            {
                PickupKind.Medkit => 0,
                PickupKind.ExtraLife1Up => 1,
                PickupKind.HeartGem => 2,
                _ => null
            };
            if (rewardIdx.HasValue)
            {
                // Subtle golden/red glow behind life rewards so player never misses them!
                Color aura = item.Kind == PickupKind.ExtraLife1Up ? Color.Gold * 0.35f : Color.LimeGreen * 0.30f;
                sb.Draw(px, new Rectangle((int)bobPos.X - 24, (int)bobPos.Y - 48, 48, 48), aura);
                SpriteAtlasManager.DrawSheetFrame(sb, atlas.WeaponsSheet, atlas.WeaponRows, 2, rewardIdx.Value, bobPos, 52f, false, Color.White);
                if (item.Kind == PickupKind.ExtraLife1Up)
                    PixelFont.DrawCentered(sb, px, "1UP", bobPos.X, bobPos.Y - 66, Color.Gold, 2, true);
                return;
            }
        }

        // Nano Banana Weapon Crates & Pickups (Row 1 of pow_pickups_spritesheet.png)
        if (atlas.UsingNanoBananaPow && atlas.PowRows.Count >= 2 &&
            item.Kind != PickupKind.Medkit && item.Kind != PickupKind.ExtraLife1Up && item.Kind != PickupKind.HeartGem)
        {
            int idx = item.Kind switch
            {
                PickupKind.HeavyMachineGun => 0,
                PickupKind.Shotgun => 1,
                PickupKind.RocketLauncher => 2,
                PickupKind.FlameShot => 3,
                PickupKind.GrenadeBox => Math.Min(7, atlas.PowRows[1].Count - 1),
                PickupKind.GoldCoin => Math.Min(8, atlas.PowRows[1].Count - 1),
                PickupKind.RoastChicken => Math.Max(0, atlas.PowRows[1].Count - 1),
                _ => 0
            };
            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.PowSheet, atlas.PowRows, 1, idx, bobPos, 48f, false, Color.White))
                return;
        }

        // Clean procedural icons for Medkit / 1UP / Heart / Weapon Crates
        if (item.Kind == PickupKind.Medkit)
        {
            Rectangle r = new((int)bobPos.X - 20, (int)bobPos.Y - 36, 40, 34);
            sb.Draw(px, r, Color.DarkSlateGray);
            sb.Draw(px, new Rectangle(r.X + 3, r.Y + 3, 34, 28), Color.WhiteSmoke);
            sb.Draw(px, new Rectangle(r.Center.X - 3, r.Y + 8, 6, 18), Color.Red);
            sb.Draw(px, new Rectangle(r.Center.X - 9, r.Y + 14, 18, 6), Color.Red);
            PixelFont.DrawCentered(sb, px, "+HP", bobPos.X, bobPos.Y - 52, Color.LimeGreen, 2, true);
            return;
        }
        if (item.Kind == PickupKind.ExtraLife1Up)
        {
            Rectangle r = new((int)bobPos.X - 20, (int)bobPos.Y - 40, 40, 38);
            sb.Draw(px, r, Color.DarkGoldenrod);
            sb.Draw(px, new Rectangle(r.X + 3, r.Y + 3, 34, 32), Color.Gold);
            PixelFont.DrawCentered(sb, px, "1UP", bobPos.X, bobPos.Y - 29, Color.DarkRed, 2, false);
            return;
        }
        if (item.Kind == PickupKind.HeartGem)
        {
            Rectangle r = new((int)bobPos.X - 14, (int)bobPos.Y - 30, 28, 26);
            sb.Draw(px, r, Color.Crimson);
            sb.Draw(px, new Rectangle(r.X + 4, r.Y + 4, 8, 8), Color.Pink);
            return;
        }

        (string lbl, Color bgCol) = item.Kind switch
        {
            PickupKind.HeavyMachineGun => ("H", new Color(225, 175, 32)),
            PickupKind.Shotgun => ("S", new Color(55, 165, 235)),
            PickupKind.RocketLauncher => ("R", new Color(215, 65, 45)),
            PickupKind.FlameShot => ("F", new Color(240, 110, 28)),
            PickupKind.GrenadeBox => ("G", new Color(75, 138, 65)),
            PickupKind.RoastChicken => ("+", new Color(195, 108, 48)),
            _ => ("$", Color.Gold)
        };
        Rectangle box = new((int)bobPos.X - 20, (int)bobPos.Y - 40, 40, 40);
        sb.Draw(px, box, Color.DarkSlateGray);
        sb.Draw(px, new Rectangle(box.X + 3, box.Y + 3, 34, 34), bgCol);
        PixelFont.DrawCentered(sb, px, lbl, bobPos.X, bobPos.Y - 31, Color.White, 3, true);
    }
}
