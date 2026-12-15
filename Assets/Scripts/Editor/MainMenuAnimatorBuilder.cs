using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Ana menü 3D kahramanı (BazdeHero) için AnimatorController üretir/günceller.
/// Assets/Animations/Menu altındaki .anim ve .fbx kliplerini tarar, Humanoid
/// import ayarını garanti eder, loop ayarlarını yazar ve Idle + Wave/Celebrate/
/// LookAround state'lerini trigger geçişleriyle kurar.
/// Not: [MenuItem] yoktur; bu sınıf başka bir builder/otomasyon tarafından çağrılır.
/// </summary>
public static class MainMenuAnimatorBuilder
{
    private const string MenuFolder = "Assets/Animations/Menu";
    private const string ControllerPath = MenuFolder + "/MainMenuAnimatorController.controller";
    private const string IdleFallbackFbx = "Assets/Animations/Anim_Idle.fbx";

    private const float IdleToStateDuration = 0.2f;
    private const float StateToIdleDuration = 0.25f;
    private const float StateToIdleExitTime = 0.88f;

    private struct ClipEntry
    {
        public AnimationClip Clip;
        public string AssetPath;
        public string ClipName;
        public string FileName;
    }

    private struct LoopRequest
    {
        public ClipEntry Entry;
        public bool Loop;
    }

    // ---------------------------------------------------------------------
    // Public API
    // ---------------------------------------------------------------------

    public static RuntimeAnimatorController BuildOrUpdateMenuAnimator()
    {
        EnsureFolder(MenuFolder);

        // 1) Klasördeki tüm modeller Humanoid olmalı (reimport gerekirse yapılır).
        foreach (string fbxPath in FindModelPaths(MenuFolder))
            EnsureHumanoid(fbxPath);

        // 2) Klipleri topla ve anahtar kelimelerle eşleştir.
        List<ClipEntry> clips = CollectClips(MenuFolder);
        ResolveClips(clips, out ClipEntry? idle, out ClipEntry? wave, out ClipEntry? celebrate, out ClipEntry? lookAround, out ClipEntry? sad);
        if (idle == null)
            idle = LoadIdleFallback();

        // 3) Loop ayarlarını uygula (fbx reimport'u klip referanslarını geçersiz kılar).
        var loopRequests = new List<LoopRequest>();
        if (idle.HasValue) loopRequests.Add(new LoopRequest { Entry = idle.Value, Loop = true });
        if (wave.HasValue) loopRequests.Add(new LoopRequest { Entry = wave.Value, Loop = false });
        if (celebrate.HasValue) loopRequests.Add(new LoopRequest { Entry = celebrate.Value, Loop = false });
        if (lookAround.HasValue) loopRequests.Add(new LoopRequest { Entry = lookAround.Value, Loop = false });
        if (sad.HasValue) loopRequests.Add(new LoopRequest { Entry = sad.Value, Loop = true });
        ApplyLoopSettings(loopRequests);

        // 4) Reimport sonrası taze referanslarla yeniden çöz.
        clips = CollectClips(MenuFolder);
        ResolveClips(clips, out idle, out wave, out celebrate, out lookAround, out sad);
        if (idle == null)
            idle = LoadIdleFallback();

        // 5) Controller'ı kur / temizleyip yeniden inşa et (asset GUID'i korunur,
        //    böylece sahnedeki referanslar kırılmaz).
        AnimatorController controller = GetOrCreateController();
        AnimatorStateMachine stateMachine = GetBaseStateMachine(controller);

        AnimatorState idleState = null;
        if (idle.HasValue && idle.Value.Clip != null)
        {
            idleState = stateMachine.AddState("Idle");
            idleState.motion = idle.Value.Clip;
            stateMachine.defaultState = idleState;
        }
        else
        {
            Debug.LogError("[MainMenuAnimatorBuilder] Idle klibi bulunamadı! " +
                           MenuFolder + " içine bir 'idle' klibi koy veya " + IdleFallbackFbx + " dosyasını ekle.");
        }

        AnimatorState waveState = AddOptionalState(controller, stateMachine, idleState, "Wave", wave, "Wave");
        AnimatorState celebrateState = AddOptionalState(controller, stateMachine, idleState, "Celebrate", celebrate, "Celebrate");
        AnimatorState lookState = AddOptionalState(controller, stateMachine, idleState, "LookAround", lookAround, "LookAround");
        AddSadState(controller, stateMachine, idleState, sad, waveState, celebrateState, lookState);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        LogResult(idle, wave, celebrate, lookAround, sad);
        return controller;
    }

