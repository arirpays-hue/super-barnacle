using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// V5 TRUE MODULAR HERO:
/// Assembled live from 4 synchronized separate body parts in modular_characters_spritesheet.png:
/// - Row 2 (0..9): 10-frame Legs (smooth run stride, crouch kneel, mid-air tuck)
/// - Row 1 (0..8): Torso / Vest (swaps to heavy ammo-bandolier vest when holding heavy weapons!)
/// - Row 0 (0..8): Expressive Head (idle focus, battle grit, shout on hit/grenade, victory grin!)
/// - Rows 0..2 (9..18): Separate Shoulder-Pivoted Arm & Hand ALREADY GRIPPING EACH WEAPON
///   (Handgun, Heavy MG, Shotgun, Rocket Launcher, Flamethrower, Combat Knife, Grenade)!
/// </summary>
public sealed class Hero
{
    public Vector2 Pos;
    public Vector2 Vel;
    public bool FacingRight = true;
    public bool OnGround;
    public bool Crouching;
    public bool AimingUp;
    public bool AimingDownAir;
    public bool CelebratingVictory;
    public bool InsideSlugTank;
    public Vector2 LastAimDir = Vector2.UnitX;

    public WeaponType CurrentWeapon = WeaponType.Handgun;
    public int Ammo = -1;
    public int Grenades = 12;

    public int Hp = 3;
    public const int MaxHp = 3;
    public int Lives = 3;
    public const int MaxLives = 6;
    public float DamageFlashTimer;

    public int Score = 0;
    public int NextLifeScoreThreshold = 10000;
    public int PowsRescued = 0;

    public float InvulnTimer;
    public float HitFlashTimer;
    public float FireCooldown;
    public float GrenadeCooldown;
    public float KnifeTimer;
    public float ShootAnimTimer;
    public float RecoilOffset;
    public float AnimTimer;
    public float RunCycleTimer;
    public float DustTimer;

    public float VisualScaleX = 1f;
    public float VisualScaleY = 1f;
    private bool _wasOnGround = true;

    public HeroAnimState AnimState { get; private set; } = HeroAnimState.Idle;

    private const float MoveSpeed = 295f;
    private const float CrouchSpeed = 135f;
    private const float JumpVel = -625f;
    private const float Gravity = 1520f;

    public Rectangle Hitbox => Crouching
        ? new Rectangle((int)Pos.X - 18, (int)Pos.Y - 48, 36, 48)
        : new Rectangle((int)Pos.X - 18, (int)Pos.Y - 84, 36, 84);

    public Rectangle KnifeHitbox => FacingRight
        ? new Rectangle((int)Pos.X + 8, (int)Pos.Y - 82, 64, 72)
        : new Rectangle((int)Pos.X - 72, (int)Pos.Y - 82, 64, 72);

    public Hero(Vector2 startPos) => Pos = startPos;

    public void GiveWeapon(WeaponType type)
    {
        int added = WeaponSpecs.InitialAmmo(type);
        if (CurrentWeapon == type && Ammo >= 0 && added > 0)
            Ammo += added;
        else
        {
            CurrentWeapon = type;
            Ammo = added;
        }
    }

    public string WeaponShortCode => CurrentWeapon switch
    {
        WeaponType.HeavyMachine => "[H] HEAVY MG",
        WeaponType.Shotgun => "[S] SHOTGUN",
        WeaponType.RocketLauncher => "[R] ROCKET",
        WeaponType.FlameShot => "[F] FLAME",
        _ => "[P] HANDGUN"
    };

    public string AmmoDisplayText => Ammo < 0 ? "INF" : $"{Ammo:D3}";

