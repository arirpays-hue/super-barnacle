using Microsoft.Xna.Framework;

namespace MetalSlugCSharp.Entities;

public enum GameScreenState
{
    Title,
    Playing,
    Paused,
    MissionComplete,
    GameOver
}

public enum WeaponType
{
    Handgun,       // [P] Infinite
    HeavyMachine,  // [H] 200 rounds rapid fire
    Shotgun,       // [S] 30 shells massive blast
    RocketLauncher,// [R] 20 homing rockets
    FlameShot      // [F] 30 billowing flames
}

public enum HeroAnimState
{
    Idle,
    Run,
    Jump,
    Crouch,
    ShootForward,
    ShootUp,
    KnifeSlash
}

public enum RebelState
{
    GoofyIdle,     // Drinking coffee, napping, chatting, leaning on rifle
    Panic,         // Helmet pops off! Jaw drops! Sweat flies! Jumps in shock!
    CombatRun,     // Running toward/into position
    ThrowGrenade,  // Winding up and lobbing grenade
    ShootRifle,    // Kneeling/aiming and shooting
    CowardFlee,    // Running away screaming with arms waving!
    DefeatedTumble // Spinning head over heels flying backwards!
}

public enum RebelIdleFlavor
{
    CampfireCoffee,
    NappingZzz,
    ChattingOnCrate,
    LeaningWithStraw
}

public enum PowState
{
    TiedUp,
    BreakingFree,
    Saluting,
    TossingSupply,
    RunningAway,
    Gone
}

public enum PickupKind
{
    HeavyMachineGun, // [H]
    Shotgun,         // [S]
    RocketLauncher,  // [R]
    FlameShot,       // [F]
    GrenadeBox,      // +10 Grenades
    RoastChicken,    // +1000 PTS & Heal
    GoldCoin         // +500 PTS
}

public sealed class Projectile
{
    public Vector2 Pos;
    public Vector2 Vel;
    public bool FromPlayer;
    public WeaponType Kind;
    public bool IsGrenade;
    public bool IsTankShell;
    public bool IsBossLaser;
    public int Damage = 1;
    public float Life = 2.0f;
    public float Radius = 6f;
    public float Rotation;
    public bool Bounced;
    public bool Alive = true;
}

public sealed class ExplosionFx
{
    public Vector2 Pos;
    public float Scale = 1f;
    public float Timer;
    public float Duration = 0.52f;
    public bool Alive => Timer < Duration;
    public int FrameIndex => (int)(Timer / Duration * 8f);
}

public sealed class Particle
{
    public Vector2 Pos;
    public Vector2 Vel;
    public Color Color;
    public float Size;
    public float Life;
    public float MaxLife;
    public float Gravity = 420f;
    public bool Alive => Life > 0f;
}

public sealed class FloatingPopup
{
    public Vector2 Pos;
    public string Text = "";
    public Color Color = Color.Yellow;
    public float Life = 1.15f;
    public float MaxLife = 1.15f;
    public int Scale = 2;
    public bool Alive => Life > 0f;
}

public sealed class PickupItem
{
    public Vector2 Pos;
    public Vector2 Vel;
    public PickupKind Kind;
    public float BobTimer;
    public bool Alive = true;
    public Rectangle Bounds => new((int)Pos.X - 18, (int)Pos.Y - 36, 36, 36);
}

public sealed class SupplyCrate
{
    public Vector2 Pos;
    public int Hp = 3;
    public PickupKind DropKind;
    public bool Alive = true;
    public float HitFlash;
    public Rectangle Bounds => new((int)Pos.X - 24, (int)Pos.Y - 46, 48, 46);
}

public sealed class Platform
{
    public Rectangle Rect;
    public bool IsBridge;
    public Platform(int x, int y, int w, int h, bool isBridge = false)
    {
        Rect = new Rectangle(x, y, w, h);
        IsBridge = isBridge;
    }
}
