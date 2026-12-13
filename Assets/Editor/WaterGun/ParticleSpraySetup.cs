using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 1회용 도구 : 씬의 총(WashGun) 총구에 CFXR Water Sprinkler 를 붙여 청소용 파티클 분사로 쓴다. 다 쓰면 지운다.
//  - 이펙트 원형은 그대로 두고, 앞(+Z)으로 뿜는 최상위 파티클에 충돌 · ParticleSprayCleaner 를 붙인다
//  - 이전에 시험한 Splash08 은 지운다
//  - 지금 분사(WaterStream 또는 Splash08 의 ParticleSprayCleaner)를 가리키던 참조를 모두 새 분사로 바꾸고 WaterStream 은 끈다
public static class ParticleSpraySetup
{
    private const string EFFECT_PATH = "Assets/Imports/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Liquids/CFXR Water Sprinkler.prefab";
    private const string OLD_EFFECT_NAME = "Splash08";
    private const float STRENGTH_PER_HIT = 0.05f;

    [MenuItem("Tools/WaterGun/Setup Water Sprinkler (Scene)")]
    private static void Setup()
    {
        GameObject effectAsset = AssetDatabase.LoadAssetAtPath<GameObject>(EFFECT_PATH);
        if(effectAsset == null)
        {
            Debug.LogError($"[ParticleSpraySetup] 이펙트를 찾지 못했습니다 : {EFFECT_PATH}");
            return;
        }

        Undo.SetCurrentGroupName("Setup Water Sprinkler");
        int group = Undo.GetCurrentGroup();
        List<string> logs = new List<string>();

        foreach (WaterStream stream in Object.FindObjectsByType<WaterStream>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if(PrefabUtility.IsPartOfPrefabAsset(stream)) continue;

            SetupGun(stream, effectAsset, logs);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[ParticleSpraySetup] 완료 (씬 저장 필요)\n{string.Join("\n", logs)}");
    }

    private static void SetupGun(WaterStream stream, GameObject effectAsset, List<string> logs)
    {
        Transform muzzle = stream.transform.parent;
        MonoBehaviour[] sceneBehaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // 이전 시험(Splash08)의 분사를 가리키던 참조는 먼저 WaterStream 으로 모은 뒤 지운다
        Transform oldEffect = FindChild(muzzle, OLD_EFFECT_NAME);
        if(oldEffect != null)
        {
            foreach (ParticleSprayCleaner oldCleaner in oldEffect.GetComponentsInChildren<ParticleSprayCleaner>(true))
            {
                ReplaceReferences(sceneBehaviours, oldCleaner, stream);
            }

            Undo.DestroyObjectImmediate(oldEffect.gameObject);
            logs.Add($"{OLD_EFFECT_NAME} 삭제");
        }

        Transform effect = FindChild(muzzle, effectAsset.name);
        if(effect == null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(effectAsset, muzzle);
            Undo.RegisterCreatedObjectUndo(instance, "Setup Water Sprinkler");
            effect = instance.transform;
        }

        // 최상위 파티클이 +Z(앞)로 뿜으므로 물줄기와 같은 자리 · 방향에 둔다
        Undo.RecordObject(effect, "Setup Water Sprinkler");
        effect.SetLocalPositionAndRotation(stream.transform.localPosition, stream.transform.localRotation);

        // 총에서 켜고 끄므로 자동 재생 · 자동 삭제만 끈다
        foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            Undo.RecordObject(system, "Setup Water Sprinkler");
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.None;
        }

        // CFXR 이펙트는 재생이 끝나면 스스로 지워지도록(Destroy) 되어 있어, 트리거를 놓는 순간 사라지지 않게 끈다
        foreach (MonoBehaviour behaviour in effect.GetComponentsInChildren<MonoBehaviour>(true))
        {
            SerializedObject serialized = new SerializedObject(behaviour);
            SerializedProperty clearBehavior = serialized.FindProperty("clearBehavior");
            if(clearBehavior == null) continue;

            clearBehavior.enumValueIndex = 0;
            serialized.ApplyModifiedProperties();
        }

        // 청소는 앞으로 뿜는 최상위 파티클만 : 부딪힘 알림을 켠다
        ParticleSystem spray = effect.GetComponent<ParticleSystem>();
        ParticleSystem.CollisionModule collision = spray.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.quality = ParticleSystemCollisionQuality.High;
        collision.collidesWith = GetHitLayers(stream);
        collision.sendCollisionMessages = true;
        collision.lifetimeLoss = 1f;

        ParticleSprayCleaner cleaner = effect.GetComponent<ParticleSprayCleaner>();
        if(cleaner == null) cleaner = Undo.AddComponent<ParticleSprayCleaner>(effect.gameObject);
        SerializedObject cleanerSerialized = new SerializedObject(cleaner);
        cleanerSerialized.FindProperty("_strengthPerHit").floatValue = STRENGTH_PER_HIT;
        cleanerSerialized.FindProperty("_effectRoot").objectReferenceValue = effect;
        cleanerSerialized.ApplyModifiedProperties();

        int count = ReplaceReferences(sceneBehaviours, stream, cleaner);
        Undo.RecordObject(stream.gameObject, "Setup Water Sprinkler");
        stream.gameObject.SetActive(false);

        logs.Add($"{stream.transform.root.name} : {effect.name} 연결, 참조 교체 {count}개, WaterStream 비활성화");
    }

    private static LayerMask GetHitLayers(WaterStream stream)
    {
        SerializedProperty property = new SerializedObject(stream).FindProperty("_hitLayers");
        return property != null ? property.intValue : ~0;
    }

    private static int ReplaceReferences(IEnumerable<MonoBehaviour> behaviours, Object from, Object to)
    {
        int count = 0;

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if(behaviour == null || behaviour == from || behaviour == to) continue;

            SerializedObject serialized = new SerializedObject(behaviour);
            SerializedProperty property = serialized.GetIterator();
            bool changed = false;

            while (property.Next(true))
            {
                if(property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue != from) continue;

                property.objectReferenceValue = to;
                changed = true;
                count++;
            }

            if(changed) serialized.ApplyModifiedProperties();
        }

        return count;
    }

    private static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if(child.name == name) return child;
        }

        return null;
    }
}
