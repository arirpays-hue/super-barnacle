using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

public sealed class RebelSoldier
{
    public Vector2 Pos;
    public Vector2 Vel;
    public bool FacingRight;
    public int Hp = 2;
    public bool Alive = true;

    public RebelState State = RebelState.GoofyIdle;
    public RebelIdleFlavor IdleFlavor;
    public float StateTimer;
    public float AnimTimer;
    public float AttackCooldown = 1.4f;
    public float HitFlash;
    public float HelmetPopOffset;

    private const float Gravity = 1350f;

    public Rectangle Hitbox => new((int)Pos.X - 20, (int)Pos.Y - 76, 40, 76);

    public RebelSoldier(Vector2 pos, RebelIdleFlavor flavor)
    {
        Pos = pos;
        IdleFlavor = flavor;
        FacingRight = false;
        AnimTimer = (float)Random.Shared.NextDouble() * 4f;
    }

    public void TriggerPanic(
        Action<Vector2, string, Color> spawnPopup,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        if (State != RebelState.GoofyIdle) return;
        State = RebelState.Panic;
        StateTimer = 0.85f;
        Vel.Y = -260f;
        sfx.PlayPanicYelp();

        string[] shouts = { "AAAH!!", "WHAT?!", "OH NO!", "YIKES!" };
        spawnPopup(Pos + new Vector2(0, -96), shouts[Random.Shared.Next(shouts.Length)], Color.Yellow);

        for (int i = 0; i < 6; i++)
        {
            spawnParticle(
                Pos + new Vector2(Random.Shared.Next(-14, 14), -76),
                new Vector2(Random.Shared.Next(-110, 110), -180f - Random.Shared.Next(90)),
                Color.LightSkyBlue, 4f);
        }
    }

    public void TriggerCowardFlee(Action<Vector2, string, Color> spawnPopup, SoundEngine sfx)
    {
        if (State == RebelState.DefeatedTumble || State == RebelState.CowardFlee) return;
        State = RebelState.CowardFlee;
        StateTimer = 3.2f;
        FacingRight = true;
        Vel.Y = -180f;
        sfx.PlayPanicYelp();
        spawnPopup(Pos + new Vector2(0, -96), "RUN AWAY!!", Color.Orange);
    }

    public void TakeDamage(
        int dmg,
        float knockDirX,
        bool isKnife,
        Action<Vector2, string, Color> spawnPopup,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        if (State == RebelState.DefeatedTumble) return;
        Hp -= dmg;
        HitFlash = 0.08f;

        if (Hp <= 0)
        {
            State = RebelState.DefeatedTumble;
            StateTimer = 1.45f;
            Vel = new Vector2(knockDirX * (isKnife ? 270f : 220f), -350f - Random.Shared.Next(80));
            sfx.PlayEnemyHit();

            string[] defeatYells = { "WAAAH!", "OUCH!", "MOMMY!", "BLARGH!" };
            spawnPopup(Pos + new Vector2(0, -84), defeatYells[Random.Shared.Next(defeatYells.Length)], Color.OrangeRed);

            for (int i = 0; i < 8; i++)
            {
                spawnParticle(
                    Pos + new Vector2(0, -45),
                    new Vector2(Random.Shared.Next(-150, 150), Random.Shared.Next(-230, -40)),
                    i % 2 == 0 ? Color.OliveDrab : Color.Tan, 5f);
            }
        }
        else if (State == RebelState.GoofyIdle)
        {
            TriggerPanic(spawnPopup, spawnParticle, sfx);
        }
    }