    public void Update(
        float dt,
        ArcadeInput input,
        float groundY,
        List<Platform> platforms,
        float minX,
        float maxX,
        Action<Vector2, Vector2, WeaponType> spawnShot,
        Action<Vector2, bool> spawnGrenade,
        Func<Rectangle, bool> tryKnifeStrike,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        Action<Vector2, bool, float> spawnDustPuff,
        Action<Vector2, string, Color> spawnPopup,
        SoundEngine sfx)
    {
        AnimTimer += dt;
        if (InvulnTimer > 0f) InvulnTimer -= dt;
        if (HitFlashTimer > 0f) HitFlashTimer -= dt;
        if (DamageFlashTimer > 0f) DamageFlashTimer -= dt;
        if (FireCooldown > 0f) FireCooldown -= dt;
        if (GrenadeCooldown > 0f) GrenadeCooldown -= dt;
        if (KnifeTimer > 0f) KnifeTimer -= dt;
        if (ShootAnimTimer > 0f) ShootAnimTimer -= dt;
        RecoilOffset = MathHelper.Lerp(RecoilOffset, 0f, Math.Clamp(dt * 22f, 0f, 1f));
        VisualScaleX = MathHelper.Lerp(VisualScaleX, 1f, Math.Clamp(dt * 12f, 0f, 1f));
        VisualScaleY = MathHelper.Lerp(VisualScaleY, 1f, Math.Clamp(dt * 12f, 0f, 1f));

        if (InsideSlugTank) return;

        Crouching = OnGround && input.Down;
        AimingUp = input.Up && !Crouching;
        AimingDownAir = !OnGround && input.Down;

        float moveDir = 0f;
        if (input.Left) { moveDir -= 1f; FacingRight = false; }
        if (input.Right) { moveDir += 1f; FacingRight = true; }

        if (AimingDownAir)
            LastAimDir = new Vector2(0f, 1f);
        else if (AimingUp && MathF.Abs(moveDir) > 0.1f)
            LastAimDir = Vector2.Normalize(new Vector2(FacingRight ? 0.72f : -0.72f, -0.72f));
        else if (AimingUp)
            LastAimDir = new Vector2(0f, -1f);
        else
            LastAimDir = new Vector2(FacingRight ? 1f : -1f, 0f);

        float speed = Crouching ? CrouchSpeed : MoveSpeed;
        Vel.X = moveDir * speed;

        if (MathF.Abs(Vel.X) > 20f)
            RunCycleTimer += dt * (Crouching ? 8f : 14f);

        if (OnGround && MathF.Abs(Vel.X) > 40f && !Crouching)
        {
            DustTimer -= dt;
            if (DustTimer <= 0f)
            {
                DustTimer = 0.16f;
                spawnDustPuff(Pos + new Vector2(FacingRight ? -18 : 18, 0), !FacingRight, 0.75f);
            }
        }

        if (input.JumpJustPressed && OnGround)
        {
            if (input.Down && Pos.Y < groundY - 5f)
            {
                Pos.Y += 12f;
                OnGround = false;
            }
            else
            {
                Vel.Y = JumpVel;
                OnGround = false;
                VisualScaleX = 0.88f;
                VisualScaleY = 1.14f;
                spawnDustPuff(Pos, !FacingRight, 0.9f);
                sfx.PlayJump();
            }
        }

        float prevY = Pos.Y;
        Vel.Y += Gravity * dt;
        Pos += Vel * dt;
        Pos.X = Math.Clamp(Pos.X, minX, maxX);

        OnGround = false;
        if (Vel.Y >= 0f)
        {
            foreach (var p in platforms)
            {
                if (Pos.X + 16 >= p.Rect.Left && Pos.X - 16 <= p.Rect.Right && prevY <= p.Rect.Top + 8 && Pos.Y >= p.Rect.Top)
                {
                    Pos.Y = p.Rect.Top;
                    Vel.Y = 0f;
                    OnGround = true;
                    break;
                }
            }
        }
        if (Pos.Y >= groundY)
        {
            Pos.Y = groundY;
            Vel.Y = 0f;
            OnGround = true;
        }

        if (OnGround && !_wasOnGround)
        {
            VisualScaleX = 1.14f;
            VisualScaleY = 0.87f;
            spawnDustPuff(Pos, !FacingRight, 1.0f);
        }
        _wasOnGround = OnGround;

        bool wantsFire = CurrentWeapon == WeaponType.HeavyMachine
            ? input.FireHeld
            : (input.FireJustPressed || (input.FireHeld && FireCooldown <= 0f));

        if (wantsFire && FireCooldown <= 0f)
        {
            if (tryKnifeStrike(KnifeHitbox))
            {
                KnifeTimer = 0.24f;
                FireCooldown = 0.20f;
                VisualScaleX = 1.10f;
                sfx.PlayKnife();
            }
            else
            {
                FireWeapon(spawnShot, spawnParticle, spawnPopup, sfx);
            }
        }

        if (input.GrenadeJustPressed && GrenadeCooldown <= 0f && Grenades > 0)
        {
            Grenades--;
            GrenadeCooldown = 0.38f;
            Vector2 handPos = GetShoulderPivot() + LastAimDir * 22f;
            spawnGrenade(handPos, FacingRight);
            sfx.PlayGrenadeToss();
        }

        if (CelebratingVictory) AnimState = HeroAnimState.VictoryDance;
        else if (KnifeTimer > 0f) AnimState = HeroAnimState.KnifeSlash;
        else if (!OnGround) AnimState = HeroAnimState.Jump;
        else if (Crouching) AnimState = HeroAnimState.Crouch;
        else if (ShootAnimTimer > 0f && MathF.Abs(Vel.X) < 10f) AnimState = AimingUp ? HeroAnimState.ShootUp : HeroAnimState.ShootForward;
        else if (MathF.Abs(Vel.X) > 10f) AnimState = HeroAnimState.Run;
        else AnimState = AimingUp ? HeroAnimState.ShootUp : HeroAnimState.Idle;
    }

