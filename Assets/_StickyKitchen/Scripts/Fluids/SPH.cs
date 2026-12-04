using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

[System.Serializable]
[StructLayout(LayoutKind.Sequential, Size = 44)]
public struct Particle
{
    public float pressure;
    public float density;
    public Vector3 currentForce;
    public Vector3 velocity;
    public Vector3 position;
}

public class SPH : MonoBehaviour
{
    [Header("Capacidad")]
    [Min(1)] public int maxParticles = 256;
    public bool startWithParticles;
    public Vector3Int numToSpawn = new Vector3Int(5, 5, 5);
    public Vector3 spawnCenter;

    [Header("Dominio en coordenadas de mundo")]
    public Vector3 boxCenter;
    public Vector3 boxSize = new Vector3(4, 10, 3);
    [Min(0.001f)] public float particleRadius = 0.1f;
    public Transform collisionSphere;

    [Header("Depuracion")]
    public bool showSpheres;
    public Mesh particleMesh;
    public Material material;
    public float particleRenderSize = 0.1f;

    [Header("Simulacion")]
    public ComputeShader shader;

    [Range(0f, 1f)] public float boundDamping = 0f;
    [Min(0f)] public float viscosity = 0.08f;
    [Min(0.0001f)] public float particleMass = 8f;
    [Min(0f)] public float gasConstant = 20f;
    [Min(0.0001f)] public float restingDensity = 1000f;
    [Min(0.0001f)] public float timestep = 0.004f;

    [Header("Vecindad y cohesion")]
    [Min(0.001f)] public float smoothingRadius = 0.35f;
    [Min(0.001f)] public float cohesionRadius = 0.6f;
    [Min(0f)] public float cohesionStrength = 24f;

    [Header("Estabilizacion")]
    [Min(0f)] public float linearDamping = 0.25f;
    [Min(0f)] public float groundFriction = 4f;
    [Min(1f)] public float maxAcceleration = 100f;

    public ComputeBuffer _particlesBuffer;
    public int ActiveParticleCount { get; private set; }

    public Bounds SimulationBounds => new Bounds(boxCenter, boxSize);
    public bool IsReady => runtimeShader != null && _particlesBuffer != null && _particlesBuffer.IsValid();

    private const int ParticleStride = 44;

    [StructLayout(LayoutKind.Sequential)]
    private struct ImpactData
    {
        public Vector4 plane;
        public Vector4 normalAndExpiry;
    }

    private ComputeShader runtimeShader;
    private ComputeBuffer impactBuffer;
    private ImpactData[] impactUpload;
    private Particle[] snapshot;
    private int snapshotCount;
    private bool readbackPending;
    private float nextReadback;
    private int removalKernel;
    private ComputeBuffer argsBuffer;
    private Particle[] upload;
    private readonly uint[] args = new uint[5];
    private MaterialPropertyBlock properties;

    private int writeIndex;
    private int densityKernel;
    private int forceKernel;
    private int integrateKernel;

    private void Awake()
    {
        if (shader == null || !SystemInfo.supportsComputeShaders)
        {
            Debug.LogError("SPH necesita un Compute Shader asignado y soporte de compute shaders.", this);
            enabled = false;
            return;
        }

        int capacity = Mathf.Max(1, maxParticles);
        upload = new Particle[capacity];

        impactUpload = new ImpactData[capacity];
        snapshot = new Particle[capacity];
        impactBuffer = new ComputeBuffer(capacity, 32);
        _particlesBuffer = new ComputeBuffer(capacity, ParticleStride);
        _particlesBuffer.SetData(upload);

        // Cada liquido necesita su propia instancia del Compute Shader.
        runtimeShader = Instantiate(shader);

        densityKernel = runtimeShader.FindKernel("ComputeDensityPressure");
        forceKernel = runtimeShader.FindKernel("ComputeForces");
        integrateKernel = runtimeShader.FindKernel("Integrate");
        removalKernel = runtimeShader.FindKernel("RemoveParticles");

        runtimeShader.SetBuffer(densityKernel, "_particles", _particlesBuffer);
        runtimeShader.SetBuffer(forceKernel, "_particles", _particlesBuffer);
        runtimeShader.SetBuffer(integrateKernel, "_particles", _particlesBuffer);
        runtimeShader.SetBuffer(integrateKernel, "_impacts", impactBuffer);
        runtimeShader.SetBuffer(removalKernel, "_particles", _particlesBuffer);
        runtimeShader.SetBuffer(removalKernel, "_impacts", impactBuffer);

        if (particleMesh != null && material != null)
        {
            material.enableInstancing = true;
            properties = new MaterialPropertyBlock();

            args[0] = particleMesh.GetIndexCount(0);
            args[2] = particleMesh.GetIndexStart(0);
            args[3] = particleMesh.GetBaseVertex(0);

            argsBuffer = new ComputeBuffer(1, 5 * sizeof(uint), ComputeBufferType.IndirectArguments);
            argsBuffer.SetData(args);
        }

        if (startWithParticles)
        {
            Emit(spawnCenter, Vector3.up, Vector3.zero, numToSpawn.x * numToSpawn.y * numToSpawn.z);
        }
    }

