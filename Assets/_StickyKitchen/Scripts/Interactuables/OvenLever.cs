using UnityEngine;

public class OvenLever : SyrupControl
{
    public GameObject[] objectMove;
    public AudioSource leverSound;
    public AudioSource leverStuckSound;

    private OvenFood ovenFood;

    public Oven Door => ovenFood != null && ovenFood.door != null
        ? ovenFood.door.GetComponent<Oven>() : null;

    protected override AudioSource ActivateSound => leverSound;
    protected override AudioSource JamSound => leverStuckSound;

    protected override bool ActionInProgress =>
        (ovenFood != null && ovenFood.isCooking) || (Door != null && Door.IsOperating) ||
        MovementInProgress(objectMove);

    protected override void Awake()
    {
        base.Awake();
        ovenFood = GetComponent<OvenFood>();
    }

    protected override bool TryStartAction()
    {
        if (ovenFood != null)
        {
            if (ovenFood.currentBaked != null) return false;
            ovenFood.InteractOven();
        }

        return StartMovement(objectMove) || ovenFood != null;
    }

    public void OnCookFinished() => LateUpdate();
}
