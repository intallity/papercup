using UnityEngine;
using UnityEngine.UI;

public sealed class GarageDial : MaskableGraphic
{
    [SerializeField] ArcadeCarController car;
    [SerializeField] EngineTelemetry engine;
    [SerializeField] Text gear;
    [SerializeField] Text speedLabel;
    [SerializeField] Text rpmLabel;
    static readonly Color32 Paper = new(237, 232, 214, 255);
    static readonly Color32 Amber = new(242, 172, 66, 255);
    static readonly Color32 Red = new(190, 62, 39, 255);
    static readonly Color32 Muted = new(97, 96, 87, 255);
    static readonly Color32 Panel = new(18, 19, 20, 224);

    Font arial;
    protected override void OnEnable()
    {
        base.OnEnable();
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
            foreach (Text label in GetComponentsInChildren<Text>(true))
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Destroy(arial);
            arial = null;
        }
    }

    void LateUpdate()
    {
        if (!Application.isPlaying || !engine || !car) return;
        int value = engine.Gear;
        if (gear) gear.text = value < 0 ? "R" : value == 0 ? "N" : value.ToString();
        if (speedLabel) speedLabel.text = Mathf.RoundToInt(car.SpeedKph).ToString();
        if (rpmLabel) rpmLabel.text = (engine.Rpm/1000f).ToString("0.0") + " RPM";
        SetVerticesDirty();
    }

    void Box(VertexHelper vh, Color32 c, float x, float y, float width, float height)
    {
        Rect r = rectTransform.rect;
        Vector2 a = new(r.xMin+x*r.width/286,r.yMin+y*r.height/136);
        Vector2 b = a+new Vector2(width*r.width/286,height*r.height/136);
        int i=vh.currentVertCount;
        vh.AddVert(a,c,Vector2.zero);
        vh.AddVert(new Vector2(a.x,b.y),c,Vector2.zero);
        vh.AddVert(b,c,Vector2.zero);
        vh.AddVert(new Vector2(b.x,a.y),c,Vector2.zero);
        vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float nitro = Application.isPlaying && car ? car.NitroFraction : 1;
        Box(vh,new Color32(8,8,8,240),111,10,163,9);
        Box(vh,new Color32(224,225,215,255),114,12,157*Mathf.Clamp01(nitro),5);
    }
}
