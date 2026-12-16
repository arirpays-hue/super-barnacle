using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// V5 MODULAR COMEDY REBEL SOLDIER & PARATROOPER:
/// - Supports Parachute Drop entry (from mega_expansion_spritesheet.png Row 1)!
/// - In PANIC state, assembles SEPARATE legs + torso + bulging-eye face + spinning flying helmet from modular_characters!
/// - Smooth 10-frame leg cycles, grenade throws, binoculars scouting, coward flee & white flag surrender!
/// </summary>
public sealed class RebelSoldier
{
    public Vector2 Pos;
    public Vector2 Vel;
    public bool FacingRight;
    public int Hp = 3;
    public bool Alive = true;

    public RebelState State = RebelState.GoofyIdle;
    public RebelIdleFlavor IdleFlavor;
    public float StateTimer;
    public float AnimTimer;
    public float AttackCooldown = 1.4f;
    public float HitFlash;
    public float HelmetPopY;
    public float HelmetSpin;

    private const float Gravity = 1350f;
    public Rectangle Hitbox => new((int)Pos.X - 20, (int)Pos.Y - 76, 40, 76);

    public RebelSoldier(Vector2 pos, RebelIdleFlavor flavor, bool startParachute = false)
    {
        Pos = pos;
        IdleFlavor = flavor;
        FacingRight = false;
        AnimTimer = (float)Random.Shared.NextDouble() * 4f;
        if (startParachute)
        {
            State = RebelState.ParachuteDrop;
            Pos.Y = 50f;
            Vel = new Vector2(0f, 105f);
        }
    }

    public void TriggerPanic(
        Action<Vector2, string, Color> spawnPopup,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        if (State != RebelState.GoofyIdle) return;
        State = RebelState.Panic;
        StateTimer = 0.92f;
        Vel.Y = -270f;
        sfx.PlayPanicYelp();

        string[] shouts = { "AAAH!!", "WHAT?!", "OH NO!", "YIKES!" };
        spawnPopup(Pos + new Vector2(0, -96), shouts[Random.Shared.Next(shouts.Length)], Color.Yellow);

        for (int i = 0; i < 6; i++)
            spawnParticle(Pos + new Vector2(Random.Shared.Next(-14, 14), -76), new Vector2(Random.Shared.Next(-110, 110), -180f - Random.Shared.Next(90)), Color.LightSkyBlue, 4f);
    }

    public void TriggerCowardFlee(Action<Vector2, string, Color> spawnPopup, SoundEngine sfx)
    {
        if (State == RebelState.DefeatedTumble || State == RebelState.CowardFlee || State == RebelState.Surrender) return;
        if (Random.Shared.NextDouble() < 0.45)
        {
            State = RebelState.Surrender;
            StateTimer = 4.2f;
            sfx.PlayPanicYelp();
            spawnPopup(Pos + new Vector2(0, -96), "I SURRENDER!!", Color.White);
            return;
        }
        State = RebelState.CowardFlee;
        StateTimer = 3.2f;
        FacingRight = true;
        Vel.Y = -180f;
        sfx.PlayPanicYelp();
        spawnPopup(Pos + new Vector2(0, -96), "RUN AWAY!!", Color.Orange);
    }

    public void TakeDamage(
        int dmg, float knockDirX, float knockForce, bool isKnife, Color sparkColor,
        Action<Vector2, string, Color> spawnPopup,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        if (State == RebelState.DefeatedTumble) return;
        Hp -= dmg;
        HitFlash = 0.09f;

        for (int i = 0; i < 5; i++)
            spawnParticle(Pos + new Vector2(0, -44), new Vector2(-knockDirX * (90f + Random.Shared.Next(90)), -120f - Random.Shared.Next(100)), sparkColor, 4f);

        if (Hp <= 0)
        {
            State = RebelState.DefeatedTumble;
            StateTimer = 1.45f;
            float s = Math.Clamp(knockForce / 140f, 0.7f, 1.8f);
            Vel = new Vector2(knockDirX * (isKnife ? 270f : 185f * s), -340f - Random.Shared.Next(80));
            sfx.PlayEnemyHit();

            string[] yells = { "WAAAH!", "OUCH!", "MOMMY!", "BLARGH!" };
            spawnPopup(Pos + new Vector2(0, -84), yells[Random.Shared.Next(yells.Length)], Color.OrangeRed);
        }
        else if (State == RebelState.GoofyIdle)
        {
            TriggerPanic(spawnPopup, spawnParticle, sfx);
        }
    }

