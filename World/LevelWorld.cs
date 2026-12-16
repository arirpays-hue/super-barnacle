using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;
using MetalSlugCSharp.Entities;

namespace MetalSlugCSharp.World;

public sealed class LevelWorld
{
    public const float GroundY = 615f;
    public const float LevelWidth = 5400f;
    public const float BossArenaStartX = 4150f;

    public List<Platform> Platforms { get; } = new();
    public List<RebelSoldier> Rebels { get; } = new();
    public List<Prisoner> Prisoners { get; } = new();
    public List<EnemyTank> Tanks { get; } = new();
    public List<SupplyCrate> Crates { get; } = new();
    public List<PickupItem> Pickups { get; } = new();
    public EndStageBoss Boss { get; private set; }

    public LevelWorld()
    {
        Boss = new EndStageBoss(new Vector2(5120, GroundY));
        BuildMissionOne();
    }

    public void BuildMissionOne()
    {
        Platforms.Clear();
        Rebels.Clear();
        Prisoners.Clear();
        Tanks.Clear();
        Crates.Clear();
        Pickups.Clear();

        // Elevated wooden scaffolds & ruined stone bridge decks
        Platforms.Add(new Platform(520, 485, 240, 22));
        Platforms.Add(new Platform(1120, 465, 310, 24, isBridge: true));
        Platforms.Add(new Platform(1840, 480, 250, 22));
        Platforms.Add(new Platform(2580, 455, 340, 24, isBridge: true));
        Platforms.Add(new Platform(3440, 480, 260, 22));
        Platforms.Add(new Platform(4380, 475, 230, 22));

        // Destructible Wooden Crates hiding Heavy Machine Gun, Shotgun, Rocket, Flame & Grenades
        Crates.Add(new SupplyCrate { Pos = new Vector2(460, GroundY), DropKind = PickupKind.HeavyMachineGun });
        Crates.Add(new SupplyCrate { Pos = new Vector2(1260, 465), DropKind = PickupKind.GrenadeBox });
        Crates.Add(new SupplyCrate { Pos = new Vector2(2150, GroundY), DropKind = PickupKind.Shotgun });
        Crates.Add(new SupplyCrate { Pos = new Vector2(2750, 455), DropKind = PickupKind.RoastChicken });
        Crates.Add(new SupplyCrate { Pos = new Vector2(3350, GroundY), DropKind = PickupKind.RocketLauncher });
        Crates.Add(new SupplyCrate { Pos = new Vector2(4050, GroundY), DropKind = PickupKind.FlameShot });
        Crates.Add(new SupplyCrate { Pos = new Vector2(4495, 475), DropKind = PickupKind.HeavyMachineGun });

        // Tied-up POWs ready to shout "THANK YOU!" and toss weapons!
        Prisoners.Add(new Prisoner(new Vector2(790, GroundY), PickupKind.HeavyMachineGun));
        Prisoners.Add(new Prisoner(new Vector2(1680, GroundY), PickupKind.Shotgun));
        Prisoners.Add(new Prisoner(new Vector2(2460, GroundY), PickupKind.RoastChicken));
        Prisoners.Add(new Prisoner(new Vector2(3180, GroundY), PickupKind.RocketLauncher));
        Prisoners.Add(new Prisoner(new Vector2(3940, GroundY), PickupKind.FlameShot));

        // Funny Rebel Soldier Camps across the warzone!
        Rebels.Add(new RebelSoldier(new Vector2(680, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(740, GroundY), RebelIdleFlavor.ChattingOnCrate));
        Rebels.Add(new RebelSoldier(new Vector2(960, GroundY), RebelIdleFlavor.NappingZzz));

        Rebels.Add(new RebelSoldier(new Vector2(1280, GroundY), RebelIdleFlavor.LeaningWithStraw));
        Rebels.Add(new RebelSoldier(new Vector2(1430, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(1580, GroundY), RebelIdleFlavor.ChattingOnCrate));

        Rebels.Add(new RebelSoldier(new Vector2(2040, GroundY), RebelIdleFlavor.NappingZzz));
        Rebels.Add(new RebelSoldier(new Vector2(2260, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(2360, GroundY), RebelIdleFlavor.LeaningWithStraw));

        Rebels.Add(new RebelSoldier(new Vector2(2880, GroundY), RebelIdleFlavor.ChattingOnCrate));
        Rebels.Add(new RebelSoldier(new Vector2(3040, GroundY), RebelIdleFlavor.CampfireCoffee));
        Rebels.Add(new RebelSoldier(new Vector2(3540, GroundY), RebelIdleFlavor.NappingZzz));
        Rebels.Add(new RebelSoldier(new Vector2(3720, GroundY), RebelIdleFlavor.LeaningWithStraw));
        Rebels.Add(new RebelSoldier(new Vector2(3820, GroundY), RebelIdleFlavor.ChattingOnCrate));

        // Enemy Armored Tanks
        Tanks.Add(new EnemyTank(new Vector2(1950, GroundY)));
        Tanks.Add(new EnemyTank(new Vector2(3420, GroundY)));

        // End-of-Stage Boss
        Boss = new EndStageBoss(new Vector2(5120, GroundY));
    }

    public void DrawParallaxBackground(SpriteBatch sb, SpriteAtlasManager atlas, float cameraX, int screenW, int screenH)
    {
        var px = atlas.Pixel;

        // 1. If Nano Banana Warzone Background is loaded, tile it seamlessly with parallax!
        if (atlas.UsingNanoBananaBg && atlas.BackgroundWarzone != null)
        {
            var bg = atlas.BackgroundWarzone;
            float scale = (float)screenH / bg.Height;
            int drawW = (int)(bg.Width * scale);
            float scroll = -(cameraX * 0.48f) % drawW;
            if (scroll > 0) scroll -= drawW;

            for (float x = scroll; x < screenW + drawW; x += drawW)
            {
                sb.Draw(bg, new Rectangle((int)x, 0, drawW + 2, screenH), Color.White);
            }
            return;
        }

        // 2. Hybrid 3-Layer Procedural Parallax Desert Sunset Battlefield
        // Layer 0: Smoky Sunset Sky Gradient
        for (int y = 0; y < screenH; y += 8)
        {
            float t = (float)y / screenH;
            Color sky = Color.Lerp(new Color(72, 34, 72), new Color(235, 128, 62), Math.Clamp(t * 1.3f, 0f, 1f));
            sb.Draw(px, new Rectangle(0, y, screenW, 8), sky);
        }

        // Layer 1: Distant Jagged Mountains (0.18x parallax)
        float mScroll = -(cameraX * 0.18f) % 420f;
        for (float x = mScroll - 420; x < screenW + 420; x += 420)
        {
            DrawMountain(sb, px, (int)x, 420, 260, new Color(115, 62, 68));
            DrawMountain(sb, px, (int)x + 190, 420, 210, new Color(96, 52, 60));
        }

        // Layer 2: Ruined Desert Buildings & Watchtowers (0.45x parallax)
        float bScroll = -(cameraX * 0.45f) % 520f;
        for (float x = bScroll - 520; x < screenW + 520; x += 520)
        {
            int bx = (int)x;
            sb.Draw(px, new Rectangle(bx + 40, 320, 140, 300), new Color(162, 122, 82));
            sb.Draw(px, new Rectangle(bx + 65, 360, 28, 42), new Color(55, 38, 28));
            sb.Draw(px, new Rectangle(bx + 115, 360, 28, 42), new Color(55, 38, 28));
            // Ruined stone arch
            sb.Draw(px, new Rectangle(bx + 250, 380, 190, 240), new Color(140, 108, 76));
            sb.Draw(px, new Rectangle(bx + 290, 430, 110, 190), new Color(185, 110, 68));
        }
    }

    private static void DrawMountain(SpriteBatch sb, Texture2D px, int baseX, int baseY, int height, Color col)
    {
        for (int i = 0; i < height; i += 8)
        {
            int w = (int)((float)i / height * 320f);
            sb.Draw(px, new Rectangle(baseX + 160 - w / 2, baseY - height + i, Math.Max(8, w), 8), col);
        }
    }

    public void DrawForegroundWorld(SpriteBatch sb, SpriteAtlasManager atlas, float cameraX, int screenW)
    {
        var px = atlas.Pixel;
        int startX = Math.Max(0, (int)cameraX - 100);
        int endX = Math.Min((int)LevelWidth, (int)cameraX + screenW + 100);

        // Cobblestone road & desert ground
        sb.Draw(px, new Rectangle(startX, (int)GroundY, endX - startX, 120), new Color(138, 104, 68));
        sb.Draw(px, new Rectangle(startX, (int)GroundY, endX - startX, 14), new Color(172, 152, 118));
        for (int tx = (startX / 48) * 48; tx < endX; tx += 48)
        {
            sb.Draw(px, new Rectangle(tx, (int)GroundY + 2, 42, 10), new Color(145, 132, 108));
            if (tx % 240 == 0)
            {
                // Decorative sandbag barricade
                sb.Draw(px, new Rectangle(tx + 12, (int)GroundY - 18, 48, 18), new Color(158, 134, 92));
                sb.Draw(px, new Rectangle(tx + 18, (int)GroundY - 28, 36, 12), new Color(176, 150, 104));
            }
        }

        // Elevated Platforms & Ruined Bridges
        foreach (var p in Platforms)
        {
            Color main = p.IsBridge ? new Color(132, 124, 112) : new Color(134, 86, 46);
            Color top = p.IsBridge ? new Color(178, 170, 156) : new Color(174, 116, 62);
            sb.Draw(px, p.Rect, main);
            sb.Draw(px, new Rectangle(p.Rect.X, p.Rect.Y, p.Rect.Width, 6), top);
            // Support pillars
            sb.Draw(px, new Rectangle(p.Rect.X + 12, p.Rect.Bottom, 12, (int)GroundY - p.Rect.Bottom), main * 0.7f);
            sb.Draw(px, new Rectangle(p.Rect.Right - 24, p.Rect.Bottom, 12, (int)GroundY - p.Rect.Bottom), main * 0.7f);
        }

        // Wooden Supply Crates
        foreach (var c in Crates)
        {
            if (!c.Alive) continue;
            Color tint = c.HitFlash > 0f ? Color.White : Color.White;
            if (atlas.UsingNanoBananaPow && atlas.PowRows.Count >= 2 && atlas.PowRows[1].Count > 4)
            {
                SpriteAtlasManager.DrawSheetFrame(sb, atlas.PowSheet, atlas.PowRows, 1, 4, c.Pos, 54f, false, c.HitFlash > 0f ? Color.Yellow : Color.White);
            }
            else
            {
                var r = c.Bounds;
                sb.Draw(px, r, c.HitFlash > 0f ? Color.Yellow : new Color(148, 94, 46));
                sb.Draw(px, new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8), new Color(182, 122, 62));
                sb.Draw(px, new Rectangle(r.X + 4, r.Y + r.Height / 2 - 2, r.Width - 8, 4), new Color(115, 70, 32));
            }
        }

        // Weapon & Bonus Pickups
        foreach (var item in Pickups)
        {
            if (!item.Alive) continue;
            Vector2 bobPos = item.Pos + new Vector2(0, MathF.Sin(item.BobTimer * 6f) * 5f);

            if (atlas.UsingNanoBananaPow && atlas.PowRows.Count >= 2)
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
                if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.PowSheet, atlas.PowRows, 1, idx, bobPos, 44f, false, Color.White))
                    continue;
            }

            // Procedural glowing arcade pickup crate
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
            Rectangle r = new((int)bobPos.X - 18, (int)bobPos.Y - 36, 36, 36);
            sb.Draw(px, r, Color.DarkSlateGray);
            sb.Draw(px, new Rectangle(r.X + 3, r.Y + 3, 30, 30), bgCol);
            PixelFont.DrawCentered(sb, px, lbl, bobPos.X, bobPos.Y - 29, Color.White, 3, true);
        }
    }
}
