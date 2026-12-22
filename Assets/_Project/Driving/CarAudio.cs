using UnityEngine;

[RequireComponent(typeof(ArcadeCarController))]
public sealed class CarAudio : MonoBehaviour
{
    [SerializeField] AudioClip idle, load, blip, air, scrub;
    AudioSource low, high, attack, wind, tires;
    ArcadeCarController car;
    int gear;
    float rev, shift, previousDrive, cooldown;
    static readonly float[] Redlines = { 53, 89, 128, 169, 225 };

    AudioSource Source(AudioClip clip, bool loop = true)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0;
        s.loop = loop;
        s.clip = clip;
        s.volume = 0;
        if (loop) s.Play();
        return s;
    }

    void Start()
    {
        car = GetComponent<ArcadeCarController>();
        low = Source(idle);
        high = Source(load);
        attack = Source(blip, false);
        wind = Source(air);
        tires = Source(scrub);
    }

    void Update()
    {
        var c = car.Tune;
        float dt = Time.deltaTime;
        float speed = car.SpeedKph;
        float drive = car.Drive;
        if (speed < 1) gear = 0;
        if (gear < Redlines.Length-1 && speed > Redlines[gear])
        {
            gear++;
            shift = .16f;
        }
        else if (gear > 0 && speed < Redlines[gear-1] * .75f) gear--;
        shift = Mathf.Max(0, shift-dt);
        cooldown -= dt;
        float target = Mathf.Clamp01(speed / Redlines[gear] + drive*.12f);
        rev = Mathf.Lerp(rev, target, 1-Mathf.Exp(-dt*9));
        float mix = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.43f,rev));
        float volume = c.volume;
        low.pitch = c.pitch * (1 + rev*.96f);
        low.volume = volume * c.idleVolume * (1-mix);
        high.pitch = c.pitch * (.53f + rev*1.16f);
        high.volume = Mathf.MoveTowards(high.volume, volume*c.engineVolume*mix*
            (.36f+.64f*drive)*(1-shift*3.5f),dt*4);
        if (drive > .5f && previousDrive <= .5f && speed < 24 && cooldown <= 0)
        {
            attack.Play();
            cooldown = .9f;
        }
        previousDrive = drive;
        attack.volume = volume * c.blipVolume;
        attack.pitch = c.pitch;
        wind.volume = volume*c.windVolume*Mathf.SmoothStep(0,1,speed/195);
        wind.pitch = .7f + speed*.003f;
        tires.volume = Mathf.MoveTowards(tires.volume, volume*c.tireVolume*
            Mathf.InverseLerp(1.7f,7,car.Slip),dt*3);
        tires.pitch = .88f + Mathf.Min(.34f,car.Slip*.025f);
    }
}
