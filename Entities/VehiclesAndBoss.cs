using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

public sealed class EnemyTank
{
    public Vector2 Pos;
    public int Hp = 16;
    public int MaxHp = 16;
    public bool Alive = true;
    public float FireCooldown = 2.2f;
    public float ChargeTelegraph;
    public float RecoilTimer;
    public float HitFlash;
    public float AnimTimer;
    public bool Activated;

    public Rectangle Hitbox => new((int)Pos.X - 72, (int)Pos.Y - 108, 144, 108);

    public EnemyTank(Vector2 pos)
    {
        Pos = pos;
    }

    public void TakeDamage(int dmg, Action<Vector2, float> spawnExplosion, SoundEngine sfx)
    {
        if (!Alive) return;
        Hp -= dmg;
        HitFlash = 0.08f;
        if (Hp <= 0)
        {
            Alive = false;
            spawnExplosion(Pos + new Vector2(0, -52), 2.0f);
            spawnExplosion(Pos + new Vector2(-38, -28), 1.4f);
            spawnExplosion(Pos + new Vector2(38, -68), 1.5f);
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
        if (MathF.Abs(dx) < 700f) Activated = true;
        if (!Activated) return;

        if (dx < -340f)
            Pos.X -= 54f * dt;
        else if (dx > -190f && dx < 0f)
            Pos.X += 36f * dt;

        if (Hp < MaxHp / 2 && Random.Shared.NextDouble() < dt * 10f)
            spawnParticle(Pos + new Vector2(Random.Shared.Next(-30, 30), -92), new Vector2(-15, -75), Color.DarkGray, 7f);

        FireCooldown -= dt;
        if (FireCooldown <= 0.45f && FireCooldown > 0f && MathF.Abs(dx) < 660f)
        {
            ChargeTelegraph = 1f - (FireCooldown / 0.45f);
        }
        else
        {
            ChargeTelegraph = 0f;
        }

        if (FireCooldown <= 0f && MathF.Abs(dx) < 660f)
        {
            FireCooldown = 2.45f;
            RecoilTimer = 0.25f;
            Vector2 muzzle = Pos + new Vector2(-78, -72);
            spawnShell(muzzle, new Vector2(-320f, -155f));
            sfx.PlayShotgun();
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? new Color(255, 210, 175) : Color.White;
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 68, (int)Pos.Y - 5, 136, 8), Color.Black * 0.35f);

        bool drew = false;
        if (atlas.UsingNanoBananaVehicles)
        {
            int frame = RecoilTimer > 0.12f ? 3 : ((int)(AnimTimer * 6f) % 3);
            drew = SpriteAtlasManager.DrawSheetFrame(sb, atlas.VehiclesSheet, atlas.VehicleRows, 0, frame, Pos, 136f, flipX: true, tint);
        }

        if (!drew)
        {
            var px = atlas.Pixel;
            int x = (int)Pos.X, y = (int)Pos.Y;
            sb.Draw(px, new Rectangle(x - 66, y - 28, 132, 28), new Color(45, 48, 42));
            sb.Draw(px, new Rectangle(x - 56, y - 66, 112, 40), new Color(115, 122, 92));
            sb.Draw(px, new Rectangle(x - 38, y - 102, 76, 38), new Color(132, 140, 104));
            sb.Draw(px, new Rectangle(x - 82, y - 88, 48, 14), new Color(75, 80, 68));
        }

        // Cannon firing telegraph glow
        if (ChargeTelegraph > 0.1f)
        {
            int r = (int)(10 + ChargeTelegraph * 10);
            sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 78 - r / 2, (int)Pos.Y - 74 - r / 2, r, r), Color.Orange * (0.4f + 0.6f * ChargeTelegraph));
        }

        // Mini HP bar when damaged
        if (Hp < MaxHp)
        {
            int bw = 88;
            int bx = (int)Pos.X - bw / 2;
            int by = (int)Pos.Y - 134;
            sb.Draw(atlas.Pixel, new Rectangle(bx - 2, by - 2, bw + 4, 10), Color.Black * 0.75f);
            sb.Draw(atlas.Pixel, new Rectangle(bx, by, (int)(bw * ((float)Hp / MaxHp)), 6), Color.OrangeRed);
        }
    }
}

/// <summary>
/// Upgraded End-of-Stage Boss: IRON SLUG BEHEMOTH!
/// - Fair 90 HP with 3 clear phases and visible attack charge telegraphs (0.7s glow + audio cue!)
/// - Shootable red cannon shells (you can shoot them out of the sky!)
/// - Turret bursts aimed at standing chest height so you can crouch under them or jump on the cover platform!
/// - Chain-reaction explosion finale!
/// </summary>
public sealed class EndStageBoss
{
    public Vector2 Pos;
    public int Hp = 90;
    public int MaxHp = 90;
    public bool Active;
    public bool Defeated;
    public float DeathExplosionTimer;
    public float HitFlash;
    public float AnimTimer;
    public float CannonChargeTimer;

    private float _mainCannonCd = 2.6f;
    private float _turretBurstCd = 2.1f;
    private float _reinforceCd = 9.0f;
    private float _patrolDir = -1f;
    private bool _playedChargeSfx;

    public int Phase => (float)Hp / MaxHp > 0.66f ? 1 : ((float)Hp / MaxHp > 0.33f ? 2 : 3);

    public Rectangle Hitbox => new((int)Pos.X - 142, (int)Pos.Y - 235, 284, 235);

    public EndStageBoss(Vector2 pos)
    {
        Pos = pos;
    }

