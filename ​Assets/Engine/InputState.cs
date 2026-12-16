using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace MetalSlugCSharp.Engine;

/// <summary>
/// Minimalist, responsive Multi-Touch Arcade HUD for Android:
/// - Left side: 8-way virtual joystick (Move Left/Right, Aim Up/Diagonal, Crouch/Down-Air)
/// - Right side: 3 responsive arcade action buttons (FIRE, JUMP, BOMB)
/// - Top-right: PAUSE & MUTE buttons
/// Also accepts physical Keyboard/Bluetooth controllers seamlessly.
/// </summary>
public sealed class ArcadeInput
{
    public bool Left { get; private set; }
    public bool Right { get; private set; }
    public bool Up { get; private set; }
    public bool Down { get; private set; }
    public bool FireHeld { get; private set; }
    public bool FireJustPressed { get; private set; }
    public bool JumpJustPressed { get; private set; }
    public bool GrenadeJustPressed { get; private set; }
    public bool PauseJustPressed { get; private set; }
    public bool MuteJustPressed { get; private set; }
    public bool AnyTapJustPressed { get; private set; }

    private Vector2 _joyCenter = new(142f, 565f);
    private const float JoyBaseRadius = 86f;
    private const float JoyDeadzone = 20f;
    private Vector2 _joyKnobOffset = Vector2.Zero;
    private int _activeJoyTouchId = -1;

    private Vector2 _fireBtnCenter;
    private Vector2 _jumpBtnCenter;
    private Vector2 _bombBtnCenter;
    private Rectangle _pauseBtnRect;
    private Rectangle _muteBtnRect;

    private const float FireBtnRadius = 60f;
    private const float JumpBtnRadius = 52f;
    private const float BombBtnRadius = 48f;

    private bool _prevFire;
    private bool _prevJump;
    private bool _prevBomb;
    private bool _prevPause;
    private bool _prevMute;
    private bool _prevAnyTouch;
    private KeyboardState _prevKb;

    public bool FirePressedVisual { get; private set; }
    public bool JumpPressedVisual { get; private set; }
    public bool BombPressedVisual { get; private set; }

    private Texture2D? _circleTex;

    public void UpdateLayout(int virtualW, int virtualH)
    {
        _joyCenter = new Vector2(142f, virtualH - 148f);
        _fireBtnCenter = new Vector2(virtualW - 115f, virtualH - 142f);
        _jumpBtnCenter = new Vector2(virtualW - 252f, virtualH - 108f);
        _bombBtnCenter = new Vector2(virtualW - 210f, virtualH - 238f);
        _pauseBtnRect = new Rectangle(virtualW - 76, 16, 60, 44);
        _muteBtnRect = new Rectangle(virtualW - 148, 16, 60, 44);
    }

    public void Update(float screenScale, int virtualW, int virtualH)
    {
        UpdateLayout(virtualW, virtualH);

        KeyboardState kb = Keyboard.GetState();
        TouchCollection touches = TouchPanel.GetState();

        bool tLeft = false, tRight = false, tUp = false, tDown = false;
        bool tFire = false, tJump = false, tBomb = false;
        bool tPause = false, tMute = false;
        bool anyTouchNow = false;
        bool joyTouchStillActive = false;

        foreach (var tl in touches)
        {
            if (tl.State == TouchLocationState.Released || tl.State == TouchLocationState.Invalid)
                continue;

            anyTouchNow = true;
            Vector2 p = tl.Position / Math.Max(0.01f, screenScale);

            // Top utility buttons
            if (_pauseBtnRect.Contains((int)p.X, (int)p.Y)) { tPause = true; continue; }
            if (_muteBtnRect.Contains((int)p.X, (int)p.Y)) { tMute = true; continue; }

            // Right-side arcade buttons
            if (Vector2.Distance(p, _fireBtnCenter) <= FireBtnRadius + 24f) { tFire = true; continue; }
            if (Vector2.Distance(p, _jumpBtnCenter) <= JumpBtnRadius + 22f) { tJump = true; continue; }
            if (Vector2.Distance(p, _bombBtnCenter) <= BombBtnRadius + 22f) { tBomb = true; continue; }

            // Left half of screen controls 8-way joystick
            if (tl.Id == _activeJoyTouchId || (_activeJoyTouchId == -1 && p.X < virtualW * 0.46f && p.Y > 140f))
            {
                _activeJoyTouchId = tl.Id;
                joyTouchStillActive = true;
                Vector2 delta = p - _joyCenter;
                float dist = delta.Length();
                if (dist > JoyBaseRadius)
                {
                    delta = Vector2.Normalize(delta) * JoyBaseRadius;
                }
                _joyKnobOffset = delta;

                if (dist >= JoyDeadzone)
                {
                    float angle = MathF.Atan2(delta.Y, delta.X);
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);
                    if (cos < -0.35f) tLeft = true;
                    if (cos > 0.35f) tRight = true;
                    if (sin < -0.38f) tUp = true;
                    if (sin > 0.42f) tDown = true;
                }
            }
        }

