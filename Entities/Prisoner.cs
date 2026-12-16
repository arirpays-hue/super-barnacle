using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// Iconic Metal Slug Bearded Blonde POW:
/// Tied up, breaks free when shot or knifed, salutes ("THANK YOU!"), tosses a supply box, and runs off.
/// </summary>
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
        StateTimer = 0.50f;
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
                if (StateTimer <= 0f) { State = PowState.Saluting; StateTimer = 0.60f; }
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

        if (atlas.UsingNanoBananaPow)
        {
            int frame = State switch
            {
                PowState.TiedUp => ((int)(AnimTimer * 2.2f) % 2),
                PowState.BreakingFree => StateTimer > 0.22f ? 2 : 3,
                PowState.Saluting => 4,
                PowState.TossingSupply => StateTimer > 0.22f ? 5 : 7,
                PowState.RunningAway => 6 + ((int)(AnimTimer * 10f) % 2),
                _ => 0
            };
            bool flip = State == PowState.RunningAway;
            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.PowSheet, atlas.PowRows, 0, frame, Pos, 94f, flip, Color.White))
                return;
        }

        var px = atlas.Pixel;
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        sb.Draw(px, new Rectangle(x - 14, y - 34, 28, 28), new Color(235, 190, 145));
        sb.Draw(px, new Rectangle(x - 14, y - 16, 28, 14), new Color(165, 142, 100));
        sb.Draw(px, new Rectangle(x - 11, y - 54, 22, 20), new Color(240, 196, 150));
        sb.Draw(px, new Rectangle(x - 13, y - 58, 26, 9), new Color(245, 205, 72));
    }
}
