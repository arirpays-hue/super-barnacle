using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.World;

public enum OneShotAnimKind { CrateShatter, PickupSparkle, DustCloud }

public sealed class OneShotAnim
{
    public Vector2 Pos;
    public OneShotAnimKind Kind;
    public float Timer;
    public float Duration;
    public float Scale = 1f;
    public bool FlipX;
    public bool Alive => Timer < Duration;
}

public sealed class AmbientFxSystem
{
    public List<Vector2> FlagPositions { get; } = new();
    public List<Vector2> CampfirePositions { get; } = new();
    public List<(Vector2 pos, int kind)> SceneryProps { get; } = new(); // Palms, Tents, Bunkers, Radars!
    public List<OneShotAnim> OneShots { get; } = new();

    private float _globalTimer;

    public void BuildForMissionOne()
    {
        FlagPositions.Clear();
        CampfirePositions.Clear();
        SceneryProps.Clear();
        OneShots.Clear();

        FlagPositions.Add(new Vector2(540, 488));
        FlagPositions.Add(new Vector2(1410, 468));
        FlagPositions.Add(new Vector2(2420, LevelWorld.GroundY));
        FlagPositions.Add(new Vector2(2880, 460));
        FlagPositions.Add(new Vector2(4120, LevelWorld.GroundY));

        CampfirePositions.Add(new Vector2(615, LevelWorld.GroundY));
        CampfirePositions.Add(new Vector2(1395, LevelWorld.GroundY));
        CampfirePositions.Add(new Vector2(2220, LevelWorld.GroundY));
        CampfirePositions.Add(new Vector2(3000, LevelWorld.GroundY));

        // Battlefield fortifications & desert scenery from mega_expansion Row 3!
        // kind: 0=Palm, 1=Military Tent, 2=Camo Bunker, 3=Radar Dish, 4=Barbed Wire
        SceneryProps.Add((new Vector2(310, LevelWorld.GroundY), 0));
        SceneryProps.Add((new Vector2(880, LevelWorld.GroundY), 1));
        SceneryProps.Add((new Vector2(1180, LevelWorld.GroundY), 2));
        SceneryProps.Add((new Vector2(1620, LevelWorld.GroundY), 0));
        SceneryProps.Add((new Vector2(2090, LevelWorld.GroundY), 3));
        SceneryProps.Add((new Vector2(2510, LevelWorld.GroundY), 1));
        SceneryProps.Add((new Vector2(3250, LevelWorld.GroundY), 2));
        SceneryProps.Add((new Vector2(3680, LevelWorld.GroundY), 0));
        SceneryProps.Add((new Vector2(3980, LevelWorld.GroundY), 3));
    }

    public void SpawnCrateShatter(Vector2 footPos) =>
        OneShots.Add(new OneShotAnim { Pos = footPos, Kind = OneShotAnimKind.CrateShatter, Duration = 0.42f, Scale = 1.0f });

    public void SpawnPickupSparkle(Vector2 centerPos) =>
        OneShots.Add(new OneShotAnim { Pos = centerPos, Kind = OneShotAnimKind.PickupSparkle, Duration = 0.36f, Scale = 1.15f });

    public void SpawnDustCloud(Vector2 footPos, bool flipX, float scale = 1f) =>
        OneShots.Add(new OneShotAnim { Pos = footPos, Kind = OneShotAnimKind.DustCloud, Duration = 0.32f, Scale = scale, FlipX = flipX });

    public void Update(float dt)
    {
        _globalTimer += dt;
        foreach (var fx in OneShots) fx.Timer += dt;
        OneShots.RemoveAll(f => !f.Alive);
    }

    public void DrawBackgroundProps(SpriteBatch sb, SpriteAtlasManager atlas, float cameraX, int screenW)
    {
        // 1. Desert Scenery (Swaying Palm Trees, Military Tents, Camo Bunkers, Radar Dishes from mega_expansion Row 3!)
        if (atlas.HasMega)
        {
            foreach (var (pos, kind) in SceneryProps)
            {
                if (pos.X < cameraX - 180 || pos.X > cameraX + screenW + 180) continue;
                switch (kind)
                {
                    case 0: // 3-frame swaying palm tree (Row 3, cols 6..8)
                        int pCol = 6 + ((int)(_globalTimer * 2.5f + pos.X * 0.01f) % 3);
                        SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 3, pCol), pos, 165f, false, Color.White * 0.94f);
                        break;
                    case 1: // Military Tent (Row 3, col 14)
                        SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 3, 14), pos, 118f, false, Color.White * 0.92f);
                        break;
                    case 2: // Camo Bunker (Row 3, col 0)
                        SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 3, 0), pos, 108f, false, Color.White * 0.95f);
                        break;
                    case 3: // Rotating Radar Dish (Row 3, cols 9..10)
                        int rCol = 9 + ((int)(_globalTimer * 2f) % 2);
                        SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 3, rCol), pos, 110f, false, Color.White);
                        break;
                }
            }
        }

        // 2. Waving Red Military Flags (modular_vehicles_fx Row 4, cols 12..17!)
        foreach (var fp in FlagPositions)
        {
            if (fp.X < cameraX - 100 || fp.X > cameraX + screenW + 100) continue;
            if (atlas.HasVehFx && atlas.VehFxRows[4].Count >= 18)
            {
                int f = 12 + ((int)(_globalTimer * 10f) % 6);
                SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetRect(atlas.VehFxRows, 4, f), fp, 82f, false, Color.White);
            }
        }

        // 3. Flickering Animated Campfires (modular_vehicles_fx Row 4, cols 0..5!)
        foreach (var cp in CampfirePositions)
        {
            if (cp.X < cameraX - 100 || cp.X > cameraX + screenW + 100) continue;
            if (atlas.HasVehFx && atlas.VehFxRows[4].Count >= 6)
            {
                int f = (int)(_globalTimer * 11f) % 6;
                SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetRect(atlas.VehFxRows, 4, f), cp, 76f, false, Color.White);
            }
        }
    }

    public void DrawForegroundOneShots(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (!atlas.HasVehFx) return;

        foreach (var fx in OneShots)
        {
            float prog = Math.Clamp(fx.Timer / Math.Max(0.01f, fx.Duration), 0f, 0.999f);
            if (fx.Kind == OneShotAnimKind.CrateShatter && atlas.VehFxRows[4].Count >= 12)
            {
                int f = 6 + (int)(prog * 6f);
                SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetRect(atlas.VehFxRows, 4, f), fx.Pos, 86f * fx.Scale, fx.FlipX, Color.White);
            }
            else if (fx.Kind == OneShotAnimKind.PickupSparkle && atlas.VehFxRows[5].Count >= 12)
            {
                int f = 6 + (int)(prog * 6f);
                SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetRect(atlas.VehFxRows, 5, f), fx.Pos, 74f * fx.Scale, 0f, false, false, Color.White);
            }
            else if (fx.Kind == OneShotAnimKind.DustCloud && atlas.VehFxRows[5].Count >= 18)
            {
                int f = 12 + (int)(prog * 6f);
                SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetRect(atlas.VehFxRows, 5, f), fx.Pos, 46f * fx.Scale, fx.FlipX, Color.White * 0.85f);
            }
        }
    }
}
