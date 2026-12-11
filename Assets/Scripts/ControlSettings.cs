using System;
using UnityEngine;

/// <summary>Zıplama kontrol düzeni.</summary>
public enum JumpControlMode
{
    /// <summary>Tek büyük buton: kısa basış = kısa zıplama, basılı tutma = tam zıplama.</summary>
    SingleButton = 0,
    /// <summary>İki buton: küçük buton kısa, büyük buton tam zıplama (mevcut düzen).</summary>
    DualButtons = 1
}

/// <summary>Joystick yerleşim düzeni.</summary>
public enum JoystickControlMode
{
    /// <summary>Sabit joystick (mevcut düzen).</summary>
    Fixed = 0,
    /// <summary>PUBG tarzı: dokunulan nokta o dokunuşun merkezi olur.</summary>
    Dynamic = 1
}

/// <summary>Kamera takip düzeni.</summary>
public enum CameraFollowMode
{
    /// <summary>Kamera, bölüm rotasına yumuşakça hizalanır (varsayılan).</summary>
    AutoFollow = 0,
    /// <summary>Kamera yalnızca oyuncunun bakış girdisiyle döner.</summary>
    Manual = 1
}

/// <summary>
/// PlayerPrefs tabanlı kontrol düzeni ayarları (zıplama modu, joystick modu).
/// Değişiklik anında <see cref="Changed"/> olayı ile UI'ları uyarır.
/// </summary>
public static class ControlSettings
{
    private const string KeyJumpMode = "Bazde_JumpMode";
    private const string KeyJoystickMode = "Bazde_JoystickMode";
    private const string KeyCameraMode = "Bazde_CameraFollowMode";

    private static bool loaded;
    private static JumpControlMode jumpMode = JumpControlMode.DualButtons;
    private static JoystickControlMode joystickMode = JoystickControlMode.Fixed;
    private static CameraFollowMode cameraFollowMode = CameraFollowMode.AutoFollow;

    /// <summary>Herhangi bir kontrol ayarı değiştiğinde tetiklenir.</summary>
    public static event Action Changed;

    public static JumpControlMode JumpMode
    {
        get { EnsureLoaded(); return jumpMode; }
        set
        {
            EnsureLoaded();
            if (jumpMode == value) return;
            jumpMode = value;
            PlayerPrefs.SetInt(KeyJumpMode, (int)jumpMode);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static JoystickControlMode JoystickMode
    {
        get { EnsureLoaded(); return joystickMode; }
        set
        {
            EnsureLoaded();
            if (joystickMode == value) return;
            joystickMode = value;
            PlayerPrefs.SetInt(KeyJoystickMode, (int)joystickMode);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static bool UsesSingleJumpButton => JumpMode == JumpControlMode.SingleButton;
    public static bool UsesDynamicJoystick => JoystickMode == JoystickControlMode.Dynamic;

    public static CameraFollowMode CameraMode
    {
        get { EnsureLoaded(); return cameraFollowMode; }
        set
        {
            EnsureLoaded();
            if (cameraFollowMode == value) return;
            cameraFollowMode = value;
            PlayerPrefs.SetInt(KeyCameraMode, (int)cameraFollowMode);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    /// <summary>Panel/testlerde değerleri okumak için (değiştirmez).</summary>
    public static void Reload()
    {
        loaded = false;
        EnsureLoaded();
    }

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        int j = PlayerPrefs.GetInt(KeyJumpMode, (int)JumpControlMode.DualButtons);
        jumpMode = j == (int)JumpControlMode.SingleButton ? JumpControlMode.SingleButton : JumpControlMode.DualButtons;

        int k = PlayerPrefs.GetInt(KeyJoystickMode, (int)JoystickControlMode.Fixed);
        joystickMode = k == (int)JoystickControlMode.Dynamic ? JoystickControlMode.Dynamic : JoystickControlMode.Fixed;

        int c = PlayerPrefs.GetInt(KeyCameraMode, (int)CameraFollowMode.AutoFollow);
        cameraFollowMode = c == (int)CameraFollowMode.Manual ? CameraFollowMode.Manual : CameraFollowMode.AutoFollow;
    }
}
