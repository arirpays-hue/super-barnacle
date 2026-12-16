using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// Iconic Metal Slug Bearded Blonde POW:
/// Tied up -> Shoot or Knife to break ropes -> Salutes ("THANK YOU!") -> Reaches into shorts & tosses a weapon crate -> Runs off!
/// </summary>
public sealed class Prisoner
{
    public Vector2 Pos;
    public PowState State = PowState.TiedUp;
    public PickupKind Reward;
    public float StateTimer;
    public float AnimTimer;
    public bool Alive => State != PowState.Gone;

    public Rectangle Hitbox => new((int)Pos.X - 20, (int)Pos.Y - 62, 40, 62);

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
        spawnPopup(Pos + new Vector2(0, -84), "THANK YOU!", Color.Cyan);
    }

    public void Update(float dt, Action<Vector2, PickupKind> spawnPickup)
    {
        AnimTimer += dt;
        switch (State)
        {
            case PowState.TiedUp:
                break;

            case PowState.BreakingFree:
                StateTimer -= dt;
                if (StateTimer <= 0f)
                {
                    State = PowState.Saluting;
                    StateTimer = 0.65f;
                }
                break;

            case PowState.Saluting:
                StateTimer -= dt;
                if (StateTimer <= 0f)
                {
                    State = PowState.TossingSupply;
                    StateTimer = 0.50f;
                    spawnPickup(Pos + new Vector2(-24, -44), Reward);
                }
                break;

            case PowState.TossingSupply:
                StateTimer -= dt;
                if (StateTimer <= 0f)
                {
                    State = PowState.RunningAway;
                    StateTimer = 2.8f;
                }
                break;

            case PowState.RunningAway:
                StateTimer -= dt;
                Pos.X -= 220f * dt;
                if (StateTimer <= 0f) State = PowState.Gone;
                break;
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        // 1. Try Nano Banana POW Sprite Sheet (Row 0: 8 frames!)
        if (atlas.UsingNanoBananaPow)
        {
            int frame = State switch
            {
                PowState.TiedUp => ((int)(AnimTimer * 2f) % 2),
                PowState.BreakingFree => StateTimer > 0.25f ? 2 : 3,
                PowState.Saluting => 4,
                PowState.TossingSupply => StateTimer > 0.25f ? 5 : 7,
                PowState.RunningAway => 6 + ((int)(AnimTimer * 10f) % 2),
                _ => 0
            };
            bool flip = State == PowState.RunningAway;
            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.PowSheet, atlas.PowRows, 0, frame, Pos, 82f, flip, Color.White))
                return;
        }

        // 2. Hybrid Procedural Bearded Blonde POW Fallback
        var px = atlas.Pixel;
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        sb.Draw(px, new Rectangle(x - 18, y - 4, 36, 6), Color.Black * 0.35f);

        if (State == PowState.TiedUp)
        {
            // Sitting tied up with ropes
            sb.Draw(px, new Rectangle(x - 14, y - 34, 28, 28), new Color(235, 190, 145)); // torso
            sb.Draw(px, new Rectangle(x - 14, y - 16, 28, 14), new Color(165, 142, 100)); // tan shorts
            sb.Draw(px, new Rectangle(x - 15, y - 28, 30, 4), new Color(130, 92, 48)); // rope
            sb.Draw(px, new Rectangle(x - 15, y - 20, 30, 4), new Color(130, 92, 48)); // rope
            sb.Draw(px, new Rectangle(x - 11, y - 54, 22, 20), new Color(240, 196, 150)); // head
            sb.Draw(px, new Rectangle(x - 13, y - 58, 26, 9), new Color(245, 205, 72)); // wild blonde hair
            sb.Draw(px, new Rectangle(x - 10, y - 41, 20, 10), new Color(230, 188, 60)); // bushy beard
        }
        else
        {
            int bounce = State == PowState.RunningAway ? (int)(MathF.Sin(AnimTimer * 22f) * 5f) : 0;
            sb.Draw(px, new Rectangle(x - 10, y - 24, 8, 22), new Color(235, 190, 145));
            sb.Draw(px, new Rectangle(x + 2, y - 24, 8, 22), new Color(235, 190, 145));
            sb.Draw(px, new Rectangle(x - 12, y - 32 + bounce, 24, 14), new Color(165, 142, 100));
            sb.Draw(px, new Rectangle(x - 12, y - 54 + bounce, 24, 24), new Color(235, 190, 145));
            sb.Draw(px, new Rectangle(x - 11, y - 74 + bounce, 22, 20), new Color(240, 196, 150));
            sb.Draw(px, new Rectangle(x - 13, y - 78 + bounce, 26, 9), new Color(245, 205, 72));
            sb.Draw(px, new Rectangle(x - 10, y - 61 + bounce, 20, 10), new Color(230, 188, 60));
            if (State == PowState.Saluting)
                sb.Draw(px, new Rectangle(x + 10, y - 72, 6, 18), new Color(235, 190, 145)); // salute arm
        }
    }
}