    // ---------------------------------------------------------------------
    // Klasör / import yardımcıları
    // ---------------------------------------------------------------------

    private static void EnsureFolder(string folder)
    {
        if (string.IsNullOrEmpty(folder)) return;
        if (AssetDatabase.IsValidFolder(folder)) return;

        string parent = Path.GetDirectoryName(folder);
        string leaf = Path.GetFileName(folder);
        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf)) return;

        parent = parent.Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static List<string> FindModelPaths(string folder)
    {
        var result = new List<string>();
        if (!AssetDatabase.IsValidFolder(folder)) return result;

        foreach (string guid in AssetDatabase.FindAssets("t:Object", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;
            if (!string.Equals(Path.GetExtension(path), ".fbx", StringComparison.OrdinalIgnoreCase)) continue;
            result.Add(path);
        }
        return result;
    }

    private static void EnsureHumanoid(string fbxPath)
    {
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return;
        if (importer.animationType == ModelImporterAnimationType.Human) return;

        importer.animationType = ModelImporterAnimationType.Human;
        importer.SaveAndReimport();
        Debug.Log("[MainMenuAnimatorBuilder] Humanoid import ayarı uygulandı: " + fbxPath);
    }

    // ---------------------------------------------------------------------
    // Klip toplama / eşleştirme
    // ---------------------------------------------------------------------

    private static List<ClipEntry> CollectClips(string folder)
    {
        var result = new List<ClipEntry>();
        if (!AssetDatabase.IsValidFolder(folder)) return result;

        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string guid in AssetDatabase.FindAssets("t:Object", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;
            if (!seenPaths.Add(path)) continue;
            if (path.IndexOf("__preview__", StringComparison.OrdinalIgnoreCase) >= 0) continue;

            string ext = Path.GetExtension(path);

            if (string.Equals(ext, ".anim", StringComparison.OrdinalIgnoreCase))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip != null)
                    result.Add(MakeEntry(clip, path));
            }
            else if (string.Equals(ext, ".fbx", StringComparison.OrdinalIgnoreCase))
            {
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    var clip = asset as AnimationClip;
                    if (clip == null) continue;
                    if (clip.name.IndexOf("__preview__", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    result.Add(MakeEntry(clip, path));
                }
            }
        }

        return result;
    }

    private static ClipEntry MakeEntry(AnimationClip clip, string assetPath)
    {
        return new ClipEntry
        {
            Clip = clip,
            AssetPath = assetPath,
            ClipName = clip != null ? clip.name : string.Empty,
            FileName = Path.GetFileNameWithoutExtension(assetPath)
        };
    }

    private static void ResolveClips(
        List<ClipEntry> clips,
        out ClipEntry? idle,
        out ClipEntry? wave,
        out ClipEntry? celebrate,
        out ClipEntry? lookAround,
        out ClipEntry? sad)
    {
        sad = FindFirst(clips, null, "sad", "defeat", "cry");
        idle = FindFirst(clips, new[] { "sad", "defeat", "cry" }, "idle");
        wave = FindFirst(clips, null, "wave", "greet", "salute");
        celebrate = FindFirst(clips, null, "celebrate", "victory", "cheer", "happy", "dance");
        lookAround = FindFirst(clips, null, "look", "stretch", "bored", "warm");
    }

    private static ClipEntry? FindFirst(List<ClipEntry> clips, string[] excludeKeywords, params string[] keywords)
    {
        if (clips == null || keywords == null || keywords.Length == 0) return null;

        foreach (ClipEntry entry in clips)
        {
            if (excludeKeywords != null && MatchesAny(entry, excludeKeywords))
                continue;

            if (MatchesAny(entry, keywords))
                return entry;
        }
        return null;
    }

    private static bool MatchesAny(ClipEntry entry, string[] keywords)
    {
        foreach (string keyword in keywords)
        {
            if (string.IsNullOrEmpty(keyword)) continue;

            if (!string.IsNullOrEmpty(entry.ClipName) &&
                entry.ClipName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (!string.IsNullOrEmpty(entry.FileName) &&
                entry.FileName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    private static ClipEntry? LoadIdleFallback()
    {
        if (!File.Exists(IdleFallbackFbx)) return null;

        // Retargeting için fallback modelin de Humanoid olması gerekir.
        EnsureHumanoid(IdleFallbackFbx);

        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(IdleFallbackFbx))
        {
            var clip = asset as AnimationClip;
            if (clip == null) continue;
            if (clip.name.IndexOf("__preview__", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            return MakeEntry(clip, IdleFallbackFbx);
        }
        return null;
    }

    // ---------------------------------------------------------------------
    // Loop ayarları
    // ---------------------------------------------------------------------

    private static void ApplyLoopSettings(List<LoopRequest> requests)
    {
        if (requests == null || requests.Count == 0) return;

        // 1) Tekil .anim dosyaları: SerializedObject üzerinden m_LoopTime.
        foreach (LoopRequest request in requests)
        {
            if (!string.Equals(Path.GetExtension(request.Entry.AssetPath), ".anim", StringComparison.OrdinalIgnoreCase))
                continue;
            SetStandaloneClipLoop(request.Entry.Clip, request.Loop);
        }

        // 2) .fbx içindeki klipler: ModelImporterClipAnimation üzerinden, dosya başına tek reimport.
        var byAssetPath = new Dictionary<string, List<LoopRequest>>(StringComparer.OrdinalIgnoreCase);
        foreach (LoopRequest request in requests)
        {
            if (!string.Equals(Path.GetExtension(request.Entry.AssetPath), ".fbx", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!byAssetPath.TryGetValue(request.Entry.AssetPath, out List<LoopRequest> list))
            {
                list = new List<LoopRequest>();
                byAssetPath[request.Entry.AssetPath] = list;
            }
            list.Add(request);
        }

        foreach (KeyValuePair<string, List<LoopRequest>> pair in byAssetPath)
        {
            var importer = AssetImporter.GetAtPath(pair.Key) as ModelImporter;
            if (importer == null) continue;

            ModelImporterClipAnimation[] clipAnimations = importer.clipAnimations;
            if (clipAnimations == null || clipAnimations.Length == 0)
                clipAnimations = importer.defaultClipAnimations;
            if (clipAnimations == null || clipAnimations.Length == 0) continue;

            bool changed = false;
            foreach (LoopRequest request in pair.Value)
            {
                for (int i = 0; i < clipAnimations.Length; i++)
                {
                    if (!string.Equals(clipAnimations[i].name, request.Entry.ClipName, StringComparison.Ordinal))
                        continue;
                    if (clipAnimations[i].loopTime == request.Loop) continue;

                    clipAnimations[i].loopTime = request.Loop;
                    changed = true;
                }
            }

            if (!changed) continue;

            importer.clipAnimations = clipAnimations;
            importer.SaveAndReimport();
            Debug.Log("[MainMenuAnimatorBuilder] Loop ayarları güncellendi: " + pair.Key);
        }
    }

    private static void SetStandaloneClipLoop(AnimationClip clip, bool loop)
    {
        if (clip == null) return;

        var serialized = new SerializedObject(clip);
        SerializedProperty settings = serialized.FindProperty("m_AnimationClipSettings");
        if (settings == null) return;

        SerializedProperty loopProperty = settings.FindPropertyRelative("m_LoopTime");
        if (loopProperty == null) return;
        if (loopProperty.boolValue == loop) return;

        loopProperty.boolValue = loop;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(clip);
    }

    // ---------------------------------------------------------------------
    // AnimatorController kurulumu
    // ---------------------------------------------------------------------

    private static AnimatorController GetOrCreateController()
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (existing != null)
        {
            ClearController(existing);
            return existing;
        }

        AnimatorController created = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        if (created == null)
            Debug.LogError("[MainMenuAnimatorBuilder] AnimatorController oluşturulamadı: " + ControllerPath);

        return created;
    }

    private static AnimatorStateMachine GetBaseStateMachine(AnimatorController controller)
    {
        if (controller.layers.Length == 0)
            controller.AddLayer("Base Layer");

        AnimatorControllerLayer[] layers = controller.layers;
        AnimatorStateMachine stateMachine = layers[0].stateMachine;
        if (stateMachine == null)
        {
            stateMachine = new AnimatorStateMachine { name = "Base Layer" };
            layers[0].stateMachine = stateMachine;
            controller.layers = layers;
        }
        return stateMachine;
    }


    private static void ClearController(AnimatorController controller)
    {
        for (int i = controller.parameters.Length - 1; i >= 0; i--)
            controller.RemoveParameter(i);

        AnimatorStateMachine sm = GetBaseStateMachine(controller);
        foreach (ChildAnimatorState s in sm.states)
            sm.RemoveState(s.state);
    }

    private static AnimatorState AddOptionalState(
        AnimatorController controller,
        AnimatorStateMachine sm,
        AnimatorState idleState,
        string stateName,
        ClipEntry? entry,
        string triggerName)
    {
        if (!entry.HasValue || entry.Value.Clip == null) return null;

        controller.AddParameter(triggerName, AnimatorControllerParameterType.Trigger);
        AnimatorState state = sm.AddState(stateName);
        state.motion = entry.Value.Clip;

        if (idleState != null)
        {
            AnimatorStateTransition toState = idleState.AddTransition(state);
            toState.hasExitTime = false;
            toState.duration = IdleToStateDuration;
            toState.AddCondition(AnimatorConditionMode.If, 0f, triggerName);

            AnimatorStateTransition toIdle = state.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = StateToIdleExitTime;
            toIdle.duration = StateToIdleDuration;
        }

        return state;
    }

    private static void AddSadState(
        AnimatorController controller,
        AnimatorStateMachine sm,
        AnimatorState idleState,
        ClipEntry? entry,
        params AnimatorState[] interruptibleStates)
    {
        if (!entry.HasValue || entry.Value.Clip == null) return;

        controller.AddParameter("IsSad", AnimatorControllerParameterType.Bool);
        AnimatorState sadState = sm.AddState("Sad");
        sadState.motion = entry.Value.Clip;

        if (idleState != null)
        {
            AnimatorStateTransition idleToSad = idleState.AddTransition(sadState);
            idleToSad.hasExitTime = false;
            idleToSad.duration = 0.22f;
            idleToSad.AddCondition(AnimatorConditionMode.If, 0f, "IsSad");

            AnimatorStateTransition sadToIdle = sadState.AddTransition(idleState);
            sadToIdle.hasExitTime = false;
            sadToIdle.duration = 0.25f;
            sadToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSad");
        }

        if (interruptibleStates != null)
        {
            foreach (AnimatorState other in interruptibleStates)
            {
                if (other == null) continue;
                AnimatorStateTransition toSad = other.AddTransition(sadState);
                toSad.hasExitTime = false;
                toSad.duration = 0.18f;
                toSad.AddCondition(AnimatorConditionMode.If, 0f, "IsSad");
            }
        }
    }

    private static void LogResult(ClipEntry? idle, ClipEntry? wave, ClipEntry? celebrate, ClipEntry? lookAround, ClipEntry? sad)
    {
        string Format(string label, ClipEntry? e) => e.HasValue ? label + "=" + e.Value.FileName : label + "=(eksik)";
        Debug.Log("[MainMenuAnimatorBuilder] Controller hazir: " +
            Format("Idle", idle) + ", " +
            Format("Wave", wave) + ", " +
            Format("Celebrate", celebrate) + ", " +
            Format("LookAround", lookAround) + ", " +
            Format("Sad", sad));
    }
}
