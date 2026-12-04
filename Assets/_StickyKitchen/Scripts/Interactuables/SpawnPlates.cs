using UnityEngine;

public class SpawnPlates : SyrupControl
{
    public GameObject plates;
    public Transform spawnPoint;
    public AudioSource buttonSound;
    public AudioSource buttonStuckSound;

    protected override AudioSource ActivateSound => buttonSound;
    protected override AudioSource JamSound => buttonStuckSound;
    protected override float MinimumDisplayTime => 0.5f;

    protected override bool TryStartAction()
    {
        if (plates == null || spawnPoint == null) return false;

        SpawningPlates();
        return true;
    }

    public void SpawningPlates()
    {
        if (plates != null && spawnPoint != null)
            Instantiate(plates, spawnPoint.position, spawnPoint.rotation);
    }

    public void DesactiveButton() => LateUpdate();
}
