using System.Collections.Generic;
using UnityEngine;

public class LP_SpatialHash
{
    private readonly float _cellSize;
    private readonly Dictionary<Vector2Int, List<LegacyCollider2D>> _buckets = new Dictionary<Vector2Int, List<LegacyCollider2D>>();

    public LP_SpatialHash(float cellSize)
    {
        _cellSize = Mathf.Max(0.01f, cellSize);
    }

    public void Clear()
    {
        foreach (var kv in _buckets)
            kv.Value.Clear();
    }

    public void Insert(LegacyCollider2D col, LP_AABB aabb)
    {
        foreach (var cell in CellsForAABB(aabb))
        {
            if (!_buckets.TryGetValue(cell, out var list))
            {
                list = new List<LegacyCollider2D>(4);
                _buckets[cell] = list;
            }
            list.Add(col);
        }
    }

    public void Query(LP_AABB aabb, List<LegacyCollider2D> results)
    {
        results.Clear();
        HashSet<LegacyCollider2D> visited = null;

        foreach (var cell in CellsForAABB(aabb))
        {
            if (_buckets.TryGetValue(cell, out var list))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var c = list[i];
                    if (c == null) continue;
                    if (!c.enabled) continue;
                    if (visited == null) visited = new HashSet<LegacyCollider2D>();
                    if (visited.Add(c))
                    {
                        if (c.WorldAABB.Overlaps(aabb))
                            results.Add(c);
                    }
                }
            }
        }
    }

    private IEnumerable<Vector2Int> CellsForAABB(LP_AABB aabb)
    {
        int minX = Mathf.FloorToInt(aabb.min.x / _cellSize);
        int minY = Mathf.FloorToInt(aabb.min.y / _cellSize);
        int maxX = Mathf.FloorToInt(aabb.max.x / _cellSize);
        int maxY = Mathf.FloorToInt(aabb.max.y / _cellSize);

        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
                yield return new Vector2Int(x, y);
    }
}