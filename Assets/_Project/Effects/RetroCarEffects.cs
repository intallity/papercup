using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArcadeCarController),typeof(Rigidbody))]
public sealed class RetroCarEffects : MonoBehaviour
{
    [SerializeField] CarEffectsConfig settings;
    [SerializeField] Shader particleShader;
    [SerializeField] Transform[] rearTyrePoints;
    [SerializeField] Transform[] exhaustPoints;
    ArcadeCarController car;
    Rigidbody body;
    ParticleSystem smoke, exhaust, flame;
    Texture2D smokeTexture, flameTexture;
    Material smokeMaterial, flameMaterial;
    float smokeBudget, exhaustBudget, flameBudget;
    readonly System.Random random = new(5501);

    void Awake()
    {
        car = GetComponent<ArcadeCarController>();
        body = GetComponent<Rigidbody>();
        if (!settings || !particleShader) { enabled = false; return; }
        smokeTexture = MakeTexture(false);
        flameTexture = MakeTexture(true);
        smokeMaterial = new Material(particleShader) { name = "Retro smoke", mainTexture = smokeTexture };
        flameMaterial = new Material(particleShader) { name = "Retro flame", mainTexture = flameTexture };
        smoke = MakeSystem("Tyre smoke",smokeMaterial,180);
        exhaust = MakeSystem("Exhaust wisps",smokeMaterial,48);
        flame = MakeSystem("Nitro flame",flameMaterial,48);
    }