    public void Update(
        float dt,
        Vector2 heroPos,
        bool heroRecentlyFired,
        float groundY,
        Action<Vector2, Vector2, bool> spawnEnemyProjectile,
        Action<Vector2, string, Color> spawnPopup,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        AnimTimer += dt;
        if (HitFlash > 0f) HitFlash -= dt;

        float distToHero = Vector2.Distance(Pos, heroPos);
        float dx = heroPos.X - Pos.X;

        switch (State)
        {
            case RebelState.GoofyIdle:
                if (IdleFlavor == RebelIdleFlavor.CampfireCoffee && Random.Shared.NextDouble() < dt * 7f)
                    spawnParticle(Pos + new Vector2(-34, -12), new Vector2(Random.Shared.Next(-12, 12), -65f), Color.Orange, 3f);

                float spotDist = heroRecentlyFired ? 540f : 380f;
                if (distToHero < spotDist)
                {
                    FacingRight = dx > 0;
                    TriggerPanic(spawnPopup, spawnParticle, sfx);
                }
                break;

            case RebelState.Panic:
                StateTimer -= dt;
                HelmetPopOffset = MathF.Sin(Math.Clamp(1f - StateTimer / 0.85f, 0f, 1f) * MathF.PI) * 32f;
                Vel.Y += Gravity * dt;
                Pos.Y += Vel.Y * dt;
                if (Pos.Y >= groundY) { Pos.Y = groundY; Vel.Y = 0f; }

                if (StateTimer <= 0f)
                {
                    HelmetPopOffset = 0f;
                    State = RebelState.CombatRun;
                    AttackCooldown = 0.65f + (float)Random.Shared.NextDouble() * 0.9f;
                }
                break;

            case RebelState.CombatRun:
                FacingRight = dx > 0;
                AttackCooldown -= dt;

                if (MathF.Abs(dx) > 270f)
                    Vel.X = MathF.Sign(dx) * 145f;
                else if (MathF.Abs(dx) < 140f)
                    Vel.X = -MathF.Sign(dx) * 115f;
                else
                    Vel.X = 0f;

                Pos.X += Vel.X * dt;
                Pos.Y = groundY;

                if (AttackCooldown <= 0f && MathF.Abs(dx) < 580f)
                {
                    if (Random.Shared.NextDouble() < 0.55)
                    {
                        State = RebelState.ThrowGrenade;
                        StateTimer = 0.65f;
                        Vel.X = 0f;
                    }
                    else
                    {
                        State = RebelState.ShootRifle;
                        StateTimer = 0.55f;
                        Vel.X = 0f;
                    }
                }
                break;

            case RebelState.ThrowGrenade:
                StateTimer -= dt;
                if (StateTimer <= 0.28f && AttackCooldown <= 0f)
                {
                    AttackCooldown = 2.2f + (float)Random.Shared.NextDouble() * 1.1f;
                    Vector2 throwVel = new(FacingRight ? 265f : -265f, -430f);
                    spawnEnemyProjectile(Pos + new Vector2(FacingRight ? 16 : -16, -64), throwVel, true);
                    sfx.PlayGrenadeToss();
                }
                if (StateTimer <= 0f) State = RebelState.CombatRun;
                break;

            case RebelState.ShootRifle:
                StateTimer -= dt;
                if (StateTimer <= 0.30f && AttackCooldown <= 0f)
                {
                    AttackCooldown = 1.9f + (float)Random.Shared.NextDouble() * 1.0f;
                    // Fires at chest height (y - 58) so crouching Hero ducks cleanly underneath!
                    Vector2 bVel = new(FacingRight ? 380f : -380f, 0f);
                    spawnEnemyProjectile(Pos + new Vector2(FacingRight ? 24 : -24, -58), bVel, false);
                    sfx.PlayHandgun();
                }
                if (StateTimer <= 0f) State = RebelState.CombatRun;
                break;

            case RebelState.CowardFlee:
                StateTimer -= dt;
                Vel.X = 250f;
                Vel.Y += Gravity * dt;
                Pos += Vel * dt;
                if (Pos.Y >= groundY) { Pos.Y = groundY; Vel.Y = 0f; }
                if (StateTimer <= 0f) Alive = false;
                break;

            case RebelState.DefeatedTumble:
                StateTimer -= dt;
                Vel.Y += Gravity * dt;
                Pos += Vel * dt;
                if (Pos.Y >= groundY)
                {
                    Pos.Y = groundY;
                    if (MathF.Abs(Vel.Y) > 130f)
                    {
                        Vel.Y = -Vel.Y * 0.42f;
                        Vel.X *= 0.65f;
                    }
                    else Vel = Vector2.Zero;
                }
                if (StateTimer <= 0f) Alive = false;
                break;
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        // Soft warm hit-flash instead of harsh solid red silhouette
        Color tint = HitFlash > 0f ? new Color(255, 210, 185) : Color.White;
        if (State == RebelState.DefeatedTumble && StateTimer < 0.4f && ((int)(StateTimer * 20) % 2 == 0))
            return;

        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 20, (int)Pos.Y - 4, 40, 6), Color.Black * 0.30f);

