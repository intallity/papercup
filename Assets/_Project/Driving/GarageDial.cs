using UnityEngine;
using UnityEngine.UI;

public sealed class GarageDial : MaskableGraphic
{
    [SerializeField] ArcadeCarController car;
    [SerializeField] EngineTelemetry engine;
    [SerializeField] Text gear;
    [SerializeField] Text speedLabel;
    [SerializeField] Text rpmLabel;

    Font arial;
    int lastGear = int.MinValue;
    int lastSpeed = int.MinValue;
    int lastRpmTenths = int.MinValue;
    float lastNitro = -1f;

    protected override void OnEnable()
    {
        base.OnEnable();
        lastGear = lastSpeed = lastRpmTenths = int.MinValue;
        lastNitro = -1f;
        if (!Application.isPlaying) return;
        arial = Font.CreateDynamicFontFromOSFont("Arial", 48);
        if (!arial) return;
        foreach (Text label in GetComponentsInChildren<Text>(true))
            label.font = arial;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (arial)
        {
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (Text label in GetComponentsInChildren<Text>(true))
                if (label) label.font = fallback;
            Destroy(arial);
            arial = null;
        }
    }

    void LateUpdate()
    {
        if (!Application.isPlaying || !engine || !car) return;

        int value = engine.Gear;
        if (gear && value != lastGear)
        {
            lastGear = value;
            gear.text = value < 0 ? "R" : value == 0 ? "N" : value.ToString();
        }

        int speed = Mathf.RoundToInt(car.SpeedKph);
        if (speedLabel && speed != lastSpeed)
        {
            lastSpeed = speed;
            speedLabel.text = speed.ToString();
        }

        int rpmTenths = Mathf.RoundToInt(engine.Rpm / 100f);
        if (rpmLabel && rpmTenths != lastRpmTenths)
        {
            lastRpmTenths = rpmTenths;
            rpmLabel.text = $"{rpmTenths * 0.1f:0.0} RPM";
        }

        float nitro = Mathf.Clamp01(car.NitroFraction);
        if (Mathf.Abs(nitro - lastNitro) > 0.002f)
        {
            lastNitro = nitro;
            SetVerticesDirty();
        }
    }

    void Box(VertexHelper vh, Color32 c, float x, float y, float width, float height)
    {
        Rect r = rectTransform.rect;
        Vector2 a = new(r.xMin + x * r.width / 286f, r.yMin + y * r.height / 136f);
        Vector2 b = a + new Vector2(width * r.width / 286f, height * r.height / 136f);
        int i = vh.currentVertCount;
        vh.AddVert(a, c, Vector2.zero);
        vh.AddVert(new Vector2(a.x, b.y), c, Vector2.zero);
        vh.AddVert(b, c, Vector2.zero);
        vh.AddVert(new Vector2(b.x, a.y), c, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float nitro = Application.isPlaying && car ? Mathf.Clamp01(car.NitroFraction) : 1f;
        Box(vh, new Color32(8, 8, 8, 240), 111, 10, 163, 9);
        Box(vh, new Color32(224, 225, 215, 255), 114, 12, 157f * nitro, 5);
    }
}
