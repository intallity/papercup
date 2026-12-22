using UnityEngine;

[CreateAssetMenu(menuName = "papercup/Camera config")]
public sealed class CameraConfigSO : ScriptableObject
{
    [Header("Chase Framing")]
    [Min(1f)] public float distance = 6.2f;
    [Min(0.5f)] public float height = 2.15f;
    [Min(0f)] public float lookAhead = 5.4f;
    public float focusHeight = 0.42f;
    [Min(0f)] public float launchSpeedKph = 43f;

    [Header("Smoothing & Lag")]
    [Min(0.1f)] public float turnResponse = 7.2f;
    [Range(0f, 1f)] public float velocityFollow = 0.55f;
    [Min(0.1f)] public float followSharpness = 14f;
    [Min(0.1f)] public float verticalSharpness = 10f;
    [Min(0f)] public float accelPullback = 0.55f;
    [Min(0f)] public float boostPullback = 0.85f;
    [Min(0f)] public float brakePushIn = 0.35f;

    [Header("Dynamic FOV")]
    [Range(40f, 90f)] public float baseFov = 59f;
    [Min(0f)] public float introFovDrop = 5.5f;
    [Min(0f)] public float speedFovGain = 10f;
    [Min(0f)] public float boostFovGain = 10.5f;
    [Min(0f)] public float brakeFovDrop = 2.2f;
    [Range(60f, 110f)] public float maxFov = 86f;
    [Min(0.1f)] public float fovResponse = 6f;

    [Header("Tilt & Weight")]
    [Range(0f, 8f)] public float maxRollDegrees = 3.2f;
    [Min(0f)] public float steerRollGain = 0.085f;
    [Min(0f)] public float slipRollGain = 0.28f;
    [Min(0f)] public float maxPitchDegrees = 2.2f;
    [Min(0.1f)] public float tiltResponse = 7f;

    [Header("Micro-shake")]
    [Min(0f)] public float speedShake = 0.022f;
    [Min(0f)] public float boostShake = 0.042f;
    [Min(0f)] public float slipShake = 0.028f;
    [Min(0f)] public float angularShakeDegrees = 0.48f;
    [Min(1f)] public float shakeFrequency = 21f;
}
