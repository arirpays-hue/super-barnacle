using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// Classic Metal Slug Comedy Rebel Soldier!
/// Starts in goofy relaxed animations (drinking coffee by a campfire, napping with Zzz, chatting on a crate).
/// When the player appears nearby, triggers the iconic PANIC reaction:
/// jumps into the air, helmet pops off, eyes bulge, jaw drops, sweat flies, and yells "AAAH!"
/// Also panics and flees wildly if a tank blows up near him, and tumbles comically when defeated!
/// </summary>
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
    public float TumbleAngle;
    public float HelmetPopOffset;
    public bool HasCampfire => IdleFlavor == RebelIdleFlavor.CampfireCoffee;

    private const float Gravity = 1350f;

    public Rectangle Hitbox => new((int)Pos.X - 18, (int)Pos.Y - 68, 36, 68);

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
        Vel.Y = -260f; // Comedic startled jump!
        sfx.PlayPanicYelp();

        string[] shouts = { "AAAH!!", "WHAT?!", "OH NO!", "YIKES!" };
        spawnPopup(Pos + new Vector2(0, -86), shouts[Random.Shared.Next(shouts.Length)], Color.Yellow);

        // Flying sweat droplets
        for (int i = 0; i < 6; i++)
        {
            spawnParticle(
                Pos + new Vector2(Random.Shared.Next(-12, 12), -68),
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
        spawnPopup(Pos + new Vector2(0, -86), "RUN AWAY!!", Color.Orange);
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
        HitFlash = 0.12f;

        if (Hp <= 0)
        {
            State = RebelState.DefeatedTumble;
            StateTimer = 1.45f;
            Vel = new Vector2(knockDirX * (isKnife ? 260f : 210f), -340f - Random.Shared.Next(80));
            sfx.PlayEnemyHit();

            string[] defeatYells = { "WAAAH!", "OUCH!", "MOMMY!", "BLARGH!" };
            spawnPopup(Pos + new Vector2(0, -76), defeatYells[Random.Shared.Next(defeatYells.Length)], Color.OrangeRed);

            for (int i = 0; i < 8; i++)
            {
                spawnParticle(
                    Pos + new Vector2(0, -40),
                    new Vector2(Random.Shared.Next(-140, 140), Random.Shared.Next(-220, -40)),
                    i % 2 == 0 ? Color.OliveDrab : Color.Tan, 4f);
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
                // Emit cozy campfire sparks or sleeping Zzz particles!
                if (IdleFlavor == RebelIdleFlavor.CampfireCoffee && Random.Shared.NextDouble() < dt * 7f)
                {
                    spawnParticle(Pos + new Vector2(-30, -10), new Vector2(Random.Shared.Next(-12, 12), -65f), Color.Orange, 3f);
                }

                // Spot the player!
                float spotDist = heroRecentlyFired ? 520f : 370f;
                if (distToHero < spotDist)
                {
                    FacingRight = dx > 0;
                    TriggerPanic(spawnPopup, spawnParticle, sfx);
                }
                break;

            case RebelState.Panic:
                StateTimer -= dt;
                HelmetPopOffset = MathF.Sin(Math.Clamp(1f - StateTimer / 0.85f, 0f, 1f) * MathF.PI) * 30f;
                Vel.Y += Gravity * dt;
                Pos.Y += Vel.Y * dt;
                if (Pos.Y >= groundY) { Pos.Y = groundY; Vel.Y = 0f; }

                if (StateTimer <= 0f)
                {
                    HelmetPopOffset = 0f;
                    State = RebelState.CombatRun;
                    AttackCooldown = 0.6f + (float)Random.Shared.NextDouble() * 0.9f;
                }
                break;

            case RebelState.CombatRun:
                FacingRight = dx > 0;
                AttackCooldown -= dt;

                // Keep mid-range combat distance
                if (MathF.Abs(dx) > 250f)
                    Vel.X = MathF.Sign(dx) * 145f;
                else if (MathF.Abs(dx) < 130f)
                    Vel.X = -MathF.Sign(dx) * 120f;
                else
                    Vel.X = 0f;

                Pos.X += Vel.X * dt;
                Pos.Y = groundY;

                if (AttackCooldown <= 0f && MathF.Abs(dx) < 560f)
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
                    AttackCooldown = 2.1f + (float)Random.Shared.NextDouble() * 1.1f;
                    Vector2 throwVel = new(FacingRight ? 260f : -260f, -430f);
                    spawnEnemyProjectile(Pos + new Vector2(FacingRight ? 14 : -14, -56), throwVel, true);
                    sfx.PlayGrenadeToss();
                }
                if (StateTimer <= 0f) State = RebelState.CombatRun;
                break;

            case RebelState.ShootRifle:
                StateTimer -= dt;
                if (StateTimer <= 0.30f && AttackCooldown <= 0f)
                {
                    AttackCooldown = 1.8f + (float)Random.Shared.NextDouble() * 1.0f;
                    Vector2 bVel = new(FacingRight ? 380f : -380f, 0f);
                    spawnEnemyProjectile(Pos + new Vector2(FacingRight ? 22 : -22, -46), bVel, false);
                    sfx.PlayHandgun();
                }
                if (StateTimer <= 0f) State = RebelState.CombatRun;
                break;

            case RebelState.CowardFlee:
                StateTimer -= dt;
                Vel.X = 240f; // Runs wildly right with hands in the air!
                Vel.Y += Gravity * dt;
                Pos += Vel * dt;
                if (Pos.Y >= groundY) { Pos.Y = groundY; Vel.Y = 0f; }
                if (StateTimer <= 0f) Alive = false;
                break;

            case RebelState.DefeatedTumble:
                StateTimer -= dt;
                TumbleAngle += dt * 11f * MathF.Sign(Vel.X == 0 ? 1 : Vel.X);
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
                    else
                    {
                        Vel = Vector2.Zero;
                    }
                }
                if (StateTimer <= 0f) Alive = false;
                break;
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? Color.Red : Color.White;
        if (State == RebelState.DefeatedTumble && StateTimer < 0.4f && ((int)(StateTimer * 20) % 2 == 0))
            return;

        // 1. Try Nano Banana Funny Rebel Soldier Sprite Sheet (4 rows x 7 cols)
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
                        RebelIdleFlavor.CampfireCoffee => ((int)(AnimTimer * 2.2f) % 2 == 0) ? 2 : 3,
                        RebelIdleFlavor.NappingZzz => ((int)(AnimTimer * 1.4f) % 2 == 0) ? 4 : 5,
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
                    frame = Math.Max(0, atlas.EnemyRows[1].Count - 1); // Running with helmet flying off!
                    flip = false;
                    break;
                case RebelState.CombatRun:
                    row = 2;
                    frame = (int)(AnimTimer * 10f) % 2;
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

            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.EnemySheet, atlas.EnemyRows, row, frame, Pos, 86f, flip, tint))
                return;
        }

        // 2. Hybrid Procedural Funny Rebel Soldier Fallback
        DrawProceduralRebel(sb, atlas.Pixel, tint);
    }

    private void DrawProceduralRebel(SpriteBatch sb, Texture2D px, Color tint)
    {
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        int dir = FacingRight ? 1 : -1;

        if (State == RebelState.DefeatedTumble)
        {
            // Spinning ragdoll body + detached helmet
            sb.Draw(px, new Rectangle(x - 16, y - 28, 32, 18), new Color(85, 118, 56));
            sb.Draw(px, new Rectangle(x - 24, y - 44, 18, 12), new Color(68, 96, 48)); // popped helmet
            return;
        }

        // Campfire prop when chilling
        if (State == RebelState.GoofyIdle && IdleFlavor == RebelIdleFlavor.CampfireCoffee)
        {
            int flick = (int)(MathF.Sin(AnimTimer * 20f) * 4f);
            sb.Draw(px, new Rectangle(x - 42, y - 8, 22, 8), new Color(100, 62, 32));
            sb.Draw(px, new Rectangle(x - 37, y - 22 - flick, 12, 16 + flick), Color.Orange);
            sb.Draw(px, new Rectangle(x - 34, y - 16, 6, 10), Color.Yellow);
        }

        // Shadow
        sb.Draw(px, new Rectangle(x - 18, y - 4, 36, 6), Color.Black * 0.35f);

        int bob = (State == RebelState.CombatRun || State == RebelState.CowardFlee)
            ? (int)(MathF.Sin(AnimTimer * 20f) * 4f) : 0;

        // Green Rebel Uniform
        Color uniform = tint == Color.Red ? Color.Red : new Color(92, 122, 62);
        Color helmet = tint == Color.Red ? Color.DarkRed : new Color(68, 96, 48);

        // Legs
        int leg = (State == RebelState.CombatRun || State == RebelState.CowardFlee)
            ? (int)(MathF.Sin(AnimTimer * 18f) * 9f) : 0;
        sb.Draw(px, new Rectangle(x - 10 + leg, y - 24, 9, 20), uniform);
        sb.Draw(px, new Rectangle(x + 2 - leg, y - 24, 9, 20), uniform);
        sb.Draw(px, new Rectangle(x - 11 + leg, y - 7, 11, 7), new Color(55, 38, 24));
        sb.Draw(px, new Rectangle(x + 1 - leg, y - 7, 11, 7), new Color(55, 38, 24));

        // Torso
        int torsoY = y - 50 + bob;
        sb.Draw(px, new Rectangle(x - 13, torsoY, 26, 28), uniform);

        // Head
        int headY = torsoY - 20;
        sb.Draw(px, new Rectangle(x - 10, headY, 20, 20), new Color(240, 195, 152));

        // PANIC FACE: wide open screaming mouth + bulging white cartoon eyes!
        if (State == RebelState.Panic || State == RebelState.CowardFlee)
        {
            sb.Draw(px, new Rectangle(x - 7, headY + 4, 6, 7), Color.White);
            sb.Draw(px, new Rectangle(x + 2, headY + 4, 6, 7), Color.White);
            sb.Draw(px, new Rectangle(x - 5, headY + 6, 2, 2), Color.Black);
            sb.Draw(px, new Rectangle(x + 4, headY + 6, 2, 2), Color.Black);
            sb.Draw(px, new Rectangle(x - 6, headY + 12, 12, 9), Color.DarkRed); // Jaw drop!
            // Raised frantic arms
            sb.Draw(px, new Rectangle(x - 20, torsoY - 12, 8, 18), uniform);
            sb.Draw(px, new Rectangle(x + 12, torsoY - 12, 8, 18), uniform);
        }
        else if (State == RebelState.GoofyIdle && IdleFlavor == RebelIdleFlavor.NappingZzz)
        {
            // Floating Zzz text
            float zOff = (AnimTimer * 18f) % 24f;
            PixelFont.DrawText(sb, px, "Z", new Vector2(x + 10, headY - 12 - zOff), Color.White, 2, true);
        }

        // Oversized Rebel Helmet (pops up into the air during PANIC!)
        int popY = State == RebelState.Panic ? (int)HelmetPopOffset : (State == RebelState.CowardFlee ? 12 : 0);
        sb.Draw(px, new Rectangle(x - 14, headY - 6 - popY, 28, 13), helmet);
        sb.Draw(px, new Rectangle(x - 16, headY + 4 - popY, 32, 4), new Color(50, 74, 34));

        // Coffee mug when chilling
        if (State == RebelState.GoofyIdle && IdleFlavor == RebelIdleFlavor.CampfireCoffee)
        {
            sb.Draw(px, new Rectangle(x - 18, torsoY + 6, 8, 8), Color.LightGray);
        }
        else if (State == RebelState.CombatRun || State == RebelState.ShootRifle)
        {
            int gx = dir > 0 ? x + 8 : x - 26;
            sb.Draw(px, new Rectangle(gx, torsoY + 10, 18, 6), new Color(60, 50, 42));
        }
    }
}
