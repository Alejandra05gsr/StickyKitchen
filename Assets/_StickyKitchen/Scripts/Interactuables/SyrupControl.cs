using UnityEngine;

public abstract class SyrupControl : MonoBehaviour
{
    public int syrupCount;
    [Min(1)] public int maxSyrupCount = 3;
    public bool isStuck;

    private StuckInteractuable indicator;
    private bool actionActive;
    private float displayUntil;

    protected virtual AudioSource ActivateSound => null;
    protected virtual AudioSource JamSound => null;
    protected virtual bool ActionInProgress => false;
    protected virtual float MinimumDisplayTime => 0.25f;

    protected virtual void Awake()
    {
        indicator = GetComponent<StuckInteractuable>();
        syrupCount = 0;
        isStuck = false;
    }

    public bool ReceiveShot(Shoot.FluidType fluid)
    {
        if (!isActiveAndEnabled) return false;

        if (fluid == Shoot.FluidType.Water)
        {
            ResetButton();
            return false;
        }

        if (isStuck) return false;

        syrupCount++;
        if (syrupCount >= Mathf.Max(1, maxSyrupCount))
        {
            isStuck = true;
            JamSound?.Play();
            indicator?.StartStuckBlink();
            return false;
        }

        if (ActionInProgress || !TryStartAction()) return false;

        actionActive = true;
        displayUntil = Time.time + MinimumDisplayTime;
        ActivateSound?.Play();
        indicator?.MaterialTurnOn();
        return true;
    }

    protected abstract bool TryStartAction();

    protected virtual void LateUpdate()
    {
        if (!actionActive || ActionInProgress || Time.time < displayUntil) return;

        actionActive = false;
        if (!isStuck) indicator?.MaterialTurnOff();
    }

    public void ResetButton()
    {
        if (syrupCount == 0 && !isStuck) return;

        syrupCount = 0;
        isStuck = false;

        if (actionActive && (ActionInProgress || Time.time < displayUntil))
            indicator?.MaterialTurnOn();
        else
            indicator?.MaterialTurnOff();
    }

    protected static bool StartMovement(GameObject[] targets)
    {
        bool started = false;
        if (targets == null) return false;

        foreach (GameObject target in targets)
        {
            if (target == null || !target.TryGetComponent(out ObjectMove movement) || !movement.isActiveAndEnabled)
                continue;

            if (movement.timeMoving > 0f) movement.StartMoving();
            if (movement.timeRotating > 0f) movement.StartRotating();
            started |= movement.IsRunning;
        }

        return started;
    }

    protected static bool MovementInProgress(GameObject[] targets)
    {
        if (targets == null) return false;

        foreach (GameObject target in targets)
        {
            if (target != null && target.TryGetComponent(out ObjectMove movement) &&
                movement.isActiveAndEnabled && movement.IsRunning) return true;
        }

        return false;
    }
}
