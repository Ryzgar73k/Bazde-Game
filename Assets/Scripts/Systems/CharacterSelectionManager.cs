using System;
using UnityEngine;

public enum CharacterId
{
    Ryzgar = 0,
    Berfyn = 1
}

/// <summary>
/// Seçili karakteri (Ryzgar / Berfyn) kalıcı olarak yönetir, hem oyun içi PlayerController
/// modelini hem de Ana Menü 3D vitrinini (BazdeHero_Showcase) çalışma anında kusursuz değiştirir.
/// Her iki karakterin hareket hızı, zıplama gücü, fizik ve kontrol özellikleri birebir aynıdır.
/// </summary>
public static class CharacterSelectionManager
{
    private const string PrefsKey = "Bazde_SelectedCharacter";
    private const string RyzgarResourcePath = "Characters/Ryzgar_Model";
    private const string BerfynResourcePath = "Characters/Berfyn_Model";

    private static bool hasSelectedThisSession;
    private static bool hasLoadedCharacter;
    private static CharacterId cachedCharacter = CharacterId.Ryzgar;

    public static event Action<CharacterId> OnCharacterChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        hasSelectedThisSession = false;
        hasLoadedCharacter = false;
        cachedCharacter = CharacterId.Ryzgar;
        OnCharacterChanged = null;
    }

    public static bool HasSelectedThisSession
    {
        get => hasSelectedThisSession;
        set => hasSelectedThisSession = value;
    }

    public static CharacterId SelectedCharacter
    {
        get
        {
            EnsureLoaded();
            return cachedCharacter;
        }
    }

    public static bool IsBerfynSelected => SelectedCharacter == CharacterId.Berfyn;

    public static string GetDisplayName(CharacterId id)
    {
        return id == CharacterId.Berfyn ? "Berfyn" : "Ryzgar";
    }

    public static string GetSubtitle(CharacterId id)
    {
        return id == CharacterId.Berfyn
            ? Loc.T("Güneşin Kızı")
            : Loc.T("Zagros Savaşçısı");
    }

    public static string GetPortraitResourceName(CharacterId id)
    {
        return id == CharacterId.Berfyn ? "ui_portrait_berfyn" : "ui_portrait_ryzgar";
    }

    public static string GetModelResourcePath(CharacterId id)
    {
        return id == CharacterId.Berfyn ? BerfynResourcePath : RyzgarResourcePath;
    }

    public static float GetNameplateHeadOffset(CharacterId id)
    {
        return id == CharacterId.Berfyn ? 0.34f : 0.56f;
    }

    public static void SelectCharacter(CharacterId id, bool markSessionSelected = true, bool saveNow = true)
    {
        EnsureLoaded();
        bool changed = cachedCharacter != id;
        cachedCharacter = id;

        if (markSessionSelected)
            hasSelectedThisSession = true;

        try
        {
            PlayerPrefs.SetInt(PrefsKey, (int)id);
            PlayerPrefs.Save();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[CharacterSelectionManager] PlayerPrefs yazılamadı: " + ex.Message);
        }

        if (saveNow)
            SaveManager.SetSelectedCharacter((int)id, saveNow: true);

        if (changed)
            OnCharacterChanged?.Invoke(id);
    }

    private static void EnsureLoaded()
    {
        if (hasLoadedCharacter) return;
        hasLoadedCharacter = true;

        int raw = PlayerPrefs.HasKey(PrefsKey)
            ? PlayerPrefs.GetInt(PrefsKey, 0)
            : SaveManager.Data.selectedCharacterId;

        cachedCharacter = raw == (int)CharacterId.Berfyn ? CharacterId.Berfyn : CharacterId.Ryzgar;
    }

    /// <summary>
    /// Oyun içi PlayerController üzerindeki CharacterModel görselini seçili karaktere göre ayarlar.
    /// PlayerController ve CharacterController parametrelerine dokunmaz; hız, zıplama ve fizik %100 aynı kalır.
    /// </summary>
    public static Animator ApplySelectedCharacterToPlayer(PlayerController player)
    {
        if (player == null) return null;

        CharacterId target = SelectedCharacter;
        Transform existingModel = player.transform.Find("CharacterModel");
        Animator existingAnim = existingModel != null
            ? existingModel.GetComponent<Animator>()
            : player.GetComponentInChildren<Animator>(true);

        if (existingModel == null && existingAnim != null && existingAnim.transform != player.transform)
            existingModel = existingAnim.transform;

        // Varsayılan prefab zaten Ryzgar ise ve seçili karakter Ryzgar ise değiştirme gerekmez.
        var existingTag = existingModel != null ? existingModel.GetComponent<CharacterModelMarker>() : null;
        if (existingModel != null)
        {
            CharacterId currentId = existingTag != null ? existingTag.characterId : CharacterId.Ryzgar;
            if (currentId == target)
                return existingAnim;
        }

        GameObject prefab = Resources.Load<GameObject>(GetModelResourcePath(target));
        if (prefab == null)
        {
            Debug.LogWarning($"[CharacterSelectionManager] Model prefabı bulunamadı: Resources/{GetModelResourcePath(target)}");
            return existingAnim;
        }

        Vector3 localPos = existingModel != null ? existingModel.localPosition : Vector3.zero;
        Quaternion localRot = existingModel != null ? existingModel.localRotation : Quaternion.identity;
        Vector3 localScale = existingModel != null ? existingModel.localScale : new Vector3(0.69f, 0.69f, 0.69f);
        RuntimeAnimatorController controller = existingAnim != null ? existingAnim.runtimeAnimatorController : null;

        // Eski modeli hemen parent'tan ayır ki GetComponentInChildren eski Animator'ı yakalamasın.
        if (existingModel != null)
        {
            existingModel.SetParent(null, false);
            existingModel.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(existingModel.gameObject);
        }

        GameObject newModel = UnityEngine.Object.Instantiate(prefab, player.transform);
        newModel.name = "CharacterModel";
        newModel.transform.localPosition = localPos;
        newModel.transform.localRotation = localRot;
        newModel.transform.localScale = localScale;

        var marker = newModel.GetComponent<CharacterModelMarker>() ?? newModel.AddComponent<CharacterModelMarker>();
        marker.characterId = target;

        Animator newAnim = newModel.GetComponent<Animator>() ?? newModel.GetComponentInChildren<Animator>(true);
        if (newAnim != null)
        {
            if (controller != null)
                newAnim.runtimeAnimatorController = controller;
            newAnim.applyRootMotion = false;
            newAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            newAnim.Rebind();
            newAnim.Update(0f);
        }

        player.animator = newAnim;

        var ragdoll = player.GetComponent<PlayerRagdollController>();
        if (ragdoll != null)
            ragdoll.RebindToCurrentAnimator();

        return newAnim;
    }

    /// <summary>
    /// Ana menüdeki 3D kahraman vitrinini (BazdeHero_Showcase) seçili karaktere geçirir.
    /// İsim rozeti, tıklayınca el sallama, panik ve çıkış düşüş sekansı yeni karakterde de birebir çalışır.
    /// </summary>
    public static GameObject ApplySelectedCharacterToMainMenuShowcase(CharacterId? overrideId = null, bool playWave = false)
    {
        CharacterId target = overrideId ?? SelectedCharacter;

        GameObject oldHero = GameObject.Find("BazdeHero_Showcase");
        if (oldHero == null)
        {
            var showcaseComp = UnityEngine.Object.FindAnyObjectByType<MenuHeroShowcaseAnimator>();
            if (showcaseComp != null)
                oldHero = showcaseComp.gameObject;
        }
        if (oldHero == null) return null;

        var oldMarker = oldHero.GetComponent<CharacterModelMarker>();
        CharacterId currentId = oldMarker != null ? oldMarker.characterId : CharacterId.Ryzgar;
        if (currentId == target)
        {
            if (oldMarker == null)
            {
                oldMarker = oldHero.AddComponent<CharacterModelMarker>();
                oldMarker.characterId = currentId;
            }
            MenuHeroNameplateTracker.RefreshAllTargets(oldHero, GetNameplateHeadOffset(target));
            if (playWave)
            {
                var sa = oldHero.GetComponent<MenuHeroShowcaseAnimator>();
                if (sa != null) sa.PlayWaveNow();
            }
            return oldHero;
        }

        GameObject prefab = Resources.Load<GameObject>(GetModelResourcePath(target));
        if (prefab == null)
        {
            Debug.LogWarning($"[CharacterSelectionManager] Vitrin modeli bulunamadı: Resources/{GetModelResourcePath(target)}");
            return oldHero;
        }

        var oldShowcase = oldHero.GetComponent<MenuHeroShowcaseAnimator>();
        Transform parent = oldHero.transform.parent;
        Vector3 localPos = oldHero.transform.localPosition;
        Quaternion localRot = oldShowcase != null ? oldShowcase.BaseLocalRotation : oldHero.transform.localRotation;
        Vector3 localScale = oldHero.transform.localScale;
        int siblingIndex = oldHero.transform.GetSiblingIndex();

        Animator oldAnim = oldHero.GetComponentInChildren<Animator>(true);
        RuntimeAnimatorController menuController = oldAnim != null ? oldAnim.runtimeAnimatorController : null;
        float maxYaw = oldShowcase != null ? oldShowcase.maxYaw : 12f;
        float yawSmooth = oldShowcase != null ? oldShowcase.yawSmoothTime : 0.35f;
        float greetDelay = oldShowcase != null ? oldShowcase.greetingDelay : 0.35f;
        float idleMin = oldShowcase != null ? oldShowcase.idleMinInterval : 7f;
        float idleMax = oldShowcase != null ? oldShowcase.idleMaxInterval : 11f;

        // Eski vitrin objesini isim çakışması olmaması için hemen yeniden adlandırıp yok et.
        oldHero.name = "OldShowcaseHero_Destroyed";
        oldHero.SetActive(false);
        UnityEngine.Object.Destroy(oldHero);

        GameObject newHero = UnityEngine.Object.Instantiate(prefab, parent);
        newHero.name = "BazdeHero_Showcase";
        newHero.transform.SetSiblingIndex(siblingIndex);
        newHero.transform.localPosition = localPos;
        newHero.transform.localRotation = localRot;
        newHero.transform.localScale = localScale;

        var marker = newHero.GetComponent<CharacterModelMarker>() ?? newHero.AddComponent<CharacterModelMarker>();
        marker.characterId = target;

        // Ana menü vitrininde FootIK ve RootMotionRelay gerekmez.
        var footIk = newHero.GetComponentInChildren<FootIK>(true);
        if (footIk != null) UnityEngine.Object.Destroy(footIk);
        var relay = newHero.GetComponentInChildren<RootMotionRelay>(true);
        if (relay != null) UnityEngine.Object.Destroy(relay);

        Animator newAnim = newHero.GetComponent<Animator>() ?? newHero.GetComponentInChildren<Animator>(true);
        if (newAnim != null)
        {
            if (menuController != null)
                newAnim.runtimeAnimatorController = menuController;
            newAnim.applyRootMotion = false;
            newAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            newAnim.Rebind();
            newAnim.Update(0f);
        }

        var showcase = newHero.AddComponent<MenuHeroShowcaseAnimator>();
        showcase.maxYaw = maxYaw;
        showcase.yawSmoothTime = yawSmooth;
        showcase.greetingDelay = playWave ? 0.08f : greetDelay;
        showcase.idleMinInterval = idleMin;
        showcase.idleMaxInterval = idleMax;

        TrailRewards.Dress(newAnim);
        MenuHeroNameplateTracker.RefreshAllTargets(newHero, GetNameplateHeadOffset(target));

        return newHero;
    }
}

/// <summary>
/// Instantiate edilmiş karakter modelinin hangi karaktere ait olduğunu işaretler.
/// </summary>
public class CharacterModelMarker : MonoBehaviour
{
    public CharacterId characterId = CharacterId.Ryzgar;
}
