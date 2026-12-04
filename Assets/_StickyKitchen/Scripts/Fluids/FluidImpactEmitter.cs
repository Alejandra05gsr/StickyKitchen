using UnityEngine;

public class FluidImpactEmitter : MonoBehaviour
{
    [SerializeField] private SPH waterSimulation;
    [SerializeField] private SPH syrupSimulation;

    [SerializeField, Min(1)] private int particlesPerImpact = 27;
    [SerializeField, Min(0f)] private float surfaceSpeed = 1f;
    [SerializeField, Min(0f)] private float outwardSpeed = 0.5f;

    [Header("Contacto con la superficie")]
    [SerializeField, Min(0f)] private float surfaceRadius = 0.65f;
    [SerializeField, Min(0f)] private float washRadius = 0.60f;
    [SerializeField, Min(0.1f)] private float waterLifetime = 6f;

    [Header("Movimiento en charcos")]
    [SerializeField, Range(0.1f, 1f)] private float syrupSpeedMultiplier = 0.55f;
    [SerializeField, Range(0.1f, 1f)] private float waterSpeedMultiplier = 0.85f;
    [SerializeField, Min(0f)] private float footTolerance = 0.12f;

    public float GetMovementMultiplier(Vector3 feet, float footRadius)
    {
        if (syrupSimulation != null && syrupSimulation.HasParticlesAtFeet(feet, footRadius, footTolerance))
            return syrupSpeedMultiplier;
        if (waterSimulation != null && waterSimulation.HasParticlesAtFeet(feet, footRadius, footTolerance))
            return waterSpeedMultiplier;

        return 1f;
    }

    public int Emit(Shoot.FluidType type, RaycastHit hit, Vector3 shotOrigin)
    {
        bool isWater = type == Shoot.FluidType.Water;
        SPH simulation = isWater ? waterSimulation : syrupSimulation;
        if (isWater && syrupSimulation != null)
            syrupSimulation.RemoveNear(hit.point, washRadius);

        if (simulation == null || !simulation.isActiveAndEnabled || !simulation.IsReady)
        {
            Debug.LogWarning("Falta una simulacion SPH activa para " + type, this);
            return 0;
        }

        Vector3 incoming = (hit.point - shotOrigin).normalized;
        Vector3 alongSurface = Vector3.ProjectOnPlane(incoming, hit.normal);
        Vector3 velocity = alongSurface * surfaceSpeed + hit.normal * outwardSpeed;

        return simulation.Emit(hit.point, hit.normal, velocity, particlesPerImpact, surfaceRadius, isWater ? waterLifetime : 0f);
    }
}