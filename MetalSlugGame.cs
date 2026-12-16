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
    private float _missionTimer = 210f;
    private float _heroFiredAlertTimer;
    private float _goArrowTimer;
    private float _uiBlinkTimer;

    // Checkpoint & Boss Parachute Supply Drop System!
    private float _checkpointX = 160f;
    private bool _midCheckpointReached;
    private float _bossSupplyDropTimer = 7.5f;
    private int _bossDropIndex;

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
        ResetMission(fromCheckpoint: false);
    }

    private void UpdateViewportMetrics()
    {
        int vpW = Math.Max(1, GraphicsDevice.Viewport.Width);
        int vpH = Math.Max(1, GraphicsDevice.Viewport.Height);
        _screenScale = vpH / (float)VirtualH;
        _virtualW = Math.Max(960, (int)MathF.Ceiling(vpW / _screenScale));
    }

    private void ResetMission(bool fromCheckpoint)
    {
        _projectiles.Clear();
        _explosions.Clear();
        _particles.Clear();
        _popups.Clear();

        if (!fromCheckpoint)
        {
            _world = new LevelWorld();
            _checkpointX = 160f;
            _midCheckpointReached = false;
            _hero = new Hero(new Vector2(160f, LevelWorld.GroundY));
            _cameraX = 0f;
            _missionTimer = 210f;
        }
        else
        {
            // Continue smoothly from last reached checkpoint (Mid-Bridge or Boss Arena!)
            _hero = new Hero(new Vector2(_checkpointX, LevelWorld.GroundY))
            {
                Lives = 3,
                Hp = Hero.MaxHp,
                Grenades = 12,
                InvulnTimer = 2.2f
            };
            _hero.GiveWeapon(WeaponType.HeavyMachine);
            _cameraX = Math.Max(0f, _checkpointX - _virtualW * 0.25f);
            _missionTimer = Math.Max(_missionTimer, 140f);
            if (_checkpointX >= LevelWorld.BossArenaStartX)
            {
                _world.Boss.Hp = _world.Boss.MaxHp;
                _world.Boss.Active = true;
                _world.Boss.Defeated = false;
            }
        }

        _shakeTimer = 0f;
        _heroFiredAlertTimer = 0f;
        _goArrowTimer = 2.4f;
        _bossSupplyDropTimer = 7.5f;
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
                    ResetMission(fromCheckpoint: false);
                    _screen = GameScreenState.Playing;
                    _sfx.PlayPowRescue();
                }
                break;

            case GameScreenState.Paused:
                if (_input.PauseJustPressed || _input.AnyTapJustPressed)
                    _screen = GameScreenState.Playing;
                break;

            case GameScreenState.MissionComplete:
                if (_input.AnyTapJustPressed)
                {
                    ResetMission(fromCheckpoint: false);
                    _screen = GameScreenState.Playing;
                    _sfx.PlayPowRescue();
                }
                break;

            case GameScreenState.GameOver:
                if (_input.AnyTapJustPressed)
                {
                    ResetMission(fromCheckpoint: _checkpointX > 200f);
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

    private void AddScore(int pts)
    {
        _hero.Score += pts;
        if (_hero.Score >= _hero.NextLifeScoreThreshold)
        {
            _hero.NextLifeScoreThreshold += 10000;
            if (_hero.Lives < Hero.MaxLives)
            {
                _hero.Lives++;
                _sfx.PlayExtraLife();
                SpawnPopup(_hero.Pos + new Vector2(0, -118), "10000 PTS! +1 LIFE!", Color.Gold, 3);
            }
        }
    }

    private void UpdateGameplay(float dt)
    {
        _missionTimer = Math.Max(0f, _missionTimer - dt);
        if (_heroFiredAlertTimer > 0f) _heroFiredAlertTimer -= dt;
        if (_goArrowTimer > 0f) _goArrowTimer -= dt;
        if (_shakeTimer > 0f) _shakeTimer -= dt;

        // Mid-Stage Checkpoint
        if (!_midCheckpointReached && _hero.Pos.X >= LevelWorld.MidCheckpointX)
        {
            _midCheckpointReached = true;
            _checkpointX = LevelWorld.MidCheckpointX;
            SpawnPopup(new Vector2(_hero.Pos.X, 240), "CHECKPOINT REACHED!", Color.LimeGreen, 3);
            _sfx.PlayPowRescue();
        }

        // Boss Arena Lock + Checkpoint!
        bool inBossArena = _hero.Pos.X >= LevelWorld.BossArenaStartX;
        if (inBossArena && !_world.Boss.Active)
        {
            _world.Boss.Active = true;
            _checkpointX = LevelWorld.BossArenaStartX + 90f;
            AddShake(10f);
            SpawnPopup(new Vector2(_cameraX + _virtualW * 0.5f, 220), "WARNING!! IRON SLUG BOSS!", Color.Red, 3);
            _sfx.PlayBigExplosion();
        }

        // Parachute Supply Drops during Boss Fight so the player ALWAYS has weapons & Medkits!
        if (_world.Boss.Active && !_world.Boss.Defeated)
        {
            _bossSupplyDropTimer -= dt;
            if (_bossSupplyDropTimer <= 0f)
            {
                _bossSupplyDropTimer = 10.0f;
                PickupKind[] bossDrops =
                {
                    PickupKind.RocketLauncher,
                    PickupKind.Medkit,
                    PickupKind.HeavyMachineGun,
                    PickupKind.Shotgun,
                    PickupKind.ExtraLife1Up
                };
                PickupKind dropKind = _hero.Hp <= 1 ? PickupKind.Medkit : bossDrops[_bossDropIndex % bossDrops.Length];
                _bossDropIndex++;
                float dropX = LevelWorld.BossArenaStartX + 160f + Random.Shared.Next(0, 340);
                _world.Pickups.Add(new PickupItem
                {
                    Pos = new Vector2(dropX, 40f),
                    Vel = new Vector2(0f, 95f),
                    Kind = dropKind,
                    HasParachute = true
                });
                SpawnPopup(new Vector2(dropX, 110f), "SUPPLY DROP!", Color.Cyan, 2);
            }
        }

        float minPlayerX = inBossArena ? LevelWorld.BossArenaStartX : Math.Max(32f, _cameraX + 28f);
        float maxPlayerX = inBossArena ? _world.Boss.Pos.X - 155f : LevelWorld.LevelWidth - 40f;
        maxPlayerX = Math.Max(minPlayerX + 120f, maxPlayerX);

        _hero.Update(
            dt, _input, LevelWorld.GroundY, _world.Platforms, minPlayerX, maxPlayerX,
            SpawnPlayerShot, SpawnPlayerGrenade, TryHeroKnifeStrike, SpawnParticle, _sfx);

        float maxCamX = Math.Max(0f, LevelWorld.LevelWidth - _virtualW);
        float targetCamX = inBossArena
            ? Math.Min(maxCamX, LevelWorld.BossArenaStartX - 60f)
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
                _world.Pickups.Add(new PickupItem { Pos = pos, Vel = new Vector2(-55f, -240f), Kind = kind });
            });
            if (pow.State == PowState.TiedUp && pow.Hitbox.Intersects(_hero.Hitbox))
            {
                pow.Free((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
                _hero.PowsRescued++;
                AddScore(500);
            }
        }
        _world.Prisoners.RemoveAll(p => !p.Alive);

        foreach (var t in _world.Tanks)
        {
            if (!t.Alive) continue;
            t.Update(dt, _hero.Pos,
                (pos, vel) => _projectiles.Add(new Projectile
                {
                    Pos = pos, Vel = vel, FromPlayer = false, IsTankShell = true,
                    ShootableByPlayer = true, Radius = 13f, Life = 3.2f, MaxLife = 3.2f
                }),
                SpawnParticle, _sfx);
        }
        _world.Tanks.RemoveAll(t => !t.Alive);

        _world.Boss.Update(
            dt, _hero.Pos, LevelWorld.BossArenaStartX, LevelWorld.LevelWidth,
            (pos, vel, isShell) => _projectiles.Add(new Projectile
            {
                Pos = pos, Vel = vel, FromPlayer = false, IsTankShell = isShell,
                ShootableByPlayer = isShell, Radius = isShell ? 15f : 8f, Life = 3.4f, MaxLife = 3.4f
            }),
            spawnPos =>
            {
                if (_world.Rebels.Count < 3)
                {
                    var reinforcements = new RebelSoldier(spawnPos, RebelIdleFlavor.LeaningWithStraw) { State = RebelState.CombatRun };
                    _world.Rebels.Add(reinforcements);
                }
            },
            SpawnExplosion, AddShake, SpawnParticle, _sfx);

        if (_world.Boss.Defeated && _world.Boss.DeathExplosionTimer <= 0f)
        {
            AddScore(10000 + _hero.PowsRescued * 1000 + (int)_missionTimer * 20);
            _screen = GameScreenState.MissionComplete;
            _sfx.PlayExtraLife();
            return;
        }

        foreach (var c in _world.Crates)
            if (c.HitFlash > 0f) c.HitFlash -= dt;
        foreach (var b in _world.Barrels)
            if (b.HitFlash > 0f) b.HitFlash -= dt;

        // Update Pickups (with gentle parachute drift!)
        foreach (var item in _world.Pickups)
        {
            if (!item.Alive) continue;
            item.BobTimer += dt;
            if (item.HasParachute)
            {
                item.Vel.Y = 92f;
                item.Pos += item.Vel * dt;
                if (item.Pos.Y >= LevelWorld.GroundY)
                {
                    item.Pos.Y = LevelWorld.GroundY;
                    item.Vel = Vector2.Zero;
                    item.HasParachute = false;
                }
            }
            else
            {
                item.Vel.Y += 980f * dt;
                item.Pos += item.Vel * dt;
                if (item.Pos.Y >= LevelWorld.GroundY)
                {
                    item.Pos.Y = LevelWorld.GroundY;
                    item.Vel = Vector2.Zero;
                }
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
            pop.Pos.Y -= 40f * dt;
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
                _projectiles.Add(new Projectile { Pos = muzzle, Vel = dir * 820f, FromPlayer = true, Kind = kind, Damage = 1, Radius = 7f, Life = 1.6f, MaxLife = 1.6f });
                break;

            case WeaponType.HeavyMachine:
                float spread = ((float)Random.Shared.NextDouble() - 0.5f) * 0.12f;
                _projectiles.Add(new Projectile { Pos = muzzle, Vel = RotateVec(dir, spread) * 900f, FromPlayer = true, Kind = kind, Damage = 1, Radius = 8f, Life = 1.5f, MaxLife = 1.5f });
                break;

            case WeaponType.Shotgun:
                // Single awesome wide fiery blast wave + high damage (replaces ugly stacked yellow squares!)
                AddShake(4.5f);
                _projectiles.Add(new Projectile { Pos = muzzle + dir * 24f, Vel = dir * 720f, FromPlayer = true, Kind = kind, Damage = 7, Radius = 34f, Life = 0.24f, MaxLife = 0.24f });
                for (int i = 0; i < 6; i++)
                    SpawnParticle(muzzle, RotateVec(dir, (i - 2.5f) * 0.18f) * (350f + Random.Shared.Next(150)), Color.Orange, 4f);
                break;

            case WeaponType.RocketLauncher:
                AddShake(3.5f);
                _projectiles.Add(new Projectile { Pos = muzzle, Vel = dir * 580f, FromPlayer = true, Kind = kind, Damage = 8, Radius = 14f, Life = 2.4f, MaxLife = 2.4f });
                break;

            case WeaponType.FlameShot:
                for (int i = 0; i < 2; i++)
                    _projectiles.Add(new Projectile { Pos = muzzle, Vel = RotateVec(dir, (i == 0 ? -0.07f : 0.07f)) * (430f + i * 55f), FromPlayer = true, Kind = kind, Damage = 2, Radius = 24f, Life = 0.48f, MaxLife = 0.48f });
                break;
        }
    }

    private void SpawnPlayerGrenade(Vector2 handPos, bool facingRight)
    {
        _projectiles.Add(new Projectile
        {
            Pos = handPos,
            Vel = new Vector2(facingRight ? 390f : -390f, -430f),
            FromPlayer = true,
            IsGrenade = true,
            Damage = 10,
            Radius = 11f,
            Life = 2.2f,
            MaxLife = 2.2f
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
            Radius = isGrenade ? 10f : 7f,
            Life = 2.6f,
            MaxLife = 2.6f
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
                AddScore(300);
                MaybeDropHeart(r.Pos);
                hitAnything = true;
            }
        }
        foreach (var pow in _world.Prisoners)
        {
            if (pow.State == PowState.TiedUp && knifeBox.Intersects(pow.Hitbox))
            {
                pow.Free((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
                _hero.PowsRescued++;
                AddScore(500);
                hitAnything = true;
            }
        }
        foreach (var c in _world.Crates)
        {
            if (c.Alive && knifeBox.Intersects(c.Bounds)) { DamageCrate(c, 3); hitAnything = true; }
        }
        return hitAnything;
    }

    private void MaybeDropHeart(Vector2 pos)
    {
        // Drop a Heart Gem if hero is wounded (~22% chance)
        if (_hero.Hp < Hero.MaxHp && Random.Shared.NextDouble() < 0.24)
        {
            _world.Pickups.Add(new PickupItem { Pos = pos + new Vector2(0, -24), Vel = new Vector2(0, -200f), Kind = PickupKind.HeartGem });
        }
    }

    private void UpdateProjectiles(float dt)
    {
        foreach (var p in _projectiles)
        {
            if (!p.Alive) continue;
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher) ExplodeAt(p.Pos, p.FromPlayer, 95f, p.Damage);
                p.Alive = false;
                continue;
            }

            if (p.IsGrenade || p.IsTankShell)
            {
                p.Vel.Y += 980f * dt;
                p.Rotation += dt * (p.IsGrenade ? 11f : 0f);
            }
            else if (p.Kind == WeaponType.RocketLauncher && p.FromPlayer)
            {
                Vector2? target = FindNearestTarget(p.Pos);
                if (target.HasValue)
                {
                    Vector2 desired = Vector2.Normalize(target.Value - p.Pos) * 600f;
                    p.Vel = Vector2.Lerp(p.Vel, desired, dt * 5.0f);
                }
                if (Random.Shared.NextDouble() < dt * 28f)
                    SpawnParticle(p.Pos - Vector2.Normalize(p.Vel) * 14f, -p.Vel * 0.12f, Color.LightGray, 6f);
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
                // Allow shooting down Boss & Tank artillery shells in mid-air!
                foreach (var other in _projectiles)
                {
                    if (!other.Alive || other.FromPlayer || !other.ShootableByPlayer) continue;
                    if (Vector2.Distance(p.Pos, other.Pos) <= p.Radius + other.Radius + 10f)
                    {
                        other.Alive = false;
                        SpawnExplosion(other.Pos, 0.75f);
                        SpawnPopup(other.Pos + new Vector2(0, -24), "+150", Color.Yellow, 2);
                        AddScore(150);
                        _sfx.PlayExplosion();
                        if (p.Kind != WeaponType.Shotgun && p.Kind != WeaponType.FlameShot) p.Alive = false;
                        break;
                    }
                }
                if (!p.Alive) continue;

                // Hit Explosive Barrels!
                foreach (var b in _world.Barrels)
                {
                    if (b.Alive && pBox.Intersects(b.Bounds))
                    {
                        b.Hp -= p.Damage;
                        b.HitFlash = 0.1f;
                        if (b.Hp <= 0)
                        {
                            b.Alive = false;
                            ExplodeAt(b.Pos + new Vector2(0, -28), true, 165f, 10);
                            SpawnPopup(b.Pos + new Vector2(0, -80), "KABOOM!", Color.Orange, 3);
                        }
                        if (p.Kind != WeaponType.Shotgun && p.Kind != WeaponType.FlameShot) p.Alive = false;
                        break;
                    }
                }
                if (!p.Alive) continue;

                // Hit Rebels
                foreach (var r in _world.Rebels)
                {
                    if (!r.Alive || r.State == RebelState.DefeatedTumble) continue;
                    if (pBox.Intersects(r.Hitbox))
                    {
                        if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher)
                            ExplodeAt(p.Pos, true, 105f, p.Damage);
                        else
                        {
                            r.TakeDamage(p.Damage, MathF.Sign(p.Vel.X == 0 ? 1 : p.Vel.X), false,
                                (pos, txt, col) => SpawnPopup(pos, txt, col, 2), SpawnParticle, _sfx);
                            if (r.Hp <= 0) { AddScore(200); MaybeDropHeart(r.Pos); }
                        }
                        if (p.Kind != WeaponType.FlameShot && p.Kind != WeaponType.Shotgun) p.Alive = false;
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
                            AddScore(500);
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
                                ExplodeAt(p.Pos, true, 105f, p.Damage);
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
                        SpawnExplosion(p.Pos, 1.25f);
                    else
                        SpawnParticle(p.Pos, new Vector2(-120f, -90f), Color.Yellow, 6f);

                    _world.Boss.TakeDamage(p.Damage, AddShake, _sfx);
                    AddScore(75);
                    p.Alive = false;
                }
            }
            else if (pBox.Intersects(_hero.Hitbox))
            {
                if (p.IsGrenade || p.IsTankShell) ExplodeAt(p.Pos, false, 64f, 1);
                ApplyHeroDamage();
                p.Alive = false;
            }
        }
        _projectiles.RemoveAll(p => !p.Alive);
    }

    private void ApplyHeroDamage()
    {
        if (_hero.TakeHit(_sfx, out bool lostLife))
        {
            AddShake(lostLife ? 11f : 6f);
            SpawnPopup(_hero.Pos + new Vector2(0, -98), lostLife ? "LIFE LOST!" : "-1 HP!", Color.Red, 2);
        }
    }

    private void OnTankDestroyed(Vector2 tankPos)
    {
        AddScore(1500);
        AddShake(12f);
        _goArrowTimer = 2.0f;

        // Every destroyed Tank drops an Extra Life (1UP) or Medkit reward!
        PickupKind tankReward = _hero.Hp < Hero.MaxHp ? PickupKind.Medkit : PickupKind.ExtraLife1Up;
        _world.Pickups.Add(new PickupItem { Pos = tankPos + new Vector2(0, -40), Vel = new Vector2(-40f, -260f), Kind = tankReward });

        foreach (var r in _world.Rebels)
        {
            if (r.Alive && Vector2.Distance(r.Pos, tankPos) < 380f)
                r.TriggerCowardFlee((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
        }
    }

    private void ExplodeAt(Vector2 pos, bool friendly, float radius, int damage)
    {
        SpawnExplosion(pos, radius > 120f ? 1.8f : (radius > 85f ? 1.35f : 1.0f));
        AddShake(radius > 120f ? 10f : 6f);
        _sfx.PlayExplosion();

        if (friendly)
        {
            foreach (var r in _world.Rebels)
            {
                if (r.Alive && r.State != RebelState.DefeatedTumble && Vector2.Distance(r.Pos, pos) <= radius + 28f)
                {
                    r.TakeDamage(damage, MathF.Sign(r.Pos.X - pos.X), false,
                        (p, t, c) => SpawnPopup(p, t, c, 2), SpawnParticle, _sfx);
                    if (r.Hp <= 0) { AddScore(250); MaybeDropHeart(r.Pos); }
                }
            }
            foreach (var t in _world.Tanks)
            {
                if (t.Alive && Vector2.Distance(t.Pos + new Vector2(0, -50), pos) <= radius + 72f)
                {
                    bool wasAlive = t.Alive;
                    t.TakeDamage(damage, SpawnExplosion, _sfx);
                    if (wasAlive && !t.Alive) OnTankDestroyed(t.Pos);
                }
            }
            if (_world.Boss.Active && !_world.Boss.Defeated && Vector2.Distance(_world.Boss.Pos + new Vector2(0, -110), pos) <= radius + 148f)
                _world.Boss.TakeDamage(damage, AddShake, _sfx);
        }
        else if (Vector2.Distance(_hero.Pos + new Vector2(0, -40), pos) <= radius)
        {
            ApplyHeroDamage();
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
            _world.Pickups.Add(new PickupItem { Pos = c.Pos + new Vector2(0, -20), Vel = new Vector2(0, -230f), Kind = c.DropKind });
        }
    }

    private void CollectPickup(PickupItem item)
    {
        switch (item.Kind)
        {
            case PickupKind.HeavyMachineGun:
                _sfx.PlayPickup();
                _hero.GiveWeapon(WeaponType.HeavyMachine);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "HEAVY MACHINE GUN!", Color.Yellow, 2);
                break;
            case PickupKind.Shotgun:
                _sfx.PlayPickup();
                _hero.GiveWeapon(WeaponType.Shotgun);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "SHOTGUN!", Color.Cyan, 2);
                break;
            case PickupKind.RocketLauncher:
                _sfx.PlayPickup();
                _hero.GiveWeapon(WeaponType.RocketLauncher);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "ROCKET LAUNCHER!", Color.OrangeRed, 2);
                break;
            case PickupKind.FlameShot:
                _sfx.PlayPickup();
                _hero.GiveWeapon(WeaponType.FlameShot);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "FLAME SHOT!", Color.Orange, 2);
                break;
            case PickupKind.GrenadeBox:
                _sfx.PlayPickup();
                _hero.Grenades += 10;
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "+10 GRENADES!", Color.LimeGreen, 2);
                break;
            case PickupKind.Medkit:
                _sfx.PlayHeal();
                _hero.Heal(Hero.MaxHp);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "FULL HEALTH RESTORED!", Color.LimeGreen, 2);
                break;
            case PickupKind.HeartGem:
                _sfx.PlayHeal();
                _hero.Heal(1);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "+1 HP!", Color.HotPink, 2);
                break;
            case PickupKind.ExtraLife1Up:
                _sfx.PlayExtraLife();
                _hero.Lives = Math.Min(Hero.MaxLives, _hero.Lives + 1);
                _hero.Heal(Hero.MaxHp);
                SpawnPopup(_hero.Pos + new Vector2(0, -110), "1UP! EXTRA LIFE!", Color.Gold, 3);
                break;
            case PickupKind.RoastChicken:
                _sfx.PlayHeal();
                _hero.Heal(2);
                AddScore(1000);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "DELICIOUS! +2 HP", Color.Gold, 2);
                break;
            case PickupKind.GoldCoin:
                _sfx.PlayPickup();
                AddScore(500);
                SpawnPopup(_hero.Pos + new Vector2(0, -104), "+500 PTS", Color.Gold, 2);
                break;
        }
        AddScore(200);
    }

    private Vector2? FindNearestTarget(Vector2 from)
    {
        Vector2? best = null;
        float bestDist = 560f;
        foreach (var r in _world.Rebels)
        {
            if (!r.Alive || r.State == RebelState.DefeatedTumble) continue;
            float d = Vector2.Distance(from, r.Pos + new Vector2(0, -45));
            if (d < bestDist) { bestDist = d; best = r.Pos + new Vector2(0, -45); }
        }
        foreach (var t in _world.Tanks)
        {
            if (!t.Alive) continue;
            float d = Vector2.Distance(from, t.Pos + new Vector2(0, -56));
            if (d < bestDist) { bestDist = d; best = t.Pos + new Vector2(0, -56); }
        }
        if (_world.Boss.Active && !_world.Boss.Defeated)
        {
            float d = Vector2.Distance(from, _world.Boss.Pos + new Vector2(0, -120));
            if (d < bestDist + 240f) best = _world.Boss.Pos + new Vector2(0, -120);
        }
        return best;
    }

    private void SpawnExplosion(Vector2 pos, float scale) => _explosions.Add(new ExplosionFx { Pos = pos, Scale = scale });
    private void SpawnParticle(Vector2 pos, Vector2 vel, Color col, float size) => _particles.Add(new Particle { Pos = pos, Vel = vel, Color = col, Size = size, Life = 0.52f, MaxLife = 0.52f });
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

        // 1. SMOOTH LinearClamp Seamless Parallax Background (no jagged pixels, no seams!)
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, screenScaleMatrix);
        _world.DrawParallaxBackground(_sb, _atlas, _cameraX - shakeOffset.X, _virtualW, VirtualH);
        _sb.End();

        // 2. SMOOTH LinearClamp World Entities & Nano Banana Sprites (eliminates rough/aliased frame edges!)
        Matrix camMatrix = Matrix.CreateTranslation(-_cameraX + shakeOffset.X, shakeOffset.Y, 0f) * screenScaleMatrix;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, camMatrix);

        _world.DrawForegroundWorld(_sb, _atlas, _cameraX, _virtualW);
        foreach (var pow in _world.Prisoners) pow.Draw(_sb, _atlas);
        foreach (var t in _world.Tanks) t.Draw(_sb, _atlas);
        if (_world.Boss.Active || _cameraX > LevelWorld.BossArenaStartX - 550)
            _world.Boss.Draw(_sb, _atlas);
        foreach (var r in _world.Rebels) r.Draw(_sb, _atlas);
        _hero.Draw(_sb, _atlas);

        DrawProjectilesAndEffects();

        _sb.End();

        // 3. Crisp Pixel HUD + Multi-Touch Controls + Overlays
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
            float angle = p.IsGrenade ? p.Rotation : MathF.Atan2(p.Vel.Y, p.Vel.X);
            bool drewSprite = false;

            // 1. Try Nano Banana Projectile Sprite (Row 1 of weapons_projectiles_spritesheet.png)
            if (_atlas.UsingNanoBananaWeapons && _atlas.WeaponRows[1].Count >= 6)
            {
                int projIdx;
                float projH;
                Color tint = Color.White;

                if (p.IsGrenade) { projIdx = 4; projH = 26f; }
                else if (p.IsTankShell) { projIdx = 5; projH = 30f; }
                else if (!p.FromPlayer) { projIdx = 0; projH = 18f; tint = new Color(255, 110, 90); }
                else if (p.Kind == WeaponType.Shotgun) { projIdx = 1; projH = 66f; }
                else if (p.Kind == WeaponType.RocketLauncher) { projIdx = 2; projH = 30f; }
                else if (p.Kind == WeaponType.FlameShot)
                {
                    projIdx = 3;
                    float age = 1f - (p.Life / Math.Max(0.01f, p.MaxLife));
                    projH = 34f + age * 28f;
                }
                else { projIdx = 0; projH = p.Kind == WeaponType.HeavyMachine ? 22f : 16f; }

                drewSprite = SpriteAtlasManager.DrawSheetFrameCentered(
                    _sb, _atlas.WeaponsSheet, _atlas.WeaponRows, 1, projIdx,
                    p.Pos, projH, angle, flipX: false, flipY: false, tint);
            }

            // 2. Shaped Procedural Projectile Models (never flat squares!)
            if (!drewSprite)
            {
                DrawShapedProjectile(px, p, angle);
            }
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
                Vector2 bottomPos = ex.Pos + new Vector2(0, 62f * ex.Scale);
                if (SpriteAtlasManager.DrawSheetFrame(_sb, _atlas.VehiclesSheet, _atlas.VehicleRows, 2, ex.FrameIndex, bottomPos, 132f * ex.Scale, false, Color.White))
                    continue;
            }
            float prog = ex.Timer / ex.Duration;
            int rad = (int)((26 + MathF.Sin(prog * MathF.PI) * 56) * ex.Scale);
            Color c = prog < 0.35f ? Color.Yellow : (prog < 0.7f ? Color.OrangeRed : Color.DimGray);
            _sb.Draw(px, new Rectangle((int)ex.Pos.X - rad, (int)ex.Pos.Y - rad, rad * 2, rad * 2), c * (1f - prog * 0.65f));
        }

        foreach (var pop in _popups)
        {
            float a = Math.Clamp(pop.Life / pop.MaxLife * 1.4f, 0f, 1f);
            PixelFont.DrawCentered(_sb, px, pop.Text, pop.Pos.X, pop.Pos.Y, pop.Color * a, pop.Scale, true);
        }
    }

    private void DrawShapedProjectile(Texture2D px, Projectile p, float angle)
    {
        Vector2 origin = new(0.5f);
        if (p.IsGrenade)
        {
            _sb.Draw(px, p.Pos, null, new Color(48, 72, 36), angle, origin, new Vector2(14, 18), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, new Color(115, 145, 76), angle, origin, new Vector2(8, 10), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos + new Vector2(0, -10), null, Color.Silver, angle, origin, new Vector2(6, 5), SpriteEffects.None, 0f);
        }
        else if (p.IsTankShell)
        {
            _sb.Draw(px, p.Pos, null, Color.OrangeRed, angle, origin, new Vector2(28, 12), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.Gold, angle, origin, new Vector2(18, 8), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.White, angle, origin, new Vector2(8, 4), SpriteEffects.None, 0f);
        }
        else if (p.Kind == WeaponType.Shotgun && p.FromPlayer)
        {
            _sb.Draw(px, p.Pos, null, Color.OrangeRed * 0.85f, angle, origin, new Vector2(54, 44), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.Gold * 0.92f, angle, origin, new Vector2(40, 28), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.White * 0.95f, angle, origin, new Vector2(24, 14), SpriteEffects.None, 0f);
        }
        else if (p.Kind == WeaponType.RocketLauncher && p.FromPlayer)
        {
            _sb.Draw(px, p.Pos, null, new Color(82, 105, 58), angle, origin, new Vector2(28, 11), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos + Vector2.Normalize(p.Vel) * 12f, null, Color.Red, angle, origin, new Vector2(10, 9), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos - Vector2.Normalize(p.Vel) * 16f, null, Color.Gold, angle, origin, new Vector2(12, 7), SpriteEffects.None, 0f);
        }
        else if (p.Kind == WeaponType.FlameShot && p.FromPlayer)
        {
            float age = 1f - (p.Life / Math.Max(0.01f, p.MaxLife));
            float sz = 24f + age * 22f;
            _sb.Draw(px, p.Pos, null, Color.OrangeRed * (1f - age * 0.4f), angle + age * 4f, origin, new Vector2(sz, sz * 0.8f), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.Yellow * (1f - age * 0.5f), angle - age * 3f, origin, new Vector2(sz * 0.55f, sz * 0.5f), SpriteEffects.None, 0f);
        }
        else if (p.FromPlayer)
        {
            float len = p.Kind == WeaponType.HeavyMachine ? 26f : 18f;
            _sb.Draw(px, p.Pos, null, Color.Orange * 0.7f, angle, origin, new Vector2(len + 6f, 7f), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.Yellow, angle, origin, new Vector2(len, 4f), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.White, angle, origin, new Vector2(len * 0.5f, 2f), SpriteEffects.None, 0f);
        }
        else
        {
            // High-visibility enemy bullet tracer
            _sb.Draw(px, p.Pos, null, Color.DarkRed, angle, origin, new Vector2(18, 10), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.OrangeRed, angle, origin, new Vector2(14, 6), SpriteEffects.None, 0f);
            _sb.Draw(px, p.Pos, null, Color.Yellow, angle, origin, new Vector2(7, 3), SpriteEffects.None, 0f);
        }
    }

    private void DrawHud()
    {
        var px = _atlas.Pixel;

        // Safe-area padded top-left Arcade Status Box (never clipped by rounded corners or notch!)
        int hudX = 46;
        int hudY = 20;
        _sb.Draw(px, new Rectangle(hudX, hudY, 396, 102), Color.Black * 0.65f);
        _sb.Draw(px, new Rectangle(hudX, hudY, 396, 3), Color.Gold);
        PixelFont.DrawText(_sb, px, $"SCORE: {_hero.Score:D6}", new Vector2(hudX + 12, hudY + 10), Color.Yellow, 2);
        PixelFont.DrawText(_sb, px, $"LIVES: {_hero.Lives}  POW: {_hero.PowsRescued}", new Vector2(hudX + 198, hudY + 10), Color.LightGreen, 2);

        // Visual 3-Heart Health Bar!
        PixelFont.DrawText(_sb, px, "HP:", new Vector2(hudX + 12, hudY + 36), Color.White, 2);
        for (int i = 0; i < Hero.MaxHp; i++)
        {
            int hx = hudX + 58 + i * 34;
            int hy = hudY + 35;
            bool filled = i < _hero.Hp;
            _sb.Draw(px, new Rectangle(hx, hy, 26, 16), Color.Black * 0.8f);
            _sb.Draw(px, new Rectangle(hx + 2, hy + 2, 22, 12), filled ? new Color(235, 48, 68) : new Color(70, 50, 55));
            if (filled) _sb.Draw(px, new Rectangle(hx + 4, hy + 4, 8, 4), Color.Pink);
        }

        string ammoStr = _hero.Ammo < 0 ? "INF" : _hero.Ammo.ToString();
        PixelFont.DrawText(_sb, px, $"{_hero.WeaponShortCode}", new Vector2(hudX + 12, hudY + 60), Color.Orange, 2);
        PixelFont.DrawText(_sb, px, $"AMMO:{ammoStr}  BOMB:{_hero.Grenades}", new Vector2(hudX + 12, hudY + 82), Color.White, 2);

        // Top-center Mission Timer
        _sb.Draw(px, new Rectangle(_virtualW / 2 - 52, hudY, 104, 48), Color.Black * 0.65f);
        PixelFont.DrawCentered(_sb, px, $"{(int)_missionTimer:D2}", _virtualW / 2f, hudY + 10, _missionTimer < 30 ? Color.Red : Color.Gold, 4);

        // Top-right Asset Status (shifted left of SFX/PAUSE buttons)
        PixelFont.DrawText(_sb, px, _atlas.LoadedSummary, new Vector2(_virtualW - 430, hudY + 12), Color.LightSkyBlue, 2);

        if (_screen == GameScreenState.Playing && _goArrowTimer > 0f && ((int)(_uiBlinkTimer * 7) % 2 == 0))
            PixelFont.DrawText(_sb, px, "GO! >>>", new Vector2(_virtualW - 220, 118), Color.Yellow, 4);

        // Boss Top Health Bar with Phase indicator
        if (_world.Boss.Active && !_world.Boss.Defeated)
        {
            int barW = Math.Min(540, _virtualW - 260);
            int barX = (_virtualW - barW) / 2;
            int barY = 78;
            _sb.Draw(px, new Rectangle(barX - 4, barY - 4, barW + 8, 28), Color.Black * 0.85f);
            float pct = (float)_world.Boss.Hp / _world.Boss.MaxHp;
            Color hpCol = pct > 0.5f ? Color.Red : (pct > 0.25f ? Color.Orange : Color.Yellow);
            _sb.Draw(px, new Rectangle(barX, barY, (int)(barW * pct), 20), hpCol);
            PixelFont.DrawCentered(_sb, px, $"IRON SLUG BEHEMOTH  (PHASE {_world.Boss.Phase})", _virtualW / 2f, barY + 3, Color.White, 2);
        }
    }

    private void DrawScreenOverlays()
    {
        var px = _atlas.Pixel;

        if (_screen == GameScreenState.Title)
        {
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Black * 0.62f);
            PixelFont.DrawCentered(_sb, px, "METAL SLUG C#  V2.0", _virtualW / 2f, 150, Color.Gold, 7);
            PixelFont.DrawCentered(_sb, px, "MISSION 1: DESERT BRIDGE ASSAULT", _virtualW / 2f, 245, Color.Orange, 3);
            PixelFont.DrawCentered(_sb, px, "UPGRADED WEAPONS + PROJECTILES + 1UP + FAIR BOSS", _virtualW / 2f, 305, Color.LightSkyBlue, 2);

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
            PixelFont.DrawCentered(_sb, px, "MISSION 1 COMPLETE!", _virtualW / 2f, 170, Color.Gold, 6);
            PixelFont.DrawCentered(_sb, px, $"FINAL SCORE: {_hero.Score:D6}", _virtualW / 2f, 290, Color.Yellow, 4);
            PixelFont.DrawCentered(_sb, px, $"POWS RESCUED: {_hero.PowsRescued}   LIVES LEFT: {_hero.Lives}", _virtualW / 2f, 360, Color.Cyan, 3);
            PixelFont.DrawCentered(_sb, px, "TAP TO PLAY AGAIN", _virtualW / 2f, 470, Color.White, 3);
        }
        else if (_screen == GameScreenState.GameOver)
        {
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Black * 0.72f);
            PixelFont.DrawCentered(_sb, px, "GAME OVER", _virtualW / 2f, 210, Color.Red, 7);
            PixelFont.DrawCentered(_sb, px, $"SCORE: {_hero.Score:D6}", _virtualW / 2f, 330, Color.Yellow, 4);
            string contMsg = _checkpointX > 200f ? "TAP TO CONTINUE FROM CHECKPOINT!" : "TAP SCREEN TO TRY AGAIN";
            PixelFont.DrawCentered(_sb, px, contMsg, _virtualW / 2f, 445, Color.LimeGreen, 3);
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