    public Vector2 GetShoulderPivot()
    {
        float bob = AnimState == HeroAnimState.Run ? MathF.Sin(RunCycleTimer * 1.4f) * 3.5f : MathF.Sin(AnimTimer * 5f) * 1.2f;
        float yOff = Crouching ? -36f : -56f;
        float xOff = FacingRight ? 3f : -3f;
        return Pos + new Vector2(xOff, yOff + bob) - LastAimDir * RecoilOffset;
    }

    private void FireWeapon(
        Action<Vector2, Vector2, WeaponType> spawnShot,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        Action<Vector2, string, Color> spawnPopup,
        SoundEngine sfx)
    {
        Vector2 dir = LastAimDir;
        float barrelLen = CurrentWeapon switch
        {
            WeaponType.Handgun => 34f,
            WeaponType.RocketLauncher => 54f,
            WeaponType.FlameShot => 52f,
            _ => 48f
        };
        Vector2 shoulder = GetShoulderPivot();
        Vector2 muzzle = shoulder + dir * barrelLen;

        spawnShot(muzzle, dir, CurrentWeapon);
        ShootAnimTimer = 0.16f;
        RecoilOffset = CurrentWeapon == WeaponType.Shotgun || CurrentWeapon == WeaponType.RocketLauncher ? 8f : 4f;

        spawnParticle(
            shoulder + dir * 18f,
            new Vector2((FacingRight ? -85f : 85f) + Random.Shared.Next(-25, 25), -180f - Random.Shared.Next(50)),
            Color.Gold, 4f);

        switch (CurrentWeapon)
        {
            case WeaponType.Handgun: FireCooldown = 0.17f; sfx.PlayHandgun(); break;
            case WeaponType.HeavyMachine: FireCooldown = 0.068f; sfx.PlayMachineGun(); break;
            case WeaponType.Shotgun: FireCooldown = 0.48f; sfx.PlayShotgun(); break;
            case WeaponType.RocketLauncher: FireCooldown = 0.42f; sfx.PlayRocket(); break;
            case WeaponType.FlameShot: FireCooldown = 0.20f; sfx.PlayFlame(); break;
        }

        if (Ammo > 0)
        {
            Ammo--;
            if (Ammo <= 0)
            {
                CurrentWeapon = WeaponType.Handgun;
                Ammo = -1;
                spawnPopup(Pos + new Vector2(0, -108), "OUT OF AMMO! [P]", Color.LightSkyBlue, 2);
            }
        }
    }

