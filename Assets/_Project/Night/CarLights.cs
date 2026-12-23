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
    int slot = -1;
    Color running;
    float level;

    void Awake()
    {
        car = GetComponent<ArcadeCarController>();
        block = new MaterialPropertyBlock();
        if (shell && tailLens)
        {
            slot = System.Array.IndexOf(shell.sharedMaterials, tailLens);
            if (tailLens.HasProperty("_EmissionColor"))
                running = tailLens.GetColor("_EmissionColor");
            else
                slot = -1;
        }
    }

    void LateUpdate()
    {
        if (!car) return;
        level = Mathf.MoveTowards(level, car.IsBraking ? 1 : 0, Time.deltaTime * 14);
        if (rearGlow) rearGlow.intensity = Mathf.Lerp(.35f, 4f, level);
        if (slot < 0 || !shell) return;
        shell.GetPropertyBlock(block, slot);
        block.SetColor("_EmissionColor", running * Mathf.Lerp(1, brakeGain, level));
        shell.SetPropertyBlock(block, slot);
    }
}
