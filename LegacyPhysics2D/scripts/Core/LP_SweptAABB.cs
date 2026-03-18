using UnityEngine;

public static class LP_SweptAABB
{
    // Swept AABB ray vs expanded target (Minkowski sum approach)
    public static bool Cast(in LP_AABB mover, in Vector2 vel, in LP_AABB target, out float toi, out Vector2 normal)
    {
        toi = 1f;
        normal = Vector2.zero;

        Vector2 moverHalf = mover.Size * 0.5f;
        LP_AABB expanded = target.ExpandBy(moverHalf);

        Vector2 origin = mover.Center;
        Vector2 dir = vel;
        if (Mathf.Abs(dir.x) < 1e-8f && Mathf.Abs(dir.y) < 1e-8f)
        {
            return false;
        }

        float tmin = 0f;
        float tmax = 1f;

        // X slab
        if (Mathf.Abs(dir.x) < 1e-8f)
        {
            if (origin.x < expanded.min.x || origin.x > expanded.max.x) return false;
        }
        else
        {
            float inv = 1f / dir.x;
            float t1 = (expanded.min.x - origin.x) * inv;
            float t2 = (expanded.max.x - origin.x) * inv;
            if (t1 > t2) { var tmp = t1; t1 = t2; t2 = tmp; }
            tmin = Mathf.Max(tmin, t1);
            tmax = Mathf.Min(tmax, t2);
            if (tmin > tmax) return false;
        }

        // Y slab
        if (Mathf.Abs(dir.y) < 1e-8f)
        {
            if (origin.y < expanded.min.y || origin.y > expanded.max.y) return false;
        }
        else
        {
            float inv = 1f / dir.y;
            float t1 = (expanded.min.y - origin.y) * inv;
            float t2 = (expanded.max.y - origin.y) * inv;
            if (t1 > t2) { var tmp = t1; t1 = t2; t2 = tmp; }
            tmin = Mathf.Max(tmin, t1);
            tmax = Mathf.Min(tmax, t2);
            if (tmin > tmax) return false;
        }

        toi = Mathf.Clamp01(tmin);

        // Determine approximate contact normal from hitpoint vs expanded AABB face
        Vector2 hitPoint = origin + dir * toi;
        float leftDist = Mathf.Abs(hitPoint.x - expanded.min.x);
        float rightDist = Mathf.Abs(hitPoint.x - expanded.max.x);
        float bottomDist = Mathf.Abs(hitPoint.y - expanded.min.y);
        float topDist = Mathf.Abs(hitPoint.y - expanded.max.y);

        float md = Mathf.Min(Mathf.Min(leftDist, rightDist), Mathf.Min(bottomDist, topDist));
        if (Mathf.Approximately(md, leftDist)) normal = Vector2.left;
        else if (Mathf.Approximately(md, rightDist)) normal = Vector2.right;
        else if (Mathf.Approximately(md, bottomDist)) normal = Vector2.down;
        else normal = Vector2.up;

        return true;
    }
}