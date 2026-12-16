using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

public sealed class EnemyTank
{
    public Vector2 Pos;
    public int Hp = 18;
    public int MaxHp = 18;
    public bool Alive = true;
    public float FireCooldown = 2.2f;
    public float RecoilTimer;
    public float HitFlash;
    public float AnimTimer;
    public bool Activated;

    public Rectangle Hitbox => new((int)Pos.X - 66, (int)Pos.Y - 96, 132, 96);

    public EnemyTank(Vector2 pos)
    {
        Pos = pos;
    }

    public void TakeDamage(int dmg, Action<Vector2, float> spawnExplosion, SoundEngine sfx)
    {
        if (!Alive) return;
        Hp -= dmg;
        HitFlash = 0.09f;
        if (Hp <= 0)
        {
            Alive = false;
            spawnExplosion(Pos + new Vector2(0, -45), 1.9f);
            spawnExplosion(Pos + new Vector2(-34, -24), 1.3f);
            spawnExplosion(Pos + new Vector2(34, -60), 1.4f);
            sfx.PlayBigExplosion();
        }
    }

    public void Update(
        float dt,
        Vector2 heroPos,
        Action<Vector2, Vector2> spawnShell,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        AnimTimer += dt;
        if (HitFlash > 0f) HitFlash -= dt;
        if (RecoilTimer > 0f) RecoilTimer -= dt;

        float dx = heroPos.X - Pos.X;
        if (MathF.Abs(dx) < 680f) Activated = true;
        if (!Activated) return;

        // Roll slowly toward a good shelling distance
        if (dx < -310f)
            Pos.X -= 55f * dt;
        else if (dx > -180f && dx < 0f)
            Pos.X += 38f * dt;

        // Damaged smoke
        if (Hp < MaxHp / 2 && Random.Shared.NextDouble() < dt * 10f)
        {
            spawnParticle(Pos + new Vector2(Random.Shared.Next(-30, 30), -80), new Vector2(-15, -75), Color.DarkGray, 7f);
        }

        FireCooldown -= dt;
        if (FireCooldown <= 0f && MathF.Abs(dx) < 640f)
        {
            FireCooldown = 2.35f;
            RecoilTimer = 0.25f;
            Vector2 muzzle = Pos + new Vector2(-68, -62);
            spawnShell(muzzle, new Vector2(-320f, -155f));
            sfx.PlayShotgun();
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? Color.OrangeRed : Color.White;

        // 1. Try Nano Banana Vehicles Sheet (Row 0: cute super-deformed heavy tank)
        if (atlas.UsingNanoBananaVehicles)
        {
            int frame = RecoilTimer > 0.12f ? 3 : ((int)(AnimTimer * 6f) % 3);
            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.VehiclesSheet, atlas.VehicleRows, 0, frame, Pos, 118f, flipX: true, tint))
                return;
        }

        // 2. Hybrid Procedural Tank Fallback
        var px = atlas.Pixel;
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        int recoil = RecoilTimer > 0f ? 8 : 0;

        sb.Draw(px, new Rectangle(x - 62, y - 26, 124, 26), new Color(45, 48, 42)); // treads
        for (int i = -50; i <= 50; i += 20)
            sb.Draw(px, new Rectangle(x + i - 6, y - 20, 12, 14), new Color(92, 96, 86)); // wheels
        sb.Draw(px, new Rectangle(x - 54, y - 62, 108, 38), tint == Color.White ? new Color(115, 122, 92) : tint); // hull
        sb.Draw(px, new Rectangle(x - 36 + recoil, y - 94, 72, 34), tint == Color.White ? new Color(132, 140, 104) : tint); // turret
        sb.Draw(px, new Rectangle(x - 76 + recoil, y - 82, 44, 14), new Color(75, 80, 68)); // cannon
    }
}

/// <summary>
/// End-of-Stage Boss: IRON SLUG BEHEMOTH!
/// Multi-turret armored war machine with 3 escalating phases, top arcade HP bar,
/// progressive visual damage (intact -> firing -> burning -> destroyed), and chain explosions!
/// </summary>
public sealed class EndStageBoss
{
    public Vector2 Pos;
    public int Hp = 120;
    public int MaxHp = 120;
    public bool Active;
    public bool Defeated;
    public float DeathExplosionTimer;
    public float HitFlash;
    public float AnimTimer;

    private float _mainCannonCd = 2.0f;
    private float _turretBurstCd = 1.4f;
    private float _reinforceCd = 6.5f;
    private float _patrolDir = -1f;

    public Rectangle Hitbox => new((int)Pos.X - 135, (int)Pos.Y - 220, 270, 220);

    public EndStageBoss(Vector2 pos)
    {
        Pos = pos;
    }

    public void TakeDamage(int dmg, Action<float> addShake, SoundEngine sfx)
    {
        if (!Active || Defeated) return;
        Hp = Math.Max(0, Hp - dmg);
        HitFlash = 0.06f;

        if (Hp == 0)
        {
            Defeated = true;
            DeathExplosionTimer = 2.4f;
            addShake(16f);
            sfx.PlayBigExplosion();
        }
    }

