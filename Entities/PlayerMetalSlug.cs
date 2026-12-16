using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// THE ICONIC RIDEABLE METAL SLUG TANK (SV-001)!
/// Built dynamically from separate modular parts in slug_vehicles_mega_spritesheet.png (or modular_vehicles_fx):
/// - Separate animated rolling treads
/// - 4 spinning & bouncing suspension wheels
/// - Bouncy super-deformed silver-white armored chassis
/// - Swiveling side Vulcan Machine Gun aiming smoothly in 8 directions!
/// - Recoiling heavy main Tank Cannon!
/// </summary>
public sealed class PlayerMetalSlug
{
    public Vector2 Pos;
    public Vector2 Vel;
    public bool FacingRight = true;
    public bool OnGround = true;
    public bool Active = true;
    public bool HasDriver;

    public int ArmorHp = 6;
    public const int MaxArmorHp = 6;
    public int CannonShells = 12;

    public float VulcanAimAngle;
    public float WheelSpin;
    public float TreadAnim;
    public float CannonRecoil;
    public float VulcanCd;
    public float CannonCd;
    public float HitFlash;
    public float SquashX = 1f;
    public float SquashY = 1f;
    private bool _wasOnGround = true;

    public Rectangle Hitbox => new((int)Pos.X - 66, (int)Pos.Y - 98, 132, 98);
    public Rectangle EnterZone => new((int)Pos.X - 96, (int)Pos.Y - 120, 192, 120);

    public PlayerMetalSlug(Vector2 startPos) => Pos = startPos;

    public void Repair(int amount)
    {
        ArmorHp = Math.Min(MaxArmorHp, ArmorHp + amount);
        CannonShells = Math.Min(20, CannonShells + 6);
    }

    public bool TakeDamage(Action<Vector2, float> spawnExplosion, Action<Vector2, string, Color> spawnPopup, SoundEngine sfx, out bool destroyed)
    {
        destroyed = false;
        if (!Active) return false;
        ArmorHp--;
        HitFlash = 0.14f;
        sfx.PlayEnemyHit();

        if (ArmorHp <= 0)
        {
            Active = false;
            HasDriver = false;
            destroyed = true;
            spawnExplosion(Pos + new Vector2(0, -45), 2.1f);
            spawnPopup(Pos + new Vector2(0, -110), "SLUG DESTROYED! EJECT!", Color.OrangeRed);
            sfx.PlayBigExplosion();
        }
        return true;
    }

