using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;

namespace MetalSlugCSharp.Entities;

/// <summary>
/// V5 BRAND-NEW MODULAR MECH WALKER:
/// Built from separate 4-frame walking mechanical legs + bobbing armored cockpit + rotating minigun cannon (mega_expansion Row 2)!
/// </summary>
public sealed class EnemyMechWalker
{
    public Vector2 Pos;
    public int Hp = 20;
    public int MaxHp = 20;
    public bool Activated;
    public bool Alive = true;
    public float WalkTimer;
    public float FireCooldown = 2.0f;
    public float CannonRecoil;
    public float HitFlash;

    public Rectangle Hitbox => new((int)Pos.X - 52, (int)Pos.Y - 122, 104, 122);

    public EnemyMechWalker(Vector2 pos) => Pos = pos;

    public void TakeDamage(int dmg, Action<Vector2, float> spawnExplosion, SoundEngine sfx)
    {
        if (!Alive) return;
        Hp -= dmg;
        HitFlash = 0.08f;
        if (Hp <= 0)
        {
            Alive = false;
            spawnExplosion(Pos + new Vector2(0, -64), 2.0f);
            spawnExplosion(Pos + new Vector2(-28, -32), 1.3f);
            sfx.PlayBigExplosion();
        }
    }

    public void Update(float dt, Vector2 heroPos, Action<Vector2, Vector2, bool> spawnAttack, Action<Vector2, Vector2, Color, float> spawnParticle, SoundEngine sfx)
    {
        if (!Alive) return;
        if (HitFlash > 0f) HitFlash -= dt;
        CannonRecoil = MathHelper.Lerp(CannonRecoil, 0f, Math.Clamp(dt * 12f, 0f, 1f));

        float dx = heroPos.X - Pos.X;
        if (MathF.Abs(dx) < 680f) Activated = true;
        if (!Activated) return;

        if (dx < -280f) { Pos.X -= 74f * dt; WalkTimer += dt * 7f; }
        else if (dx > -170f && dx < 0f) { Pos.X += 48f * dt; WalkTimer += dt * 5f; }

        if (Hp < MaxHp / 2 && Random.Shared.NextDouble() < dt * 10f)
            spawnParticle(Pos + new Vector2(0, -100), new Vector2(-15, -75), Color.DimGray, 7f);

        FireCooldown -= dt;
        if (FireCooldown <= 0f && MathF.Abs(dx) < 620f)
        {
            FireCooldown = 1.95f;
            CannonRecoil = 10f;
            Vector2 muzzle = Pos + new Vector2(-56, -86);
            spawnAttack(muzzle, new Vector2(-390f, -15f), false);
            spawnAttack(muzzle + new Vector2(0, 12), new Vector2(-370f, 20f), false);
            sfx.PlayMachineGun();
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (!Alive) return;
        Color tint = HitFlash > 0f ? new Color(255, 210, 175) : Color.White;
        sb.Draw(atlas.Pixel, new Rectangle((int)Pos.X - 48, (int)Pos.Y - 5, 96, 8), Color.Black * 0.35f);

        if (atlas.HasMega)
        {
            // 1. Separate 4-Frame Walking Mechanical Legs (Row 2, cols 1..4)
            int legCol = 1 + ((int)WalkTimer % 4);
            float bodyBob = MathF.Sin(WalkTimer * 1.5f) * 4f;
            SpriteAtlasManager.DrawFoot(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 2, legCol),
                Pos, 118f, flipX: true, tint);

            // 2. Separate Heavy Rotary Minigun Mounted on Shoulder (Row 2, col 6, sub 0)
            SpriteAtlasManager.DrawCentered(sb, atlas.MegaSheet, SpriteAtlasManager.GetSubRect(atlas.MegaSubCells, 2, 6, 0),
                Pos + new Vector2(-36f + CannonRecoil, -86f + bodyBob), 38f, 0f, flipX: true, flipY: false, tint);

            // 3. Separate Rocket Pod on Top (Row 2, col 7, sub 0)
            SpriteAtlasManager.DrawCentered(sb, atlas.MegaSheet, SpriteAtlasManager.GetSubRect(atlas.MegaSubCells, 2, 7, 0),
                Pos + new Vector2(8f, -118f + bodyBob), 34f, 0f, flipX: true, flipY: false, tint);
        }

        if (Hp < MaxHp)
        {
            int bw = 88, bx = (int)Pos.X - bw / 2, by = (int)Pos.Y - 146;
            sb.Draw(atlas.Pixel, new Rectangle(bx - 2, by - 2, bw + 4, 10), Color.Black * 0.75f);
            sb.Draw(atlas.Pixel, new Rectangle(bx, by, (int)(bw * ((float)Hp / MaxHp)), 6), Color.OrangeRed);
        }
    }
}

/// <summary>
/// V5 BRAND-NEW HOVERING COMBAT SCOUT DRONE (mega_expansion Row 2, cols 11..12)!
/// </summary>
public sealed class EnemyDrone
{
    public Vector2 Pos;
    public int Hp = 6;
    public bool Alive = true;
    public float AnimTimer;
    public float FireCooldown = 2.0f;
    public float HitFlash;

    public Rectangle Hitbox => new((int)Pos.X - 32, (int)Pos.Y - 26, 64, 52);

    public EnemyDrone(Vector2 pos) => Pos = pos;

    public void TakeDamage(int dmg, Action<Vector2, float> spawnExplosion, SoundEngine sfx)
    {
        if (!Alive) return;
        Hp -= dmg;
        HitFlash = 0.08f;
        if (Hp <= 0)
        {
            Alive = false;
            spawnExplosion(Pos, 1.25f);
            sfx.PlayExplosion();
        }
    }

    public void Update(float dt, Vector2 heroPos, Action<Vector2, Vector2, bool> spawnAttack, SoundEngine sfx)
    {
        if (!Alive) return;
        AnimTimer += dt;
        if (HitFlash > 0f) HitFlash -= dt;

        float dx = heroPos.X - Pos.X;
        if (MathF.Abs(dx) > 740f) return;

        Pos.X += MathF.Sign(dx + 180f) * 85f * dt;
        Pos.Y = 300f + MathF.Sin(AnimTimer * 3.8f) * 32f;

        FireCooldown -= dt;
        if (FireCooldown <= 0f && MathF.Abs(dx) < 540f)
        {
            FireCooldown = 2.4f;
            Vector2 aim = Vector2.Normalize((heroPos + new Vector2(0, -45)) - Pos);
            spawnAttack(Pos + new Vector2(0, 14), aim * 340f, false);
            sfx.PlayHandgun();
        }
    }

    public void Draw(SpriteBatch sb, SpriteAtlasManager atlas)
    {
        if (!Alive) return;
        Color tint = HitFlash > 0f ? new Color(255, 210, 175) : Color.White;
        if (atlas.HasMega)
        {
            int col = 11 + ((int)(AnimTimer * 10f) % 2);
            SpriteAtlasManager.DrawCentered(sb, atlas.MegaSheet, SpriteAtlasManager.GetRect(atlas.MegaRows, 2, col),
                Pos, 56f, MathF.Sin(AnimTimer * 4f) * 0.1f, false, false, tint);
        }
    }
}
