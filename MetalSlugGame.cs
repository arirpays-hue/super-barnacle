using System;
using System.Collections.Generic;
using Android.Content.Res;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MetalSlugCSharp.Engine;
using MetalSlugCSharp.Entities;
using MetalSlugCSharp.World;

namespace MetalSlugCSharp;

public sealed class MetalSlugGame : Game
{
    private const int VirtualH = 720;

    private readonly GraphicsDeviceManager _graphics;
    private readonly AssetManager? _androidAssets;
    private SpriteBatch _sb = null!;
    private SpriteAtlasManager _atlas = null!;
    private SoundEngine _sfx = null!;
    private ArcadeInput _input = null!;

    private GameScreenState _screen = GameScreenState.Title;
    private LevelWorld _world = null!;
    private Hero _hero = null!;

    private readonly List<Projectile> _projectiles = new();
    private readonly List<ExplosionFx> _explosions = new();
    private readonly List<Particle> _particles = new();
    private readonly List<FloatingPopup> _popups = new();

    private float _screenScale = 1f;
    private int _virtualW = 1280;
    private float _cameraX;
    private float _shakeTimer;
    private float _shakeIntensity;
    private float _missionTimer = 180f;
    private float _heroFiredAlertTimer;
    private float _goArrowTimer;
    private float _uiBlinkTimer;

