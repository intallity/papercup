using UnityEngine;

[CreateAssetMenu(menuName = "papercup/Car config")]
public sealed class CarConfigSO : ScriptableObject
{
    [Header("Longitudinal (m/s², km/h)")]
    [Min(0)] public float acceleration = 7.6f;
    [Min(1)] public float maxSpeedKph = 175;
    [Min(1)] public float reverseKph = 32;
    [Min(0)] public float brake = 12;
    [Min(0)] public float coast = 1.1f;

    [Header("Handling")]
    public float mass = 1480;
    public float steeringLock = 31;
    public float steeringTime = .32f;
    public float speedSteer = 10.5f;
    public float frontGrip = 1.15f;
    public float rearGrip = 1.24f;
    public float yawDamping = 1.25f;
    [Min(0)] public float antiRoll = 32f;
    public float centreHeight = .33f;
    [Range(0, 0.95f)] public float handbrakeSlip = 0.59f;
    [Min(0)] public float handbrakeDrag = 4;

    [Header("Nitro")]
    [Min(0)] public float nitroAcceleration = 5;
    [Min(0)] public float nitroSeconds = 4;
    [Min(1)] public float nitroSpeedMultiplier = 1.25f;
    [Min(0)] public float nitroCruiseRecharge = .06f;
    [Min(0)] public float nitroDriftRecharge = .45f;

    [Header("Suspension per corner (m, N/m, N·s/m)")]
    [Min(0.1f)] public float restLength = 0.65f;
    [Min(1)] public float spring = 41000;
    [Min(0)] public float damper = 4700;

    [Header("Mix")]
    public float volume = .7f;
    public float idleVolume = .42f;
    public float engineVolume = .8f;
    public float blipVolume = .35f;
    public float tireVolume = .42f;
    public float windVolume = .31f;
    public float pitch = 1f;
}
