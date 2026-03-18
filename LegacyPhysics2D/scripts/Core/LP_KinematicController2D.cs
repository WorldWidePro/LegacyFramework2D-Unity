using System.Collections.Generic;
using UnityEngine;

public static class LP_KinematicController2D
{
    // Reused list to avoid GC in inner loop (local to method scope)
    private static readonly List<LegacyCollider2D> _candidates = new List<LegacyCollider2D>(32);

    public static void Move(LegacyPhysicsWorld world, LegacyBody2D body, Vector2 desiredDelta)
    {
        if (body.bodyType == LegacyBodyType.Static || body.Collider == null)
            return;

        Vector2 startPos = body.transform.position;
        Vector2 motion = desiredDelta;
        Vector2 currentPos = startPos;
        Vector2 groundNormal = Vector2.up;
        bool grounded = false;

        // PRE-PASS: resolve initial penetrations (e.g., player starting inside ground)
        {
            var moverAABB = LP_AABB.FromCenter((Vector2)currentPos + body.Collider.offset, body.Collider.size);
            world.Broadphase.Query(moverAABB, _candidates);
#if UNITY_EDITOR
            world.IncrementCandidateCount(_candidates.Count);
#endif
            float bestMTVMag = float.MaxValue;
            Vector2 bestMTV = Vector2.zero;
            for (int i = 0; i < _candidates.Count; i++)
            {
                var c = _candidates[i];
                if (c == null || c == body.Collider) continue;
                if (!world.LayerCollides(body.Collider.layer, c.layer)) continue;
                if (c.isTrigger) continue;

                var target = c.WorldAABB;
                if (!moverAABB.Overlaps(target)) continue;

                // Compute 2D AABB MTV
                float overlapX1 = moverAABB.max.x - target.min.x;
                float overlapX2 = target.max.x - moverAABB.min.x;
                float overlapY1 = moverAABB.max.y - target.min.y;
                float overlapY2 = target.max.y - moverAABB.min.y;

                float overlapX = Mathf.Min(overlapX1, overlapX2);
                float overlapY = Mathf.Min(overlapY1, overlapY2);

                Vector2 mtv;
                if (overlapX < overlapY)
                {
                    // Resolve horizontally: push left or right based on centers
                    float dir = (moverAABB.Center.x < target.Center.x) ? -1f : 1f;
                    mtv = new Vector2(overlapX * dir + Mathf.Sign(dir) * world.skinWidth, 0f);
                }
                else
                {
                    // Resolve vertically: push up or down based on centers
                    float dir = (moverAABB.Center.y < target.Center.y) ? -1f : 1f;
                    mtv = new Vector2(0f, overlapY * dir + Mathf.Sign(dir) * world.skinWidth);
                }

                float mag = mtv.sqrMagnitude;
                if (mag < bestMTVMag)
                {
                    bestMTVMag = mag;
                    bestMTV = mtv;
                }
            }

            if (bestMTVMag < float.MaxValue)
            {
                currentPos += bestMTV;
                moverAABB = LP_AABB.FromCenter((Vector2)currentPos + body.Collider.offset, body.Collider.size);
                // If we pushed up, consider grounded
                if (bestMTV.y > 0.0f) { grounded = true; groundNormal = Vector2.up; }
            }
        }

        for (int iter = 0; iter < world.maxSolverIterations && motion.sqrMagnitude > 1e-12f; iter++)
        {
            var moverAABB = LP_AABB.FromCenter((Vector2)currentPos + body.Collider.offset, body.Collider.size);
            var goalAABB  = LP_AABB.FromCenter((Vector2)(currentPos + motion) + body.Collider.offset, body.Collider.size);

            var queryAABB = new LP_AABB
            {
                min = new Vector2(Mathf.Min(moverAABB.min.x, goalAABB.min.x), Mathf.Min(moverAABB.min.y, goalAABB.min.y)),
                max = new Vector2(Mathf.Max(moverAABB.max.x, goalAABB.max.x), Mathf.Max(moverAABB.max.y, goalAABB.max.y))
            };

            world.Broadphase.Query(queryAABB, _candidates);
#if UNITY_EDITOR
            world.IncrementCandidateCount(_candidates.Count);
#endif
            float bestTOI = 1f;
            Vector2 bestNormal = Vector2.zero;
            LegacyCollider2D bestCollider = null;

            for (int i = 0; i < _candidates.Count; i++)
            {
                var c = _candidates[i];
                if (c == null || c == body.Collider) continue;
                if (!world.LayerCollides(body.Collider.layer, c.layer)) continue;
                if (c.isTrigger) continue;

                var targetAABB = c.WorldAABB;

                if (LP_SweptAABB.Cast(moverAABB, motion, targetAABB, out float toi, out Vector2 n))
                {
#if UNITY_EDITOR
                    world.IncrementTOISample(toi, true);
#endif
                    if (toi < bestTOI)
                    {
                        bestTOI = toi;
                        bestNormal = n;
                        bestCollider = c;
                    }
                }
                else
                {
                    // If already overlapping due to numerical issues, treat as immediate contact
                    if (moverAABB.Overlaps(targetAABB))
                    {
                        bestTOI = 0f;
                        bestNormal = Vector2.up;
                        bestCollider = c;
                    }
                }
            }

            if (bestCollider == null)
            {
                currentPos += motion;
                motion = Vector2.zero;
                break;
            }

            // Move to exact contact, then back off by skin along contact normal
            Vector2 moveToContact = motion * Mathf.Clamp01(bestTOI);
            currentPos += moveToContact;
            // Only back off by skin when we truly moved into the surface (avoid adding skin each horizontal tick)
            if (bestTOI > 1e-5f && bestNormal != Vector2.zero && Vector2.Dot(motion, -bestNormal) > 0f)
                currentPos += bestNormal * world.skinWidth; // push away from surface

            // Remaining motion to slide along the plane
            Vector2 remainingMotion = motion * (1f - bestTOI);

            // Treat gentle slopes as ground
            if (Vector2.Angle(bestNormal, Vector2.up) <= world.slopeLimitDeg)
            {
                grounded = true;
                groundNormal = bestNormal;
            }

            Vector2 slide = Vector2.zero;
            if (remainingMotion.sqrMagnitude > 1e-12f)
            {
                slide = remainingMotion - Vector2.Dot(remainingMotion, bestNormal) * bestNormal;

                if (grounded && body.material != null)
                {
                    slide *= Mathf.Clamp01(1f - body.material.friction);
                }
            }

            // If grounded, do not allow any vertical component in slide (prevents tiny up/down jitter).
            if (grounded) slide.y = 0f;

            // If grounded and the projected slide is extremely small, zero it out to avoid micro-crawling.
            if (grounded && Mathf.Abs(slide.x) < 0.001f) slide.x = 0f;

            motion = slide;

            if (motion.sqrMagnitude < 1e-8f)
            {
                motion = Vector2.zero;
                break;
            }
        }

        // Ground snap: if descending and very close to ground after motion, snap to it
        if (!grounded && body.velocity.y <= 0f)
        {
            const float snapDist = 0.1f;
            var aabb = LP_AABB.FromCenter((Vector2)currentPos + body.Collider.offset, body.Collider.size);
            var probe = aabb;
            probe.min.y -= snapDist;

            world.Broadphase.Query(probe, _candidates);
#if UNITY_EDITOR
            world.IncrementCandidateCount(_candidates.Count);
#endif
            float bestGap = float.MaxValue;
            for (int i = 0; i < _candidates.Count; i++)
            {
                var c = _candidates[i];
                if (c == null || c == body.Collider) continue;
                if (!world.LayerCollides(body.Collider.layer, c.layer)) continue;
                if (c.isTrigger) continue;

                var t = c.WorldAABB;

                // horizontal overlap check
                bool horizOverlap = !(aabb.max.x <= t.min.x || aabb.min.x >= t.max.x);
                if (!horizOverlap) continue;

                // consider surfaces with top just below our feet
                float gap = aabb.min.y - t.max.y;
                if (gap >= 0f && gap <= snapDist)
                {
                    if (gap < bestGap) bestGap = gap;
                }
            }

            if (bestGap != float.MaxValue)
            {
                currentPos.y -= bestGap;
                grounded = true;
                groundNormal = Vector2.up;
                if (body.velocity.y < 0f) body.velocity.y = 0f; // remove tiny downward drift
            }
        }

        // Ground stabilization: clamp Y exactly to the top of the best support surface underfoot
        if (grounded)
        {
            var aabbNow = LP_AABB.FromCenter((Vector2)currentPos + body.Collider.offset, body.Collider.size);
            float halfH = body.Collider.size.y * 0.5f;
            float supportProbe = 0.2f;

            // Probe a small region under feet to find the highest support top
            var probe = aabbNow;
            probe.min.y -= supportProbe;

            world.Broadphase.Query(probe, _candidates);
#if UNITY_EDITOR
            world.IncrementCandidateCount(_candidates.Count);
#endif
            bool foundSupport = false;
            float bestTop = -Mathf.Infinity;

            for (int i = 0; i < _candidates.Count; i++)
            {
                var c = _candidates[i];
                if (c == null || c == body.Collider) continue;
                if (!world.LayerCollides(body.Collider.layer, c.layer)) continue;
                if (c.isTrigger) continue;

                var t = c.WorldAABB;
                // Must overlap horizontally
                bool horizOverlap = !(aabbNow.max.x <= t.min.x || aabbNow.min.x >= t.max.x);
                if (!horizOverlap) continue;

                // Consider surfaces with top close to or below feet
                if (t.max.y <= aabbNow.min.y + supportProbe && t.max.y > bestTop)
                {
                    bestTop = t.max.y;
                    foundSupport = true;
                }
            }

            if (foundSupport)
            {
                // Exact Y so bottom sits on support top (no oscillation)
                float idealY = bestTop + halfH - body.Collider.offset.y;
                currentPos.y = idealY;
                // Zero tiny vertical velocity on ground
                if (body.velocity.y < 0f) body.velocity.y = 0f;
            }
        }

        body.transform.position = currentPos;
        body.Collider.RecalculateAABB();

        body.SetGrounded(grounded, groundNormal);

        if (body.linearDamping > 0f && grounded)
        {
            body.velocity = new Vector2(Mathf.Lerp(body.velocity.x, 0f, body.linearDamping), body.velocity.y);
        }

        if (grounded && body.material != null && body.material.restitution > 0f && body.velocity.y < 0f)
        {
            body.velocity.y = -body.velocity.y * body.material.restitution;
            if (Mathf.Abs(body.velocity.y) < 0.1f) body.velocity.y = 0f;
        }
        else
        {
            float dt = world.FixedDt;
            if (dt > 0f)
            {
                float newVX = (currentPos.x - startPos.x) / dt;
                body.velocity.x = newVX;
                if (grounded && body.velocity.y < 0f) body.velocity.y = 0f;
            }
            
            // Final micro-motion clamp to eliminate sub‑pixel ground creep
            if (grounded)
            {
                if (Mathf.Abs(body.velocity.x) < 0.005f) body.velocity.x = 0f;
                if (body.velocity.y < 0f) body.velocity.y = 0f;
            }
        }
    }
}