    public void Update(
        float dt,
        ArcadeInput input,
        float groundY,
        float minX,
        float maxX,
        Action<Vector2, Vector2> spawnVulcanShot,
        Action<Vector2, Vector2> spawnSlugCannon,
        Action<Vector2, bool, float> spawnDust,
        SoundEngine sfx)
    {
        if (!Active) return;
        if (HitFlash > 0f) HitFlash -= dt;
        if (VulcanCd > 0f) VulcanCd -= dt;
        if (CannonCd > 0f) CannonCd -= dt;
        CannonRecoil = MathHelper.Lerp(CannonRecoil, 0f, Math.Clamp(dt * 14f, 0f, 1f));
        SquashX = MathHelper.Lerp(SquashX, 1f, Math.Clamp(dt * 10f, 0f, 1f));
        SquashY = MathHelper.Lerp(SquashY, 1f, Math.Clamp(dt * 10f, 0f, 1f));

        if (!HasDriver)
        {
            Vel.X = 0f;
            Vel.Y += 1400f * dt;
            Pos.Y += Vel.Y * dt;
            if (Pos.Y >= groundY) { Pos.Y = groundY; Vel.Y = 0f; OnGround = true; }
            return;
        }

        float moveDir = 0f;
        if (input.Left) { moveDir -= 1f; FacingRight = false; }
        if (input.Right) { moveDir += 1f; FacingRight = true; }

        Vel.X = moveDir * 245f;
        if (MathF.Abs(Vel.X) > 10f)
        {
            WheelSpin += moveDir * dt * 11f;
            TreadAnim += dt * 14f;
            if (OnGround && Random.Shared.NextDouble() < dt * 7f)
                spawnDust(Pos + new Vector2(FacingRight ? -52 : 52, 0), !FacingRight, 1.1f);
        }

        // Aim swiveling side Vulcan smoothly in 8 directions!
        Vector2 aimVec = new(
            (input.Right ? 1f : (input.Left ? -1f : (input.Up ? 0f : (FacingRight ? 1f : -1f)))),
            input.Up ? -1f : (input.Down && !OnGround ? 1f : 0f));
        if (aimVec.LengthSquared() < 0.01f) aimVec = new Vector2(FacingRight ? 1f : -1f, 0f);
        aimVec.Normalize();
        VulcanAimAngle = MathF.Atan2(aimVec.Y, aimVec.X);

        // Iconic bouncy Metal Slug tank jump!
        if (input.JumpJustPressed && OnGround)
        {
            Vel.Y = -560f;
            OnGround = false;
            SquashX = 0.88f;
            SquashY = 1.14f;
            spawnDust(Pos, !FacingRight, 1.25f);
            sfx.PlayJump();
        }

        Vel.Y += 1450f * dt;
        Pos += Vel * dt;
        Pos.X = Math.Clamp(Pos.X, minX + 45f, maxX - 45f);
        if (Pos.Y >= groundY)
        {
            Pos.Y = groundY;
            Vel.Y = 0f;
            OnGround = true;
        }

        if (OnGround && !_wasOnGround)
        {
            SquashX = 1.16f;
            SquashY = 0.84f;
            spawnDust(Pos, !FacingRight, 1.3f);
        }
        _wasOnGround = OnGround;

        // Swiveling Vulcan rapid fire
        if (input.FireHeld && VulcanCd <= 0f)
        {
            VulcanCd = 0.085f;
            Vector2 vOrigin = Pos + new Vector2(FacingRight ? 10 : -10, -56);
            spawnVulcanShot(vOrigin + aimVec * 38f, aimVec);
            sfx.PlayMachineGun();
        }

        // Heavy Main Tank Cannon (BOMB button)
        if (input.GrenadeJustPressed && CannonCd <= 0f && CannonShells > 0)
        {
            CannonShells--;
            CannonCd = 0.72f;
            CannonRecoil = 14f;
            SquashX = 1.10f;
            SquashY = 0.92f;
            Vector2 cMuzzle = Pos + new Vector2(FacingRight ? 68 : -68, -68);
            spawnSlugCannon(cMuzzle, new Vector2(FacingRight ? 520f : -520f, -135f));
            sfx.PlayShotgun();
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (!Active) return;
        Color tint = HitFlash > 0f ? new Color(255, 200, 175) : Color.White;
        bool flip = !FacingRight;
        float bounceY = HasDriver && MathF.Abs(Vel.X) > 10f ? MathF.Sin(TreadAnim * 1.6f) * 2.5f : 0f;

        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 66, (int)Pos.Y - 5, 132, 9), Color.Black * 0.36f);

