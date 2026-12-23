using UnityEngine;

[CreateAssetMenu(menuName = "papercup/Effects/Car effects")]
public sealed class CarEffectsConfig : ScriptableObject
{
    [Header("Tyres")]
    public float slipThreshold = 2.2f;
    public float fullSmokeSlip = 9f;
    public float particlesPerSecondPerWheel = 34f;
    public Vector2 smokeLifetime = new(.75f, 1.65f);
    public Vector2 smokeSize = new(.28f, .54f);

    [Header("Exhaust")]
    public float idleRate = 3f;
    public float loadedRate = 8f;
    public float flameRate = 45f;
    public float flameLength = .55f;
    public Color smokeColor = new(.66f,.66f,.63f,.62f);
    public Color exhaustColor = new(.59f,.61f,.63f,.31f);
    public Color flameColor = new(1f,.50f,.17f,1f);
}

