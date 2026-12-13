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

/// <summary>
/// PlayerPrefs tabanlı kontrol düzeni ayarları (zıplama modu, joystick modu).
/// Değişiklik anında <see cref="OnSettingsChanged"/> olayı ile UI'ları uyarır.
/// </summary>
public static class ControlSettings
{
    private const string KeyJumpMode = "Bazde_JumpMode";
    private const string KeyAutoCamera = "Bazde_AutoCamera";
    private static bool autoCamera;

    public static bool AutoCamera
    {
        get { EnsureLoaded(); return autoCamera; }
        set
        {
            EnsureLoaded();
            if (autoCamera == value) return;
            autoCamera = value;
            PlayerPrefs.SetInt(KeyAutoCamera, value ? 1 : 0);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }
    }

    private const string KeyJoystickMode = "Bazde_JoystickMode";

    private static bool loaded;
    private static JumpControlMode jumpMode = JumpControlMode.DualButtons;
    private static JoystickControlMode joystickMode = JoystickControlMode.Fixed;

    /// <summary>
    /// Herhangi bir kontrol ayarı değiştiğinde ANINDA (timeScale'den bağımsız) tetiklenir.
    /// Abone UI'lar düzeni aynı karede uygular; böylece Pause (timeScale = 0) sırasında da geçerlidir.
    /// </summary>
    public static event Action OnSettingsChanged;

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
            OnSettingsChanged?.Invoke();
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
            OnSettingsChanged?.Invoke();
        }
    }

    public static bool UsesSingleJumpButton => JumpMode == JumpControlMode.SingleButton;
    public static bool UsesDynamicJoystick => JoystickMode == JoystickControlMode.Dynamic;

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
        autoCamera = PlayerPrefs.GetInt(KeyAutoCamera, 1) != 0;

        int j = PlayerPrefs.GetInt(KeyJumpMode, (int)JumpControlMode.DualButtons);
        jumpMode = j == (int)JumpControlMode.SingleButton ? JumpControlMode.SingleButton : JumpControlMode.DualButtons;

        int k = PlayerPrefs.GetInt(KeyJoystickMode, (int)JoystickControlMode.Fixed);
        joystickMode = k == (int)JoystickControlMode.Dynamic ? JoystickControlMode.Dynamic : JoystickControlMode.Fixed;
    }
}