    public MetalSlugGame(AssetManager? androidAssets)
    {
        _androidAssets = androidAssets;
        _graphics = new GraphicsDeviceManager(this)
        {
            IsFullScreen = true,
            SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight
        };
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void LoadContent()
    {
        _sb = new SpriteBatch(GraphicsDevice);
        _atlas = new SpriteAtlasManager(GraphicsDevice, _androidAssets);
        _sfx = new SoundEngine();
        _input = new ArcadeInput();
        UpdateViewportMetrics();
        ResetMission();
    }

    private void UpdateViewportMetrics()
    {
        int vpW = Math.Max(1, GraphicsDevice.Viewport.Width);
        int vpH = Math.Max(1, GraphicsDevice.Viewport.Height);
        _screenScale = vpH / (float)VirtualH;
        _virtualW = Math.Max(960, (int)MathF.Ceiling(vpW / _screenScale));
    }

    private void ResetMission()
    {
        _world = new LevelWorld();
        _hero = new Hero(new Vector2(160, LevelWorld.GroundY));
        _projectiles.Clear();
        _explosions.Clear();
        _particles.Clear();
        _popups.Clear();
        _cameraX = 0f;
        _missionTimer = 180f;
        _shakeTimer = 0f;
        _heroFiredAlertTimer = 0f;
        _goArrowTimer = 2.4f;
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
        UpdateViewportMetrics();
        _input.Update(_screenScale, _virtualW, VirtualH);
        _uiBlinkTimer += dt;

        if (_input.MuteJustPressed)
            _sfx.Muted = !_sfx.Muted;

        switch (_screen)
        {
            case GameScreenState.Title:
                if (_input.AnyTapJustPressed)
                {
                    ResetMission();
                    _screen = GameScreenState.Playing;
                    _sfx.PlayPowRescue();
                }
                break;

            case GameScreenState.Paused:
                if (_input.PauseJustPressed || _input.AnyTapJustPressed)
                    _screen = GameScreenState.Playing;
                break;

            case GameScreenState.GameOver:
            case GameScreenState.MissionComplete:
                if (_input.AnyTapJustPressed)
                {
                    ResetMission();
                    _screen = GameScreenState.Playing;
                    _sfx.PlayPowRescue();
                }
                break;

            case GameScreenState.Playing:
                if (_input.PauseJustPressed)
                {
                    _screen = GameScreenState.Paused;
                    break;
                }
                UpdateGameplay(dt);
                break;
        }

        base.Update(gameTime);
    }

    private void UpdateGameplay(float dt)
    {
        _missionTimer = Math.Max(0f, _missionTimer - dt);
        if (_heroFiredAlertTimer > 0f) _heroFiredAlertTimer -= dt;
        if (_goArrowTimer > 0f) _goArrowTimer -= dt;
        if (_shakeTimer > 0f) _shakeTimer -= dt;

        bool inBossArena = _hero.Pos.X >= LevelWorld.BossArenaStartX;
        if (inBossArena && !_world.Boss.Active)
        {
            _world.Boss.Active = true;
            AddShake(10f);
            SpawnPopup(new Vector2(_cameraX + _virtualW * 0.5f, 220), "WARNING!! BOSS APPROACHING!", Color.Red, 3);
            _sfx.PlayBigExplosion();
        }

        float minPlayerX = inBossArena ? LevelWorld.BossArenaStartX : Math.Max(32f, _cameraX + 28f);
        float maxPlayerX = LevelWorld.LevelWidth - 40f;

        _hero.Update(
            dt, _input, LevelWorld.GroundY, _world.Platforms, minPlayerX, maxPlayerX,
            SpawnPlayerShot, SpawnPlayerGrenade, TryHeroKnifeStrike, SpawnParticle, _sfx);

        float maxCamX = Math.Max(0f, LevelWorld.LevelWidth - _virtualW);
        float targetCamX = inBossArena
            ? Math.Min(maxCamX, LevelWorld.BossArenaStartX - 80f)
            : Math.Clamp(_hero.Pos.X - _virtualW * 0.34f, _cameraX, maxCamX);
        _cameraX = MathHelper.Lerp(_cameraX, targetCamX, Math.Clamp(dt * 6.5f, 0f, 1f));

        foreach (var r in _world.Rebels)
        {
            if (!r.Alive) continue;
            r.Update(dt, _hero.Pos, _heroFiredAlertTimer > 0f, LevelWorld.GroundY,
                SpawnEnemyProjectile, (p, t, c) => SpawnPopup(p, t, c, 2), SpawnParticle, _sfx);
        }
        _world.Rebels.RemoveAll(r => !r.Alive);

        foreach (var pow in _world.Prisoners)
        {
            if (!pow.Alive) continue;
            pow.Update(dt, (pos, kind) =>
            {
                _world.Pickups.Add(new PickupItem { Pos = pos, Vel = new Vector2(-50f, -240f), Kind = kind });
            });
            if (pow.State == PowState.TiedUp && pow.Hitbox.Intersects(_hero.Hitbox))
            {
                pow.Free((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
                _hero.PowsRescued++;
                _hero.Score += 500;
            }
        }
        _world.Prisoners.RemoveAll(p => !p.Alive);

        foreach (var t in _world.Tanks)
        {
            if (!t.Alive) continue;
            t.Update(dt, _hero.Pos,
                (pos, vel) => _projectiles.Add(new Projectile { Pos = pos, Vel = vel, FromPlayer = false, IsTankShell = true, Radius = 11f, Life = 3f }),
                SpawnParticle, _sfx);
        }
        _world.Tanks.RemoveAll(t => !t.Alive);

        _world.Boss.Update(
            dt, _hero.Pos, LevelWorld.BossArenaStartX, LevelWorld.LevelWidth,
            (pos, vel, isShell) => _projectiles.Add(new Projectile { Pos = pos, Vel = vel, FromPlayer = false, IsTankShell = isShell, Radius = isShell ? 12f : 7f, Life = 3.2f }),
            spawnPos =>
            {
                if (_world.Rebels.Count < 4)
                {
                    var reinforcements = new RebelSoldier(spawnPos, RebelIdleFlavor.LeaningWithStraw) { State = RebelState.CombatRun };
                    _world.Rebels.Add(reinforcements);
                }
            },
            SpawnExplosion, AddShake, SpawnParticle, _sfx);

        if (_world.Boss.Defeated && _world.Boss.DeathExplosionTimer <= 0f)
        {
            _hero.Score += 10000 + _hero.PowsRescued * 1000;
            _screen = GameScreenState.MissionComplete;
            _sfx.PlayPowRescue();
            return;
        }

        foreach (var c in _world.Crates)
            if (c.HitFlash > 0f) c.HitFlash -= dt;

        foreach (var item in _world.Pickups)
        {
            if (!item.Alive) continue;
            item.BobTimer += dt;
            item.Vel.Y += 980f * dt;
            item.Pos += item.Vel * dt;
            if (item.Pos.Y >= LevelWorld.GroundY)
            {
                item.Pos.Y = LevelWorld.GroundY;
                item.Vel = Vector2.Zero;
            }
            if (item.Bounds.Intersects(_hero.Hitbox))
            {
                CollectPickup(item);
                item.Alive = false;
            }
        }
        _world.Pickups.RemoveAll(i => !i.Alive);

        UpdateProjectiles(dt);

        foreach (var ex in _explosions) ex.Timer += dt;
        _explosions.RemoveAll(ex => !ex.Alive);

        foreach (var p in _particles)
        {
            p.Life -= dt;
            p.Vel.Y += p.Gravity * dt;
            p.Pos += p.Vel * dt;
            if (p.Pos.Y > LevelWorld.GroundY) { p.Pos.Y = LevelWorld.GroundY; p.Vel *= 0.4f; }
        }
        _particles.RemoveAll(p => !p.Alive);

        foreach (var pop in _popups)
        {
            pop.Life -= dt;
            pop.Pos.Y -= 38f * dt;
        }
        _popups.RemoveAll(p => !p.Alive);

        if (_hero.Lives <= 0 || _missionTimer <= 0f)
            _screen = GameScreenState.GameOver;
    }

    private void SpawnPlayerShot(Vector2 muzzle, Vector2 dir, WeaponType kind)
    {
        _heroFiredAlertTimer = 0.6f;

        switch (kind)
        {
            case WeaponType.Handgun:
                _projectiles.Add(new Projectile { Pos = muzzle, Vel = dir * 780f, FromPlayer = true, Kind = kind, Damage = 1, Radius = 5f });
                break;
            case WeaponType.HeavyMachine:
                float spread = ((float)Random.Shared.NextDouble() - 0.5f) * 0.14f;
                _projectiles.Add(new Projectile { Pos = muzzle, Vel = RotateVec(dir, spread) * 860f, FromPlayer = true, Kind = kind, Damage = 1, Radius = 6f });
                break;
            case WeaponType.Shotgun:
                AddShake(4f);
                for (int i = -3; i <= 3; i++)
                    _projectiles.Add(new Projectile { Pos = muzzle, Vel = RotateVec(dir, i * 0.085f) * 680f, FromPlayer = true, Kind = kind, Damage = 2, Radius = 11f, Life = 0.32f });
                break;
            case WeaponType.RocketLauncher:
                AddShake(3f);
                _projectiles.Add(new Projectile { Pos = muzzle, Vel = dir * 560f, FromPlayer = true, Kind = kind, Damage = 6, Radius = 11f, Life = 2.2f });
                break;
            case WeaponType.FlameShot:
                for (int i = 0; i < 3; i++)
                    _projectiles.Add(new Projectile { Pos = muzzle, Vel = RotateVec(dir, (i - 1) * 0.12f) * (380f + i * 35f), FromPlayer = true, Kind = kind, Damage = 2, Radius = 18f, Life = 0.45f });
                break;
        }
    }

    private void SpawnPlayerGrenade(Vector2 handPos, bool facingRight)
    {
        _projectiles.Add(new Projectile
        {
            Pos = handPos,
            Vel = new Vector2(facingRight ? 380f : -380f, -420f),
            FromPlayer = true,
            IsGrenade = true,
            Damage = 9,
            Radius = 9f,
            Life = 2.2f
        });
    }

    private void SpawnEnemyProjectile(Vector2 pos, Vector2 vel, bool isGrenade)
    {
        _projectiles.Add(new Projectile
        {
            Pos = pos,
            Vel = vel,
            FromPlayer = false,
            IsGrenade = isGrenade,
            Damage = 1,
            Radius = isGrenade ? 9f : 6f,
            Life = 2.6f
        });
    }

    private bool TryHeroKnifeStrike(Rectangle knifeBox)
    {
        bool hitAnything = false;
        foreach (var r in _world.Rebels)
        {
            if (r.Alive && r.State != RebelState.DefeatedTumble && knifeBox.Intersects(r.Hitbox))
            {
                r.TakeDamage(5, _hero.FacingRight ? 1f : -1f, true, (p, t, c) => SpawnPopup(p, t, c, 2), SpawnParticle, _sfx);
                _hero.Score += 300;
                hitAnything = true;
            }
        }
        foreach (var pow in _world.Prisoners)
        {
            if (pow.State == PowState.TiedUp && knifeBox.Intersects(pow.Hitbox))
            {
                pow.Free((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
                _hero.PowsRescued++;
                _hero.Score += 500;
                hitAnything = true;
            }
        }
        foreach (var c in _world.Crates)
        {
            if (c.Alive && knifeBox.Intersects(c.Bounds))
            {
                DamageCrate(c, 3);
                hitAnything = true;
            }
        }
        return hitAnything;
    }

    private void UpdateProjectiles(float dt)
    {
        foreach (var p in _projectiles)
        {
            if (!p.Alive) continue;
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher) ExplodeAt(p.Pos, p.FromPlayer, 85f, p.Damage);
                p.Alive = false;
                continue;
            }

            if (p.IsGrenade || p.IsTankShell)
            {
                p.Vel.Y += 980f * dt;
                p.Rotation += dt * 10f;
            }
            else if (p.Kind == WeaponType.RocketLauncher && p.FromPlayer)
            {
                Vector2? target = FindNearestTarget(p.Pos);
                if (target.HasValue)
                {
                    Vector2 desired = Vector2.Normalize(target.Value - p.Pos) * 580f;
                    p.Vel = Vector2.Lerp(p.Vel, desired, dt * 4.5f);
                }
                if (Random.Shared.NextDouble() < dt * 25f)
                    SpawnParticle(p.Pos, -p.Vel * 0.1f, Color.LightGray, 5f);
            }

            p.Pos += p.Vel * dt;

            if (p.Pos.Y >= LevelWorld.GroundY)
            {
                if (p.IsGrenade && !p.Bounced)
                {
                    p.Pos.Y = LevelWorld.GroundY - 2;
                    p.Vel.Y = -p.Vel.Y * 0.45f;
                    p.Vel.X *= 0.72f;
                    p.Bounced = true;
                }
                else
                {
                    if (p.IsGrenade || p.IsTankShell || p.Kind == WeaponType.RocketLauncher)
                        ExplodeAt(p.Pos, p.FromPlayer, 95f, p.Damage);
                    p.Alive = false;
                    continue;
                }
            }

            Rectangle pBox = new((int)(p.Pos.X - p.Radius), (int)(p.Pos.Y - p.Radius), (int)(p.Radius * 2), (int)(p.Radius * 2));

            if (p.FromPlayer)
            {
                foreach (var r in _world.Rebels)
                {
                    if (!r.Alive || r.State == RebelState.DefeatedTumble) continue;
                    if (pBox.Intersects(r.Hitbox))
                    {
                        if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher)
                            ExplodeAt(p.Pos, true, 95f, p.Damage);
                        else
                        {
                            r.TakeDamage(p.Damage, MathF.Sign(p.Vel.X == 0 ? 1 : p.Vel.X), false,
                                (pos, txt, col) => SpawnPopup(pos, txt, col, 2), SpawnParticle, _sfx);
                            if (r.Hp <= 0) _hero.Score += 200;
                        }
                        if (p.Kind != WeaponType.FlameShot) p.Alive = false;
                        break;
                    }
                }

                if (p.Alive)
                {
                    foreach (var pow in _world.Prisoners)
                    {
                        if (pow.State == PowState.TiedUp && pBox.Intersects(pow.Hitbox))
                        {
                            pow.Free((pos, txt, col) => SpawnPopup(pos, txt, col, 2), _sfx);
                            _hero.PowsRescued++;
                            _hero.Score += 500;
                            p.Alive = false;
                            break;
                        }
                    }
                }

                if (p.Alive)
                {
                    foreach (var c in _world.Crates)
                    {
                        if (c.Alive && pBox.Intersects(c.Bounds))
                        {
                            DamageCrate(c, p.Damage);
                            p.Alive = false;
                            break;
                        }
                    }
                }

                if (p.Alive)
                {
                    foreach (var t in _world.Tanks)
                    {
                        if (t.Alive && pBox.Intersects(t.Hitbox))
                        {
                            bool wasAlive = t.Alive;
                            if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher)
                                ExplodeAt(p.Pos, true, 100f, p.Damage);
                            else
                                t.TakeDamage(p.Damage, SpawnExplosion, _sfx);

                            if (wasAlive && !t.Alive) OnTankDestroyed(t.Pos);
                            p.Alive = false;
                            break;
                        }
                    }
                }

                if (p.Alive && _world.Boss.Active && !_world.Boss.Defeated && pBox.Intersects(_world.Boss.Hitbox))
                {
                    if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher)
                        SpawnExplosion(p.Pos, 1.15f);
                    _world.Boss.TakeDamage(p.Damage, AddShake, _sfx);
                    _hero.Score += 50;
                    p.Alive = false;
                }
            }
            else if (pBox.Intersects(_hero.Hitbox))
            {
                if (p.IsGrenade || p.IsTankShell) ExplodeAt(p.Pos, false, 70f, 1);
                if (_hero.TakeHit(_sfx))
                {
                    AddShake(7f);
                    SpawnPopup(_hero.Pos + new Vector2(0, -84), "OUCH!", Color.Red, 2);
                }
                p.Alive = false;
            }
        }
        _projectiles.RemoveAll(p => !p.Alive);
    }

