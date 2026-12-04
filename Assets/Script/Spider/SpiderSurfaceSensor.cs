using UnityEngine;

/// <summary>
/// Kumpulan probe permukaan yang dipakai SpiderHybridController.
/// Dibuat terpisah supaya controller tidak penuh raycast dan angka hardcode.
/// </summary>
public static class SpiderSurfaceSensor
{
    private static readonly RaycastHit[] Hits = new RaycastHit[8];

    /// <summary>
    /// Mencari dinding di depan badan. Memakai 3 ray (bawah, tengah, atas)
    /// supaya tidak mudah kehilangan dinding tipis atau kena lantai.
    /// </summary>
    public static bool TryDetectWall(
        Vector3 origin,
        Vector3 direction,
        float distance,
        float fanHeight,
        LayerMask wallMask,
        float maxWallNormalY,
        float minWallHeight,
        out RaycastHit wallHit)
    {
        wallHit = default;
        if (direction.sqrMagnitude < 0.0001f) return false;

        bool found = false;
        float nearest = float.PositiveInfinity;

        // fanHeight = 0 berarti hanya 1 ray.
        for (int i = -1; i <= 1; i++)
        {
            Vector3 rayOrigin = origin + Vector3.up * (fanHeight * i);
            if (!Physics.Raycast(rayOrigin, direction, out RaycastHit hit, distance,
                    wallMask, QueryTriggerInteraction.Ignore))
                continue;

            if (hit.normal.y > maxWallNormalY) continue;
            if (hit.distance >= nearest) continue;
            if (!HasClimbableHeight(hit, wallMask, minWallHeight)) continue;

            wallHit = hit;
            nearest = hit.distance;
            found = true;
        }

        return found;
    }

    /// <summary>
    /// Menempel ke permukaan yang sedang diinjak (dipakai saat wall climb).
    /// </summary>
    public static bool TryDetectSurface(
        Vector3 origin,
        Vector3 direction,
        float distance,
        LayerMask mask,
        out RaycastHit hit)
    {
        return Physics.Raycast(origin, direction, out hit, distance, mask,
            QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// Mencari lantai di bawah badan. Hasil difilter berdasarkan kemiringan normal.
    /// </summary>
    public static bool TryDetectFloor(
        Vector3 origin,
        float radius,
        float distance,
        LayerMask groundMask,
        float minFloorNormalY,
        out RaycastHit floorHit)
    {
        floorHit = default;

        int count = Physics.SphereCastNonAlloc(
            origin, radius, Vector3.down, Hits, distance, groundMask,
            QueryTriggerInteraction.Ignore);

        bool found = false;
        float nearest = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = Hits[i];
            if (hit.normal.y < minFloorNormalY) continue;
            if (hit.distance >= nearest) continue;

            floorHit = hit;
            nearest = hit.distance;
            found = true;
        }

        return found;
    }

    /// <summary>
    /// Sweep perpindahan airborne supaya tidak menembus lantai saat jatuh cepat.
    /// </summary>
    public static bool TrySweep(
        Vector3 from,
        Vector3 delta,
        float radius,
        LayerMask mask,
        out RaycastHit hit)
    {
        hit = default;
        float distance = delta.magnitude;
        if (distance < 0.0001f) return false;

        return Physics.SphereCast(from, radius, delta / distance, out hit,
            distance, mask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// Membuat rotasi badan dari normal permukaan tanpa mengubah arah hadap
    /// kalau masih memungkinkan.
    /// </summary>
    public static Quaternion BuildRotation(
        Quaternion currentRotation,
        Vector3 normal,
        Vector3 fallbackForward)
    {
        Vector3 forward = Vector3.ProjectOnPlane(currentRotation * Vector3.forward, normal);

        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.ProjectOnPlane(fallbackForward, normal);
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.ProjectOnPlane(Vector3.forward, normal);

        return Quaternion.LookRotation(forward.normalized, normal);
    }

    /// <summary>
    /// Arah "atas" pada permukaan. Dipakai saat menempel ke dinding supaya
    /// input W terasa naik ke atas dinding.
    /// </summary>
    public static Vector3 GetSurfaceUp(Vector3 normal, Vector3 fallbackForward)
    {
        Vector3 up = Vector3.ProjectOnPlane(Vector3.up, normal);

        if (up.sqrMagnitude < 0.0001f)
            up = Vector3.ProjectOnPlane(fallbackForward, normal);
        if (up.sqrMagnitude < 0.0001f)
            up = Vector3.ProjectOnPlane(Vector3.forward, normal);

        return up.normalized;
    }

    private static bool HasClimbableHeight(
        RaycastHit wallHit,
        LayerMask wallMask,
        float minHeight)
    {
        if (minHeight <= 0f) return true;

        // Untuk mesh tidak rata (batu, tebing), ray ke atas bisa meleset.
        // Bounds collider dipakai sebagai pengecekan pertama.
        if (wallHit.collider != null &&
            wallHit.collider.bounds.max.y - wallHit.point.y >= minHeight)
            return true;

        Vector3 up = Vector3.ProjectOnPlane(Vector3.up, wallHit.normal);
        if (up.sqrMagnitude < 0.0001f) return false;

        Vector3 start = wallHit.point + wallHit.normal * 0.02f;
        return Physics.Raycast(start, up.normalized, minHeight, wallMask,
            QueryTriggerInteraction.Ignore);
    }
}
