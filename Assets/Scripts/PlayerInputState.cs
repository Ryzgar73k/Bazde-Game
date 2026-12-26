using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Klavye/gamepad ve mobil ekran kontrollerini tek bir yerde birleştirir.
/// Mobil UI (MobileControlsUI) bu sınıfa değer yazar, PlayerController buradan okur.
/// </summary>
public static class PlayerInputState
{
    // Mobil UI tarafından yazılır
    public static Vector2 TouchMove;
    public static Vector2 TouchLookDelta; // bu karedeki piksel değişimi
    public static bool TouchLookHeld;
    public static bool TouchRun;          // koşma butonu basılı mı (toggle değil, basılı tutma)
    public static bool TouchJumpPressed;  // bu karede zıplama basıldı
    public static bool TouchJumpHeld;     // zıplama butonu basılı tutuluyor mu
    public static bool LastJumpWasSmall;  // son zıplama küçük yıldız-toplama butonundan mı geldi?
    public static bool LastJumpFromTouch; // son zıplama dokunmatik butondan mı geldi?

    // Pause / Victory gibi durumlarda tüm oyun girdilerini tek noktadan keser.
    public static bool InputBlocked;

    // Tutorial aşamalı kontrol kilitleri (varsayılan hepsi açık; Tutorial dışına asla sızmaz).
    public static bool TutorialAllowMove = true;
    public static bool TutorialAllowLook = true;
    public static bool TutorialAllowJump = true;

    public static void ResetTutorialLocks()
    {
        TutorialAllowMove = true;
        TutorialAllowLook = true;
        TutorialAllowJump = true;
    }

    // SaveManager'daki kamera hassasiyeti (0.4x - 2.0x). Varsayılan 1 = mevcut hissiyat.
    public static float LookSensitivity = 1f;

    public static bool IsTouchMoveActive => TouchMove.sqrMagnitude > 0.001f;

    public static bool IsAnalogStickMove
    {
        get
        {
            if (IsTouchMoveActive) return true;
            var gp = Gamepad.current;
            return gp != null && gp.leftStick.ReadValue().sqrMagnitude > 0.01f;
        }
    }

    public static float MoveMagnitude => Move.magnitude;

    public static Vector2 Move
    {
        get
        {
            if (InputBlocked || !TutorialAllowMove) return Vector2.zero;

            Vector2 v = TouchMove;
            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                float y = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                v += new Vector2(x, y);
            }
            var gp = Gamepad.current;
            if (gp != null) v += gp.leftStick.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
        }
    }

    public static Vector2 Look => PeekOrConsumeLook(consumeTouch: false);

    public static Vector2 ConsumeLook() => PeekOrConsumeLook(consumeTouch: true);

    static Vector2 PeekOrConsumeLook(bool consumeTouch)
    {
        if (InputBlocked || !TutorialAllowLook)
        {
            if (consumeTouch) TouchLookDelta = Vector2.zero;
            return Vector2.zero;
        }

        float dpiScale = 1080f / Mathf.Max(360f, Screen.height);
        Vector2 v = new Vector2(
            TouchLookDelta.x * (0.135f * dpiScale),
            TouchLookDelta.y * (0.105f * dpiScale));
        if (consumeTouch) TouchLookDelta = Vector2.zero;
        if (!Application.isMobilePlatform)
        {
            var mouse = Mouse.current;
            // PC Editöründe doğrudan fare hareketiyle bakış (herhangi bir tuşa basmadan serbest dönüş)
            if (mouse != null && !TouchLookHeld && (Cursor.lockState == CursorLockMode.Locked || mouse.rightButton.isPressed))
                v += Vector2.ClampMagnitude(mouse.delta.ReadValue(),130f)*.15f;
        }
        var gp = Gamepad.current;
        if (gp != null) v += gp.rightStick.ReadValue() * 150f * Time.deltaTime;
        return v * Mathf.Clamp(LookSensitivity, 0.05f, 4f);
    }

    public static bool Run
    {
        get
        {
            if (InputBlocked) return false;
            if (TouchRun) return true;
            var kb = Keyboard.current;
            if (kb != null && kb.leftShiftKey.isPressed) return true;
            var gp = Gamepad.current;
            return gp != null && gp.leftStickButton.isPressed;
        }
    }

    public static bool JumpPressed
    {
        get
        {
            if (InputBlocked || !TutorialAllowJump) return false;
            if (TouchJumpPressed) return true;
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) { LastJumpWasSmall = false; LastJumpFromTouch = false; return true; }
            var gp = Gamepad.current;
            if (gp != null && gp.buttonSouth.wasPressedThisFrame) { LastJumpWasSmall = false; LastJumpFromTouch = false; return true; }
            return false;
        }
    }

    public static bool JumpHeld
    {
        get
        {
            if (InputBlocked || !TutorialAllowJump) return false;
            if (TouchJumpHeld) return true;
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.isPressed) return true;
            var gp = Gamepad.current;
            return gp != null && gp.buttonSouth.isPressed;
        }
    }

    /// <summary>Pause / sahne geçişi sırasında dokunmatik girdileri tamamen sıfırlar.</summary>
    public static void ResetTouchInput()
    {
        TouchMove = Vector2.zero;
        TouchLookHeld = false;
        TouchLookDelta = Vector2.zero;
        TouchRun = false;
        TouchJumpPressed = false;
        TouchJumpHeld = false;
        LastJumpWasSmall = false;
    }

    /// <summary>Kare sonunda tek seferlik girdileri temizler.</summary>
    public static void EndFrame()
    {
        TouchJumpPressed = false;
    }
}
