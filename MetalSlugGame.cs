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
    private readonly AmbientFxSystem _ambientFx = new();
    private Hero _hero = null!;

    private readonly List<Projectile> _projectiles = new();
    private readonly List<ExplosionFx> _explosions = new();
    private readonly List<Particle> _particles = new();
    private readonly List<FloatingPopup> _popups = new();

    private float _screenScale = 1f;
    private int _virtualW = 1280;
    private float _cameraX;
    private float _worldTime;
    private float _shakeTimer;
    private float _shakeIntensity;
    private float _missionTimer = 220f;
    private float _heroFiredAlertTimer;
    private float _goArrowTimer;
    private float _uiBlinkTimer;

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
            _ambientFx.BuildForMissionOne();
            _checkpointX = 160f;
            _midCheckpointReached = false;
            _hero = new Hero(new Vector2(160f, LevelWorld.GroundY));
            _cameraX = 0f;
            _missionTimer = 220f;
        }
        else
        {
            _hero = new Hero(new Vector2(_checkpointX, LevelWorld.GroundY))
            {
                Lives = 3,
                Hp = Hero.MaxHp,
                Grenades = 12,
                InvulnTimer = 2.2f
            };
            _hero.GiveWeapon(WeaponType.HeavyMachine);
            _cameraX = Math.Max(0f, _checkpointX - _virtualW * 0.25f);
            _missionTimer = Math.Max(_missionTimer, 150f);
            if (_checkpointX >= LevelWorld.BossArenaStartX)
            {
                _world.Boss.Hp = _world.Boss.MaxHp;
                _world.Boss.Active = true;
                _world.Boss.Defeated = false;
                _world.Boss.HatchOpen = false;
                _world.Boss.ResetParts();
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
        _worldTime += dt;
        UpdateViewportMetrics();
        _input.Update(_screenScale, _virtualW, VirtualH);
        _uiBlinkTimer += dt;

        if (_input.MuteJustPressed) _sfx.Muted = !_sfx.Muted;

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
                if (_input.PauseJustPressed || _input.AnyTapJustPressed) _screen = GameScreenState.Playing;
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
                if (_input.PauseJustPressed) { _screen = GameScreenState.Paused; break; }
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
                SpawnPopup(ActivePlayerPos + new Vector2(0, -124), "10000 PTS! +1 LIFE!", Color.Gold, 3);
            }
        }
    }

    private Vector2 ActivePlayerPos => _hero.InsideSlugTank && _world.SlugTank.Active ? _world.SlugTank.Pos : _hero.Pos;
    private Rectangle ActivePlayerHitbox => _hero.InsideSlugTank && _world.SlugTank.Active ? _world.SlugTank.Hitbox : _hero.Hitbox;

    private void UpdateGameplay(float dt)
    {
        _missionTimer = Math.Max(0f, _missionTimer - dt);
        if (_heroFiredAlertTimer > 0f) _heroFiredAlertTimer -= dt;
        if (_goArrowTimer > 0f) _goArrowTimer -= dt;
        if (_shakeTimer > 0f) _shakeTimer -= dt;
        _ambientFx.Update(dt);

        // Metal Slug Tank Enter / Eject Toggle!
        bool nearSlug = _world.SlugTank.Active && (_hero.InsideSlugTank || _world.SlugTank.EnterZone.Intersects(_hero.Hitbox));
        _input.ShowSlugButton = nearSlug;
        _input.InsideSlug = _hero.InsideSlugTank;

        if (_input.VehicleJustPressed && nearSlug)
        {
            if (!_hero.InsideSlugTank)
            {
                _hero.InsideSlugTank = true;
                _world.SlugTank.HasDriver = true;
                _sfx.PlayPickup();
                SpawnPopup(_world.SlugTank.Pos + new Vector2(0, -118), "METAL SLUG READY!", Color.Cyan, 3);
            }
            else
            {
                _hero.InsideSlugTank = false;
                _world.SlugTank.HasDriver = false;
                _hero.Pos = _world.SlugTank.Pos + new Vector2(0, -56f);
                _hero.Vel = new Vector2(0f, -420f);
                _hero.InvulnTimer = 1.0f;
                _sfx.PlayJump();
            }
        }

        Vector2 playerPos = ActivePlayerPos;

        if (!_midCheckpointReached && playerPos.X >= LevelWorld.MidCheckpointX)
        {
            _midCheckpointReached = true;
            _checkpointX = LevelWorld.MidCheckpointX;
            SpawnPopup(new Vector2(playerPos.X, 240), "CHECKPOINT REACHED!", Color.LimeGreen, 3);
            _sfx.PlayPowRescue();
        }

        bool inBossArena = playerPos.X >= LevelWorld.BossArenaStartX;
        if (inBossArena && !_world.Boss.Active)
        {
            _world.Boss.Active = true;
            _checkpointX = LevelWorld.BossArenaStartX + 90f;
            AddShake(10f);
            SpawnPopup(new Vector2(_cameraX + _virtualW * 0.5f, 220), "WARNING!! IRON SLUG BOSS!", Color.Red, 3);
            _sfx.PlayBigExplosion();
        }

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
                    PickupKind.WrenchRepair,
                    PickupKind.ExtraLife1Up
                };
                PickupKind dropKind = _hero.Hp <= 1 ? PickupKind.Medkit : bossDrops[_bossDropIndex % bossDrops.Length];
                _bossDropIndex++;
                float dropX = LevelWorld.BossArenaStartX + 160f + Random.Shared.Next(0, 340);
                _world.Pickups.Add(new PickupItem { Pos = new Vector2(dropX, 40f), Vel = new Vector2(0f, 95f), Kind = dropKind, HasParachute = true });
                SpawnPopup(new Vector2(dropX, 110f), "SUPPLY DROP!", Color.Cyan, 2);
            }
        }

        float minPlayerX = inBossArena ? LevelWorld.BossArenaStartX : Math.Max(32f, _cameraX + 28f);
        float maxPlayerX = inBossArena ? _world.Boss.Pos.X - 155f : LevelWorld.LevelWidth - 40f;
        maxPlayerX = Math.Max(minPlayerX + 120f, maxPlayerX);

        // Update Hero OR Rideable Metal Slug Tank!
        _hero.Update(
            dt, _input, LevelWorld.GroundY, _world.Platforms, minPlayerX, maxPlayerX,
            SpawnPlayerShot, SpawnPlayerGrenade, TryHeroKnifeStrike, SpawnParticle, _ambientFx.SpawnDustCloud,
            (p, t, c) => SpawnPopup(p, t, c, 2), _sfx);

        _world.SlugTank.Update(
            dt, _input, LevelWorld.GroundY, minPlayerX, maxPlayerX,
            (m, d) => SpawnPlayerShot(m, d, WeaponType.SlugVulcan),
            SpawnSlugCannonShell, _ambientFx.SpawnDustCloud, _sfx);

        if (_hero.InsideSlugTank && _world.SlugTank.Active)
            _hero.Pos = _world.SlugTank.Pos;

        playerPos = ActivePlayerPos;
        float maxCamX = Math.Max(0f, LevelWorld.LevelWidth - _virtualW);
        float targetCamX = inBossArena
            ? Math.Min(maxCamX, LevelWorld.BossArenaStartX - 60f)
            : Math.Clamp(playerPos.X - _virtualW * 0.34f, _cameraX, maxCamX);
        _cameraX = MathHelper.Lerp(_cameraX, targetCamX, Math.Clamp(dt * 6.5f, 0f, 1f));

        // Update Enemies
        foreach (var r in _world.Rebels)
            if (r.Alive) r.Update(dt, playerPos, _heroFiredAlertTimer > 0f, LevelWorld.GroundY, SpawnEnemyProjectile, (p, t, c) => SpawnPopup(p, t, c, 2), SpawnParticle, _sfx);
        _world.Rebels.RemoveAll(r => !r.Alive);

        foreach (var pow in _world.Prisoners)
        {
            if (!pow.Alive) continue;
            pow.Update(dt, (pos, kind) => _world.Pickups.Add(new PickupItem { Pos = pos, Vel = new Vector2(-55f, -240f), Kind = kind }));
            if (pow.State == PowState.TiedUp && pow.Hitbox.Intersects(ActivePlayerHitbox))
            {
                pow.Free((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
                _hero.PowsRescued++;
                AddScore(500);
            }
        }
        _world.Prisoners.RemoveAll(p => !p.Alive);

        foreach (var t in _world.Tanks)
            if (t.Alive) t.Update(dt, playerPos, (pos, vel) => _projectiles.Add(new Projectile { Pos = pos, Vel = vel, FromPlayer = false, IsTankShell = true, ShootableByPlayer = true, Radius = 13f, Life = 3.2f, MaxLife = 3.2f }), SpawnParticle, _sfx);
        _world.Tanks.RemoveAll(t => !t.Alive);

        foreach (var h in _world.Helicopters)
            if (h.Alive) h.Update(dt, playerPos, SpawnEnemyProjectile, SpawnParticle, _sfx);
        _world.Helicopters.RemoveAll(h => !h.Alive);

        foreach (var m in _world.Mechs)
            if (m.Alive) m.Update(dt, playerPos, SpawnEnemyProjectile, SpawnParticle, _sfx);
        _world.Mechs.RemoveAll(m => !m.Alive);

        foreach (var d in _world.Drones)
            if (d.Alive) d.Update(dt, playerPos, SpawnEnemyProjectile, _sfx);
        _world.Drones.RemoveAll(d => !d.Alive);

        _world.Boss.Update(
            dt, playerPos, LevelWorld.BossArenaStartX, LevelWorld.LevelWidth,
            (pos, vel, isShell) => _projectiles.Add(new Projectile { Pos = pos, Vel = vel, FromPlayer = false, IsTankShell = isShell, ShootableByPlayer = isShell, Radius = isShell ? 15f : 8f, Life = 3.4f, MaxLife = 3.4f }),
            spawnPos => { if (_world.Rebels.Count < 3) _world.Rebels.Add(new RebelSoldier(spawnPos, RebelIdleFlavor.LeaningWithStraw, startParachute: true)); },
            SpawnExplosion, AddShake, SpawnParticle, (p, t, c) => SpawnPopup(p, t, c, 2), _sfx);

        if (_world.Boss.Defeated) _hero.CelebratingVictory = true;
        if (_world.Boss.Defeated && _world.Boss.DeathExplosionTimer <= 0f)
        {
            AddScore(10000 + _hero.PowsRescued * 1000 + (int)_missionTimer * 20);
            _screen = GameScreenState.MissionComplete;
            _sfx.PlayExtraLife();
            return;
        }

        foreach (var c in _world.Crates) if (c.HitFlash > 0f) c.HitFlash -= dt;
        foreach (var b in _world.Barrels) if (b.HitFlash > 0f) b.HitFlash -= dt;
        foreach (var bldg in _world.Buildings) bldg.Update(dt, SpawnParticle);

        Rectangle pHit = ActivePlayerHitbox;
        foreach (var item in _world.Pickups)
        {
            if (!item.Alive) continue;
            item.BobTimer += dt;
            item.Vel.Y = item.HasParachute ? 92f : item.Vel.Y + 980f * dt;
            item.Pos += item.Vel * dt;
            if (item.Pos.Y >= LevelWorld.GroundY) { item.Pos.Y = LevelWorld.GroundY; item.Vel = Vector2.Zero; item.HasParachute = false; }
            if (item.Bounds.Intersects(pHit)) { CollectPickup(item); item.Alive = false; }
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

        foreach (var pop in _popups) { pop.Life -= dt; pop.Pos.Y -= 38f * dt; }
        _popups.RemoveAll(p => !p.Alive);

        if (_hero.Lives <= 0 || _missionTimer <= 0f) _screen = GameScreenState.GameOver;
    }

    private void SpawnPlayerShot(Vector2 muzzle, Vector2 dir, WeaponType kind)
    {
        _heroFiredAlertTimer = 0.6f;
        WeaponDamageModel spec = WeaponSpecs.For(kind);

        switch (kind)
        {
            case WeaponType.Handgun:
            case WeaponType.HeavyMachine:
            case WeaponType.SlugVulcan:
                float sp = kind == WeaponType.Handgun ? 0f : (((float)Random.Shared.NextDouble() - 0.5f) * 0.11f);
                _projectiles.Add(new Projectile
                {
                    Pos = muzzle, Vel = RotateVec(dir, sp) * (kind == WeaponType.Handgun ? 820f : 920f),
                    FromPlayer = true, Kind = kind, Damage = spec.BaseDamage, WeakSpotMult = spec.WeakSpotMultiplier,
                    ArmorMult = spec.ArmorMultiplier, Knockback = spec.KnockbackForce, PiercesArmor = spec.PiercesArmor,
                    SparkColor = spec.SparkColor, Radius = kind == WeaponType.SlugVulcan ? 10f : 8f, Life = 1.5f, MaxLife = 1.5f
                });
                break;

            case WeaponType.Shotgun:
                AddShake(4.5f);
                _projectiles.Add(new Projectile
                {
                    Pos = muzzle + dir * 24f, Vel = dir * 720f, FromPlayer = true, Kind = kind,
                    Damage = spec.BaseDamage, WeakSpotMult = spec.WeakSpotMultiplier, ArmorMult = spec.ArmorMultiplier,
                    Knockback = spec.KnockbackForce, PiercesArmor = spec.PiercesArmor, SparkColor = spec.SparkColor,
                    Radius = 34f, Life = 0.24f, MaxLife = 0.24f
                });
                break;

            case WeaponType.RocketLauncher:
                AddShake(3.5f);
                _projectiles.Add(new Projectile
                {
                    Pos = muzzle, Vel = dir * 580f, FromPlayer = true, Kind = kind,
                    Damage = spec.BaseDamage, WeakSpotMult = spec.WeakSpotMultiplier, ArmorMult = spec.ArmorMultiplier,
                    Knockback = spec.KnockbackForce, PiercesArmor = spec.PiercesArmor, SparkColor = spec.SparkColor,
                    Radius = 14f, Life = 2.4f, MaxLife = 2.4f
                });
                break;

            case WeaponType.FlameShot:
                for (int i = 0; i < 2; i++)
                    _projectiles.Add(new Projectile
                    {
                        Pos = muzzle, Vel = RotateVec(dir, i == 0 ? -0.07f : 0.07f) * (430f + i * 55f),
                        FromPlayer = true, Kind = kind, Damage = spec.BaseDamage, WeakSpotMult = spec.WeakSpotMultiplier,
                        ArmorMult = spec.ArmorMultiplier, Knockback = spec.KnockbackForce, PiercesArmor = spec.PiercesArmor,
                        SparkColor = spec.SparkColor, Radius = 24f, Life = 0.48f, MaxLife = 0.48f
                    });
                break;
        }
    }

    private void SpawnSlugCannonShell(Vector2 muzzle, Vector2 vel)
    {
        AddShake(6f);
        WeaponDamageModel spec = WeaponSpecs.For(WeaponType.RocketLauncher, isSlugCannon: true);
        _projectiles.Add(new Projectile
        {
            Pos = muzzle, Vel = vel, FromPlayer = true, IsTankShell = true, IsSlugCannon = true,
            Damage = spec.BaseDamage, WeakSpotMult = spec.WeakSpotMultiplier, ArmorMult = spec.ArmorMultiplier,
            Knockback = spec.KnockbackForce, PiercesArmor = true, SparkColor = spec.SparkColor,
            Radius = 16f, Life = 2.6f, MaxLife = 2.6f
        });
    }

    private void SpawnPlayerGrenade(Vector2 handPos, bool facingRight)
    {
        WeaponDamageModel gSpec = WeaponSpecs.For(WeaponType.Handgun, isGrenade: true);
        _projectiles.Add(new Projectile
        {
            Pos = handPos, Vel = new Vector2(facingRight ? 390f : -390f, -430f), FromPlayer = true, IsGrenade = true,
            Damage = gSpec.BaseDamage, WeakSpotMult = gSpec.WeakSpotMultiplier, ArmorMult = gSpec.ArmorMultiplier,
            Knockback = gSpec.KnockbackForce, PiercesArmor = true, SparkColor = gSpec.SparkColor,
            Radius = 11f, Life = 2.2f, MaxLife = 2.2f
        });
    }

    private void SpawnEnemyProjectile(Vector2 pos, Vector2 vel, bool isGrenade)
    {
        _projectiles.Add(new Projectile { Pos = pos, Vel = vel, FromPlayer = false, IsGrenade = isGrenade, Damage = 1, Radius = isGrenade ? 10f : 7f, Life = 2.6f, MaxLife = 2.6f });
    }

    private bool TryHeroKnifeStrike(Rectangle knifeBox)
    {
        WeaponDamageModel kSpec = WeaponSpecs.For(_hero.CurrentWeapon, isKnife: true);
        float dirX = _hero.FacingRight ? 1f : -1f;
        bool hitAnything = false;

        foreach (var r in _world.Rebels)
            if (r.Alive && r.State != RebelState.DefeatedTumble && knifeBox.Intersects(r.Hitbox))
            {
                r.TakeDamage(kSpec.BaseDamage, dirX, kSpec.KnockbackForce, true, kSpec.SparkColor, (p, t, c) => SpawnPopup(p, t, c, 2), SpawnParticle, _sfx);
                AddScore(300); MaybeDropHeart(r.Pos); hitAnything = true;
            }
        foreach (var pow in _world.Prisoners)
            if (pow.State == PowState.TiedUp && knifeBox.Intersects(pow.Hitbox))
            {
                pow.Free((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
                _hero.PowsRescued++; AddScore(500); hitAnything = true;
            }
        foreach (var c in _world.Crates)
            if (c.Alive && knifeBox.Intersects(c.Bounds)) { DamageCrate(c, 3); hitAnything = true; }
        return hitAnything;
    }

    private void MaybeDropHeart(Vector2 pos)
    {
        if (_hero.Hp < Hero.MaxHp && Random.Shared.NextDouble() < 0.25)
            _world.Pickups.Add(new PickupItem { Pos = pos + new Vector2(0, -24), Vel = new Vector2(0, -200f), Kind = PickupKind.HeartGem });
    }

    private void UpdateProjectiles(float dt)
    {
        Rectangle playerHit = ActivePlayerHitbox;

        foreach (var p in _projectiles)
        {
            if (!p.Alive) continue;
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher || p.IsSlugCannon)
                    ExplodeAt(p.Pos, p.FromPlayer, 100f, p.Damage, p.WeakSpotMult, p.ArmorMult, p.Knockback, p.PiercesArmor);
                p.Alive = false;
                continue;
            }

            if (p.IsGrenade || p.IsTankShell)
            {
                p.Vel.Y += (p.IsSlugCannon ? 540f : 980f) * dt;
                p.Rotation += dt * (p.IsGrenade ? 11f : 0f);
            }
            else if (p.Kind == WeaponType.RocketLauncher && p.FromPlayer)
            {
                Vector2? target = FindNearestTarget(p.Pos);
                if (target.HasValue)
                    p.Vel = Vector2.Lerp(p.Vel, Vector2.Normalize(target.Value - p.Pos) * 610f, dt * 5.0f);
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
                        ExplodeAt(p.Pos, p.FromPlayer, 100f, p.Damage, p.WeakSpotMult, p.ArmorMult, p.Knockback, p.PiercesArmor);
                    p.Alive = false;
                    continue;
                }
            }

            Rectangle pBox = new((int)(p.Pos.X - p.Radius), (int)(p.Pos.Y - p.Radius), (int)(p.Radius * 2), (int)(p.Radius * 2));

            if (p.FromPlayer)
            {
                float dirX = MathF.Sign(p.Vel.X == 0 ? 1 : p.Vel.X);

                foreach (var other in _projectiles)
                {
                    if (!other.Alive || other.FromPlayer || !other.ShootableByPlayer) continue;
                    if (Vector2.Distance(p.Pos, other.Pos) <= p.Radius + other.Radius + 10f)
                    {
                        other.Alive = false;
                        SpawnExplosion(other.Pos, 0.75f);
                        SpawnPopup(other.Pos + new Vector2(0, -24), "INTERCEPT! +200", Color.Yellow, 2);
                        AddScore(200); _sfx.PlayExplosion();
                        if (p.Kind != WeaponType.Shotgun && p.Kind != WeaponType.FlameShot) p.Alive = false;
                        break;
                    }
                }
                if (!p.Alive) continue;

                foreach (var b in _world.Barrels)
                {
                    if (b.Alive && pBox.Intersects(b.Bounds))
                    {
                        b.Hp -= p.Damage; b.HitFlash = 0.1f;
                        if (b.Hp <= 0) { b.Alive = false; ExplodeAt(b.Pos + new Vector2(0, -28), true, 165f, 10, 2.0f, 1.5f, 260f, true); SpawnPopup(b.Pos + new Vector2(0, -80), "KABOOM!", Color.Orange, 3); }
                        if (p.Kind != WeaponType.Shotgun && p.Kind != WeaponType.FlameShot) p.Alive = false;
                        break;
                    }
                }
                if (!p.Alive) continue;

                foreach (var r in _world.Rebels)
                {
                    if (!r.Alive || r.State == RebelState.DefeatedTumble) continue;
                    if (pBox.Intersects(r.Hitbox))
                    {
                        if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher || p.IsSlugCannon)
                            ExplodeAt(p.Pos, true, 110f, p.Damage, p.WeakSpotMult, p.ArmorMult, p.Knockback, p.PiercesArmor);
                        else
                        {
                            r.TakeDamage(p.Damage, dirX, p.Knockback, false, p.SparkColor, (pos, txt, col) => SpawnPopup(pos, txt, col, 2), SpawnParticle, _sfx);
                            if (r.Hp <= 0) { AddScore(200); MaybeDropHeart(r.Pos); }
                        }
                        if (p.Kind != WeaponType.FlameShot && p.Kind != WeaponType.Shotgun) p.Alive = false;
                        break;
                    }
                }

                if (p.Alive)
                    foreach (var pow in _world.Prisoners)
                        if (pow.State == PowState.TiedUp && pBox.Intersects(pow.Hitbox))
                        { pow.Free((pos, txt, col) => SpawnPopup(pos, txt, col, 2), _sfx); _hero.PowsRescued++; AddScore(500); p.Alive = false; break; }

                if (p.Alive)
                    foreach (var bldg in _world.Buildings)
                        if (!bldg.IsDestroyed && pBox.Intersects(bldg.Hitbox))
                        {
                            bldg.TakeDamage(p.Damage, SpawnExplosion, SpawnParticle,
                                (pos, kind) => _world.Pickups.Add(new PickupItem { Pos = pos, Vel = new Vector2(0, -240f), Kind = kind }),
                                (pos, txt, col) => SpawnPopup(pos, txt, col, 2), _sfx, out bool collapsed);
                            if (collapsed) { AddScore(1000); AddShake(11f); }
                            if (p.Kind != WeaponType.Shotgun && p.Kind != WeaponType.FlameShot) p.Alive = false;
                            break;
                        }

                if (p.Alive)
                    foreach (var c in _world.Crates)
                        if (c.Alive && pBox.Intersects(c.Bounds)) { DamageCrate(c, p.Damage); p.Alive = false; break; }

                if (p.Alive)
                    foreach (var t in _world.Tanks)
                        if (t.Alive && pBox.Intersects(t.Hitbox))
                        {
                            bool was = t.Alive;
                            if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher || p.IsSlugCannon) ExplodeAt(p.Pos, true, 110f, p.Damage, p.WeakSpotMult, p.ArmorMult, p.Knockback, p.PiercesArmor);
                            else t.TakeDamage(p.PiercesArmor ? p.Damage : Math.Max(1, (int)MathF.Round(p.Damage * p.ArmorMult)), p.PiercesArmor, SpawnExplosion, _sfx);
                            if (was && !t.Alive) OnHeavyVehicleDestroyed(t.Pos);
                            p.Alive = false; break;
                        }

                if (p.Alive)
                    foreach (var h in _world.Helicopters)
                        if (h.Alive && pBox.Intersects(h.Hitbox))
                        {
                            bool was = h.Alive;
                            h.TakeDamage(p.Damage, SpawnExplosion, _sfx);
                            if (was && !h.Alive) OnHeavyVehicleDestroyed(h.Pos);
                            if (p.Kind != WeaponType.FlameShot) p.Alive = false; break;
                        }

                if (p.Alive)
                    foreach (var m in _world.Mechs)
                        if (m.Alive && pBox.Intersects(m.Hitbox))
                        {
                            bool was = m.Alive;
                            m.TakeDamage(p.Damage, SpawnExplosion, _sfx);
                            if (was && !m.Alive) OnHeavyVehicleDestroyed(m.Pos);
                            p.Alive = false; break;
                        }

                if (p.Alive)
                    foreach (var d in _world.Drones)
                        if (d.Alive && pBox.Intersects(d.Hitbox))
                        {
                            d.TakeDamage(p.Damage, SpawnExplosion, _sfx);
                            if (!d.Alive) AddScore(450);
                            p.Alive = false; break;
                        }

                if (p.Alive && _world.Boss.Active && !_world.Boss.Defeated && pBox.Intersects(_world.Boss.Hitbox))
                {
                    if (p.IsGrenade || p.Kind == WeaponType.RocketLauncher || p.IsSlugCannon) SpawnExplosion(p.Pos, 1.3f);
                    else SpawnParticle(p.Pos, new Vector2(-120f, -90f), p.SparkColor, 6f);
                    int dealt = _world.Boss.ApplyTacticalDamage(p.Pos, p.Damage, p.WeakSpotMult, p.ArmorMult, p.PiercesArmor, SpawnExplosion, AddShake, (pos, txt, col) => SpawnPopup(pos, txt, col, 2), _sfx);
                    AddScore(dealt * 25);
                    p.Alive = false;
                }
            }
            else if (pBox.Intersects(playerHit))
            {
                if (p.IsGrenade || p.IsTankShell) ExplodeAt(p.Pos, false, 64f, 1, 1f, 1f, 160f, false);
                ApplyPlayerHit(MathF.Sign(p.Vel.X));
                p.Alive = false;
            }
        }
        _projectiles.RemoveAll(p => !p.Alive);
    }

    private void ApplyPlayerHit(float hitDirX)
    {
        if (_hero.InsideSlugTank && _world.SlugTank.Active)
        {
            _world.SlugTank.TakeDamage(SpawnExplosion, (p, t, c) => SpawnPopup(p, t, c, 2), _sfx, out bool destroyed);
            AddShake(destroyed ? 14f : 5f);
            if (destroyed)
            {
                _hero.InsideSlugTank = false;
                _hero.Pos = _world.SlugTank.Pos + new Vector2(0, -56f);
                _hero.Vel = new Vector2(-120f, -440f);
                _hero.InvulnTimer = 2.0f;
            }
            return;
        }

        if (_hero.TakeHit(hitDirX, SpawnParticle, _sfx, out bool lostLife))
        {
            AddShake(lostLife ? 11f : 6f);
            SpawnPopup(_hero.Pos + new Vector2(0, -102), lostLife ? "LIFE LOST!" : "-1 HP!", Color.Red, 2);
        }
    }

    private void OnHeavyVehicleDestroyed(Vector2 pos)
    {
        AddScore(1500);
        AddShake(12f);
        _goArrowTimer = 2.0f;

        PickupKind reward = _hero.InsideSlugTank ? PickupKind.WrenchRepair : (_hero.Hp < Hero.MaxHp ? PickupKind.Medkit : PickupKind.ExtraLife1Up);
        _world.Pickups.Add(new PickupItem { Pos = pos + new Vector2(0, -40), Vel = new Vector2(-40f, -260f), Kind = reward });

        foreach (var r in _world.Rebels)
            if (r.Alive && Vector2.Distance(r.Pos, pos) < 380f)
                r.TriggerCowardFlee((p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
    }

    private void ExplodeAt(Vector2 pos, bool friendly, float radius, int damage, float weakMult, float armorMult, float knockback, bool piercesArmor)
    {
        SpawnExplosion(pos, radius > 120f ? 1.8f : (radius > 85f ? 1.35f : 1.0f));
        AddShake(radius > 120f ? 10f : 6f);
        _sfx.PlayExplosion();

        if (friendly)
        {
            foreach (var r in _world.Rebels)
                if (r.Alive && r.State != RebelState.DefeatedTumble && Vector2.Distance(r.Pos, pos) <= radius + 28f)
                {
                    float dirX = MathF.Sign(r.Pos.X - pos.X);
                    r.TakeDamage(damage, dirX == 0 ? 1f : dirX, knockback, false, Color.OrangeRed, (p, t, c) => SpawnPopup(p, t, c, 2), SpawnParticle, _sfx);
                    if (r.Hp <= 0) { AddScore(250); MaybeDropHeart(r.Pos); }
                }
            foreach (var t in _world.Tanks)
                if (t.Alive && Vector2.Distance(t.Pos + new Vector2(0, -50), pos) <= radius + 72f)
                { bool was = t.Alive; t.TakeDamage(damage, true, SpawnExplosion, _sfx); if (was && !t.Alive) OnHeavyVehicleDestroyed(t.Pos); }
            foreach (var m in _world.Mechs)
                if (m.Alive && Vector2.Distance(m.Pos + new Vector2(0, -60), pos) <= radius + 72f)
                { bool was = m.Alive; m.TakeDamage(damage, SpawnExplosion, _sfx); if (was && !m.Alive) OnHeavyVehicleDestroyed(m.Pos); }
            foreach (var bldg in _world.Buildings)
                if (!bldg.IsDestroyed && Vector2.Distance(bldg.Pos + new Vector2(0, -70), pos) <= radius + 82f)
                {
                    bldg.TakeDamage(damage, SpawnExplosion, SpawnParticle,
                        (lp, lk) => _world.Pickups.Add(new PickupItem { Pos = lp, Vel = new Vector2(0, -240f), Kind = lk }),
                        (pp, pt, pc) => SpawnPopup(pp, pt, pc, 2), _sfx, out bool collapsed);
                    if (collapsed) { AddScore(1000); AddShake(11f); }
                }
            foreach (var h in _world.Helicopters)
                if (h.Alive && Vector2.Distance(h.Pos, pos) <= radius + 75f)
                { bool was = h.Alive; h.TakeDamage(damage, SpawnExplosion, _sfx); if (was && !h.Alive) OnHeavyVehicleDestroyed(h.Pos); }
            if (_world.Boss.Active && !_world.Boss.Defeated && Vector2.Distance(_world.Boss.Pos + new Vector2(0, -110), pos) <= radius + 148f)
            {
                int dealt = _world.Boss.ApplyTacticalDamage(pos, damage, weakMult, armorMult, piercesArmor, SpawnExplosion, AddShake, (p, t, c) => SpawnPopup(p, t, c, 2), _sfx);
                AddScore(dealt * 30);
            }
        }
        else if (Vector2.Distance(ActivePlayerPos + new Vector2(0, -40), pos) <= radius)
        {
            ApplyPlayerHit(MathF.Sign(ActivePlayerPos.X - pos.X));
        }
    }

    private void DamageCrate(SupplyCrate c, int dmg)
    {
        c.Hp -= dmg;
        c.HitFlash = 0.12f;
        if (c.Hp <= 0)
        {
            c.Alive = false;
            _ambientFx.SpawnCrateShatter(c.Pos);
            _sfx.PlayEnemyHit();
            _world.Pickups.Add(new PickupItem { Pos = c.Pos + new Vector2(0, -20), Vel = new Vector2(0, -230f), Kind = c.DropKind });
        }
    }

    private void CollectPickup(PickupItem item)
    {
        _ambientFx.SpawnPickupSparkle(item.Pos + new Vector2(0, -24));
        Vector2 popPos = ActivePlayerPos + new Vector2(0, -108);
        switch (item.Kind)
        {
            case PickupKind.HeavyMachineGun: _sfx.PlayPickup(); _hero.GiveWeapon(WeaponType.HeavyMachine); SpawnPopup(popPos, "HEAVY MACHINE GUN!", Color.Yellow, 2); break;
            case PickupKind.Shotgun: _sfx.PlayPickup(); _hero.GiveWeapon(WeaponType.Shotgun); SpawnPopup(popPos, "SHOTGUN!", Color.Cyan, 2); break;
            case PickupKind.RocketLauncher: _sfx.PlayPickup(); _hero.GiveWeapon(WeaponType.RocketLauncher); SpawnPopup(popPos, "ROCKET LAUNCHER!", Color.OrangeRed, 2); break;
            case PickupKind.FlameShot: _sfx.PlayPickup(); _hero.GiveWeapon(WeaponType.FlameShot); SpawnPopup(popPos, "FLAME SHOT!", Color.Orange, 2); break;
            case PickupKind.GrenadeBox: _sfx.PlayPickup(); _hero.Grenades += 10; SpawnPopup(popPos, "+10 GRENADES!", Color.LimeGreen, 2); break;
            case PickupKind.Medkit: _sfx.PlayHeal(); _hero.Heal(Hero.MaxHp); SpawnPopup(popPos, "FULL HEALTH RESTORED!", Color.LimeGreen, 2); break;
            case PickupKind.HeartGem: _sfx.PlayHeal(); _hero.Heal(1); SpawnPopup(popPos, "+1 HP!", Color.HotPink, 2); break;
            case PickupKind.ExtraLife1Up: _sfx.PlayExtraLife(); _hero.Lives = Math.Min(Hero.MaxLives, _hero.Lives + 1); _hero.Heal(Hero.MaxHp); SpawnPopup(popPos, "1UP! EXTRA LIFE!", Color.Gold, 3); break;
            case PickupKind.WrenchRepair: _sfx.PlayHeal(); _world.SlugTank.Repair(3); _hero.Heal(1); SpawnPopup(popPos, "SLUG REPAIRED! +SHELLS", Color.Cyan, 2); break;
            case PickupKind.RoastChicken: _sfx.PlayHeal(); _hero.Heal(2); AddScore(1000); SpawnPopup(popPos, "DELICIOUS! +2 HP", Color.Gold, 2); break;
            case PickupKind.RubyGem: _sfx.PlayPickup(); AddScore(1500); SpawnPopup(popPos, "TREASURE! +1500", Color.HotPink, 2); break;
            case PickupKind.GoldCoin: _sfx.PlayPickup(); AddScore(500); SpawnPopup(popPos, "+500 PTS", Color.Gold, 2); break;
        }
        AddScore(200);
    }

    private Vector2? FindNearestTarget(Vector2 from)
    {
        Vector2? best = null;
        float bestDist = 560f;
        foreach (var r in _world.Rebels)
            if (r.Alive && r.State != RebelState.DefeatedTumble) { float d = Vector2.Distance(from, r.Pos + new Vector2(0, -45)); if (d < bestDist) { bestDist = d; best = r.Pos + new Vector2(0, -45); } }
        foreach (var t in _world.Tanks)
            if (t.Alive) { float d = Vector2.Distance(from, t.Pos + new Vector2(0, -56)); if (d < bestDist) { bestDist = d; best = t.Pos + new Vector2(0, -56); } }
        foreach (var m in _world.Mechs)
            if (m.Alive) { float d = Vector2.Distance(from, m.Pos + new Vector2(0, -64)); if (d < bestDist) { bestDist = d; best = m.Pos + new Vector2(0, -64); } }
        foreach (var h in _world.Helicopters)
            if (h.Alive) { float d = Vector2.Distance(from, h.Pos); if (d < bestDist) { bestDist = d; best = h.Pos; } }
        if (_world.Boss.Active && !_world.Boss.Defeated)
        { float d = Vector2.Distance(from, _world.Boss.Pos + new Vector2(0, -150)); if (d < bestDist + 240f) best = _world.Boss.Pos + new Vector2(0, -150); }
        return best;
    }

    private void SpawnExplosion(Vector2 pos, float scale) => _explosions.Add(new ExplosionFx { Pos = pos, Scale = scale });
    private void SpawnParticle(Vector2 pos, Vector2 vel, Color col, float size) => _particles.Add(new Particle { Pos = pos, Vel = vel, Color = col, Size = size, Life = 0.52f, MaxLife = 0.52f });

    private void SpawnPopup(Vector2 pos, string text, Color col, int scale = 2)
    {
        Vector2 p = pos;
        foreach (var ex in _popups) if (Vector2.Distance(ex.Pos, p) < 42f) p.Y -= 26f;
        _popups.Add(new FloatingPopup { Pos = p, Text = text, Color = col, Scale = scale });
    }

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

        // 1. TRUE 3-Layer Multi-Depth Parallax Background
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, screenScaleMatrix);
        _world.DrawParallaxBackground(_sb, _atlas, _cameraX - shakeOffset.X, _virtualW, VirtualH, _worldTime);
        _sb.End();

        // 2. Smooth Modular World Entities
        Matrix camMatrix = Matrix.CreateTranslation(-_cameraX + shakeOffset.X, shakeOffset.Y, 0f) * screenScaleMatrix;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, camMatrix);

        _world.DrawForegroundWorld(_sb, _atlas, _cameraX, _virtualW);
        _ambientFx.DrawBackgroundProps(_sb, _atlas, _cameraX, _virtualW);
        foreach (var pow in _world.Prisoners) pow.Draw(_sb, _atlas);
        foreach (var t in _world.Tanks) t.Draw(_sb, _atlas);
        foreach (var m in _world.Mechs) m.Draw(_sb, _atlas);
        foreach (var h in _world.Helicopters) h.Draw(_sb, _atlas);
        foreach (var d in _world.Drones) d.Draw(_sb, _atlas);
        if (_world.Boss.Active || _cameraX > LevelWorld.BossArenaStartX - 550) _world.Boss.Draw(_sb, _atlas);
        foreach (var r in _world.Rebels) r.Draw(_sb, _atlas);
        _world.SlugTank.Draw(_sb, _atlas);
        _hero.Draw(_sb, _atlas);

        DrawProjectilesAndEffects();
        _ambientFx.DrawForegroundOneShots(_sb, _atlas);

        _sb.End();

        // 3. Arcade HUD & Touch Controls
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, screenScaleMatrix);
        DrawHud();
        if (_screen == GameScreenState.Playing) _input.DrawTouchControls(_sb, _atlas.Pixel, _sfx.Muted);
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
            int col;
            float h;
            Color tint = Color.White;

            if (p.IsGrenade) { col = 4; h = 28f; }
            else if (p.IsTankShell) { col = 5; h = p.IsSlugCannon ? 34f : 28f; tint = p.IsSlugCannon ? Color.Gold : Color.White; }
            else if (!p.FromPlayer) { col = 0; h = 18f; tint = new Color(255, 110, 85); }
            else if (p.Kind == WeaponType.Shotgun) { col = 1; h = 64f; }
            else if (p.Kind == WeaponType.RocketLauncher) { col = 2; h = 30f; }
            else if (p.Kind == WeaponType.FlameShot)
            {
                col = 3;
                float age = 1f - (p.Life / Math.Max(0.01f, p.MaxLife));
                h = 34f + age * 26f;
            }
            else { col = 0; h = p.Kind == WeaponType.SlugVulcan ? 22f : (p.Kind == WeaponType.HeavyMachine ? 18f : 15f); }

            _atlas.DrawCenteredById(_sb, (SpriteId)((int)SpriteId.ProjBullet + col), p.Pos, h, angle, false, false, tint);
        }

        foreach (var pt in _particles)
        {
            float a = Math.Clamp(pt.Life / pt.MaxLife, 0f, 1f);
            int s = (int)pt.Size;
            _sb.Draw(px, new Rectangle((int)pt.Pos.X, (int)pt.Pos.Y, s, s), pt.Color * a);
        }

        foreach (var ex in _explosions)
        {
            int col = Math.Clamp(ex.FrameIndex, 0, 7);
            _atlas.DrawCenteredById(_sb, (SpriteId)((int)SpriteId.FxExplosion0 + col), ex.Pos, 134f * ex.Scale, 0f, false, false, Color.White);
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
        if (_hero.DamageFlashTimer > 0f)
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Red * (Math.Clamp(_hero.DamageFlashTimer / 0.28f, 0f, 1f) * 0.28f));

        int hudX = 56, hudY = 22;
        _sb.Draw(px, new Rectangle(hudX, hudY, 430, 106), Color.Black * 0.68f);
        _sb.Draw(px, new Rectangle(hudX, hudY, 430, 3), Color.Gold);
        PixelFont.DrawText(_sb, px, $"SCORE: {_hero.Score:D6}", new Vector2(hudX + 12, hudY + 10), Color.Yellow, 2);
        PixelFont.DrawText(_sb, px, $"LIVES: {_hero.Lives}  POW: {_hero.PowsRescued}", new Vector2(hudX + 210, hudY + 10), Color.LightGreen, 2);

        PixelFont.DrawText(_sb, px, "HP:", new Vector2(hudX + 12, hudY + 36), Color.White, 2);
        for (int i = 0; i < Hero.MaxHp; i++)
        {
            int hx = hudX + 58 + i * 34, hy = hudY + 35;
            bool filled = i < _hero.Hp;
            _sb.Draw(px, new Rectangle(hx, hy, 26, 16), Color.Black * 0.8f);
            _sb.Draw(px, new Rectangle(hx + 2, hy + 2, 22, 12), filled ? new Color(235, 48, 68) : new Color(70, 50, 55));
            if (filled) _sb.Draw(px, new Rectangle(hx + 4, hy + 4, 8, 4), Color.Pink);
        }

        if (_hero.InsideSlugTank)
        {
            PixelFont.DrawText(_sb, px, "METAL SLUG SV-001", new Vector2(hudX + 12, hudY + 60), Color.Cyan, 2);
            PixelFont.DrawText(_sb, px, $"SHELLS: {_world.SlugTank.CannonShells:D2}  ARMOR: {_world.SlugTank.ArmorHp}/{PlayerMetalSlug.MaxArmorHp}", new Vector2(hudX + 12, hudY + 84), Color.Yellow, 2);
        }
        else
        {
            Color ammoCol = (_hero.Ammo > 0 && _hero.Ammo <= 10) ? Color.Red : Color.Cyan;
            PixelFont.DrawText(_sb, px, $"{_hero.WeaponShortCode}", new Vector2(hudX + 12, hudY + 60), Color.Orange, 2);
            PixelFont.DrawText(_sb, px, $"AMMO: {_hero.AmmoDisplayText}", new Vector2(hudX + 215, hudY + 60), ammoCol, 2);
            PixelFont.DrawText(_sb, px, $"BOMB: {_hero.Grenades:D2}", new Vector2(hudX + 12, hudY + 84), Color.White, 2);
        }

        _sb.Draw(px, new Rectangle(_virtualW / 2 - 52, hudY, 104, 48), Color.Black * 0.65f);
        PixelFont.DrawCentered(_sb, px, $"{(int)_missionTimer:D2}", _virtualW / 2f, hudY + 10, _missionTimer < 30 ? Color.Red : Color.Gold, 4);

        PixelFont.DrawText(_sb, px, _atlas.LoadedSummary, new Vector2(_virtualW - 560, hudY + 12), Color.LightSkyBlue, 2);

        if (_screen == GameScreenState.Playing && _goArrowTimer > 0f && ((int)(_uiBlinkTimer * 7) % 2 == 0))
            PixelFont.DrawText(_sb, px, "GO! >>>", new Vector2(_virtualW - 220, 118), Color.Yellow, 4);

        if (_world.Boss.Active && !_world.Boss.Defeated)
        {
            int barW = Math.Min(560, _virtualW - 260), barX = (_virtualW - barW) / 2, barY = 78;
            _sb.Draw(px, new Rectangle(barX - 4, barY - 4, barW + 8, 28), Color.Black * 0.85f);
            float pct = (float)_world.Boss.Hp / _world.Boss.MaxHp;
            Color hpCol = _world.Boss.HatchOpen ? Color.LimeGreen : (pct > 0.5f ? Color.Red : (pct > 0.25f ? Color.Orange : Color.Yellow));
            _sb.Draw(px, new Rectangle(barX, barY, (int)(barW * pct), 20), hpCol);
            string bossLabel = _world.Boss.HatchOpen ? "IRON SLUG BEHEMOTH — CORE VENT OPEN!" : $"IRON SLUG BEHEMOTH (PHASE {_world.Boss.Phase})";
            PixelFont.DrawCentered(_sb, px, bossLabel, _virtualW / 2f, barY + 3, Color.White, 2);
        }
    }

    private void DrawScreenOverlays()
    {
        var px = _atlas.Pixel;
        if (_screen == GameScreenState.Title)
        {
            _sb.Draw(px, new Rectangle(0, 0, _virtualW, VirtualH), Color.Black * 0.62f);
            PixelFont.DrawCentered(_sb, px, "METAL SLUG C#  V8.0", _virtualW / 2f, 145, Color.Gold, 7);
            PixelFont.DrawCentered(_sb, px, "HIDDEN-ID ENGINE + DESTRUCTIBLE BUILDINGS & BOSS PARTS", _virtualW / 2f, 240, Color.Orange, 3);
            PixelFont.DrawCentered(_sb, px, "10-FRAME REBEL ACTIONS | PIXEL-VERIFIED IDS | ZERO SWAP BUGS", _virtualW / 2f, 300, Color.LightSkyBlue, 2);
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
        if (disposing) { _input?.Dispose(); _atlas?.Dispose(); _sfx?.Dispose(); }
        base.Dispose(disposing);
    }
}