    public bool TakeHit(float hitDirX, Action<Vector2, Vector2, Color, float> spawnParticle, SoundEngine sfx, out bool lostLife)
    {
        lostLife = false;
        if (InvulnTimer > 0f || InsideSlugTank) return false;

        Hp--;
        HitFlashTimer = 0.20f;
        DamageFlashTimer = 0.28f;

        float pushX = MathF.Abs(hitDirX) > 0.01f ? MathF.Sign(hitDirX) * 150f : (FacingRight ? -130f : 130f);
        Vel.X = pushX * 0.45f;
        Vel.Y = -230f;
        VisualScaleX = 1.18f;
        VisualScaleY = 0.84f;
        sfx.PlayEnemyHit();

        for (int i = 0; i < 10; i++)
            spawnParticle(Pos + new Vector2(0, -45), new Vector2(pushX + Random.Shared.Next(-110, 110), -220f - Random.Shared.Next(90)), i % 2 == 0 ? Color.Red : Color.Yellow, 5f);

        if (Hp <= 0)
        {
            Lives--;
            lostLife = true;
            Hp = MaxHp;
            InvulnTimer = 2.6f;
            Grenades = Math.Max(Grenades, 8);
            if (Lives > 0 && CurrentWeapon != WeaponType.Handgun)
                Ammo = Math.Max(10, Ammo / 2);
        }
        else
        {
            InvulnTimer = 1.45f;
        }
        return true;
    }

    public void Heal(int amount) => Hp = Math.Min(MaxHp, Hp + amount);

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (InsideSlugTank) return;
        if (InvulnTimer > 0f && ((int)(InvulnTimer * 16) % 2 == 0)) return;

