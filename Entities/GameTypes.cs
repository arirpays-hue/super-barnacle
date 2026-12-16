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
    Handgun,        // [P] Infinite
    HeavyMachine,   // [H] 200 rounds rapid fire
    Shotgun,        // [S] 30 shells wide blast
    RocketLauncher, // [R] 20 homing rockets
    FlameShot,      // [F] 30 billowing flames
    SlugVulcan      // Metal Slug tank twin vulcan!
}

public readonly record struct WeaponDamageModel(
    int BaseDamage,
    float WeakSpotMultiplier,
    float ArmorMultiplier,
    float KnockbackForce,
    bool PiercesArmor,
    Color SparkColor
);

public static class WeaponSpecs
{
    public static WeaponDamageModel For(WeaponType kind, bool isGrenade = false, bool isKnife = false, bool isSlugCannon = false)
    {
        if (isSlugCannon)
            return new WeaponDamageModel(14, 2.5f, 2.0f, 340f, true, Color.Gold);
        if (isKnife)
            return new WeaponDamageModel(5, 1.5f, 1.0f, 280f, true, Color.Cyan);
        if (isGrenade)
            return new WeaponDamageModel(9, 2.2f, 1.6f, 240f, true, Color.OrangeRed);

        return kind switch
        {
            WeaponType.HeavyMachine => new WeaponDamageModel(1, 2.0f, 0.55f, 120f, false, Color.Yellow),
            WeaponType.SlugVulcan => new WeaponDamageModel(2, 2.0f, 0.85f, 150f, false, Color.Gold),
            WeaponType.Shotgun => new WeaponDamageModel(5, 2.2f, 0.90f, 270f, false, Color.Orange),
            WeaponType.RocketLauncher => new WeaponDamageModel(8, 2.5f, 1.90f, 310f, true, Color.Red),
            WeaponType.FlameShot => new WeaponDamageModel(2, 2.0f, 0.75f, 95f, false, Color.OrangeRed),
            _ => new WeaponDamageModel(1, 1.8f, 0.50f, 130f, false, Color.Gold)
        };
    }

    public static int InitialAmmo(WeaponType kind) => kind switch
    {
        WeaponType.HeavyMachine => 200,
        WeaponType.Shotgun => 30,
        WeaponType.RocketLauncher => 20,
        WeaponType.FlameShot => 30,
        _ => -1
    };
}

public enum HeroAnimState
{
    Idle,
    Run,
    Jump,
    Crouch,
    ShootForward,
    ShootUp,
    KnifeSlash,
    VictoryDance
}

public enum RebelState
{
    ParachuteDrop,  // Paratrooper dropping from the sky!
    GoofyIdle,
    Panic,          // Helmet flies off separately + jaw drops!
    CombatRun,
    ThrowGrenade,
    ShootRifle,
    CowardFlee,
    Surrender,
    DefeatedTumble
}

public enum RebelIdleFlavor
{
    CampfireCoffee,
    NappingZzz,
    ChattingOnCrate,
    LeaningWithStraw,
    BinocularsScout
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
    RoastChicken,    // +1000 PTS & +2 HP
    GoldCoin,        // +500 PTS
    RubyGem,         // +1500 PTS
    Medkit,          // FULL HP RESTORE
    HeartGem,        // +1 HP
    ExtraLife1Up,    // +1 EXTRA LIFE
    WrenchRepair     // Repairs Rideable Metal Slug Tank!
}

public sealed class Projectile
{
    public Vector2 Pos;
    public Vector2 Vel;
    public bool FromPlayer;
    public WeaponType Kind;
    public bool IsGrenade;
    public bool IsTankShell;
    public bool IsSlugCannon;
    public bool ShootableByPlayer;
    public int Damage = 1;
    public float WeakSpotMult = 1.8f;
    public float ArmorMult = 0.5f;
    public float Knockback = 130f;
    public bool PiercesArmor;
    public Color SparkColor = Color.Yellow;
    public float Life = 2.0f;
    public float MaxLife = 2.0f;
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
    public float Duration = 0.50f;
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
    public float Life = 1.25f;
    public float MaxLife = 1.25f;
    public int Scale = 2;
    public bool Alive => Life > 0f;
}

public sealed class PickupItem
{
    public Vector2 Pos;
    public Vector2 Vel;
    public PickupKind Kind;
    public bool HasParachute;
    public float BobTimer;
    public bool Alive = true;
    public Rectangle Bounds => new((int)Pos.X - 24, (int)Pos.Y - 46, 48, 46);
}

public sealed class SupplyCrate
{
    public Vector2 Pos;
    public int Hp = 2;
    public PickupKind DropKind;
    public bool Alive = true;
    public float HitFlash;
    public Rectangle Bounds => new((int)Pos.X - 26, (int)Pos.Y - 50, 52, 50);
}

public sealed class ExplosiveBarrel
{
    public Vector2 Pos;
    public int Hp = 2;
    public bool Alive = true;
    public float HitFlash;
    public Rectangle Bounds => new((int)Pos.X - 22, (int)Pos.Y - 56, 44, 56);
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
