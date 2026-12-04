using UnityEngine;

public class Button : SyrupControl
{
    public GameObject[] objectMove;
    public float activeDuration = 1.0f;

    public AudioSource buttonSound;
    public AudioSource buttonStuckSound;
    public AudioSource leverSound;
    public AudioSource leverStuckSound;

    protected override AudioSource ActivateSound => CompareTag("Button") ? buttonSound : leverSound;
    protected override AudioSource JamSound => CompareTag("Button") ? buttonStuckSound : leverStuckSound;
    protected override bool ActionInProgress => MovementInProgress(objectMove);
    protected override float MinimumDisplayTime => hasMovement ? 0f : activeDuration;

    private bool hasMovement;

    protected override bool TryStartAction()
    {
        hasMovement = StartMovement(objectMove);
        return hasMovement || activeDuration > 0f;
    }
}
