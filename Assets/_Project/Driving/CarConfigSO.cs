using UnityEngine;

[CreateAssetMenu(menuName = "papercup/Car config")]
public sealed class CarConfigSO : ScriptableObject
{
    [Header("Longitudinal (m/s², km/h)")]
    [Min(0)] public float acceleration = 10;
    [Min(1)] public float maxSpeedKph = 175;
    [Min(1)] public float reverseKph = 32;
    [Min(0)] public float brake = 21;
    [Min(0)] public float coast = 1.8f;

    [Header("Handling")]
    [Min(1)] public float turnDegreesPerSecond = 90;
    [Min(1)] public float grip = 16;
    [Range(0, 0.95f)] public float handbrakeSlip = 0.88f;
    [Min(0)] public float handbrakeDrag = 5;

    [Header("Nitro")]
    [Min(0)] public float nitroAcceleration = 14;
    [Min(0)] public float nitroSeconds = 4;
    [Min(1)] public float nitroSpeedMultiplier = 1.25f;

    [Header("Suspension per corner (m, N/m, N·s/m)")]
    [Min(0.1f)] public float restLength = 0.65f;
    [Min(1)] public float spring = 30000;
    [Min(0)] public float damper = 4600;
}