        if (!joyTouchStillActive)
        {
            _activeJoyTouchId = -1;
            _joyKnobOffset = Vector2.Lerp(_joyKnobOffset, Vector2.Zero, 0.4f);
        }

        // Merge with keyboard / hardware gamepad keys
        bool kLeft = kb.IsKeyDown(Keys.Left) || kb.IsKeyDown(Keys.A);
        bool kRight = kb.IsKeyDown(Keys.Right) || kb.IsKeyDown(Keys.D);
        bool kUp = kb.IsKeyDown(Keys.Up) || kb.IsKeyDown(Keys.W);
        bool kDown = kb.IsKeyDown(Keys.Down) || kb.IsKeyDown(Keys.S);
        bool kFire = kb.IsKeyDown(Keys.J) || kb.IsKeyDown(Keys.Z) || kb.IsKeyDown(Keys.LeftControl);
        bool kJump = kb.IsKeyDown(Keys.Space) || kb.IsKeyDown(Keys.K) || kb.IsKeyDown(Keys.X);
        bool kBomb = kb.IsKeyDown(Keys.L) || kb.IsKeyDown(Keys.C) || kb.IsKeyDown(Keys.G);
        bool kPause = kb.IsKeyDown(Keys.Escape) || kb.IsKeyDown(Keys.Back);
        bool kMute = kb.IsKeyDown(Keys.M);
        bool kConfirm = kb.IsKeyDown(Keys.Enter) || kb.IsKeyDown(Keys.Space);

        Left = tLeft || kLeft;
        Right = tRight || kRight;
        Up = tUp || kUp;
        Down = tDown || kDown;

        bool curFire = tFire || kFire;
        bool curJump = tJump || kJump;
        bool curBomb = tBomb || kBomb;
        bool curPause = tPause || kPause;
        bool curMute = tMute || kMute;

        FireHeld = curFire;
        FireJustPressed = curFire && !_prevFire;
        JumpJustPressed = curJump && !_prevJump;
        GrenadeJustPressed = curBomb && !_prevBomb;
        PauseJustPressed = curPause && !_prevPause;
        MuteJustPressed = curMute && !_prevMute;
        AnyTapJustPressed = (anyTouchNow && !_prevAnyTouch) || (kConfirm && !(_prevKb.IsKeyDown(Keys.Enter) || _prevKb.IsKeyDown(Keys.Space)));

        FirePressedVisual = tFire;
        JumpPressedVisual = tJump;
        BombPressedVisual = tBomb;