    public void Update(
        float dt,
        Vector2 heroPos,
        float arenaMinX,
        float arenaMaxX,
        Action<Vector2, Vector2, bool> spawnBossAttack,
        Action<Vector2> spawnRebelReinforcement,
        Action<Vector2, float> spawnExplosion,
        Action<float> addShake,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        if (!Active) return;
        AnimTimer += dt;
        if (HitFlash > 0f) HitFlash -= dt;

        // Glorious 2.4s Metal Slug chain-reaction boss destruction!
        if (Defeated)
        {
            if (DeathExplosionTimer > 0f)
            {
                DeathExplosionTimer -= dt;
                if (Random.Shared.NextDouble() < dt * 11f)
                {
                    Vector2 offset = new(Random.Shared.Next(-120, 120), Random.Shared.Next(-200, -20));
                    spawnExplosion(Pos + offset, 1.3f + (float)Random.Shared.NextDouble() * 1.1f);
                    addShake(8f);
                    sfx.PlayExplosion();
                }
            }
            return;
        }

        // Phase escalation based on HP
        float hpPct = (float)Hp / MaxHp;
        int phase = hpPct > 0.66f ? 1 : (hpPct > 0.33f ? 2 : 3);

        // Heavy lumbering tank movement
        float moveSpd = phase == 3 ? 65f : 38f;
        Pos.X += _patrolDir * moveSpd * dt;
        if (Pos.X < arenaMinX + 460f) _patrolDir = 1f;
        if (Pos.X > arenaMaxX - 160f) _patrolDir = -1f;

        // Smoke & fire particles when damaged
        if (phase >= 2 && Random.Shared.NextDouble() < dt * (phase == 3 ? 18f : 8f))
        {
            spawnParticle(
                Pos + new Vector2(Random.Shared.Next(-100, 90), Random.Shared.Next(-210, -70)),
                new Vector2(Random.Shared.Next(-20, 20), -110f),
                phase == 3 ? Color.OrangeRed : Color.DimGray, 8f);
        }

        // Main heavy cannon lobbing explosive shells
        _mainCannonCd -= dt;
        if (_mainCannonCd <= 0f)
        {
            _mainCannonCd = phase == 3 ? 1.55f : (phase == 2 ? 2.0f : 2.5f);
            Vector2 cannonMuzzle = Pos + new Vector2(-130, -110);
            spawnBossAttack(cannonMuzzle, new Vector2(-330f, -190f), true);
            if (phase >= 2)
                spawnBossAttack(cannonMuzzle + new Vector2(10, -55), new Vector2(-430f, -240f), true);
            addShake(5f);
            sfx.PlayShotgun();
        }

        // Secondary turret rapid bullets
        _turretBurstCd -= dt;
        if (_turretBurstCd <= 0f)
        {
            _turretBurstCd = phase == 3 ? 0.65f : 1.15f;
            Vector2 turretMuzzle = Pos + new Vector2(-105, -165);
            Vector2 aim = Vector2.Normalize((heroPos + new Vector2(0, -40)) - turretMuzzle);
            spawnBossAttack(turretMuzzle, aim * 360f, false);
            sfx.PlayMachineGun();
        }

        // Drop funny rebel reinforcements in Phase 2+
        _reinforceCd -= dt;
        if (_reinforceCd <= 0f && phase >= 2)
        {
            _reinforceCd = 7.5f;
            spawnRebelReinforcement(Pos + new Vector2(-145, 0));
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? Color.OrangeRed : Color.White;

        // 1. Try Nano Banana Boss Row (Row 1: 4 damage/firing states!)
        if (atlas.UsingNanoBananaVehicles)
        {
            float hpPct = (float)Hp / MaxHp;
            int frame = Defeated ? 3 : (hpPct < 0.38f ? 2 : (((int)(AnimTimer * 5f) % 2 == 0) ? 1 : 0));
            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.VehiclesSheet, atlas.VehicleRows, 1, frame, Pos, 255f, flipX: false, tint))
                return;
        }

        // 2. Hybrid Procedural Multi-Turret Boss Fallback
        var px = atlas.Pixel;
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        Color steel = tint == Color.White ? new Color(96, 102, 86) : tint;
        Color darkSteel = new Color(56, 60, 52);

        sb.Draw(px, new Rectangle(x - 135, y - 42, 270, 42), darkSteel); // giant treads
        sb.Draw(px, new Rectangle(x - 125, y - 125, 250, 86), steel); // main chassis
        sb.Draw(px, new Rectangle(x - 90, y - 185, 175, 64), new Color(112, 118, 98)); // mid deck
        sb.Draw(px, new Rectangle(x - 46, y - 235, 92, 52), steel); // command tower
        // Heavy cannons
        sb.Draw(px, new Rectangle(x - 165, y - 110, 55, 20), darkSteel);
        sb.Draw(px, new Rectangle(x - 135, y - 165, 50, 14), darkSteel);
        sb.Draw(px, new Rectangle(x - 75, y - 220, 38, 10), darkSteel);
    }
}
