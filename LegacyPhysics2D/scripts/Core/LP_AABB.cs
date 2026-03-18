using UnityEngine;

[System.Serializable]
public struct LP_AABB
{
    public Vector2 min;
    public Vector2 max;

    public Vector2 Size => max - min;
    public Vector2 Center => (min + max) * 0.5f;

    public static LP_AABB FromCenter(Vector2 c, Vector2 size)
    {
        Vector2 half = size * 0.5f;
        return new LP_AABB { min = c - half, max = c + half };
    }

    public LP_AABB Expanded(float amount)
    {
        return new LP_AABB
        {
            min = new Vector2(min.x - amount, min.y - amount),
            max = new Vector2(max.x + amount, max.y + amount)
        };
    }

    public LP_AABB ExpandBy(Vector2 extents)
    {
        return new LP_AABB { min = min - extents, max = max + extents };
    }

    public bool Overlaps(in LP_AABB other)
    {
        if (max.x < other.min.x || min.x > other.max.x) return false;
        if (max.y < other.min.y || min.y > other.max.y) return false;
        return true;
    }

    public Vector2 ClosestPoint(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, min.x, max.x), Mathf.Clamp(p.y, min.y, max.y));
    }
}