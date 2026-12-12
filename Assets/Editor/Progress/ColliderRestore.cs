using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 1회용 도구 : 씬에서 프리팹의 MeshCollider 를 지우고 BoxCollider 로 바꿨던 Paintable 을 프리팹 원래 상태(MeshCollider)로 되돌린다.
// 잡을 수 있는 물건은 움직이는 물체라 박스가 안정적이므로 건드리지 않는다. 다 쓰면 지운다
public static class ColliderRestore
{
    [MenuItem("Tools/Progress/Restore Mesh Colliders")]
    private static void Restore()
    {
        if(!EditorUtility.DisplayDialog("Restore Mesh Colliders", "씬에서 지웠던 MeshCollider 를 되돌리고, 같은 오브젝트에 추가했던 BoxCollider 를 지웁니다. (잡을 수 있는 물건 제외)", "되돌리기", "취소")) return;

        Undo.SetCurrentGroupName("Restore Mesh Colliders");
        int group = Undo.GetCurrentGroup();

        int restoredCount = 0;
        int removedBoxCount = 0;

        foreach (GameObject root in FindPaintableRoots())
        {
            foreach (RemovedComponent removed in PrefabUtility.GetRemovedComponents(root))
            {
                if(removed.assetComponent is not MeshCollider) continue;

                GameObject owner = removed.containingInstanceGameObject;
                if(owner.GetComponentInParent<XRGrabInteractable>() != null) continue;

                removed.Revert(InteractionMode.UserAction);
                restoredCount++;
                removedBoxCount += RemoveAddedBoxes(root, owner);
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[ColliderRestore] MeshCollider {restoredCount}개 복원, BoxCollider {removedBoxCount}개 제거");
    }

    private static int RemoveAddedBoxes(GameObject root, GameObject owner)
    {
        int count = 0;

        foreach (AddedComponent added in PrefabUtility.GetAddedComponents(root))
        {
            if(added.instanceComponent is not BoxCollider box || box.gameObject != owner) continue;

            added.Revert(InteractionMode.UserAction);
            count++;
        }

        return count;
    }

    private static HashSet<GameObject> FindPaintableRoots()
    {
        HashSet<GameObject> roots = new HashSet<GameObject>();

        foreach (Paintable paintable in Object.FindObjectsByType<Paintable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(paintable.gameObject);
            if(root != null) roots.Add(root);
        }

        return roots;
    }
}
