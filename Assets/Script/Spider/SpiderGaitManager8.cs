using UnityEngine;

public class SpiderGaitManager8 : MonoBehaviour
{
    [Header("Grup A (Tetrapod Silang 1)")]
    public SpiderLeg[] groupA; // L_First, R_Second, L_Third, R_Fourth

    [Header("Grup B (Tetrapod Silang 2)")]
    public SpiderLeg[] groupB; // R_First, L_Second, R_Third, L_Fourth

    [Header("Sensitivitas Langkah")]
    public float stepDistance = 0.75f;

    private SpiderHybridController hybridController;
    private int activeGroup = 0;
    private Vector3 lastBodyPos;
    private Vector3 currentVelocity;
    private bool gaitEnabled = true;

    void Start()
    {
        lastBodyPos = transform.position;
        hybridController = GetComponent<SpiderHybridController>();
    }

    void Update()
    {
        if (!gaitEnabled) return;

        if (hybridController != null &&
            (hybridController.CurrentState == SpiderHybridController.MovementState.Airborne ||
             hybridController.CurrentState == SpiderHybridController.MovementState.Transition))
            return;

        Vector3 frameMove = transform.position - lastBodyPos;
        if (Time.deltaTime > 0f)
            currentVelocity = frameMove / Time.deltaTime;
        lastBodyPos = transform.position;

        Vector3 moveDirection = currentVelocity.normalized;

        if (IsGroupStepping(groupA) || IsGroupStepping(groupB)) return;

        if (activeGroup == 0)
        {
            if (ShouldGroupStep(groupA))
            {
                TriggerGroupStep(groupA, moveDirection);
                activeGroup = 1;
            }
        }
        else if (ShouldGroupStep(groupB))
        {
            TriggerGroupStep(groupB, moveDirection);
            activeGroup = 0;
        }
    }

    public void SetGaitEnabled(bool enabled)
    {
        gaitEnabled = enabled;
        if (enabled)
            lastBodyPos = transform.position;
    }

    public void ReplantAll()
    {
        ReplantGroup(groupA);
        ReplantGroup(groupB);
        activeGroup = 0;
        lastBodyPos = transform.position;
    }

    void ReplantGroup(SpiderLeg[] group)
    {
        if (group == null) return;

        for (int i = 0; i < group.Length; i++)
        {
            if (group[i] != null)
                group[i].ForceReplant();
        }
    }

    bool IsGroupStepping(SpiderLeg[] group)
    {
        if (group == null) return false;

        for (int i = 0; i < group.Length; i++)
        {
            if (group[i] != null && group[i].IsStepping)
                return true;
        }

        return false;
    }

    bool ShouldGroupStep(SpiderLeg[] group)
    {
        if (group == null) return false;

        for (int i = 0; i < group.Length; i++)
        {
            if (group[i] != null && group[i].GetHorizontalDistance() > stepDistance)
                return true;
        }

        return false;
    }

    void TriggerGroupStep(SpiderLeg[] group, Vector3 moveDir)
    {
        if (group == null) return;

        for (int i = 0; i < group.Length; i++)
        {
            if (group[i] != null)
                group[i].ExecuteStep(moveDir);
        }
    }
}
