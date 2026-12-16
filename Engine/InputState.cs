using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace MetalSlugCSharp.Engine;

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
    public bool VehicleJustPressed { get; private set; }
    public bool PauseJustPressed { get; private set; }
    public bool MuteJustPressed { get; private set; }
    public bool AnyTapJustPressed { get; private set; }

    public bool ShowSlugButton { get; set; }
    public bool InsideSlug { get; set; }

    private Vector2 _joyCenter = new(162f, 565f);
    private const float JoyBaseRadius = 88f;
    private const float JoyDeadzone = 18f;
    private Vector2 _joyKnobOffset = Vector2.Zero;
    private int _activeJoyTouchId = -1;

    private Vector2 _fireBtnCenter;
    private Vector2 _jumpBtnCenter;
    private Vector2 _bombBtnCenter;
    private Vector2 _slugBtnCenter;
    private Rectangle _pauseBtnRect;
    private Rectangle _muteBtnRect;

    private const float FireBtnRadius = 62f;
    private const float JumpBtnRadius = 54f;
    private const float BombBtnRadius = 48f;
    private const float SlugBtnRadius = 44f;

    private bool _prevFire, _prevJump, _prevBomb, _prevSlug, _prevPause, _prevMute, _prevAnyTouch;
    private KeyboardState _prevKb;

    public bool FirePressedVisual { get; private set; }
    public bool JumpPressedVisual { get; private set; }
    public bool BombPressedVisual { get; private set; }
    public bool SlugPressedVisual { get; private set; }

    private Texture2D? _circleTex;

    public void UpdateLayout(int virtualW, int virtualH)
    {
        _joyCenter = new Vector2(162f, virtualH - 148f);
        _fireBtnCenter = new Vector2(virtualW - 128f, virtualH - 142f);
        _jumpBtnCenter = new Vector2(virtualW - 266f, virtualH - 108f);
        _bombBtnCenter = new Vector2(virtualW - 224f, virtualH - 242f);
        _slugBtnCenter = new Vector2(virtualW - 110f, virtualH - 275f);
        _pauseBtnRect = new Rectangle(virtualW - 102, 24, 58, 42);
        _muteBtnRect = new Rectangle(virtualW - 172, 24, 58, 42);
    }

    public void Update(float screenScale, int virtualW, int virtualH)
    {
        UpdateLayout(virtualW, virtualH);

        KeyboardState kb = Keyboard.GetState();
        TouchCollection touches = TouchPanel.GetState();

        bool tLeft = false, tRight = false, tUp = false, tDown = false;
        bool tFire = false, tJump = false, tBomb = false, tSlug = false;
        bool tPause = false, tMute = false;
        bool anyTouchNow = false, joyTouchStillActive = false;

        foreach (var tl in touches)
        {
            if (tl.State == TouchLocationState.Released || tl.State == TouchLocationState.Invalid)
                continue;

            anyTouchNow = true;
            Vector2 p = tl.Position / Math.Max(0.01f, screenScale);

            if (_pauseBtnRect.Contains((int)p.X, (int)p.Y)) { tPause = true; continue; }
            if (_muteBtnRect.Contains((int)p.X, (int)p.Y)) { tMute = true; continue; }
            if (ShowSlugButton && Vector2.Distance(p, _slugBtnCenter) <= SlugBtnRadius + 20f) { tSlug = true; continue; }

            if (Vector2.Distance(p, _fireBtnCenter) <= FireBtnRadius + 26f) { tFire = true; continue; }
            if (Vector2.Distance(p, _jumpBtnCenter) <= JumpBtnRadius + 24f) { tJump = true; continue; }
            if (Vector2.Distance(p, _bombBtnCenter) <= BombBtnRadius + 24f) { tBomb = true; continue; }

            if (tl.Id == _activeJoyTouchId || (_activeJoyTouchId == -1 && p.X < virtualW * 0.45f && p.Y > 140f))
            {
                _activeJoyTouchId = tl.Id;
                joyTouchStillActive = true;
                Vector2 delta = p - _joyCenter;
                float dist = delta.Length();
                if (dist > JoyBaseRadius) delta = Vector2.Normalize(delta) * JoyBaseRadius;
                _joyKnobOffset = delta;

                if (dist >= JoyDeadzone)
                {
                    float angle = MathF.Atan2(delta.Y, delta.X);
                    float cos = MathF.Cos(angle), sin = MathF.Sin(angle);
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
            _joyKnobOffset = Vector2.Lerp(_joyKnobOffset, Vector2.Zero, 0.35f);
        }

        bool kLeft = kb.IsKeyDown(Keys.Left) || kb.IsKeyDown(Keys.A);
        bool kRight = kb.IsKeyDown(Keys.Right) || kb.IsKeyDown(Keys.D);
        bool kUp = kb.IsKeyDown(Keys.Up) || kb.IsKeyDown(Keys.W);
        bool kDown = kb.IsKeyDown(Keys.Down) || kb.IsKeyDown(Keys.S);
        bool kFire = kb.IsKeyDown(Keys.J) || kb.IsKeyDown(Keys.Z) || kb.IsKeyDown(Keys.LeftControl);
        bool kJump = kb.IsKeyDown(Keys.Space) || kb.IsKeyDown(Keys.K) || kb.IsKeyDown(Keys.X);
        bool kBomb = kb.IsKeyDown(Keys.L) || kb.IsKeyDown(Keys.C) || kb.IsKeyDown(Keys.G);
        bool kSlug = kb.IsKeyDown(Keys.E);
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
        bool curSlug = tSlug || kSlug;
        bool curPause = tPause || kPause;
        bool curMute = tMute || kMute;

        FireHeld = curFire;
        FireJustPressed = curFire && !_prevFire;
        JumpJustPressed = curJump && !_prevJump;
        GrenadeJustPressed = curBomb && !_prevBomb;
        VehicleJustPressed = curSlug && !_prevSlug;
        PauseJustPressed = curPause && !_prevPause;
        MuteJustPressed = curMute && !_prevMute;
        AnyTapJustPressed = (anyTouchNow && !_prevAnyTouch) || (kConfirm && !(_prevKb.IsKeyDown(Keys.Enter) || _prevKb.IsKeyDown(Keys.Space)));

        FirePressedVisual = tFire;
        JumpPressedVisual = tJump;
        BombPressedVisual = tBomb;
        SlugPressedVisual = tSlug;

        _prevFire = curFire;
        _prevJump = curJump;
        _prevBomb = curBomb;
        _prevSlug = curSlug;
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
            for (int x = 0; x < size; x++)
            {
                float dx = x - r + 0.5f, dy = y - r + 0.5f;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                data[y * size + x] = d <= r - 1f ? Color.White : (d <= r ? Color.White * (r - d) : Color.Transparent);
            }
        _circleTex = new Texture2D(gd, size, size);
        _circleTex.SetData(data);
    }

    public void DrawTouchControls(SpriteBatch sb, Texture2D px, bool isMuted)
    {
        EnsureCircleTexture(sb.GraphicsDevice);
        if (_circleTex == null) return;

        DrawCircle(sb, _joyCenter, JoyBaseRadius + 3f, Color.White * 0.28f);
        DrawCircle(sb, _joyCenter, JoyBaseRadius, Color.Black * 0.34f);
        sb.Draw(px, new Rectangle((int)_joyCenter.X - 3, (int)(_joyCenter.Y - JoyBaseRadius + 10), 6, 14), Up ? Color.Yellow : Color.White * 0.4f);
        sb.Draw(px, new Rectangle((int)_joyCenter.X - 3, (int)(_joyCenter.Y + JoyBaseRadius - 24), 6, 14), Down ? Color.Yellow : Color.White * 0.4f);
        sb.Draw(px, new Rectangle((int)(_joyCenter.X - JoyBaseRadius + 10), (int)_joyCenter.Y - 3, 14, 6), Left ? Color.Yellow : Color.White * 0.4f);
        sb.Draw(px, new Rectangle((int)(_joyCenter.X + JoyBaseRadius - 24), (int)_joyCenter.Y - 3, 14, 6), Right ? Color.Yellow : Color.White * 0.4f);

        Vector2 knobPos = _joyCenter + _joyKnobOffset;
        DrawCircle(sb, knobPos, 35f, Color.White * 0.72f);
        DrawCircle(sb, knobPos, 28f, new Color(48, 56, 68) * 0.85f);

        DrawActionButton(sb, px, _fireBtnCenter, FireBtnRadius, InsideSlug ? "VULCAN" : "FIRE", new Color(225, 62, 42), FirePressedVisual);
        DrawActionButton(sb, px, _jumpBtnCenter, JumpBtnRadius, "JUMP", new Color(45, 165, 225), JumpPressedVisual);
        DrawActionButton(sb, px, _bombBtnCenter, BombBtnRadius, InsideSlug ? "CANNON" : "BOMB", new Color(225, 168, 38), BombPressedVisual);

        if (ShowSlugButton)
            DrawActionButton(sb, px, _slugBtnCenter, SlugBtnRadius, InsideSlug ? "EJECT" : "SLUG!", new Color(65, 195, 115), SlugPressedVisual);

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

    public void Dispose() => _circleTex?.Dispose();
}
