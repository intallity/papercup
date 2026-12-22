using UnityEngine;

[RequireComponent(typeof(ArcadeCarController))]
public sealed class CarLights : MonoBehaviour
{
    [SerializeField] Renderer shell;
    [SerializeField] Material tailLens;
    [SerializeField] Light rearGlow;
    [SerializeField] float brakeGain = 7f;
    ArcadeCarController car;
    MaterialPropertyBlock block;
    int slot;
    Color running;
    float level;

    void Awake()
    {
        car = GetComponent<ArcadeCarController>();
        block = new MaterialPropertyBlock();
        slot = System.Array.IndexOf(shell.sharedMaterials, tailLens);
        running = tailLens.GetColor("_EmissionColor");
    }

    void LateUpdate()
    {
        level = Mathf.MoveTowards(level, car.IsBraking ? 1 : 0, Time.deltaTime * 14);
        rearGlow.intensity = Mathf.Lerp(.35f, 4f, level);
        if (slot < 0) return;
        shell.GetPropertyBlock(block, slot);
        block.SetColor("_EmissionColor", running * Mathf.Lerp(1, brakeGain, level));
        shell.SetPropertyBlock(block, slot);
    }
}