        bool flip = !FacingRight;
        Color tint = HitFlashTimer > 0f ? new Color(255, 195, 165) : Color.White;
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 24, (int)Pos.Y - 4, 48, 7), Color.Black * 0.32f);

        // Victory Dance full animated sequence (Row 4 cols 13..17 of modular_characters!)
        if (CelebratingVictory && atlas.HasChars && atlas.CharRows[4].Count >= 18)
        {
            int vf = 13 + ((int)(AnimTimer * 8f) % 5);
            SpriteAtlasManager.DrawFoot(sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 4, vf), Pos, 108f, flip, tint);
            return;
        }

        // TRUE 4-PART MODULAR HERO ASSEMBLY (Legs + Torso + Expressive Head + Shoulder-Pivoted Weapon Arm!)
        if (atlas.HasChars)
        {
            DrawModularHeroRig(sb, atlas, flip, tint);
            return;
        }

        DrawProceduralFallback(sb, atlas.Pixel);
    }

    private void DrawModularHeroRig(SpriteBatch sb, SpriteAtlasManager atlas, bool flip, Color tint)
    {
        float bob = AnimState == HeroAnimState.Run ? MathF.Sin(RunCycleTimer * 1.4f) * 3.5f : MathF.Sin(AnimTimer * 5f) * 1.2f;
        float crouchDrop = Crouching ? 20f : 0f;

        // 1. LAYER 1 — SEPARATE 10-FRAME LEGS (Row 2, cols 0..9)
        int legCol;
        if (!OnGround)
            legCol = Vel.Y < 0 ? 2 : 3;
        else if (Crouching)
            legCol = MathF.Abs(Vel.X) > 10f ? (5 + ((int)(RunCycleTimer) % 2)) : 5;
        else if (MathF.Abs(Vel.X) > 15f)
            legCol = (int)RunCycleTimer % 5; // 5-frame smooth run cycle (cols 0..4)
        else
            legCol = 7; // sturdy standing stance

        float legH = Crouching ? 34f : 42f;
        SpriteAtlasManager.DrawFoot(
            sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 2, legCol),
            Pos, legH, flip, tint, VisualScaleX, VisualScaleY);

        // 2. LAYER 2 — SEPARATE TORSO / TACTICAL VEST (Row 1, cols 0..8)
        // Automatically upgrades to heavy ammo-bandolier vest when holding Heavy MG / Rocket / Shotgun!
        int torsoCol = CurrentWeapon switch
        {
            WeaponType.HeavyMachine => 4,
            WeaponType.RocketLauncher => 5,
            WeaponType.FlameShot => 6,
            _ => (MathF.Abs(Vel.X) > 15f ? 8 : 1)
        };
        Vector2 torsoPos = Pos + new Vector2(0, -34f + crouchDrop + bob);
        SpriteAtlasManager.DrawFoot(
            sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 1, torsoCol),
            torsoPos, 38f, flip, tint, VisualScaleX, VisualScaleY);

        // 3. LAYER 3 — SEPARATE EXPRESSIVE HEAD (Row 0, cols 0..8)
        int headCol = HitFlashTimer > 0f ? 3
            : (ShootAnimTimer > 0.04f ? 2
            : (KnifeTimer > 0f ? 5
            : 1));
        Vector2 headPos = Pos + new Vector2(FacingRight ? 2f : -2f, -66f + crouchDrop + bob);
        SpriteAtlasManager.DrawFoot(
            sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 0, headCol),
            headPos, 34f, flip, tint);

        // 4. LAYER 4 — SEPARATE SHOULDER-PIVOTED ARM & HAND HOLDING THE CURRENT WEAPON!
        Vector2 shoulder = GetShoulderPivot();
        float aimAngle = MathF.Atan2(LastAimDir.Y, LastAimDir.X);
        bool flipArmY = !FacingRight && MathF.Abs(LastAimDir.X) > 0.1f;

        (int armRow, int armCol, float armH, float pivX, float pivY) = GetWeaponArmSprite();
        if (KnifeTimer > 0f)
        {
            // Dynamic knife slash swing arc!
            float swingProg = 1f - (KnifeTimer / 0.24f);
            float slashRot = (FacingRight ? -1.1f + swingProg * 2.2f : MathF.PI + 1.1f - swingProg * 2.2f);
            SpriteAtlasManager.DrawPivoted(
                sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, 0, 14),
                shoulder, 40f, slashRot, 0.18f, 0.45f, flipArmY, Color.White);
        }
        else
        {
            SpriteAtlasManager.DrawPivoted(
                sb, atlas.CharSheet, SpriteAtlasManager.GetRect(atlas.CharRows, armRow, armCol),
                shoulder, armH, aimAngle, pivX, pivY, flipArmY, Color.White);
        }

        // 5. LAYER 5 — CRISP MUZZLE FLASH RIGHT AT BARREL TIP!
        if (ShootAnimTimer > 0.07f && KnifeTimer <= 0f)
        {
            float barrelLen = CurrentWeapon switch
            {
                WeaponType.Handgun => 34f,
                WeaponType.RocketLauncher => 54f,
                WeaponType.FlameShot => 52f,
                _ => 48f
            };
            Vector2 flashPos = shoulder + LastAimDir * barrelLen;
            if (atlas.HasWeapons && atlas.WeaponsRows[1].Count >= 13)
            {
                int flashCol = (CurrentWeapon == WeaponType.Shotgun || CurrentWeapon == WeaponType.FlameShot) ? 11 : 10;
                SpriteAtlasManager.DrawCentered(
                    sb, atlas.WeaponsSheet, SpriteAtlasManager.GetRect(atlas.WeaponsRows, 1, flashCol),
                    flashPos, CurrentWeapon == WeaponType.Shotgun ? 44f : 28f, aimAngle, false, false, Color.White);
            }
            else
            {
                sb.Draw(atlas.Pixel, flashPos, null, Color.Gold, aimAngle, new Vector2(0.5f), new Vector2(18f, 10f), SpriteEffects.None, 0f);
            }
        }
    }

    /// <summary>
    /// Maps every weapon directly to the Hero's custom arm+hand gripping that exact weapon in modular_characters_spritesheet.png!
    /// </summary>
    private (int row, int col, float height, float pivX, float pivY) GetWeaponArmSprite()
    {
        return CurrentWeapon switch
        {
            WeaponType.HeavyMachine => (2, 10, 34f, 0.16f, 0.45f),  // Arm gripping Heavy Machine Gun
            WeaponType.Shotgun => (2, 12, 32f, 0.16f, 0.48f),       // Arm gripping Combat Shotgun
            WeaponType.RocketLauncher => (1, 13, 38f, 0.24f, 0.55f),// Arm gripping Bazooka Rocket Launcher
            WeaponType.FlameShot => (2, 13, 36f, 0.15f, 0.48f),     // Arm gripping Flamethrower with flame!
            _ => (0, 9, 30f, 0.18f, 0.32f)                          // Arm gripping Handgun
        };
    }

    private void DrawProceduralFallback(SpriteBatch sb, Texture2D px)
    {
        int x = (int)Pos.X, y = (int)Pos.Y;
        sb.Draw(px, new Rectangle(x - 14, y - 64, 28, 34), new Color(120, 126, 72));
        sb.Draw(px, new Rectangle(x - 11, y - 86, 22, 22), new Color(245, 198, 152));
        sb.Draw(px, new Rectangle(x - 12, y - 84, 24, 5), Color.Red);
    }
}
