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

    public WeaponType CurrentWeapon = WeaponType.Handgun;
    public int Ammo = -1;
    public int Grenades = 10;
    public int Lives = 3;
    public int Score = 0;
    public int PowsRescued = 0;

    public float InvulnTimer;
    public float FireCooldown;
    public float GrenadeCooldown;
    public float KnifeTimer;
    public float ShootAnimTimer;
    public float AnimTimer;
    public float DustTimer;

    public HeroAnimState AnimState { get; private set; } = HeroAnimState.Idle;

    private const float MoveSpeed = 285f;
    private const float CrouchSpeed = 120f;
    private const float JumpVel = -610f;
    private const float Gravity = 1520f;

    public Rectangle Hitbox => Crouching
        ? new Rectangle((int)Pos.X - 18, (int)Pos.Y - 46, 36, 46)
        : new Rectangle((int)Pos.X - 18, (int)Pos.Y - 76, 36, 76);

    public Rectangle KnifeHitbox => FacingRight
        ? new Rectangle((int)Pos.X + 8, (int)Pos.Y - 72, 54, 62)
        : new Rectangle((int)Pos.X - 62, (int)Pos.Y - 72, 54, 62);

    public Hero(Vector2 startPos)
    {
        Pos = startPos;
    }

    public void GiveWeapon(WeaponType type)
    {
        CurrentWeapon = type;
        Ammo = type switch
        {
            WeaponType.HeavyMachine => 200,
            WeaponType.Shotgun => 30,
            WeaponType.RocketLauncher => 20,
            WeaponType.FlameShot => 30,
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
        if (FireCooldown > 0f) FireCooldown -= dt;
        if (GrenadeCooldown > 0f) GrenadeCooldown -= dt;
        if (KnifeTimer > 0f) KnifeTimer -= dt;
        if (ShootAnimTimer > 0f) ShootAnimTimer -= dt;

        Crouching = OnGround && input.Down;
        AimingUp = input.Up && !Crouching;
        AimingDownAir = !OnGround && input.Down;

        float moveDir = 0f;
        if (input.Left) { moveDir -= 1f; FacingRight = false; }
        if (input.Right) { moveDir += 1f; FacingRight = true; }

        float speed = Crouching ? CrouchSpeed : MoveSpeed;
        Vel.X = moveDir * speed;

        if (OnGround && MathF.Abs(Vel.X) > 30f && !Crouching)
        {
            DustTimer -= dt;
            if (DustTimer <= 0f)
            {
                DustTimer = 0.09f;
                spawnParticle(
                    Pos + new Vector2(FacingRight ? -16 : 16, -4),
                    new Vector2(-moveDir * 50f, -40f - Random.Shared.Next(30)),
                    new Color(210, 190, 155), 5f);
            }
        }

        if (input.JumpJustPressed && OnGround)
        {
            if (input.Down && Pos.Y < groundY - 5f)
            {
                Pos.Y += 10f;
                OnGround = false;
            }
            else
            {
                Vel.Y = JumpVel;
                OnGround = false;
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
                if (Pos.X + 14 >= p.Rect.Left && Pos.X - 14 <= p.Rect.Right)
                {
                    if (prevY <= p.Rect.Top + 6 && Pos.Y >= p.Rect.Top)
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

        bool wantsFire = CurrentWeapon == WeaponType.HeavyMachine
            ? input.FireHeld
            : (input.FireJustPressed || (input.FireHeld && FireCooldown <= 0f));

        if (wantsFire && FireCooldown <= 0f)
        {
            if (tryKnifeStrike(KnifeHitbox))
            {
                KnifeTimer = 0.24f;
                FireCooldown = 0.22f;
                sfx.PlayKnife();
            }
            else
            {
                FireWeapon(moveDir, spawnShot, spawnParticle, sfx);
            }
        }

        if (input.GrenadeJustPressed && GrenadeCooldown <= 0f && Grenades > 0)
        {
            Grenades--;
            GrenadeCooldown = 0.42f;
            Vector2 handPos = Pos + new Vector2(FacingRight ? 18 : -18, Crouching ? -30 : -54);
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
        float moveDir,
        Action<Vector2, Vector2, WeaponType> spawnShot,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        Vector2 dir;
        if (AimingDownAir)
            dir = new Vector2(0f, 1f);
        else if (AimingUp && MathF.Abs(moveDir) > 0.1f)
            dir = Vector2.Normalize(new Vector2(FacingRight ? 0.72f : -0.72f, -0.72f));
        else if (AimingUp)
            dir = new Vector2(0f, -1f);
        else
            dir = new Vector2(FacingRight ? 1f : -1f, 0f);

        Vector2 muzzle = Pos + new Vector2(
            dir.X * 28f,
            Crouching ? -28f : (AimingUp ? -72f : -50f));

        spawnShot(muzzle, dir, CurrentWeapon);
        ShootAnimTimer = 0.16f;

        spawnParticle(
            muzzle - dir * 12f,
            new Vector2((FacingRight ? -75f : 75f) + Random.Shared.Next(-25, 25), -170f - Random.Shared.Next(50)),
            Color.Gold, 4f);

        switch (CurrentWeapon)
        {
            case WeaponType.Handgun: FireCooldown = 0.18f; sfx.PlayHandgun(); break;
            case WeaponType.HeavyMachine: FireCooldown = 0.068f; sfx.PlayMachineGun(); break;
            case WeaponType.Shotgun: FireCooldown = 0.55f; sfx.PlayShotgun(); break;
            case WeaponType.RocketLauncher: FireCooldown = 0.44f; sfx.PlayRocket(); break;
            case WeaponType.FlameShot: FireCooldown = 0.24f; sfx.PlayFlame(); break;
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

    public bool TakeHit(SoundEngine sfx)
    {
        if (InvulnTimer > 0f) return false;
        Lives--;
        InvulnTimer = 2.2f;
        CurrentWeapon = WeaponType.Handgun;
        Ammo = -1;
        Vel.Y = -280f;
        sfx.PlayEnemyHit();
        return true;
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (InvulnTimer > 0f && ((int)(InvulnTimer * 18) % 2 == 0))
            return;

        bool flip = !FacingRight;

        if (atlas.UsingNanoBananaHero)
        {
            int row = 0;
            int frame = 0;
            float targetH = 88f;

            switch (AnimState)
            {
                case HeroAnimState.Idle:
                    row = 0;
                    frame = (int)(AnimTimer * 7f) % Math.Max(1, atlas.HeroRows[0].Count);
                    break;
                case HeroAnimState.Run:
                    row = 1;
                    frame = (int)(AnimTimer * 14f) % Math.Max(1, atlas.HeroRows[1].Count);
                    break;
                case HeroAnimState.Jump:
                    row = 2;
                    frame = Vel.Y < 0 ? 1 : 3;
                    break;
                case HeroAnimState.Crouch:
                    row = 2;
                    int r2Count = atlas.HeroRows[2].Count;
                    frame = Math.Abs(Vel.X) > 10f ? r2Count - 1 : Math.Max(0, r2Count - 2);
                    targetH = 68f;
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

            if (SpriteAtlasManager.DrawSheetFrame(sb, atlas.HeroSheet, atlas.HeroRows, row, frame, Pos, targetH, flip, Color.White))
            {
                if (ShootAnimTimer > 0.08f)
                {
                    Vector2 muzzle = Pos + new Vector2(FacingRight ? 38 : -38, Crouching ? -30 : (AimingUp ? -80 : -52));
                    sb.Draw(atlas.Pixel, new Rectangle((int)muzzle.X - 7, (int)muzzle.Y - 7, 14, 14), Color.Yellow * 0.9f);
                    sb.Draw(atlas.Pixel, new Rectangle((int)muzzle.X - 4, (int)muzzle.Y - 4, 8, 8), Color.White);
                }
                return;
            }
        }

        DrawProceduralCommando(sb, atlas.Pixel);
    }

    private void DrawProceduralCommando(SpriteBatch sb, Texture2D px)
    {
        int x = (int)Pos.X;
        int y = (int)Pos.Y;
        int dir = FacingRight ? 1 : -1;
        int bob = AnimState == HeroAnimState.Run ? (int)(MathF.Sin(AnimTimer * 24f) * 4f) : (int)(MathF.Sin(AnimTimer * 6f) * 1.5f);
        int crouchOff = Crouching ? 20 : 0;

        sb.Draw(px, new Rectangle(x - 20, y - 4, 40, 6), Color.Black * 0.35f);

        int legSwing = AnimState == HeroAnimState.Run ? (int)(MathF.Sin(AnimTimer * 20f) * 11f) : 0;
        if (!OnGround) legSwing = 8;
        sb.Draw(px, new Rectangle(x - 10 + legSwing, y - 28 + crouchOff / 2, 10, 22 - crouchOff / 2), new Color(115, 120, 75));
        sb.Draw(px, new Rectangle(x + 2 - legSwing, y - 28 + crouchOff / 2, 10, 22 - crouchOff / 2), new Color(95, 100, 62));
        sb.Draw(px, new Rectangle(x - 11 + legSwing, y - 8, 12, 8), new Color(40, 35, 30));
        sb.Draw(px, new Rectangle(x + 1 - legSwing, y - 8, 12, 8), new Color(40, 35, 30));

        int torsoY = y - 58 + crouchOff + bob;
        sb.Draw(px, new Rectangle(x - 14, torsoY, 28, 30), new Color(220, 215, 195));
        sb.Draw(px, new Rectangle(x - 15, torsoY + 2, 30, 26), new Color(120, 126, 72));
        sb.Draw(px, new Rectangle(x - 12 * dir - 5, torsoY + 6, 10, 20), new Color(92, 80, 50));

        int headY = torsoY - 22;
        sb.Draw(px, new Rectangle(x - 11, headY, 22, 22), new Color(245, 198, 152));
        sb.Draw(px, new Rectangle(x - 12, headY - 5, 24, 9), new Color(242, 195, 65));
        sb.Draw(px, new Rectangle(x - 12, headY + 2, 24, 5), new Color(220, 32, 32));
        int flutter = (int)(MathF.Sin(AnimTimer * 18f) * 3f);
        sb.Draw(px, new Rectangle(x - 12 * dir - (dir > 0 ? 10 : -2), headY + 3 + flutter, 10, 4), new Color(200, 25, 25));
        sb.Draw(px, new Rectangle(x + dir * 4, headY + 9, 4, 4), Color.Black);

        if (KnifeTimer > 0f)
        {
            int slashX = x + dir * 24;
            sb.Draw(px, new Rectangle(slashX - 6, torsoY - 12, 14, 48), Color.Cyan * 0.85f);
            sb.Draw(px, new Rectangle(slashX + dir * 6, torsoY - 6, 8, 36), Color.White * 0.9f);
        }
        else if (AimingUp)
        {
            sb.Draw(px, new Rectangle(x + dir * 4, headY - 20, 8, 26), new Color(65, 70, 78));
            if (ShootAnimTimer > 0.06f)
                sb.Draw(px, new Rectangle(x + dir * 2, headY - 34, 14, 14), Color.OrangeYellow);
        }
        else
        {
            int gunLen = CurrentWeapon == WeaponType.Handgun ? 18 : 30;
            Color gunCol = CurrentWeapon switch
            {
                WeaponType.HeavyMachine => new Color(60, 68, 82),
                WeaponType.Shotgun => new Color(110, 72, 42),
                WeaponType.RocketLauncher => new Color(75, 115, 65),
                WeaponType.FlameShot => new Color(180, 65, 35),
                _ => new Color(55, 58, 65)
            };
            int gx = dir > 0 ? x + 8 : x - 8 - gunLen;
            sb.Draw(px, new Rectangle(gx, torsoY + 8, gunLen, 9), gunCol);
            if (ShootAnimTimer > 0.06f)
            {
                int fx = dir > 0 ? gx + gunLen : gx - 16;
                sb.Draw(px, new Rectangle(fx, torsoY + 4, 16, 16), Color.Orange);
                sb.Draw(px, new Rectangle(fx + 3, torsoY + 7, 10, 10), Color.Yellow);
            }
        }
    }
}
