using UnityEngine;

[RequireComponent(typeof(ArcadeCarController),typeof(EngineTelemetry))]
public sealed class CarAudio : MonoBehaviour
{
    [SerializeField] AudioClip idle, startup, limiter, air, scrub;
    [SerializeField] AudioClip[] onThrottle, offThrottle;
    [SerializeField] float[] sampleRpm = { 2655, 4380, 5515 };
    readonly AudioSource[] power = new AudioSource[3], coast = new AudioSource[3];
    AudioSource low, high, ignition, wind, tires;
    EngineTelemetry engine;
    ArcadeCarController car;

    AudioSource Source(AudioClip clip)
    {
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
        for (int i=0;i<3;i++)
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
        var c = car.Tune;
        float rpm = engine.Rpm;
        float load = engine.Load;
        float speed = car.SpeedKph;
        float master = c.volume;
        ignition.volume = c.blipVolume * master;
        float run = ignition.isPlaying ? Mathf.Max(load, Mathf.InverseLerp(.4f,1.15f,ignition.time)) : 1;
        float idleMix = Mathf.InverseLerp(1550,950,rpm);
        low.pitch = c.pitch * Mathf.Clamp(rpm/850,.9f,1.46f);
        low.volume = run * master * c.idleVolume * idleMix * .65f;
        float gain = run * master * c.engineVolume * (1-idleMix);
        float maxMix = Mathf.InverseLerp(7050,7750,rpm)*load;
        high.pitch = c.pitch * Mathf.Clamp(rpm/5850, .8f,1.44f);
        high.volume = gain * maxMix * .56f;
        for (int i=0;i<3;i++)
        {
            float rise = i==0 ? 1 : Mathf.InverseLerp(sampleRpm[i-1],sampleRpm[i],rpm);
            float fall = i==2 ? 1 : Mathf.InverseLerp(sampleRpm[i+1],sampleRpm[i],rpm);
            float mix = gain * Mathf.Sqrt(rise*fall) * (1-maxMix);
            power[i].pitch = coast[i].pitch = c.pitch * Mathf.Clamp(rpm/sampleRpm[i], .48f,1.55f);
            power[i].volume = mix * load * .46f;
            coast[i].volume = mix * (1-load) * .23f;
        }
        wind.volume = master*c.windVolume*Mathf.SmoothStep(0,1,speed/195);
        wind.pitch = .7f + speed*.003f;
        tires.volume = Mathf.MoveTowards(tires.volume, master*c.tireVolume*
            Mathf.InverseLerp(1.7f,7,car.Slip),Time.deltaTime*3);
        tires.pitch = .88f + Mathf.Min(.34f,car.Slip*.025f);
    }
}