    private void OnTankDestroyed(Vector2 tankPos)
    {
        _hero.Score += 1500;
        AddShake(12f);
        _goArrowTimer = 2.0f;

        foreach (var r in _world.Rebels)
        {
            if (r.Alive && Vector2.Distance(r.Pos, tankPos) < 360f)
                r.TriggerCowardFlee((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
        }
    }

    private void ExplodeAt(Vector2 pos, bool friendly, float radius, int damage)
    {
        SpawnExplosion(pos, radius > 85f ? 1.35f : 1.0f);
        AddShake(6f);
        _sfx.PlayExplosion();

        if (friendly)
        {
            foreach (var r in _world.Rebels)
            {
                if (r.Alive && r.State != RebelState.DefeatedTumble && Vector2.Distance(r.Pos, pos) <= radius + 24f)
                {
                    r.TakeDamage(damage, MathF.Sign(r.Pos.X - pos.X), false,
                        (p, t, c) => SpawnPopup(p, t, c, 2), SpawnParticle, _sfx);
                    if (r.Hp <= 0) _hero.Score += 250;
                }
            }
            foreach (var t in _world.Tanks)
            {
                if (t.Alive && Vector2.Distance(t.Pos + new Vector2(0, -45), pos) <= radius + 65f)
                {
                    bool wasAlive = t.Alive;
                    t.TakeDamage(damage, SpawnExplosion, _sfx);
                    if (wasAlive && !t.Alive) OnTankDestroyed(t.Pos);
                }
            }
            if (_world.Boss.Active && !_world.Boss.Defeated && Vector2.Distance(_world.Boss.Pos + new Vector2(0, -100), pos) <= radius + 140f)
                _world.Boss.TakeDamage(damage, AddShake, _sfx);
        }
        else if (Vector2.Distance(_hero.Pos + new Vector2(0, -35), pos) <= radius)
        {
            if (_hero.TakeHit(_sfx)) AddShake(7f);
        }
    }

    private void DamageCrate(SupplyCrate c, int dmg)
    {
        c.Hp -= dmg;
        c.HitFlash = 0.12f;
        if (c.Hp <= 0)
        {
            c.Alive = false;
            _sfx.PlayEnemyHit();
            for (int i = 0; i < 10; i++)
                SpawnParticle(c.Pos + new Vector2(0, -24), new Vector2(Random.Shared.Next(-160, 160), Random.Shared.Next(-220, -40)), new Color(165, 108, 52), 6f);
            _world.Pickups.Add(new PickupItem { Pos = c.Pos + new Vector2(0, -20), Vel = new Vector2(0, -220f), Kind = c.DropKind });
        }
    }

    private void CollectPickup(PickupItem item)
    {
        _sfx.PlayPickup();
        switch (item.Kind)
        {
            case PickupKind.HeavyMachineGun:
                _hero.GiveWeapon(WeaponType.HeavyMachine);
                SpawnPopup(_hero.Pos + new Vector2(0, -90), "HEAVY MACHINE GUN!", Color.Yellow, 2);
                break;
            case PickupKind.Shotgun:
                _hero.GiveWeapon(WeaponType.Shotgun);
                SpawnPopup(_hero.Pos + new Vector2(0, -90), "SHOTGUN!", Color.Cyan, 2);
                break;
            case PickupKind.RocketLauncher:
                _hero.GiveWeapon(WeaponType.RocketLauncher);
                SpawnPopup(_hero.Pos + new Vector2(0, -90), "ROCKET LAUNCHER!", Color.OrangeRed, 2);
                break;
            case PickupKind.FlameShot:
                _hero.GiveWeapon(WeaponType.FlameShot);
                SpawnPopup(_hero.Pos + new Vector2(0, -90), "FLAME SHOT!", Color.Orange, 2);
                break;
            case PickupKind.GrenadeBox:
                _hero.Grenades += 10;
                SpawnPopup(_hero.Pos + new Vector2(0, -90), "+10 GRENADES!", Color.LimeGreen, 2);
                break;
            case PickupKind.RoastChicken:
                _hero.Score += 1000;
                _hero.Lives = Math.Min(5, _hero.Lives + 1);
                SpawnPopup(_hero.Pos + new Vector2(0, -90), "DELICIOUS! +1 UP", Color.Gold, 2);
                break;
            case PickupKind.GoldCoin:
                _hero.Score += 500;
                SpawnPopup(_hero.Pos + new Vector2(0, -90), "+500 PTS", Color.Gold, 2);
                break;
        }
        _hero.Score += 200;
    }

    private Vector2? FindNearestTarget(Vector2 from)
    {
        Vector2? best = null;
        float bestDist = 520f;
        foreach (var r in _world.Rebels)
        {
            if (!r.Alive || r.State == RebelState.DefeatedTumble) continue;
            float d = Vector2.Distance(from, r.Pos + new Vector2(0, -40));
            if (d < bestDist) { bestDist = d; best = r.Pos + new Vector2(0, -40); }
        }
        foreach (var t in _world.Tanks)
        {
            if (!t.Alive) continue;
            float d = Vector2.Distance(from, t.Pos + new Vector2(0, -50));
            if (d < bestDist) { bestDist = d; best = t.Pos + new Vector2(0, -50); }
        }
        if (_world.Boss.Active && !_world.Boss.Defeated)
        {
            float d = Vector2.Distance(from, _world.Boss.Pos + new Vector2(0, -110));
            if (d < bestDist + 200f) best = _world.Boss.Pos + new Vector2(0, -110);
        }
        return best;
    }

    private void SpawnExplosion(Vector2 pos, float scale) => _explosions.Add(new ExplosionFx { Pos = pos, Scale = scale });
    private void SpawnParticle(Vector2 pos, Vector2 vel, Color col, float size) => _particles.Add(new Particle { Pos = pos, Vel = vel, Color = col, Size = size, Life = 0.55f, MaxLife = 0.55f });
    private void SpawnPopup(Vector2 pos, string text, Color col, int scale = 2) => _popups.Add(new FloatingPopup { Pos = pos, Text = text, Color = col, Scale = scale });
    private void AddShake(float intensity) { _shakeIntensity = Math.Max(_shakeIntensity, intensity); _shakeTimer = Math.Max(_shakeTimer, 0.28f); }

    private static Vector2 RotateVec(Vector2 v, float rad)
    {
        float c = MathF.Cos(rad), s = MathF.Sin(rad);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(32, 24, 34));

        Matrix screenScaleMatrix = Matrix.CreateScale(_screenScale, _screenScale, 1f);
        Vector2 shakeOffset = _shakeTimer > 0f
            ? new Vector2((float)(Random.Shared.NextDouble() * 2 - 1) * _shakeIntensity, (float)(Random.Shared.NextDouble() * 2 - 1) * _shakeIntensity)
            : Vector2.Zero;

        // 1. Fullscreen Parallax Background (Virtual Screen Space -> Scaled to Device)
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, screenScaleMatrix);
        _world.DrawParallaxBackground(_sb, _atlas, _cameraX - shakeOffset.X, _virtualW, VirtualH);
        _sb.End();

        // 2. World Entities (Camera Space -> Scaled to Device)
        Matrix camMatrix = Matrix.CreateTranslation(-_cameraX + shakeOffset.X, shakeOffset.Y, 0f) * screenScaleMatrix;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, camMatrix);