    public void Update(
        float dt, Vector2 heroPos, bool heroRecentlyFired, float groundY,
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
            case RebelState.ParachuteDrop:
                Pos.X += MathF.Sin(AnimTimer * 3.5f) * 35f * dt;
                Pos.Y += 115f * dt;
                if (Pos.Y >= groundY)
                {
                    Pos.Y = groundY;
                    FacingRight = dx > 0;
                    State = RebelState.Panic;
                    StateTimer = 0.65f;
                    spawnPopup(Pos + new Vector2(0, -90), "OOOF!", Color.Yellow);
                }
                break;

            case RebelState.GoofyIdle:
                if (IdleFlavor == RebelIdleFlavor.CampfireCoffee && Random.Shared.NextDouble() < dt * 7f)
                    spawnParticle(Pos + new Vector2(-34, -12), new Vector2(Random.Shared.Next(-12, 12), -65f), Color.Orange, 3f);
                if (distToHero < (heroRecentlyFired ? 540f : 380f))
                {
                    FacingRight = dx > 0;
                    TriggerPanic(spawnPopup, spawnParticle, sfx);
                }
                break;

            case RebelState.Panic:
                StateTimer -= dt;
                float pProg = Math.Clamp(1f - StateTimer / 0.92f, 0f, 1f);
                HelmetPopY = MathF.Sin(pProg * MathF.PI) * 44f;
                HelmetSpin = MathF.Sin(pProg * MathF.PI * 2f) * 0.55f;
                Vel.Y += Gravity * dt;
                Pos.Y += Vel.Y * dt;
                if (Pos.Y >= groundY) { Pos.Y = groundY; Vel.Y = 0f; }

                if (StateTimer <= 0f)
                {
                    HelmetPopY = 0f;
                    HelmetSpin = 0f;
                    State = RebelState.CombatRun;
                    AttackCooldown = 0.65f + (float)Random.Shared.NextDouble() * 0.9f;
                }
                break;

            case RebelState.CombatRun:
                FacingRight = dx > 0;
                AttackCooldown -= dt;
                Vel.X = MathF.Abs(dx) > 270f ? MathF.Sign(dx) * 145f : (MathF.Abs(dx) < 140f ? -MathF.Sign(dx) * 115f : 0f);
                Pos.X += Vel.X * dt;
                Pos.Y = groundY;

                if (AttackCooldown <= 0f && MathF.Abs(dx) < 580f)
                {
                    if (Random.Shared.NextDouble() < 0.52) { State = RebelState.ThrowGrenade; StateTimer = 0.72f; Vel.X = 0f; }
                    else { State = RebelState.ShootRifle; StateTimer = 0.60f; Vel.X = 0f; }
                }
                break;

            case RebelState.ThrowGrenade:
                StateTimer -= dt;
                if (StateTimer <= 0.30f && AttackCooldown <= 0f)
                {
                    AttackCooldown = 2.2f + (float)Random.Shared.NextDouble() * 1.1f;
                    spawnEnemyProjectile(Pos + new Vector2(FacingRight ? 16 : -16, -64), new Vector2(FacingRight ? 265f : -265f, -430f), true);
                    sfx.PlayGrenadeToss();
                }
                if (StateTimer <= 0f) State = RebelState.CombatRun;
                break;

            case RebelState.ShootRifle:
                StateTimer -= dt;
                if (StateTimer <= 0.30f && AttackCooldown <= 0f)
                {
                    AttackCooldown = 1.9f + (float)Random.Shared.NextDouble() * 1.0f;
                    spawnEnemyProjectile(Pos + new Vector2(FacingRight ? 24 : -24, -58), new Vector2(FacingRight ? 380f : -380f, 0f), false);
                    sfx.PlayHandgun();
                }
                if (StateTimer <= 0f) State = RebelState.CombatRun;
                break;

            case RebelState.Surrender:
                StateTimer -= dt;
                if (StateTimer <= 0f) Alive = false;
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
                    if (MathF.Abs(Vel.Y) > 130f) { Vel.Y = -Vel.Y * 0.42f; Vel.X *= 0.65f; }
                    else Vel = Vector2.Zero;
                }
                if (StateTimer <= 0f) Alive = false;
                break;
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? new Color(255, 220, 185) : Color.White;
        if (State == RebelState.DefeatedTumble && StateTimer < 0.35f && ((int)(StateTimer * 20) % 2 == 0)) return;