        if (atlas.UsingNanoBananaEnemy)
        {
            int row = 0;
            int frame = 0;
            bool flip = !FacingRight;

            switch (State)
            {
                case RebelState.GoofyIdle:
                    row = 0;
                    frame = IdleFlavor switch
                    {
                        RebelIdleFlavor.LeaningWithStraw => 0,
                        RebelIdleFlavor.ChattingOnCrate => 1,
                        RebelIdleFlavor.CampfireCoffee => ((int)(AnimTimer * 2.4f) % 2 == 0) ? 2 : 3,
                        RebelIdleFlavor.NappingZzz => ((int)(AnimTimer * 1.6f) % 2 == 0) ? 4 : 5,
                        _ => 6
                    };
                    flip = false;
                    break;
                case RebelState.Panic:
                    row = 1;
                    float pNorm = 1f - Math.Clamp(StateTimer / 0.85f, 0f, 1f);
                    frame = Math.Clamp((int)(pNorm * 5f), 0, Math.Max(0, atlas.EnemyRows[1].Count - 2));
                    break;
                case RebelState.CowardFlee:
                    row = 1;
                    frame = Math.Max(0, atlas.EnemyRows[1].Count - 1);
                    flip = false;
                    break;
                case RebelState.CombatRun:
                    row = 2;
                    frame = (int)(AnimTimer * 12f) % 2;
                    break;
                case RebelState.ThrowGrenade:
                    row = 2;
                    frame = StateTimer > 0.35f ? 2 : (StateTimer > 0.15f ? 3 : 4);
                    break;
                case RebelState.ShootRifle:
                    row = 2;
                    frame = Math.Min(5, atlas.EnemyRows[2].Count - 1);
                    break;
                case RebelState.DefeatedTumble:
                    row = 3;
                    float dNorm = 1f - Math.Clamp(StateTimer / 1.45f, 0f, 1f);
                    frame = Math.Clamp((int)(dNorm * atlas.EnemyRows[3].Count), 0, atlas.EnemyRows[3].Count - 1);
                    break;
            }

            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.EnemySheet, atlas.EnemyRows, row, frame, Pos, 98f, flip, tint))
                return;
        }

        DrawProceduralRebel(sb, atlas.Pixel, tint);
    }

    private void DrawProceduralRebel(SpriteBatch sb, Texture2D px, Color tint)
    {
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        int dir = FacingRight ? 1 : -1;

        if (State == RebelState.DefeatedTumble)
        {
            sb.Draw(px, new Rectangle(x - 18, y - 30, 36, 20), new Color(85, 118, 56));
            sb.Draw(px, new Rectangle(x - 26, y - 46, 20, 13), new Color(68, 96, 48));
            return;
        }

        Color uniform = HitFlash > 0f ? new Color(255, 175, 145) : new Color(92, 122, 62);
        Color helmet = new Color(68, 96, 48);
        int bob = (State == RebelState.CombatRun || State == RebelState.CowardFlee) ? (int)(MathF.Sin(AnimTimer * 20f) * 4f) : 0;
        int leg = (State == RebelState.CombatRun || State == RebelState.CowardFlee) ? (int)(MathF.Sin(AnimTimer * 18f) * 9f) : 0;

        sb.Draw(px, new Rectangle(x - 10 + leg, y - 26, 9, 22), uniform);
        sb.Draw(px, new Rectangle(x + 2 - leg, y - 26, 9, 22), uniform);
        sb.Draw(px, new Rectangle(x - 13, y - 54 + bob, 26, 30), uniform);
        int headY = y - 74 + bob;
        sb.Draw(px, new Rectangle(x - 10, headY, 20, 20), new Color(240, 195, 152));
        int popY = State == RebelState.Panic ? (int)HelmetPopOffset : 0;
        sb.Draw(px, new Rectangle(x - 14, headY - 6 - popY, 28, 13), helmet);
        if (State == RebelState.CombatRun || State == RebelState.ShootRifle)
            sb.Draw(px, new Rectangle(dir > 0 ? x + 8 : x - 26, y - 44 + bob, 18, 6), new Color(60, 50, 42));
    }
}