        _world.DrawForegroundWorld(_sb, _atlas, _cameraX, _virtualW);
        foreach (var pow in _world.Prisoners) pow.Draw(_sb, _atlas);
        foreach (var t in _world.Tanks) t.Draw(_sb, _atlas);
        if (_world.Boss.Active || _cameraX > LevelWorld.BossArenaStartX - 500)
            _world.Boss.Draw(_sb, _atlas);
        foreach (var r in _world.Rebels) r.Draw(_sb, _atlas);
        _hero.Draw(_sb, _atlas);

        DrawProjectilesAndEffects();

        _sb.End();

        // 3. Arcade HUD + Multi-Touch Controls + Overlays
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, screenScaleMatrix);
        DrawHud();
        if (_screen == GameScreenState.Playing)
            _input.DrawTouchControls(_sb, _atlas.Pixel, _sfx.Muted);
        DrawScreenOverlays();
        _sb.End();

        base.Draw(gameTime);
    }

    private void DrawProjectilesAndEffects()
    {
        var px = _atlas.Pixel;

        foreach (var p in _projectiles)
        {
            Color col = p.IsGrenade ? Color.DarkOliveGreen
                : p.IsTankShell ? Color.OrangeRed
                : p.Kind == WeaponType.FlameShot ? Color.Orange
                : p.Kind == WeaponType.RocketLauncher ? Color.Red
                : p.FromPlayer ? Color.Yellow : Color.Magenta;

            int r = (int)p.Radius;
            _sb.Draw(px, new Rectangle((int)p.Pos.X - r, (int)p.Pos.Y - r, r * 2, r * 2), col);
            _sb.Draw(px, new Rectangle((int)p.Pos.X - r / 2, (int)p.Pos.Y - r / 2, Math.Max(2, r), Math.Max(2, r)), Color.White);
        }

        foreach (var pt in _particles)
        {
            float a = Math.Clamp(pt.Life / pt.MaxLife, 0f, 1f);
            int s = (int)pt.Size;
            _sb.Draw(px, new Rectangle((int)pt.Pos.X, (int)pt.Pos.Y, s, s), pt.Color * a);
        }

        foreach (var ex in _explosions)
        {
            if (_atlas.UsingNanoBananaVehicles && _atlas.VehicleRows.Count >= 3)
            {
                Vector2 bottomPos = ex.Pos + new Vector2(0, 56f * ex.Scale);
                if (SpriteAtlasManager.DrawSheetFrame(_sb, _atlas.VehiclesSheet, _atlas.VehicleRows, 2, ex.FrameIndex, bottomPos, 118f * ex.Scale, false, Color.White))
                    continue;
            }
            float prog = ex.Timer / ex.Duration;
            int rad = (int)((24 + MathF.Sin(prog * MathF.PI) * 52) * ex.Scale);
            Color c = prog < 0.35f ? Color.Yellow : (prog < 0.7f ? Color.OrangeRed : Color.DimGray);
            _sb.Draw(px, new Rectangle((int)ex.Pos.X - rad, (int)ex.Pos.Y - rad, rad * 2, rad * 2), c * (1f - prog * 0.65f));
            int inner = rad / 2;
            _sb.Draw(px, new Rectangle((int)ex.Pos.X - inner, (int)ex.Pos.Y - inner, inner * 2, inner * 2), Color.White * (1f - prog));
        }

        foreach (var pop in _popups)
        {
            float a = Math.Clamp(pop.Life / pop.MaxLife * 1.4f, 0f, 1f);
            PixelFont.DrawCentered(_sb, px, pop.Text, pop.Pos.X, pop.Pos.Y, pop.Color * a, pop.Scale, true);
        }
    }

    private void DrawHud()
    {
        var px = _atlas.Pixel;

        _sb.Draw(px, new Rectangle(18, 14, 385, 82), Color.Black * 0.62f);
        _sb.Draw(px, new Rectangle(18, 14, 385, 3), Color.Gold);
        PixelFont.DrawText(_sb, px, $"SCORE: {_hero.Score:D6}", new Vector2(30, 24), Color.Yellow, 2);
        PixelFont.DrawText(_sb, px, $"LIVES: {_hero.Lives}   POW: {_hero.PowsRescued}", new Vector2(210, 24), Color.LightGreen, 2);

        string ammoStr = _hero.Ammo < 0 ? "INF" : _hero.Ammo.ToString();
        PixelFont.DrawText(_sb, px, $"{_hero.WeaponShortCode}", new Vector2(30, 50), Color.Orange, 2);
        PixelFont.DrawText(_sb, px, $"AMMO:{ammoStr}  BOMB:{_hero.Grenades}", new Vector2(30, 72), Color.White, 2);

        _sb.Draw(px, new Rectangle(_virtualW / 2 - 52, 14, 104, 48), Color.Black * 0.62f);
        PixelFont.DrawCentered(_sb, px, $"{(int)_missionTimer:D2}", _virtualW / 2f, 24, _missionTimer < 30 ? Color.Red : Color.Gold, 4);

        PixelFont.DrawText(_sb, px, _atlas.LoadedSummary, new Vector2(_virtualW - 410, 24), Color.LightSkyBlue, 2);

        if (_screen == GameScreenState.Playing && _goArrowTimer > 0f && ((int)(_uiBlinkTimer * 7) % 2 == 0))
            PixelFont.DrawText(_sb, px, "GO! >>>", new Vector2(_virtualW - 210, 110), Color.Yellow, 4);

        if (_world.Boss.Active && !_world.Boss.Defeated)
        {
            int barW = Math.Min(540, _virtualW - 220);
            int barX = (_virtualW - barW) / 2;
            int barY = 74;
            _sb.Draw(px, new Rectangle(barX - 4, barY - 4, barW + 8, 26), Color.Black * 0.85f);
            float pct = (float)_world.Boss.Hp / _world.Boss.MaxHp;
            Color hpCol = pct > 0.5f ? Color.Red : (pct > 0.25f ? Color.Orange : Color.Yellow);
            _sb.Draw(px, new Rectangle(barX, barY, (int)(barW * pct), 18), hpCol);
            PixelFont.DrawCentered(_sb, px, "IRON SLUG BEHEMOTH", _virtualW / 2f, barY + 2, Color.White, 2);
        }
    }

    private void DrawScreenOverlays()
    {
        var px = _atlas.Pixel;

        if (_screen == GameScreenState.Title)
        {
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Black * 0.62f);
            PixelFont.DrawCentered(_sb, px, "METAL SLUG C#", _virtualW / 2f, 160, Color.Gold, 7);
            PixelFont.DrawCentered(_sb, px, "MISSION 1: DESERT BRIDGE ASSAULT", _virtualW / 2f, 250, Color.Orange, 3);
            PixelFont.DrawCentered(_sb, px, "FUNNY REBEL AI + NANO BANANA SPRITE ENGINE", _virtualW / 2f, 305, Color.LightSkyBlue, 2);

            if ((int)(_uiBlinkTimer * 3.5f) % 2 == 0)
                PixelFont.DrawCentered(_sb, px, "TAP SCREEN TO START!", _virtualW / 2f, 430, Color.Yellow, 4);
        }
        else if (_screen == GameScreenState.Paused)
        {
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Black * 0.65f);
            PixelFont.DrawCentered(_sb, px, "PAUSED", _virtualW / 2f, 290, Color.Yellow, 6);
            PixelFont.DrawCentered(_sb, px, "TAP TO RESUME", _virtualW / 2f, 390, Color.White, 3);
        }
        else if (_screen == GameScreenState.MissionComplete)
        {
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Black * 0.68f);
            PixelFont.DrawCentered(_sb, px, "MISSION 1 COMPLETE!", _virtualW / 2f, 180, Color.Gold, 6);
            PixelFont.DrawCentered(_sb, px, $"FINAL SCORE: {_hero.Score:D6}", _virtualW / 2f, 300, Color.Yellow, 4);
            PixelFont.DrawCentered(_sb, px, $"POWS RESCUED: {_hero.PowsRescued}", _virtualW / 2f, 365, Color.Cyan, 3);
            PixelFont.DrawCentered(_sb, px, "TAP TO PLAY AGAIN", _virtualW / 2f, 470, Color.White, 3);
        }
        else if (_screen == GameScreenState.GameOver)
        {
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Black * 0.72f);
            PixelFont.DrawCentered(_sb, px, "GAME OVER", _virtualW / 2f, 220, Color.Red, 7);
            PixelFont.DrawCentered(_sb, px, $"SCORE: {_hero.Score:D6}", _virtualW / 2f, 340, Color.Yellow, 4);
            PixelFont.DrawCentered(_sb, px, "TAP SCREEN TO CONTINUE", _virtualW / 2f, 445, Color.White, 3);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _input?.Dispose();
            _atlas?.Dispose();
            _sfx?.Dispose();
        }
        base.Dispose(disposing);
    }
}
