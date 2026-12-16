using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

public sealed class Hero
{
    public Vector2 Pos;
    public Vector2 Vel;
    public bool FacingRight = true;
    public bool OnGround;
    public bool Crouching;
    public bool AimingUp;
    public bool AimingDownAir;
    public Vector2 LastAimDir = Vector2.UnitX;

    public WeaponType CurrentWeapon = WeaponType.Handgun;
    public int Ammo = -1;
    public int Grenades = 12;

    // Upgraded Health + Extra Life System!
    public int Hp = 3;
    public const int MaxHp = 3;
    public int Lives = 3;
    public const int MaxLives = 6;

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
    public float DustTimer;

    // Smooth squash-and-stretch animation polish
    public float VisualScaleX = 1f;
    public float VisualScaleY = 1f;
    private bool _wasOnGround = true;

    public HeroAnimState AnimState { get; private set; } = HeroAnimState.Idle;

    private const float MoveSpeed = 295f;
    private const float CrouchSpeed = 135f;
    private const float JumpVel = -625f;
    private const float Gravity = 1520f;

    public Rectangle Hitbox => Crouching
        ? new Rectangle((int)Pos.X - 18, (int)Pos.Y - 46, 36, 46)
        : new Rectangle((int)Pos.X - 18, (int)Pos.Y - 82, 36, 82);

    public Rectangle KnifeHitbox => FacingRight
        ? new Rectangle((int)Pos.X + 8, (int)Pos.Y - 82, 62, 72)
        : new Rectangle((int)Pos.X - 70, (int)Pos.Y - 82, 62, 72);

    public Hero(Vector2 startPos)
    {
        Pos = startPos;
    }

    public void GiveWeapon(WeaponType type)
    {
        CurrentWeapon = type;
        Ammo = type switch
        {
            WeaponType.HeavyMachine => 220,
            WeaponType.Shotgun => 35,
            WeaponType.RocketLauncher => 25,
            WeaponType.FlameShot => 35,
            _ => -1
        };
    }

