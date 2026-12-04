using System.Collections;
using UnityEngine;

public class SpiderLeg : MonoBehaviour
{
    [Header("Referensi")]
    public Transform footHome;
    public LayerMask WalkableLayer;

    [Header("Pengaturan Langkah")]
    public float stepDistance = 0.8f;
    public float stepHeight = 0.35f;
    public float stepSpeed = 9f;
    public float stepOvershoot = 0.4f;

    public bool IsStepping { get; private set; }

    public float GetHorizontalDistance()
    {
        if (footHome == null) return 0f;

        Vector3 toHome = footHome.position - transform.position;
        Vector3 surfaceDist = Vector3.ProjectOnPlane(toHome, footHome.up);
        return surfaceDist.magnitude;
    }

    // Dipanggil serentak oleh SpiderGaitManager8
    public void ExecuteStep(Vector3 moveDirection)
    {
        if (!IsStepping)
            StartCoroutine(PerformStep(moveDirection));
    }

    // Dipakai setelah transisi ground <-> wall.
    public void ForceReplant()
    {
        StopAllCoroutines();
        IsStepping = false;

        if (footHome == null) return;

        transform.position = footHome.position;
        transform.rotation = footHome.rotation;

        Vector3 up = footHome.up;
        Vector3 rayOrigin = footHome.position + up * 1.5f;

        if (Physics.Raycast(rayOrigin, -up, out RaycastHit hit, 4f,
                WalkableLayer, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point;
            transform.rotation = Quaternion.FromToRotation(up, hit.normal) * footHome.rotation;
        }
    }

    void Update()
    {
        if (footHome == null) return;

        // Probe mengikuti orientasi kaki, bukan selalu Vector3.down.
        Vector3 surfaceUp = footHome.up;
        Vector3 rayOrigin = footHome.position + surfaceUp * 1.5f;

        bool hasGround = Physics.Raycast(rayOrigin, -surfaceUp, out _,
            4f, WalkableLayer, QueryTriggerInteraction.Ignore);

        if (!hasGround)
        {
            transform.position = Vector3.Lerp(transform.position, footHome.position, 12f * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, footHome.rotation, 12f * Time.deltaTime);
            return;
        }

        if (IsStepping) return;

        Vector3 toHome = footHome.position - transform.position;
        Vector3 surfaceDist = Vector3.ProjectOnPlane(toHome, surfaceUp);

        if (surfaceDist.magnitude > stepDistance)
            StartCoroutine(PerformStep(surfaceDist.normalized));
    }

    IEnumerator PerformStep(Vector3 moveDirection)
    {
        IsStepping = true;

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        Vector3 projectedMove = Vector3.ProjectOnPlane(moveDirection, footHome.up).normalized;

        Vector3 predictedHome = footHome.position + (projectedMove * stepOvershoot);
        Vector3 targetPos = predictedHome;
        Quaternion targetRot = footHome.rotation;

        Vector3 rayOrigin = predictedHome + footHome.up * 1f;
        if (Physics.Raycast(rayOrigin, -footHome.up, out RaycastHit hit, 3f,
                WalkableLayer, QueryTriggerInteraction.Ignore))
        {
            targetPos = hit.point;
            targetRot = Quaternion.FromToRotation(footHome.up, hit.normal) * footHome.rotation;
        }

        float progress = 0f;

        while (progress < 1f)
        {
            progress += Time.deltaTime * stepSpeed;

            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, progress);
            currentPos += footHome.up * (Mathf.Sin(progress * Mathf.PI) * stepHeight);
            transform.position = currentPos;
            transform.rotation = Quaternion.Slerp(startRot, targetRot, progress);
            yield return null;
        }

        transform.position = targetPos;
        transform.rotation = targetRot;
        IsStepping = false;
    }

    void OnDrawGizmos()
    {
        if (footHome == null) return;

        Gizmos.color = IsStepping ? Color.green : Color.red;
        Gizmos.DrawLine(transform.position, footHome.position);
    }
}