        // 1. MODULAR ASSEMBLY FROM slug_vehicles_mega_spritesheet.png (or modular_vehicles_fx fallback)!
        if (atlas.HasSlug)
        {
            // Separate Rolling Treads (Row 1, cols 0..3)
            int treadCol = (int)TreadAnim % 4;
            SpriteAtlasManager.DrawFoot(
                sb, atlas.SlugSheet, SpriteAtlasManager.GetSubRect(atlas.SlugSubCells, 1, treadCol, 1),
                Pos, 38f, flip, tint, SquashX, SquashY);

            // 4 Separate Spinning Suspension Wheels (Row 1, cols 4..7)
            var wheelRect = SpriteAtlasManager.GetSubRect(atlas.SlugSubCells, 1, 4, 0);
            for (int i = -1; i <= 2; i++)
            {
                Vector2 wp = Pos + new Vector2(i * 26f - 13f, -17f);
                SpriteAtlasManager.DrawCentered(sb, atlas.SlugSheet, wheelRect, wp, 24f, WheelSpin, false, false, tint);
            }

            // Main Silver-White Metal Slug Chassis (Row 0, cols 0..3 bounce!)
            int hullCol = !OnGround ? 3 : ((int)(TreadAnim * 0.5f) % 3);
            SpriteAtlasManager.DrawFoot(
                sb, atlas.SlugSheet, SpriteAtlasManager.GetRect(atlas.SlugRows, 0, hullCol),
                Pos + new Vector2(0, -14f + bounceY), 96f, flip, tint, SquashX, SquashY);

            // Separate Recoiling Main Cannon Barrel (Row 0, cols 10..13)
            Vector2 cannonBase = Pos + new Vector2((FacingRight ? 26f : -26f) - (FacingRight ? CannonRecoil : -CannonRecoil), -68f + bounceY);
            SpriteAtlasManager.DrawCentered(
                sb, atlas.SlugSheet, SpriteAtlasManager.GetSubRect(atlas.SlugSubCells, 0, CannonRecoil > 4f ? 11 : 10, 0),
                cannonBase, 26f, 0f, flip, false, tint);

            // Separate Swiveling Side Vulcan Machine Gun (Row 0, sub-row 1!)
            Vector2 vulcanPivot = Pos + new Vector2(FacingRight ? 8f : -8f, -54f + bounceY);
            bool flipV = !FacingRight && MathF.Abs(MathF.Cos(VulcanAimAngle)) > 0.1f;
            SpriteAtlasManager.DrawPivoted(
                sb, atlas.SlugSheet, SpriteAtlasManager.GetSubRect(atlas.SlugSubCells, 0, 4, 1),
                vulcanPivot, 24f, VulcanAimAngle, 0.25f, 0.5f, flipV, Color.White);
        }
        else if (atlas.HasVehFx)
        {
            // Modular assembly using modular_vehicles_fx_spritesheet.png (tinted silver-blue for Player Slug!)
            Color slugTint = HitFlash > 0f ? Color.OrangeRed : new Color(210, 232, 255);
            int treadCol = (int)TreadAnim % 2;
            SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, treadCol, 0), Pos, 42f, flip, slugTint, SquashX, SquashY);
            var wheelRect = SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, 2, 0);
            for (int i = -1; i <= 2; i++)
                SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, wheelRect, Pos + new Vector2(i * 26f - 13f, -18f), 24f, WheelSpin, false, false, slugTint);
            SpriteAtlasManager.DrawFoot(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, 5, 0), Pos + new Vector2(0, -34f + bounceY), 58f, !flip, slugTint, SquashX, SquashY);
            SpriteAtlasManager.DrawPivoted(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 0, 7, 0),
                Pos + new Vector2((FacingRight ? 18f : -18f) - (FacingRight ? CannonRecoil : -CannonRecoil), -64f + bounceY),
                20f, VulcanAimAngle, 0.15f, 0.5f, flip, slugTint);
        }

        // Armor indicator above parked/active Slug
        if (!HasDriver)
        {
            PixelFont.DrawCentered(sb, atlas.Pixel, "METAL SLUG! TAP [SLUG]", Pos.X, Pos.Y - 122, Color.LimeGreen, 2, true);
        }
        else
        {
            int bw = 96;
            int bx = (int)Pos.X - bw / 2;
            int by = (int)Pos.Y - 120;
            sb.Draw(atlas.Pixel, new Rectangle(bx - 2, by - 2, bw + 4, 10), Color.Black * 0.8f);
            sb.Draw(atlas.Pixel, new Rectangle(bx, by, (int)(bw * ((float)ArmorHp / MaxArmorHp)), 6), Color.Cyan);
        }
    }
}