    public int Emit(Vector3 point, Vector3 normal, Vector3 velocity, int amount,
        float surfaceRadius = 0f, float lifetime = 0f)
    {
        if (!isActiveAndEnabled || !IsReady || amount <= 0) return 0;

        int requested = Mathf.Min(amount, upload.Length);
        int side = 1;

        while (side * side * side < requested) side++;

        Vector3 n = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
        Vector3 tangent = Vector3.Cross(n, Mathf.Abs(n.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
        Vector3 bitangent = Vector3.Cross(n, tangent);

        float radius = Mathf.Max(0.001f, particleRadius);
        float spacing = radius * 2f;

        Vector3 min = SimulationBounds.min + Vector3.one * radius;
        Vector3 max = SimulationBounds.max - Vector3.one * radius;

        int count = 0;

        for (int i = 0; i < requested; i++)
        {
            float x = i % side - (side - 1) * 0.5f;
            float z = i / side % side - (side - 1) * 0.5f;
            int y = i / (side * side);

            Vector3 position = point + n * (radius + 0.02f + y * spacing) + (tangent * x + bitangent * z) * spacing;

            if (position.x < min.x || position.y < min.y || position.z < min.z || position.x > max.x || position.y > max.y || position.z > max.z) continue;

            upload[count++] = new Particle
            {
                position = position,
                velocity = velocity
            };
        }

        if (count == 0)
        {
            Debug.LogWarning("El impacto o sus particulas quedan fuera de Box Center / Box Size.", this);
            return 0;
        }

        // Copiar solamente las particulas nuevas.
        int first = Mathf.Min(count, upload.Length - writeIndex);
        ImpactData impact = new ImpactData
        {
            plane = new Vector4(point.x, point.y, point.z, surfaceRadius),
            normalAndExpiry = new Vector4(n.x, n.y, n.z, lifetime > 0f ? Time.time + lifetime : float.MaxValue)
        };
        for (int i = 0; i < count; i++) impactUpload[i] = impact;

        _particlesBuffer.SetData(upload, 0, writeIndex, first);
        impactBuffer.SetData(impactUpload, 0, writeIndex, first);

        if (count > first)
        {
            _particlesBuffer.SetData(upload, first, 0, count - first);
            impactBuffer.SetData(impactUpload, first, 0, count - first);
        }

        writeIndex = (writeIndex + count) % upload.Length;
        ActiveParticleCount = Mathf.Min(upload.Length, ActiveParticleCount + count);

        if (argsBuffer != null)
        {
            args[1] = (uint)ActiveParticleCount;
            argsBuffer.SetData(args);
        }

        return count;
    }

    private void FixedUpdate()
    {
        if (!IsReady || ActiveParticleCount == 0) return;

        float radius = Mathf.Max(0.001f, particleRadius);
        float h = Mathf.Max(radius * 2.1f, smoothingRadius);

        float frameTime = Time.fixedDeltaTime;
        int substeps = Mathf.Clamp(Mathf.CeilToInt(frameTime / Mathf.Max(0.0001f, timestep)), 1, 16);

        runtimeShader.SetInt("particleLength", ActiveParticleCount);

        runtimeShader.SetFloat("particleMass", Mathf.Max(0.0001f, particleMass));
        runtimeShader.SetFloat("viscosity", Mathf.Max(0f, viscosity));
        runtimeShader.SetFloat("gasConstant", Mathf.Max(0f, gasConstant));
        runtimeShader.SetFloat("restDensity", Mathf.Max(0.0001f, restingDensity));

        runtimeShader.SetFloat("boundDamping", boundDamping);
        runtimeShader.SetFloat("radius", radius);
        runtimeShader.SetFloat("smoothingRadius", h);

        runtimeShader.SetFloat("cohesionRadius", Mathf.Max(h, cohesionRadius));
        runtimeShader.SetFloat("cohesionStrength", Mathf.Max(0f, cohesionStrength));

        runtimeShader.SetFloat("linearDamping", Mathf.Max(0f, linearDamping));
        runtimeShader.SetFloat("groundFriction", Mathf.Max(0f, groundFriction));
        runtimeShader.SetFloat("maxAcceleration", Mathf.Max(1f, maxAcceleration));

        runtimeShader.SetFloat("timestep", frameTime / substeps);
        runtimeShader.SetVector("gravity", Physics.gravity);

        runtimeShader.SetVector("boxCenter", boxCenter);
        runtimeShader.SetVector("boxSize", boxSize);

        runtimeShader.SetVector("spherePos", collisionSphere != null ? collisionSphere.position : Vector3.zero);
        runtimeShader.SetFloat("sphereRadius", collisionSphere != null ? Mathf.Abs(collisionSphere.lossyScale.x) * 0.5f : 0f);

        int groups = Mathf.CeilToInt(ActiveParticleCount / 100f);
        DispatchRemoval(Vector3.zero, 0f, groups);

        for (int step = 0; step < substeps; step++)
        {
            runtimeShader.Dispatch(densityKernel, groups, 1, 1);
            runtimeShader.Dispatch(forceKernel, groups, 1, 1);
            runtimeShader.Dispatch(integrateKernel, groups, 1, 1);
        }

        if (SystemInfo.supportsAsyncGPUReadback && !readbackPending && Time.time >= nextReadback)
        {
            readbackPending = true;
            nextReadback = Time.time + 0.08f;
            AsyncGPUReadback.Request(_particlesBuffer, ActiveParticleCount * ParticleStride, 0, UpdateSnapshot);
        }
    }


    public void RemoveNear(Vector3 point, float radius)
    {
        if (!IsReady || ActiveParticleCount == 0 || radius <= 0f) return;

        DispatchRemoval(point, radius, Mathf.CeilToInt(ActiveParticleCount / 100f));
    }

    private void DispatchRemoval(Vector3 point, float radius, int groups)
    {
        runtimeShader.SetInt("particleLength", ActiveParticleCount);
        runtimeShader.SetFloat("simulationTime", Time.time);
        runtimeShader.SetVector("washPoint", point);
        runtimeShader.SetFloat("washRadiusSquared", radius * radius);
        runtimeShader.Dispatch(removalKernel, groups, 1, 1);
    }

    private void UpdateSnapshot(AsyncGPUReadbackRequest request)
    {
        readbackPending = false;
        if (this == null || !isActiveAndEnabled || request.hasError)
        {
            snapshotCount = 0;
            return;
        }

        var data = request.GetData<Particle>();
        snapshotCount = data.Length;
        for (int i = 0; i < snapshotCount; i++) snapshot[i] = data[i];
    }

    public bool HasParticlesAtFeet(Vector3 feet, float footRadius, float footTolerance)
    {
        if (!isActiveAndEnabled) return false;

        float reach = footRadius + particleRadius;
        float verticalReach = footTolerance + particleRadius;
        for (int i = 0; i < snapshotCount; i++)
        {
            if (snapshot[i].density < 0f) continue;
            Vector3 delta = snapshot[i].position - feet;
            if (Mathf.Abs(delta.y) <= verticalReach && delta.x * delta.x + delta.z * delta.z <= reach * reach)
                return true;
        }

        return false;
    }

    private void Update()
    {
        if (!showSpheres || !IsReady || ActiveParticleCount == 0 || argsBuffer == null || material == null) return;

        properties.SetFloat("_Size", particleRenderSize);
        properties.SetBuffer("_particlesBuffer", _particlesBuffer);

        Graphics.DrawMeshInstancedIndirect(particleMesh, 0, material, SimulationBounds, argsBuffer, 0, properties, ShadowCastingMode.Off);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(boxCenter, boxSize);
    }

    private void OnDestroy()
    {
        argsBuffer?.Release();
        impactBuffer?.Release();
        _particlesBuffer?.Release();
        _particlesBuffer = null;

        if (runtimeShader != null) Destroy(runtimeShader);
    }
}