using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 구역 안에서 같은 이름의 대상을 구분하도록 실행 시 이름을 붙인다
// - 이름이 하나뿐이면 그대로 : "1층 거실 소파"
// - 여럿이면 위치 순서로 번호 : "1층 주방 벽 3"
// - 잡을 수 있는 물건이 서로 붙어 있으면 묶음 : "1층 거실 책 묶음 2 (5권)" (같은 묶음은 이름이 같다)
public static class ZoneItemNaming
{
    // 이 거리(m) 안으로 붙어 있는 물건을 한 묶음으로 본다
    private const float GROUP_GAP = 0.02f;
    private const string BOOK_UNIT = "권";
    private const string ITEM_UNIT = "개";

    private static readonly string[] BOOK_SUFFIXES = { "책", "노트" };

    public static void Assign(List<Paintable> paintables)
    {
        foreach (List<Paintable> sameNames in GroupByBaseName(paintables).Values)
        {
            AssignSameName(sameNames);
        }
    }

    private static Dictionary<string, List<Paintable>> GroupByBaseName(List<Paintable> paintables)
    {
        Dictionary<string, List<Paintable>> byName = new();

        foreach (Paintable paintable in paintables)
        {
            if(string.IsNullOrWhiteSpace(paintable.BaseName)) continue;

            if(!byName.TryGetValue(paintable.BaseName, out List<Paintable> list))
            {
                list = new List<Paintable>();
                byName.Add(paintable.BaseName, list);
            }

            list.Add(paintable);
        }

        return byName;
    }

    private static void AssignSameName(List<Paintable> sameNames)
    {
        if(sameNames.Count == 1) return;

        // 실행할 때마다 같은 번호가 나오도록 위치로 정렬한다
        sameNames.Sort(ComparePosition);

        List<List<Paintable>> clusters = BuildClusters(sameNames);
        string baseName = sameNames[0].BaseName;
        string unit = GetUnit(baseName);

        List<Paintable> singles = new();
        int groupNumber = 0;

        foreach (List<Paintable> cluster in clusters)
        {
            if(cluster.Count == 1)
            {
                singles.Add(cluster[0]);
                continue;
            }

            groupNumber++;
            string groupLabel = $"{baseName} 묶음 {groupNumber} ({cluster.Count}{unit})";

            foreach (Paintable member in cluster)
            {
                member.SetLabel(groupLabel);
            }
        }

        if(singles.Count == 1) return;

        for(int i = 0; i < singles.Count; i++)
        {
            singles[i].SetLabel($"{baseName} {i + 1}");
        }
    }

    // 잡을 수 있는 물건끼리 Bounds 가 GROUP_GAP 안으로 닿으면 같은 묶음으로 잇는다 (정렬 순서 유지)
    private static List<List<Paintable>> BuildClusters(List<Paintable> sorted)
    {
        int count = sorted.Count;
        int[] parent = new int[count];
        Bounds?[] bounds = new Bounds?[count];

        for(int i = 0; i < count; i++)
        {
            parent[i] = i;
            bounds[i] = GetGrabbableBounds(sorted[i]);
        }

        for(int i = 0; i < count; i++)
        {
            if(bounds[i] == null) continue;

            for(int j = i + 1; j < count; j++)
            {
                if(bounds[j] == null) continue;
                if(bounds[i].Value.Intersects(bounds[j].Value)) Union(parent, i, j);
            }
        }

        Dictionary<int, List<Paintable>> byRoot = new();
        List<List<Paintable>> clusters = new();

        for(int i = 0; i < count; i++)
        {
            int root = Find(parent, i);
            if(!byRoot.TryGetValue(root, out List<Paintable> cluster))
            {
                cluster = new List<Paintable>();
                byRoot.Add(root, cluster);
                clusters.Add(cluster);
            }

            cluster.Add(sorted[i]);
        }

        return clusters;
    }

    // 잡을 수 없는 대상(벽, 바닥 등)은 묶지 않는다
    private static Bounds? GetGrabbableBounds(Paintable paintable)
    {
        if(!paintable.TryGetComponent(out XRGrabInteractable _)) return null;
        if(!paintable.TryGetComponent(out Renderer renderer)) return null;

        Bounds bounds = renderer.bounds;
        bounds.Expand(GROUP_GAP);
        return bounds;
    }

    private static int Find(int[] parent, int index)
    {
        while(parent[index] != index)
        {
            parent[index] = parent[parent[index]];
            index = parent[index];
        }

        return index;
    }

    private static void Union(int[] parent, int a, int b)
    {
        int rootA = Find(parent, a);
        int rootB = Find(parent, b);
        if(rootA == rootB) return;

        // 작은 번호를 뿌리로 둬 묶음 순서가 정렬 순서를 따르게 한다
        if(rootA < rootB) parent[rootB] = rootA;
        else parent[rootA] = rootB;
    }

    private static int ComparePosition(Paintable a, Paintable b)
    {
        Vector3 pa = a.transform.position;
        Vector3 pb = b.transform.position;

        int compare = pa.x.CompareTo(pb.x);
        if(compare != 0) return compare;

        compare = pa.z.CompareTo(pb.z);
        if(compare != 0) return compare;

        return pa.y.CompareTo(pb.y);
    }

    private static string GetUnit(string baseName)
    {
        foreach (string suffix in BOOK_SUFFIXES)
        {
            if(baseName.EndsWith(suffix)) return BOOK_UNIT;
        }

        return ITEM_UNIT;
    }
}
