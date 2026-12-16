using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

public sealed class Prisoner
{
    public Vector2 Pos;
    public PowState State = PowState.TiedUp;
    public PickupKind Reward;
    public float StateTimer;
    public float AnimTimer;
    public bool Alive => State != PowState.Gone;

    public Rectangle Hitbox => new((int)Pos.X - 22, (int)Pos.Y - 68, 44, 68);

    public Prisoner(Vector2 pos, PickupKind reward)
    {
        Pos = pos;
        Reward = reward;
    }

    public void Free(Action<Vector2, string, Color> spawnPopup, SoundEngine sfx)
    {
        if (State != PowState.TiedUp) return;
        State = PowState.BreakingFree;
        StateTimer = 0.55f;
        sfx.PlayPowRescue();
        spawnPopup(Pos + new Vector2(0, -94), "THANK YOU!", Color.Cyan);
    }

    public void Update(float dt, Action<Vector2, PickupKind> spawnPickup)
    {
        AnimTimer += dt;
        switch (State)
        {
            case PowState.TiedUp: break;
            case PowState.BreakingFree:
                StateTimer -= dt;
                if (StateTimer <= 0f) { State = PowState.Saluting; StateTimer = 0.65f; }
                break;
            case PowState.Saluting:
                StateTimer -= dt;
                if (StateTimer <= 0f)
                {
                    State = PowState.TossingSupply;
                    StateTimer = 0.45f;
                    spawnPickup(Pos + new Vector2(-24, -48), Reward);
                }
                break;
            case PowState.TossingSupply:
                StateTimer -= dt;
                if (StateTimer <= 0f) { State = PowState.RunningAway; StateTimer = 2.6f; }
                break;
            case PowState.RunningAway:
                StateTimer -= dt;
                Pos.X -= 230f * dt;
                if (StateTimer <= 0f) State = PowState.Gone;
                break;
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 20, (int)Pos.Y - 4, 40, 6), Color.Black * 0.30f);

        // 40-Frame Ultra-Smooth POW in modular_weapons_pickups_spritesheet.png (Rows 5 & 6, 20 frames each!)
        if (atlas.HasWeapons)
        {
            int row = 5;
            int col = 0;
            bool flip = false;

            switch (State)
            {
                case PowState.TiedUp:
                    row = 5;
                    col = (int)(AnimTimer * 5f) % 6; // 6-frame tied wiggle
                    break;
                case PowState.BreakingFree:
                    row = 5;
                    float bp = 1f - Math.Clamp(StateTimer / 0.55f, 0f, 1f);
                    col = 6 + Math.Clamp((int)(bp * 9f), 0, 8); // breaking ropes + cheering!
                    break;
                case PowState.Saluting:
                    row = 6;
                    col = 14 + ((int)(AnimTimer * 6f) % 3); // crisp salute!
                    break;
                case PowState.TossingSupply:
                    row = 5;
                    col = 16 + ((int)(AnimTimer * 8f) % 4); // reaching into pocket & tossing crate!
                    break;
                case PowState.RunningAway:
                    row = 6;
                    col = 17 + ((int)(AnimTimer * 12f) % 3); // happy sprint off-screen!
                    flip = true;
                    break;
            }

            SpriteAtlasManager.DrawFoot(sb, atlas.WeaponsSheet, SpriteAtlasManager.GetRect(atlas.WeaponsRows, row, col), Pos, 92f, flip, Color.White);
        }
    }
}
