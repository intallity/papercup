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

    void LateUpdate()
    {
        if (!Application.isPlaying || !engine || !car) return;
        int value = engine.Gear;
        if (gear) gear.text = value < 0 ? "R" : value == 0 ? "N" : value.ToString();
        if (speedLabel) speedLabel.text = Mathf.RoundToInt(car.SpeedKph).ToString("000");
        if (rpmLabel) rpmLabel.text = (engine.Rpm/1000f).ToString("0.0");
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
        float rpm = Application.isPlaying && engine ? engine.Rpm : 850;
        float nitro = Application.isPlaying && car ? car.NitroFraction : 1;
        Box(vh,Panel,0,0,286,136);
        Box(vh,Paper,0,135,286,1);
        Box(vh,Muted,0,0,286,1);
        // Traditional bar tachometer. Empty segments remain visible.
        for(int i=0;i<36;i++)
        {
            float x=12+i*7.28f;
            float height=12+i*.22f;
            float fill=Mathf.Clamp01(rpm/9000f*36-i);
            Box(vh,Muted,x,101,5,height);
            Box(vh,i>=30?Red:Paper,x,101,5,height*fill);
        }
        Box(vh,Muted,12,98,262,1);
        Box(vh,Muted,201,36,1,55);
        Box(vh,Muted,12,31,262,1);
        // Nitro reserve, expressed in five simple rectangular cells.
        for(int i=0;i<5;i++)
        {
            float x=62+i*42.4f;
            Box(vh,Muted,x,10,39,9);
            Box(vh,Amber,x,10,39*Mathf.Clamp01(nitro*5-i),9);
        }
    }
}