        if (State != RebelState.ParachuteDrop)
            sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 20, (int)Pos.Y - 4, 40, 6), Color.Black * 0.30f);

        // 1. Paratrooper Descent (mega_expansion Row 1, cols 0..3!)
        if (State == RebelState.ParachuteDrop && atlas.HasMega)
        {
            int pf = (int)(AnimTimer * 5f) % 4;
            SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 1, pf), Pos, 128f, false, tint);
            return;
        }

        // 2. Comedy Idle using mega_expansion Row 1 (sleeping col 11, cooking by fire col 12..13) & modular_characters Row 8!
        if (State == RebelState.GoofyIdle && atlas.HasMega)
        {
            if (IdleFlavor == RebelIdleFlavor.NappingZzz)
            {
                SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 1, 11), Pos, 88f, false, tint);
                return;
            }
            if (IdleFlavor == RebelIdleFlavor.CampfireCoffee)
            {
                int cf = 12 + ((int)(AnimTimer * 3f) % 2);
                SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 1, cf), Pos, 94f, false, tint);
                return;
            }
        }

        // 3. TRUE MODULAR PANIC RIG (Separate Legs + Torso + Bulging-Eye Face + Flying Rotating Helmet!)
        if (State == RebelState.Panic && atlas.HasChars)
        {
            bool flip = !FacingRight;
            // Legs (Row 7, col 3..4)
            SpriteAtlasManager.DrawFoot(sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 7, 3), Pos, 40f, flip, tint);
            // Torso (Row 6, col 2)
            SpriteAtlasManager.DrawFoot(sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 6, 2), Pos + new Vector2(0, -32f), 38f, flip, tint);
            // Separate Bulging-Eye Screaming Face (Row 5, cols 8..9)
            int faceCol = 8 + ((int)(AnimTimer * 12f) % 2);
            SpriteAtlasManager.DrawFoot(sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 5, faceCol), Pos + new Vector2(0, -64f), 32f, flip, tint);
            // Separate Flying Helmet popping up and rotating! (Row 5, col 5..6)
            SpriteAtlasManager.DrawCentered(sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 5, 5), Pos + new Vector2(0, -86f - HelmetPopY), 28f, HelmetSpin, flip, false, tint);
            return;
        }

        // 4. Full Modular Character Sheet Animations (Rows 8 & 9 of modular_characters_spritesheet.png!)
        if (atlas.HasChars)
        {
            bool flip = !FacingRight;
            int row = 8;
            int col = 0;

            switch (State)
            {
                case RebelState.GoofyIdle:
                    row = 8;
                    col = IdleFlavor == RebelIdleFlavor.BinocularsScout ? (11 + ((int)(AnimTimer * 3f) % 3)) : 0;
                    break;
                case RebelState.CombatRun:
                    row = 8;
                    col = (int)(AnimTimer * 12f) % 6; // 6-frame smooth combat run!
                    break;
                case RebelState.ThrowGrenade:
                    row = 8;
                    float gProg = 1f - Math.Clamp(StateTimer / 0.72f, 0f, 1f);
                    col = 6 + Math.Clamp((int)(gProg * 5f), 0, 4); // 5-frame smooth grenade throw!
                    break;
                case RebelState.ShootRifle:
                    row = 8;
                    col = 4 + ((int)(AnimTimer * 10f) % 2);
                    break;
                case RebelState.CowardFlee:
                    row = 8;
                    col = 14 + ((int)(AnimTimer * 10f) % 2);
                    flip = false;
                    break;
                case RebelState.Surrender:
                    row = 9;
                    col = 9 + ((int)(AnimTimer * 6f) % 3); // 3-frame white flag wave!
                    flip = false;
                    break;
                case RebelState.DefeatedTumble:
                    row = 9;
                    float dProg = 1f - Math.Clamp(StateTimer / 1.45f, 0f, 1f);
                    col = Math.Clamp((int)(dProg * 8f), 0, 7); // 8-frame tumble + helmet pop!
                    break;
            }

            SpriteAtlasManager.DrawFoot(sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, row, col), Pos, 98f, flip, tint);
        }
    }
}
