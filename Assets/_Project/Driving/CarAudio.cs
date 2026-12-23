using UnityEngine;

[RequireComponent(typeof(ArcadeCarController), typeof(EngineTelemetry))]
public sealed class CarAudio : MonoBehaviour
{
    [SerializeField] AudioClip idle, startup, limiter, air, scrub;
    [SerializeField] AudioClip[] onThrottle, offThrottle;
    [SerializeField] float[] sampleRpm = { 2655, 4380, 5515 };
    AudioSource[] power = System.Array.Empty<AudioSource>();
    AudioSource[] coast = System.Array.Empty<AudioSource>();
    AudioSource low, high, ignition, wind, tires;
    EngineTelemetry engine;
    ArcadeCarController car;
    int bandCount;

    AudioSource Source(AudioClip clip)
    {
        if (!clip) return null;
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0;
        s.loop = clip != startup;
        s.clip = clip;
        s.volume = 0;
        s.Play();
        return s;
    }

    void Start()
    {
        car = GetComponent<ArcadeCarController>();
        engine = GetComponent<EngineTelemetry>();
        low = Source(idle);
        high = Source(limiter);
        bandCount = sampleRpm != null ? sampleRpm.Length : 0;
        if (onThrottle != null) bandCount = Mathf.Min(bandCount, onThrottle.Length); else bandCount = 0;
        if (offThrottle != null) bandCount = Mathf.Min(bandCount, offThrottle.Length); else bandCount = 0;
        power = new AudioSource[bandCount];
        coast = new AudioSource[bandCount];
        for (int i = 0; i < bandCount; i++)
        {
            power[i] = Source(onThrottle[i]);
            coast[i] = Source(offThrottle[i]);
        }
        ignition = Source(startup);
        wind = Source(air);
        tires = Source(scrub);
    }

    void Update()
    {
        if (!car || !engine || !car.Tune) return;
        var c = car.Tune;
        float rpm = engine.Rpm;
        float load = engine.Load;
        float speed = car.SpeedKph;
        float master = c.volume;
        if (ignition) ignition.volume = c.blipVolume * master;
        float run = ignition && ignition.isPlaying ? Mathf.Max(load, Mathf.InverseLerp(.4f, 1.15f, ignition.time)) : 1f;
        float idleMix = Mathf.InverseLerp(1550, 950, rpm);
        if (low)
        {
            low.pitch = c.pitch * Mathf.Clamp(rpm / 850f, .9f, 1.46f);
            low.volume = run * master * c.idleVolume * idleMix * .65f;
        }
        float gain = run * master * c.engineVolume * (1 - idleMix);
        float maxMix = Mathf.InverseLerp(7050, 7750, rpm) * load;
        if (high)
        {
            high.pitch = c.pitch * Mathf.Clamp(rpm / 5850f, .8f, 1.44f);
            high.volume = gain * maxMix * .56f;
        }
        for (int i = 0; i < bandCount; i++)
        {
            float rise = i == 0 ? 1 : Mathf.InverseLerp(sampleRpm[i - 1], sampleRpm[i], rpm);
            float fall = i == bandCount - 1 ? 1 : Mathf.InverseLerp(sampleRpm[i + 1], sampleRpm[i], rpm);
            float mix = gain * Mathf.Sqrt(rise * fall) * (1 - maxMix);
            float pitch = c.pitch * Mathf.Clamp(rpm / Mathf.Max(100f, sampleRpm[i]), .48f, 1.55f);
            if (power[i]) { power[i].pitch = pitch; power[i].volume = mix * load * .46f; }
            if (coast[i]) { coast[i].pitch = pitch; coast[i].volume = mix * (1 - load) * .23f; }
        }
        if (wind)
        {
            wind.volume = master * c.windVolume * Mathf.SmoothStep(0, 1, speed / 195f);
            wind.pitch = .7f + speed * .003f;
        }
        if (tires)
        {
            tires.volume = Mathf.MoveTowards(tires.volume, master * c.tireVolume *
                Mathf.InverseLerp(1.7f, 7, car.Slip), Time.deltaTime * 3);
            tires.pitch = .88f + Mathf.Min(.34f, car.Slip * .025f);
        }
    }
}
