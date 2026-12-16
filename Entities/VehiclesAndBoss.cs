using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// V5 MODULAR ENEMY TANK:
/// Built from separate parts in modular_vehicles_fx_spritesheet.png (Row 0):
/// - Separate 2-frame rolling treads (cols 0..1)
/// - 3 separate spinning wheels/sprockets (cols 2..4)
/// - Separate recoiling turret (cols 5..6)
/// - Separate recoiling cannon barrel (col 7)
/// </summary>
public sealed class EnemyTank
{
    public Vector2 Pos;
    public int Hp = 18;
    public int MaxHp = 18;
    public bool Alive = true;
    public float FireCooldown = 2.2f;
    public float ChargeTelegraph;
    public float RecoilTimer;
    public float HitFlash;
    public float WheelSpin;
    public float TreadAnim;
    public bool Activated;

    public Rectangle Hitbox => new((int)Pos.X - 72, (int)Pos.Y - 108, 144, 108);

    public EnemyTank(Vector2 pos) => Pos = pos;

    public void TakeDamage(int dmg, bool isHeavyOrExplosive, Action<Vector2, float> spawnExplosion, SoundEngine sfx)
    {
        if (!Alive) return;
        Hp -= isHeavyOrExplosive ? dmg : Math.Max(1, dmg);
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

    public void Update(float dt, Vector2 heroPos, Action<Vector2, Vector2> spawnShell, Action<Vector2, Vector2, Color, float> spawnParticle, SoundEngine sfx)
    {
        if (HitFlash > 0f) HitFlash -= dt;
        if (RecoilTimer > 0f) RecoilTimer -= dt;

        float dx = heroPos.X - Pos.X;
        if (MathF.Abs(dx) < 700f) Activated = true;
        if (!Activated) return;

        if (dx < -340f) { Pos.X -= 54f * dt; WheelSpin -= dt * 5f; TreadAnim += dt * 8f; }
        else if (dx > -190f && dx < 0f) { Pos.X += 36f * dt; WheelSpin += dt * 3.5f; TreadAnim += dt * 6f; }

        if (Hp < MaxHp / 2 && Random.Shared.NextDouble() < dt * 10f)
            spawnParticle(Pos + new Vector2(Random.Shared.Next(-30, 30), -92), new Vector2(-15, -75), Color.DarkGray, 7f);

        FireCooldown -= dt;
        ChargeTelegraph = (FireCooldown <= 0.45f && FireCooldown > 0f && MathF.Abs(dx) < 660f)
            ? 1f - (FireCooldown / 0.45f) : 0f;

        if (FireCooldown <= 0f && MathF.Abs(dx) < 660f)
        {
            FireCooldown = 2.45f;
            RecoilTimer = 0.28f;
            spawnShell(Pos + new Vector2(-84, -74), new Vector2(-320f, -155f));
            sfx.PlayShotgun();
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? new Color(255, 210, 175) : Color.White;
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 68, (int)Pos.Y - 5, 136, 8), Color.Black * 0.35f);

        if (atlas.HasVehFx)
        {
            float recoilPx = RecoilTimer > 0f ? (RecoilTimer / 0.28f) * 12f : 0f;
            int treadSub = ((int)TreadAnim) % 2;

            // 1. Separate Rolling Treads (Row 0, col 0, sub 0..1)
            SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, 0, treadSub),
                Pos, 54f, flipX: false, tint);

            // 2. 3 Separate Spinning Suspension Wheels (Row 0, col 2 & 4)
            var wheelRect = SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, 2, 0);
            for (int i = -1; i <= 1; i++)
                SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, wheelRect, Pos + new Vector2(i * 34f, -22f), 28f, WheelSpin, false, false, tint);

            // 3. Separate Long Recoiling Cannon Barrel (Row 0, col 7, sub 1)
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, 7, 1),
                Pos + new Vector2(-58f + recoilPx, -76f), 26f, 0f, flipX: true, flipY: false, tint);

            // 4. Separate Armored Tank Turret (Row 0, col 5, sub 0)
            SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, 5, 0),
                Pos + new Vector2(4f + recoilPx * 0.4f, -44f), 64f, flipX: false, tint);
        }

        if (ChargeTelegraph > 0.1f)
        {
            int r = (int)(10 + ChargeTelegraph * 10);
            sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 84 - r / 2, (int)Pos.Y - 76 - r / 2, r, r), Color.Orange * (0.4f + 0.6f * ChargeTelegraph));
        }

        if (Hp < MaxHp)
        {
            int bw = 88, bx = (int)Pos.X - bw / 2, by = (int)Pos.Y - 134;
            sb.Draw(atlas.Pixel, new Rectangle(bx - 2, by - 2, bw + 4, 10), Color.Black * 0.75f);
            sb.Draw(atlas.Pixel, new Rectangle(bx, by, (int)(bw * ((float)Hp / MaxHp)), 6), Color.OrangeRed);
        }
    }
}