    public void TakeDamage(int dmg, Action<float> addShake, SoundEngine sfx)
    {
        if (!Active || Defeated) return;
        Hp = Math.Max(0, Hp - dmg);
        HitFlash = 0.07f;

        if (Hp == 0)
        {
            Defeated = true;
            DeathExplosionTimer = 2.6f;
            addShake(18f);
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

        if (Defeated)
        {
            if (DeathExplosionTimer > 0f)
            {
                DeathExplosionTimer -= dt;
                if (Random.Shared.NextDouble() < dt * 12f)
                {
                    Vector2 offset = new(Random.Shared.Next(-130, 130), Random.Shared.Next(-220, -20));
                    spawnExplosion(Pos + offset, 1.4f + (float)Random.Shared.NextDouble() * 1.1f);
                    addShake(9f);
                    sfx.PlayExplosion();
                }
            }
            return;
        }

        int phase = Phase;

        // Keep boss on the right side of the arena so the player ALWAYS has room to maneuver & dodge!
        float moveSpd = phase == 3 ? 58f : 34f;
        Pos.X += _patrolDir * moveSpd * dt;
        if (Pos.X < arenaMinX + 680f) _patrolDir = 1f;
        if (Pos.X > arenaMaxX - 180f) _patrolDir = -1f;

        if (phase >= 2 && Random.Shared.NextDouble() < dt * (phase == 3 ? 16f : 7f))
        {
            spawnParticle(
                Pos + new Vector2(Random.Shared.Next(-100, 90), Random.Shared.Next(-220, -70)),
                new Vector2(Random.Shared.Next(-20, 20), -110f),
                phase == 3 ? Color.OrangeRed : Color.DimGray, 8f);
        }

        // Main heavy cannon with 0.70s clear warning telegraph!
        _mainCannonCd -= dt;
        if (_mainCannonCd <= 0.70f && _mainCannonCd > 0f)
        {
            CannonChargeTimer = 1f - (_mainCannonCd / 0.70f);
            if (!_playedChargeSfx)
            {
                _playedChargeSfx = true;
                sfx.PlayBossCharge();
            }
        }
        else if (_mainCannonCd <= 0f)
        {
            CannonChargeTimer = 0f;
            _playedChargeSfx = false;
            _mainCannonCd = phase == 3 ? 2.4f : (phase == 2 ? 2.8f : 3.2f);
            Vector2 cannonMuzzle = Pos + new Vector2(-142, -120);
            // Shootable lobbing artillery shell (player can jump, duck, or shoot it down!)
            spawnBossAttack(cannonMuzzle, new Vector2(-310f, -210f), true);
            if (phase == 3)
                spawnBossAttack(cannonMuzzle + new Vector2(12, -55), new Vector2(-420f, -260f), true);
            addShake(5f);
            sfx.PlayShotgun();
        }

        // Horizontal turret shot at crouch-dodgeable height (or slightly angled)
        _turretBurstCd -= dt;
        if (_turretBurstCd <= 0f)
        {
            _turretBurstCd = phase == 3 ? 1.55f : (phase == 2 ? 1.85f : 2.25f);
            Vector2 turretMuzzle = Pos + new Vector2(-115, -60);
            spawnBossAttack(turretMuzzle, new Vector2(-355f, 0f), false);
            sfx.PlayMachineGun();
        }

        // Occasional single rebel reinforcement in Phase 2+
        _reinforceCd -= dt;
        if (_reinforceCd <= 0f && phase >= 2)
        {
            _reinforceCd = 10.5f;
            spawnRebelReinforcement(Pos + new Vector2(-150, 0));
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? new Color(255, 220, 185) : Color.White;
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 140, (int)Pos.Y - 6, 280, 10), Color.Black * 0.40f);

        bool drew = false;
        if (atlas.UsingNanoBananaVehicles)
        {
            float hpPct = (float)Hp / MaxHp;
            int frame = Defeated ? 3 : (hpPct < 0.36f ? 2 : (((int)(AnimTimer * 4.5f) % 2 == 0) ? 1 : 0));
            drew = SpriteAtlasManager.DrawSheetFrame(sb, atlas.VehiclesSheet, atlas.VehicleRows, 1, frame, Pos, 275f, flipX: false, tint);
        }

        if (!drew)
        {
            var px = atlas.Pixel;
            int x = (int)Pos.X, y = (int)Pos.Y;
            sb.Draw(px, new Rectangle(x - 140, y - 46, 280, 46), new Color(56, 60, 52));
            sb.Draw(px, new Rectangle(x - 130, y - 134, 260, 92), new Color(96, 102, 86));
            sb.Draw(px, new Rectangle(x - 94, y - 198, 188, 68), new Color(112, 118, 98));
            sb.Draw(px, new Rectangle(x - 48, y - 250, 96, 54), new Color(96, 102, 86));
            sb.Draw(px, new Rectangle(x - 175, y - 120, 58, 22), new Color(56, 60, 52));
        }

        // Pulsing Cannon Charge Telegraph Warning!
        if (CannonChargeTimer > 0.02f && !Defeated)
        {
            int sz = (int)(18 + CannonChargeTimer * 32);
            Vector2 m = Pos + new Vector2(-142, -120);
            sb.Draw(atlas.Pixel, new Rectangle((int)m.X - sz / 2, (int)m.Y - sz / 2, sz, sz), Color.OrangeRed * (0.45f + 0.55f * CannonChargeTimer));
            int inner = sz / 2;
            sb.Draw(atlas.Pixel, new Rectangle((int)m.X - inner / 2, (int)m.Y - inner / 2, inner, inner), Color.Yellow);
        }
    }
}