    public string WeaponShortCode => CurrentWeapon switch
    {
        WeaponType.HeavyMachine => "[H] HEAVY MG",
        WeaponType.Shotgun => "[S] SHOTGUN",
        WeaponType.RocketLauncher => "[R] ROCKET",
        WeaponType.FlameShot => "[F] FLAME",
        _ => "[P] HANDGUN"
    };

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
        SoundEngine sfx)
    {
        AnimTimer += dt;
        if (InvulnTimer > 0f) InvulnTimer -= dt;
        if (HitFlashTimer > 0f) HitFlashTimer -= dt;
        if (FireCooldown > 0f) FireCooldown -= dt;
        if (GrenadeCooldown > 0f) GrenadeCooldown -= dt;
        if (KnifeTimer > 0f) KnifeTimer -= dt;
        if (ShootAnimTimer > 0f) ShootAnimTimer -= dt;
        RecoilOffset = MathHelper.Lerp(RecoilOffset, 0f, Math.Clamp(dt * 18f, 0f, 1f));
        VisualScaleX = MathHelper.Lerp(VisualScaleX, 1f, Math.Clamp(dt * 12f, 0f, 1f));
        VisualScaleY = MathHelper.Lerp(VisualScaleY, 1f, Math.Clamp(dt * 12f, 0f, 1f));

        Crouching = OnGround && input.Down;
        AimingUp = input.Up && !Crouching;
        AimingDownAir = !OnGround && input.Down;

        float moveDir = 0f;
        if (input.Left) { moveDir -= 1f; FacingRight = false; }
        if (input.Right) { moveDir += 1f; FacingRight = true; }

        // Keep aim direction always up-to-date so the held weapon rotates smoothly!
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

        if (OnGround && MathF.Abs(Vel.X) > 30f && !Crouching)
        {
            DustTimer -= dt;
            if (DustTimer <= 0f)
            {
                DustTimer = 0.08f;
                spawnParticle(
                    Pos + new Vector2(FacingRight ? -18 : 18, -4),
                    new Vector2(-moveDir * 55f, -45f - Random.Shared.Next(30)),
                    new Color(220, 198, 162), 6f);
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
                if (Pos.X + 16 >= p.Rect.Left && Pos.X - 16 <= p.Rect.Right)
                {
                    if (prevY <= p.Rect.Top + 8 && Pos.Y >= p.Rect.Top)
                    {
                        Pos.Y = p.Rect.Top;
                        Vel.Y = 0f;
                        OnGround = true;
                        break;
                    }
                }
            }
        }
        if (Pos.Y >= groundY)
        {
            Pos.Y = groundY;
            Vel.Y = 0f;
            OnGround = true;
        }

        // Smooth landing squash + dust puff
        if (OnGround && !_wasOnGround)
        {
            VisualScaleX = 1.14f;
            VisualScaleY = 0.87f;
            for (int i = 0; i < 4; i++)
                spawnParticle(Pos + new Vector2(Random.Shared.Next(-16, 16), -4), new Vector2(Random.Shared.Next(-70, 70), -35f), new Color(215, 192, 154), 5f);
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
                FireWeapon(spawnShot, spawnParticle, sfx);
            }
        }

        if (input.GrenadeJustPressed && GrenadeCooldown <= 0f && Grenades > 0)
        {
            Grenades--;
            GrenadeCooldown = 0.38f;
            Vector2 handPos = Pos + new Vector2(FacingRight ? 20 : -20, Crouching ? -34 : -60);
            spawnGrenade(handPos, FacingRight);
            sfx.PlayGrenadeToss();
        }

        if (KnifeTimer > 0f)
            AnimState = HeroAnimState.KnifeSlash;
        else if (!OnGround)
            AnimState = HeroAnimState.Jump;
        else if (Crouching)
            AnimState = HeroAnimState.Crouch;
        else if (ShootAnimTimer > 0f && MathF.Abs(Vel.X) < 10f)
            AnimState = AimingUp ? HeroAnimState.ShootUp : HeroAnimState.ShootForward;
        else if (MathF.Abs(Vel.X) > 10f)
            AnimState = HeroAnimState.Run;
        else
            AnimState = AimingUp ? HeroAnimState.ShootUp : HeroAnimState.Idle;
    }

    private void FireWeapon(
        Action<Vector2, Vector2, WeaponType> spawnShot,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        Vector2 dir = LastAimDir;
        float weaponLen = CurrentWeapon == WeaponType.Handgun ? 34f : 50f;
        Vector2 handAnchor = GetWeaponAnchor();
        Vector2 muzzle = handAnchor + dir * weaponLen;

        spawnShot(muzzle, dir, CurrentWeapon);
        ShootAnimTimer = 0.16f;
        RecoilOffset = CurrentWeapon == WeaponType.Shotgun || CurrentWeapon == WeaponType.RocketLauncher ? 10f : 5f;

        spawnParticle(
            handAnchor + new Vector2(FacingRight ? -4 : 4, -4),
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
            if (Ammo == 0)
            {
                CurrentWeapon = WeaponType.Handgun;
                Ammo = -1;
            }
        }
    }

    public Vector2 GetWeaponAnchor()
    {
        float yOff = Crouching ? -36f : (AimingUp ? -74f : -58f);
        float xOff = FacingRight ? 10f : -10f;
        return Pos + new Vector2(xOff, yOff) - LastAimDir * RecoilOffset;
    }

    /// <summary>
    /// Returns true if hit was registered; out lostLife is true only when HP reaches 0!
    /// </summary>
    public bool TakeHit(SoundEngine sfx, out bool lostLife)
    {
        lostLife = false;
        if (InvulnTimer > 0f) return false;

        Hp--;
        HitFlashTimer = 0.18f;
        Vel.Y = -220f;
        sfx.PlayEnemyHit();

        if (Hp <= 0)
        {
            Lives--;
            lostLife = true;
            Hp = MaxHp;
            InvulnTimer = 2.6f;
            Grenades = Math.Max(Grenades, 8);
            if (Lives > 0 && CurrentWeapon != WeaponType.Handgun)
            {
                // Keep half ammo on respawn so boss fights feel fair!
                Ammo = Math.Max(10, Ammo / 2);
            }
        }
        else
        {
            InvulnTimer = 1.45f;
        }

        return true;
    }

    public void Heal(int amount)
    {
        Hp = Math.Min(MaxHp, Hp + amount);
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (InvulnTimer > 0f && ((int)(InvulnTimer * 16) % 2 == 0))
            return;

        bool flip = !FacingRight;
        Color tint = HitFlashTimer > 0f ? new Color(255, 200, 175) : Color.White;

        // Ground shadow
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 24, (int)Pos.Y - 4, 48, 7), Color.Black * 0.32f);

        bool drewNanoHero = false;
        if (atlas.UsingNanoBananaHero)
        {
            int row = 0;
            int frame = 0;
            float targetH = 104f;

            switch (AnimState)
            {
                case HeroAnimState.Idle:
                    row = 0;
                    frame = (int)(AnimTimer * 8f) % Math.Max(1, atlas.HeroRows[0].Count);
                    break;
                case HeroAnimState.Run:
                    row = 1;
                    frame = (int)(AnimTimer * 15f) % Math.Max(1, atlas.HeroRows[1].Count);
                    break;
                case HeroAnimState.Jump:
                    row = 2;
                    frame = Vel.Y < 0 ? 1 : 3;
                    break;
                case HeroAnimState.Crouch:
                    row = 2;
                    int r2Count = atlas.HeroRows[2].Count;
                    frame = Math.Abs(Vel.X) > 10f ? r2Count - 1 : Math.Max(0, r2Count - 2);
                    targetH = 78f;
                    break;
                case HeroAnimState.ShootForward:
                    row = 3;
                    frame = (int)(AnimTimer * 16f) % 2;
                    break;
                case HeroAnimState.ShootUp:
                    row = 3;
                    frame = 2 + ((int)(AnimTimer * 12f) % 2);
                    break;
                case HeroAnimState.KnifeSlash:
                    row = 3;
                    int slashStep = (int)((1f - KnifeTimer / 0.24f) * 4f);
                    frame = Math.Clamp(4 + slashStep, 4, atlas.HeroRows[3].Count - 1);
                    break;
            }

            drewNanoHero = SpriteAtlasManager.DrawSheetFrame(
                sb, atlas.HeroSheet, atlas.HeroRows, row, frame, Pos, targetH, flip, tint, VisualScaleX, VisualScaleY);
        }

        if (!drewNanoHero)
        {
            DrawProceduralCommando(sb, atlas.Pixel);
        }

        // DYNAMICALLY EQUIPPED WEAPON IN HERO'S HANDS! (Always visible when holding [H], [S], [R], [F]!)
        if (KnifeTimer <= 0f)
        {
            DrawEquippedWeaponOverlay(sb, atlas);
        }
    }

    private void DrawEquippedWeaponOverlay(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        Vector2 anchor = GetWeaponAnchor();
        float aimAngle = MathF.Atan2(LastAimDir.Y, LastAimDir.X);
        bool flipVert = !FacingRight && MathF.Abs(LastAimDir.X) > 0.1f;

        // 1. Draw Nano Banana Weapon Sprite if upgraded weapon is equipped!
        if (CurrentWeapon != WeaponType.Handgun)
        {
            Vector2 gunCenter = anchor + LastAimDir * 16f;
            bool drewSprite = false;

            if (atlas.UsingNanoBananaWeapons && atlas.WeaponRows[0].Count >= 4)
            {
                int weaponIdx = CurrentWeapon switch
                {
                    WeaponType.HeavyMachine => 0,
                    WeaponType.Shotgun => 1,
                    WeaponType.RocketLauncher => 2,
                    WeaponType.FlameShot => 3,
                    _ => 0
                };
                float gunH = CurrentWeapon switch
                {
                    WeaponType.RocketLauncher => 34f,
                    WeaponType.HeavyMachine => 32f,
                    WeaponType.FlameShot => 32f,
                    _ => 26f
                };
                drewSprite = SpriteAtlasManager.DrawSheetFrameCentered(
                    sb, atlas.WeaponsSheet, atlas.WeaponRows, 0, weaponIdx,
                    gunCenter, gunH, aimAngle, flipX: false, flipY: flipVert, Color.White);
            }

            if (!drewSprite)
            {
                DrawDetailedProceduralWeapon(sb, atlas.Pixel, gunCenter, aimAngle);
            }
        }

        // 2. Draw crisp Muzzle Flash Sprite when firing!
        if (ShootAnimTimer > 0.08f)
        {
            float flashDist = CurrentWeapon == WeaponType.Handgun ? 34f : 50f;
            Vector2 flashPos = anchor + LastAimDir * flashDist;
            int flashIdx = (CurrentWeapon == WeaponType.Shotgun || CurrentWeapon == WeaponType.FlameShot) ? 5 : 4;
            float flashH = (CurrentWeapon == WeaponType.Shotgun || CurrentWeapon == WeaponType.FlameShot) ? 46f : 32f;

            bool drewFlash = false;
            if (atlas.UsingNanoBananaWeapons && atlas.WeaponRows[0].Count >= 6)
            {
                drewFlash = SpriteAtlasManager.DrawSheetFrameCentered(
                    sb, atlas.WeaponsSheet, atlas.WeaponRows, 0, flashIdx,
                    flashPos, flashH, aimAngle, flipX: false, flipY: false, Color.White);
            }

            if (!drewFlash)
            {
                sb.Draw(atlas.Pixel, flashPos, null, Color.Orange * 0.9f, aimAngle, new Vector2(0.5f), new Vector2(24f, 16f), SpriteEffects.None, 0f);
                sb.Draw(atlas.Pixel, flashPos, null, Color.Yellow, aimAngle, new Vector2(0.5f), new Vector2(14f, 9f), SpriteEffects.None, 0f);
            }
        }
    }

    private void DrawDetailedProceduralWeapon(SpriteBatch sb, Texture2D px, Vector2 center, float angle)
    {
        switch (CurrentWeapon)
        {
            case WeaponType.HeavyMachine:
                sb.Draw(px, center, null, new Color(42, 48, 56), angle, new Vector2(0.5f), new Vector2(46, 13), SpriteEffects.None, 0f);
                sb.Draw(px, center + new Vector2(0, 6), null, new Color(96, 108, 66), angle, new Vector2(0.5f), new Vector2(14, 11), SpriteEffects.None, 0f); // ammo box
                sb.Draw(px, center, null, Color.Gold, angle, new Vector2(0.5f), new Vector2(10, 4), SpriteEffects.None, 0f); // brass belt
                break;
            case WeaponType.Shotgun:
                sb.Draw(px, center, null, new Color(138, 76, 38), angle, new Vector2(0.5f), new Vector2(42, 9), SpriteEffects.None, 0f); // wood stock
                sb.Draw(px, center + LastAimDir * 8f, null, new Color(115, 126, 140), angle, new Vector2(0.5f), new Vector2(30, 6), SpriteEffects.None, 0f); // steel barrel
                break;
            case WeaponType.RocketLauncher:
                sb.Draw(px, center, null, new Color(78, 102, 56), angle, new Vector2(0.5f), new Vector2(52, 16), SpriteEffects.None, 0f); // olive tube
                sb.Draw(px, center + LastAimDir * 22f, null, new Color(48, 62, 38), angle, new Vector2(0.5f), new Vector2(10, 20), SpriteEffects.None, 0f); // muzzle bell
                sb.Draw(px, center - LastAimDir * 22f, null, new Color(48, 62, 38), angle, new Vector2(0.5f), new Vector2(10, 19), SpriteEffects.None, 0f); // rear cone
                break;
            case WeaponType.FlameShot:
                sb.Draw(px, center, null, new Color(185, 52, 36), angle, new Vector2(0.5f), new Vector2(46, 12), SpriteEffects.None, 0f); // red body
                sb.Draw(px, center + new Vector2(0, 7), null, new Color(215, 165, 42), angle, new Vector2(0.5f), new Vector2(18, 10), SpriteEffects.None, 0f); // fuel canister
                sb.Draw(px, center + LastAimDir * 24f, null, Color.Orange, angle, new Vector2(0.5f), new Vector2(8, 6), SpriteEffects.None, 0f); // pilot flame
                break;
        }
    }

    private void DrawProceduralCommando(SpriteBatch sb, Texture2D px)
    {
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        int dir = FacingRight ? 1 : -1;
        int bob = AnimState == HeroAnimState.Run ? (int)(MathF.Sin(AnimTimer * 24f) * 4f) : (int)(MathF.Sin(AnimTimer * 6f) * 1.5f);
        int crouchOff = Crouching ? 22 : 0;

        int legSwing = AnimState == HeroAnimState.Run ? (int)(MathF.Sin(AnimTimer * 20f) * 11f) : 0;
        if (!OnGround) legSwing = 8;
        sb.Draw(px, new Rectangle(x - 11 + legSwing, y - 32 + crouchOff / 2, 11, 25 - crouchOff / 2), new Color(115, 120, 75));
        sb.Draw(px, new Rectangle(x + 2 - legSwing, y - 32 + crouchOff / 2, 11, 25 - crouchOff / 2), new Color(95, 100, 62));
        sb.Draw(px, new Rectangle(x - 12 + legSwing, y - 9, 13, 9), new Color(40, 35, 30));
        sb.Draw(px, new Rectangle(x + 1 - legSwing, y - 9, 13, 9), new Color(40, 35, 30));

        int torsoY = y - 64 + crouchOff + bob;
        sb.Draw(px, new Rectangle(x - 15, torsoY, 30, 34), new Color(220, 215, 195));
        sb.Draw(px, new Rectangle(x - 16, torsoY + 2, 32, 28), new Color(120, 126, 72));
        sb.Draw(px, new Rectangle(x - 13 * dir - 5, torsoY + 6, 11, 22), new Color(92, 80, 50));

        int headY = torsoY - 24;
        sb.Draw(px, new Rectangle(x - 12, headY, 24, 24), new Color(245, 198, 152));
        sb.Draw(px, new Rectangle(x - 13, headY - 6, 26, 10), new Color(242, 195, 65));
        sb.Draw(px, new Rectangle(x - 13, headY + 2, 26, 6), new Color(220, 32, 32));
        int flutter = (int)(MathF.Sin(AnimTimer * 18f) * 3f);
        sb.Draw(px, new Rectangle(x - 13 * dir - (dir > 0 ? 11 : -2), headY + 3 + flutter, 11, 5), new Color(200, 25, 25));
        sb.Draw(px, new Rectangle(x + dir * 4, headY + 10, 4, 4), Color.Black);

        if (KnifeTimer > 0f)
        {
            int slashX = x + dir * 28;
            sb.Draw(px, new Rectangle(slashX - 6, torsoY - 14, 15, 54), Color.Cyan * 0.85f);
            sb.Draw(px, new Rectangle(slashX + dir * 6, torsoY - 8, 8, 40), Color.White * 0.9f);
        }
    }
}