    ParticleSystem MakeSystem(string label, Material material, int maximum)
    {
        var node = new GameObject(label);
        node.transform.SetParent(transform,false);
        var system = node.AddComponent<ParticleSystem>();
        system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maximum;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0,.62f), new Keyframe(.34f,1.15f), new Keyframe(1,1.75f)));
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
            new[] { new GradientAlphaKey(.25f,0), new GradientAlphaKey(1,.15f), new GradientAlphaKey(0,1) });
        fade.color = gradient;
        var renderer = node.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortMode = ParticleSystemSortMode.Distance;
        system.Play();
        return system;
    }

    Texture2D MakeTexture(bool fire)
    {
        const int size = 32;
        var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y=0;y<size;y++) for (int x=0;x<size;x++)
        {
            float u=(x+.5f-size*.5f)/(size*.5f);
            float v=(y+.5f-size*.5f)/(size*.5f);
            float rough= fire ? .09f : .16f;
            float radius = Mathf.Sqrt(u*u+v*v);
            float noise = Mathf.PerlinNoise(x*.22f,y*.24f);
            float alpha = Mathf.Clamp01((1-radius+rough*(noise-.5f))*2.1f);
            alpha = Mathf.Round(alpha*6)/6;
            float shade = fire ? Mathf.Lerp(.65f,1,1-radius) : Mathf.Lerp(.66f,1,noise);
            texture.SetPixel(x,y,new Color(shade,shade,shade,alpha));
        }
        texture.Apply();
        return texture;
    }

    float Range(float low,float high) => Mathf.Lerp(low,high,(float)random.NextDouble());

    void Update()
    {
        if (!smoke) return;
        float dt = Time.deltaTime;
        float slip = Mathf.InverseLerp(settings.slipThreshold,settings.fullSmokeSlip,car.Slip);
        bool moving = car.SpeedKph > 6 && car.Contacts >= 2;
        smokeBudget = Mathf.Min(8,smokeBudget+(moving?slip:0)*settings.particlesPerSecondPerWheel*dt);
        exhaustBudget = Mathf.Min(5,exhaustBudget+Mathf.Lerp(settings.idleRate,settings.loadedRate,car.Drive)*dt);
        flameBudget = car.IsBoosting ? Mathf.Min(6,flameBudget+settings.flameRate*dt) : 0;
        while (smokeBudget >= 1)
        {
            smokeBudget--;
            if (rearTyrePoints != null && rearTyrePoints.Length > 0)
            {
                for (int i = 0; i < rearTyrePoints.Length; i++)
                    if (rearTyrePoints[i]) EmitTyreAt(rearTyrePoints[i].position);
            }
            else
            {
                EmitTyre(-1);
                EmitTyre(1);
            }
        }
        while (exhaustBudget >= 1)
        {
            exhaustBudget--;
            if (exhaustPoints != null && exhaustPoints.Length > 0)
            {
                for (int i = 0; i < exhaustPoints.Length; i++)
                    if (exhaustPoints[i]) EmitExhaustAt(exhaustPoints[i].position, false);
            }
            else
            {
                EmitExhaust(-1, false);
                EmitExhaust(1, false);
            }
        }
        while (flameBudget >= 1)
        {
            flameBudget--;
            if (exhaustPoints != null && exhaustPoints.Length > 0)
            {
                for (int i = 0; i < exhaustPoints.Length; i++)
                    if (exhaustPoints[i]) EmitExhaustAt(exhaustPoints[i].position, true);
            }
            else
            {
                EmitExhaust(-1, true);
                EmitExhaust(1, true);
            }
        }
    }

    void EmitTyre(float side)
    {
        EmitTyreAt(transform.TransformPoint(new Vector3(side * .77f, -.21f, -1.34f)));
    }

    void EmitTyreAt(Vector3 position)
    {
        LayerMask groundMask = car ? car.GroundMask : (LayerMask)1;
        if (!Physics.Raycast(position + Vector3.up * .3f, Vector3.down, out var hit, .8f, groundMask, QueryTriggerInteraction.Ignore)) return;
        var velocity = body.linearVelocity * .13f + Vector3.up * Range(.24f, .62f) + transform.right * Range(-.3f, .3f);
        Emit(smoke, hit.point + Vector3.up * .13f, velocity, settings.smokeLifetime, settings.smokeSize, settings.smokeColor);
    }

    void EmitExhaust(float side, bool boost)
    {
        EmitExhaustAt(transform.TransformPoint(new Vector3(side * .68f, -.31f, -2.16f)), boost);
    }

    void EmitExhaustAt(Vector3 p, bool boost)
    {
        Vector3 forward = transform.forward;
        if (boost)
        {
            float life = Range(.07f, .13f);
            Vector3 velocity = body.linearVelocity - forward * (settings.flameLength / life);
            Emit(flame, p, velocity, new Vector2(life, life), new Vector2(.12f, .25f), settings.flameColor);
        }
        else
        {
            Vector3 velocity = body.linearVelocity * .55f - forward * Range(.45f, 1.0f) + Vector3.up * .17f;
            Emit(exhaust, p, velocity, new Vector2(.22f, .52f), new Vector2(.09f, .18f), settings.exhaustColor);
        }
    }

    void Emit(ParticleSystem system,Vector3 position,Vector3 velocity,Vector2 lifetime,Vector2 size,Color color)
    {
        var particle = new ParticleSystem.EmitParams {
            position = position, velocity = velocity,
            startLifetime = Range(lifetime.x,lifetime.y),
            startSize = Range(size.x,size.y),
            rotation = Range(-180,180), startColor = color
        };
        system.Emit(particle,1);
    }

    void OnDisable()
    {
        if (car) car.CarReset -= ResetBudgets;
        if (smoke) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (exhaust) exhaust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (flame) flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ResetBudgets();
    }

    void OnEnable()
    {
        if (!car) car = GetComponent<ArcadeCarController>();
        if (car) car.CarReset += ResetBudgets;
        if (smoke) smoke.Play();
        if (exhaust) exhaust.Play();
        if (flame) flame.Play();
    }

    void ResetBudgets()
    {
        smokeBudget = exhaustBudget = flameBudget = 0;
        if (flame) flame.Clear(true);
    }

    void OnDestroy()
    {
        if (smoke) Destroy(smoke.gameObject);
        if (exhaust) Destroy(exhaust.gameObject);
        if (flame) Destroy(flame.gameObject);
        if (smokeMaterial) Destroy(smokeMaterial);
        if (flameMaterial) Destroy(flameMaterial);
        if (smokeTexture) Destroy(smokeTexture);
        if (flameTexture) Destroy(flameTexture);
    }
}

