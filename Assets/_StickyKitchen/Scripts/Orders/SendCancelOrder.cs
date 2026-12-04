using UnityEngine;

public class SendCancelOrder : SyrupControl
{
    public GameObject[] objectMove;
    public GameObject startOrder;
    public AudioSource buttonSound;
    public AudioSource buttonStuckSound;

    protected override AudioSource ActivateSound => buttonSound;
    protected override AudioSource JamSound => buttonStuckSound;
    protected override bool ActionInProgress => IsInvoking(nameof(SendOrder)) || MovementInProgress(objectMove);

    protected override bool TryStartAction()
    {
        Invoke(nameof(SendOrder), 1.5f);
        StartMovement(objectMove);
        return true;
    }

    public void SendOrder()
    {
        if (startOrder != null)
            startOrder.GetComponent<StartOrder>()?.VerifyDelivery();
    }
}