        _prevFire = curFire;
        _prevJump = curJump;
        _prevBomb = curBomb;
        _prevPause = curPause;
        _prevMute = curMute;
        _prevAnyTouch = anyTouchNow;
        _prevKb = kb;
    }

    public void EnsureCircleTexture(GraphicsDevice gd)
    {
        if (_circleTex != null) return;
        const int size = 128;
        Color[] data = new Color[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - r + 0.5f;
                float dy = y - r + 0.5f;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (d <= r - 1f)
                    data[y * size + x] = Color.White;
                else if (d <= r)
                    data[y * size + x] = Color.White * (r - d);
                else
                    data[y * size + x] = Color.Transparent;
            }
        }
        _circleTex = new Texture2D(gd, size, size);
        _circleTex.SetData(data);
    }

    public void DrawTouchControls(SpriteBatch sb, Texture2D px, bool isMuted)
    {
        EnsureCircleTexture(sb.GraphicsDevice);
        if (_circleTex == null) return;

        // 1. Left 8-Way Virtual Joystick (clean minimalist translucent rings)
        DrawCircle(sb, _joyCenter, JoyBaseRadius + 3f, Color.White * 0.28f);
        DrawCircle(sb, _joyCenter, JoyBaseRadius, Color.Black * 0.36f);
        // Subtle 4-way directional ticks
        sb.Draw(px, new Rectangle((int)_joyCenter.X - 3, (int)(_joyCenter.Y - JoyBaseRadius + 10), 6, 14), Color.White * 0.4f);
        sb.Draw(px, new Rectangle((int)_joyCenter.X - 3, (int)(_joyCenter.Y + JoyBaseRadius - 24), 6, 14), Color.White * 0.4f);
        sb.Draw(px, new Rectangle((int)(_joyCenter.X - JoyBaseRadius + 10), (int)_joyCenter.Y - 3, 14, 6), Color.White * 0.4f);
        sb.Draw(px, new Rectangle((int)(_joyCenter.X + JoyBaseRadius - 24), (int)_joyCenter.Y - 3, 14, 6), Color.White * 0.4f);

        Vector2 knobPos = _joyCenter + _joyKnobOffset;
        DrawCircle(sb, knobPos, 35f, Color.White * 0.72f);
        DrawCircle(sb, knobPos, 28f, new Color(48, 56, 68) * 0.85f);

        // 2. Right-Side Arcade Action Buttons: FIRE, JUMP, BOMB
        DrawActionButton(sb, px, _fireBtnCenter, FireBtnRadius, "FIRE", new Color(225, 62, 42), FirePressedVisual);
        DrawActionButton(sb, px, _jumpBtnCenter, JumpBtnRadius, "JUMP", new Color(45, 165, 225), JumpPressedVisual);
        DrawActionButton(sb, px, _bombBtnCenter, BombBtnRadius, "BOMB", new Color(225, 168, 38), BombPressedVisual);

        // 3. Top-Right Utility Buttons (MUTE & PAUSE)
        DrawRectButton(sb, px, _muteBtnRect, isMuted ? "OFF" : "SFX");
        DrawRectButton(sb, px, _pauseBtnRect, "II");
    }

    private void DrawActionButton(SpriteBatch sb, Texture2D px, Vector2 center, float radius, string label, Color accent, bool pressed)
    {
        float alpha = pressed ? 0.88f : 0.52f;
        float r = pressed ? radius * 0.94f : radius;
        DrawCircle(sb, center, r + 3f, Color.White * (pressed ? 0.9f : 0.42f));
        DrawCircle(sb, center, r, accent * alpha);
        PixelFont.DrawCentered(sb, px, label, center.X, center.Y - 7f, Color.White * 0.95f, 2, true);
    }

    private void DrawRectButton(SpriteBatch sb, Texture2D px, Rectangle rect, string label)
    {
        sb.Draw(px, rect, Color.Black * 0.55f);
        sb.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, 2), Color.White * 0.45f);
        sb.Draw(px, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), Color.White * 0.45f);
        PixelFont.DrawCentered(sb, px, label, rect.Center.X, rect.Center.Y - 7, Color.White, 2, true);
    }

    private void DrawCircle(SpriteBatch sb, Vector2 center, float radius, Color color)
    {
        if (_circleTex == null) return;
        float scale = (radius * 2f) / _circleTex.Width;
        sb.Draw(_circleTex, center, null, color, 0f, new Vector2(_circleTex.Width * 0.5f, _circleTex.Height * 0.5f), scale, SpriteEffects.None, 0f);
    }

    public void Dispose()
    {
        _circleTex?.Dispose();
    }
}