/// <summary>
/// V5 TRUE MODULAR TACTICAL BOSS — IRON SLUG BEHEMOTH!
/// Assembled live from separate animated parts in modular_vehicles_fx_spritesheet.png (Row 2):
/// - Col 0: Giant Armored Boss Hull
/// - Col 1: Separate Recoiling Heavy Main Cannon!
/// - Col 2: Separate Aiming Upper Turret!
/// - Cols 4..7: 4-Stage Opening & Blazing Glowing Core Vent (CLOSED -> WARM -> OPEN -> BLAZING)!
/// - Col 11: Spinning Command Radar Dish!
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
    public float CannonChargeTimer;
    public float MainCannonRecoil;

    public bool HatchOpen;
    public float HatchCycleTimer = 4.5f;

    private float _mainCannonCd = 2.5f;
    private float _turretBurstCd = 2.0f;
    private float _reinforceCd = 9.5f;
    private float _patrolDir = -1f;
    private bool _playedChargeSfx;

    public int Phase => (float)Hp / MaxHp > 0.66f ? 1 : ((float)Hp / MaxHp > 0.33f ? 2 : 3);
    public Rectangle Hitbox => new((int)Pos.X - 150, (int)Pos.Y - 235, 300, 235);
    public Rectangle WeakSpotCoreBox => new((int)Pos.X - 95, (int)Pos.Y - 235, 160, 105);

    public EndStageBoss(Vector2 pos) => Pos = pos;

    public int ApplyTacticalDamage(
        Vector2 hitPos, int baseDamage, float weakSpotMult, float armorMult, bool piercesArmor,
        Action<float> addShake, Action<Vector2, string, Color> spawnPopup, SoundEngine sfx)
    {
        if (!Active || Defeated) return 0;

        bool hitUpperCore = WeakSpotCoreBox.Contains((int)hitPos.X, (int)hitPos.Y) || hitPos.Y < Pos.Y - 125f;
        float mult;
        string tag;
        Color tagColor;

        if (HatchOpen && hitUpperCore)
        {
            mult = Math.Max(weakSpotMult, 2.5f) * 1.45f;
            tag = "CORE OVERLOAD!!";
            tagColor = Color.LimeGreen;
        }
        else if (hitUpperCore || piercesArmor)
        {
            mult = Math.Max(1.0f, piercesArmor ? Math.Max(armorMult, weakSpotMult * 0.85f) : weakSpotMult * 0.78f);
            tag = piercesArmor ? "ARMOR BREACH!" : "WEAK SPOT!";
            tagColor = Color.Yellow;
        }
        else
        {
            mult = armorMult * 0.45f;
            tag = "ARMORED! AIM CORE/BOMB";
            tagColor = Color.LightSkyBlue;
        }

        int finalDmg = Math.Max(1, (int)MathF.Round(baseDamage * mult));
        Hp = Math.Max(0, Hp - finalDmg);
        HitFlash = 0.07f;

        if (Random.Shared.NextDouble() < 0.45 || finalDmg >= 6)
            spawnPopup(hitPos + new Vector2(0, -18), $"{tag} -{finalDmg}", tagColor, 2);

        if (Hp == 0)
        {
            Defeated = true;
            DeathExplosionTimer = 2.6f;
            addShake(18f);
            sfx.PlayBigExplosion();
        }
        return finalDmg;
    }

    public void Update(
        float dt, Vector2 heroPos, float arenaMinX, float arenaMaxX,
        Action<Vector2, Vector2, bool> spawnBossAttack,
        Action<Vector2> spawnParatrooperReinforcement,
        Action<Vector2, float> spawnExplosion,
        Action<float> addShake,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        Action<Vector2, string, Color> spawnPopup,
        SoundEngine sfx)
    {
        if (!Active) return;
        AnimTimer += dt;
        if (HitFlash > 0f) HitFlash -= dt;
        MainCannonRecoil = MathHelper.Lerp(MainCannonRecoil, 0f, Math.Clamp(dt * 10f, 0f, 1f));

        if (Defeated)
        {
            HatchOpen = false;
            if (DeathExplosionTimer > 0f)
            {
                DeathExplosionTimer -= dt;
                if (Random.Shared.NextDouble() < dt * 12f)
                {
                    spawnExplosion(Pos + new Vector2(Random.Shared.Next(-130, 130), Random.Shared.Next(-220, -20)), 1.4f + (float)Random.Shared.NextDouble() * 1.1f);
                    addShake(9f);
                    sfx.PlayExplosion();
                }
            }
            return;
        }

        HatchCycleTimer -= dt;
        if (HatchCycleTimer <= 0f)
        {
            HatchOpen = !HatchOpen;
            if (HatchOpen)
            {
                HatchCycleTimer = 3.4f;
                sfx.PlayBossCharge();
                spawnPopup(Pos + new Vector2(-40, -245), "CORE VENT OPEN! SHOOT TOP!", Color.LimeGreen, 2);
            }
            else HatchCycleTimer = 4.5f;
        }

        int phase = Phase;
        float moveSpd = HatchOpen ? 16f : (phase == 3 ? 56f : 34f);
        Pos.X += _patrolDir * moveSpd * dt;
        if (Pos.X < arenaMinX + 680f) _patrolDir = 1f;
        if (Pos.X > arenaMaxX - 180f) _patrolDir = -1f;

        if ((phase >= 2 || HatchOpen) && Random.Shared.NextDouble() < dt * (HatchOpen ? 22f : 9f))
        {
            spawnParticle(
                Pos + new Vector2(Random.Shared.Next(-65, 45), -205 + Random.Shared.Next(-16, 16)),
                new Vector2(Random.Shared.Next(-25, 25), -110f),
                HatchOpen ? Color.LimeGreen : (phase == 3 ? Color.OrangeRed : Color.DimGray), 8f);
        }

        _mainCannonCd -= dt;
        if (_mainCannonCd <= 0.70f && _mainCannonCd > 0f)
        {
            CannonChargeTimer = 1f - (_mainCannonCd / 0.70f);
            if (!_playedChargeSfx) { _playedChargeSfx = true; sfx.PlayBossCharge(); }
        }
        else if (_mainCannonCd <= 0f)
        {
            CannonChargeTimer = 0f;
            _playedChargeSfx = false;
            MainCannonRecoil = 22f;
            _mainCannonCd = phase == 3 ? 2.4f : (phase == 2 ? 2.8f : 3.2f);
            Vector2 cannonMuzzle = Pos + new Vector2(-156, -126);
            spawnBossAttack(cannonMuzzle, new Vector2(-315f, -210f), true);
            if (phase == 3)
                spawnBossAttack(cannonMuzzle + new Vector2(12, -55), new Vector2(-420f, -260f), true);
            addShake(5f);
            sfx.PlayShotgun();
        }

        _turretBurstCd -= dt;
        if (_turretBurstCd <= 0f)
        {
            _turretBurstCd = phase == 3 ? 1.55f : (phase == 2 ? 1.85f : 2.25f);
            spawnBossAttack(Pos + new Vector2(-120, -64), new Vector2(-360f, 0f), false);
            sfx.PlayMachineGun();
        }

        _reinforceCd -= dt;
        if (_reinforceCd <= 0f && phase >= 2)
        {
            _reinforceCd = 10.5f;
            spawnParatrooperReinforcement(new Vector2(arenaMinX + 260f + Random.Shared.Next(0, 260), 40f));
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Color tint = HitFlash > 0f ? new Color(255, 220, 185) : Color.White;
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 150, (int)Pos.Y - 6, 300, 10), Color.Black * 0.40f);

        if (atlas.HasVehFx)
        {
            // 1. Separate Spinning Command Radar Dish (Row 2, col 11)
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 2, 11, 0),
                Pos + new Vector2(74f, -206f), 58f, MathF.Sin(AnimTimer * 2.8f) * 0.35f, false, false, tint);

            // 2. Giant Armored Boss Hull (Row 2, col 0)
            SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 2, 0, 0),
                Pos, 232f, flipX: true, tint);

            // 3. Separate Recoiling Heavy Main Cannon (Row 2, col 1)
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 2, 1, 0),
                Pos + new Vector2(-108f + MainCannonRecoil, -126f), 74f, 0f, flipX: true, flipY: false, tint);

            // 4. Separate Upper Secondary Turret (Row 2, col 2)
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 2, 2, 0),
                Pos + new Vector2(-78f, -66f), 50f, 0f, flipX: true, flipY: false, tint);

            // 5. Separate 4-Stage Opening Glowing Core Vent on Top! (Row 2, cols 4..7!)
            int coreCol = Defeated ? 7 : (HatchOpen ? (6 + ((int)(AnimTimer * 6f) % 2)) : 4);
            Color coreTint = HatchOpen ? Color.White : tint;
            SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 2, coreCol, 0),
                Pos + new Vector2(-6f, -184f), 64f, false, coreTint);
        }

        if (CannonChargeTimer > 0.02f && !Defeated)
        {
            int sz = (int)(18 + CannonChargeTimer * 32);
            Vector2 m = Pos + new Vector2(-156, -126);
            sb.Draw(atlas.Pixel, new Rectangle((int)m.X - sz / 2, (int)m.Y - sz / 2, sz, sz), Color.OrangeRed * (0.45f + 0.55f * CannonChargeTimer));
            int inner = sz / 2;
            sb.Draw(atlas.Pixel, new Rectangle((int)m.X - inner / 2, (int)m.Y - inner / 2, inner, inner), Color.Yellow);
        }
    }
}
