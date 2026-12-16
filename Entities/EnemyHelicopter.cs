using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// V5 MODULAR ATTACK HELICOPTER GUNSHIP:
/// Assembled live from separate parts in modular_vehicles_fx_spritesheet.png (Row 1):
/// - Col 0: Armored Gunship Hull (separate from blades!)
/// - Cols 1..2 (Sub 0 & 1): 4-frame High-Speed Spinning Main Rotor mounted on the top mast!
/// - Cols 3..6: Spinning Tail Rotor mounted on the rear fin!
/// - Cols 8..9: Wing-mounted Minigun & Rocket Pod!
/// </summary>
public sealed class EnemyHelicopter
{
    public Vector2 Pos;
    public int Hp = 24;
    public int MaxHp = 24;
    public bool Active;
    public bool Alive = true;
    public float AnimTimer;
    public float HitFlash;
    public float FireCooldown = 2.0f;
    public float ShootFlashTimer;
    private float _hoverPhase;

    public Rectangle Hitbox => new((int)Pos.X - 78, (int)Pos.Y - 56, 156, 108);

    public EnemyHelicopter(Vector2 startPos) => Pos = startPos;

    public void TakeDamage(int dmg, Action<Vector2, float> spawnExplosion, SoundEngine sfx)
    {
        if (!Alive) return;
        Hp -= dmg;
        HitFlash = 0.08f;
        if (Hp <= 0)
        {
            Alive = false;
            spawnExplosion(Pos, 2.1f);
            spawnExplosion(Pos + new Vector2(-42, 18), 1.4f);
            spawnExplosion(Pos + new Vector2(40, -18), 1.4f);
            sfx.PlayBigExplosion();
        }
    }

    public void Update(
        float dt, Vector2 heroPos,
        Action<Vector2, Vector2, bool> spawnAttack,
        Action<Vector2, Vector2, Color, float> spawnParticle,
        SoundEngine sfx)
    {
        if (!Alive) return;
        AnimTimer += dt;
        _hoverPhase += dt * 2.6f;
        if (HitFlash > 0f) HitFlash -= dt;
        if (ShootFlashTimer > 0f) ShootFlashTimer -= dt;

        if (!Active && MathF.Abs(heroPos.X - Pos.X) < 760f) Active = true;
        if (!Active) return;

        Pos.X = MathHelper.Lerp(Pos.X, heroPos.X + 260f, Math.Clamp(dt * 1.4f, 0f, 1f));
        Pos.Y = MathHelper.Lerp(Pos.Y, 225f + MathF.Sin(_hoverPhase) * 34f, Math.Clamp(dt * 2.2f, 0f, 1f));

        if (Hp < MaxHp / 2 && Random.Shared.NextDouble() < dt * 12f)
            spawnParticle(Pos + new Vector2(Random.Shared.Next(-30, 30), -10), new Vector2(20, -65), Color.DimGray, 7f);

        FireCooldown -= dt;
        if (FireCooldown <= 0f)
        {
            FireCooldown = 2.2f;
            ShootFlashTimer = 0.30f;
            Vector2 muzzle = Pos + new Vector2(-62, 26);
            Vector2 aim = Vector2.Normalize((heroPos + new Vector2(0, -45)) - muzzle);
            spawnAttack(muzzle, aim * 365f, false);
            sfx.PlayMachineGun();
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (!Alive) return;
        Color tint = HitFlash > 0f ? new Color(255, 215, 185) : Color.White;
        float pitch = MathF.Sin(_hoverPhase) * 0.08f - 0.06f;

        if (atlas.HasVehFx)
        {
            // 1. Separate Spinning Tail Rotor (Row 1, cols 3..5)
            int tailCol = 3 + ((int)(AnimTimer * 24f) % 3);
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 1, tailCol, 0),
                Pos + new Vector2(74f, -26f), 42f, AnimTimer * 26f, false, false, tint);

            // 2. Separate Gunship Hull (Row 1, col 0)
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 1, 0, 0),
                Pos, 118f, pitch, flipX: true, flipY: false, tint);

            // 3. Separate High-Speed Spinning Main Rotor Blades on Top Mast (Row 1, cols 1..2, sub 0..1!)
            int rotorStep = (int)(AnimTimer * 28f) % 4;
            int rCol = 1 + (rotorStep / 2);
            int rSub = rotorStep % 2;
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 1, rCol, rSub),
                Pos + new Vector2(-4f, -54f), 44f, 0f, false, false, Color.White);

            // 4. Separate Wing Rocket Pod (Row 1, col 9)
            SpriteAtlasManager.DrawCentered(sb, atlas.VehFxSheet, SpriteAtlasManager.GetSubRect(atlas.VehFxSubCells, 1, 9, 0),
                Pos + new Vector2(-18f, 22f), 30f, pitch, flipX: true, flipY: false, tint);

            // Muzzle flash when firing
            if (ShootFlashTimer > 0.12f)
                sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 74, (int)Pos.Y + 18, 18, 14), Color.Gold);
        }

        if (Hp < MaxHp)
        {
            int bw = 96, bx = (int)Pos.X - bw / 2, by = (int)Pos.Y - 82;
            sb.Draw(atlas.Pixel, new Rectangle(bx - 2, by - 2, bw + 4, 10), Color.Black * 0.75f);
            sb.Draw(atlas.Pixel, new Rectangle(bx, by, (int)(bw * ((float)Hp / MaxHp)), 6), Color.OrangeRed);
        }
    }
}
