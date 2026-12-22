using UnityEngine;
using UnityEngine.UI;

public sealed class GarageDial : MaskableGraphic
{
    [SerializeField] ArcadeCarController car;
    [SerializeField] EngineTelemetry engine;
    [SerializeField] Text gear;
    int lastGear = -2;
    static readonly string[] Gears = { "R", "N", "1", "2", "3", "4", "5" };
    static readonly int[] Digits = { 63,6,91,79,102,109,125,7,127,111 };
    static readonly float[] Angles = { 216,190,163,136,109,81,53,22,-4,-31 };
    static readonly Vector2[] Cells = {
        new(249,626),new(270,679),new(296,726),new(326,766),
        new(360,802),new(391,831),new(428,850),new(467,869),
        new(509,883),new(553,894),new(598,901),new(644,905)
    };
    static readonly Color32 Ivory = new Color32(255,235,194,255);
    static readonly Color32 Aqua = new Color32(18,248,225,255);

    void LateUpdate()
    {
        if (!Application.isPlaying || !engine) return;
        if (engine.Gear != lastGear)
        {
            lastGear = engine.Gear;
            gear.text = Gears[lastGear+1];
        }
        SetVerticesDirty();
    }

    // Artwork coordinates are measured from the top left of the 1536 by 1024 design.
    Vector2 Pixel(Vector2 pt)
    {
        var r = rectTransform.rect;
        return new Vector2(r.xMin+pt.x*r.width/1536, r.yMax-pt.y*r.height/1024);
    }

    void Quad(VertexHelper vh, Color32 color, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int i = vh.currentVertCount;
        vh.AddVert(Pixel(a),color,Vector2.zero);
        vh.AddVert(Pixel(b),color,Vector2.zero);
        vh.AddVert(Pixel(c),color,Vector2.zero);
        vh.AddVert(Pixel(d),color,Vector2.zero);
        vh.AddTriangle(i,i+1,i+2);
        vh.AddTriangle(i,i+2,i+3);
    }

    void Digit(VertexHelper vh,int digit,float x,float y,float size)
    {
        int mask = Digits[digit];
        Vector2 At(float u,float v) => new Vector2(x+size*(u-v*.15f),y+size*v);
        void Bar(int bit,float u,float v,float w,float h)
        {
            if ((mask & (1<<bit)) != 0)
                Quad(vh,Ivory,At(u,v),At(u+w,v),At(u+w,v+h),At(u,v+h));
        }
        Bar(0,-.39f,-1,.78f,.215f);
        Bar(1,.28f,-.89f,.22f,.865f);
        Bar(2,.28f,.025f,.22f,.865f);
        Bar(3,-.39f,.785f,.78f,.215f);
        Bar(4,-.5f,.025f,.22f,.865f);
        Bar(5,-.5f,-.89f,.22f,.865f);
        Bar(6,-.39f,-.11f,.78f,.22f);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float rpm = Application.isPlaying && engine ? engine.Rpm/1000 : .85f;
        int speed = Application.isPlaying && car ? Mathf.RoundToInt(car.SpeedKph) : 0;
        float reserve = Application.isPlaying && car ? car.NitroFraction : 1;
        int index = Mathf.Clamp((int)rpm,0,8);
        float angle = Mathf.Lerp(Angles[index],Angles[index+1],rpm-index)*Mathf.Deg2Rad;
        Vector2 d = new Vector2(Mathf.Cos(angle),-Mathf.Sin(angle));
        Vector2 n = Vector2.Perpendicular(d);
        Vector2 hub = new Vector2(704,462);
        Vector2 start = hub+d*45, end = hub+d*367;
        Quad(vh,new Color32(255,41,12,255),start-n*12,start+n*12,end+n*3,end-n*3);
        Quad(vh,Ivory,start-n*10,start-n*7,end-n*1,end-n*3);
        if (speed>=100) Digit(vh,speed/100,909,793,80);
        if (speed>=10) Digit(vh,speed/10%10,1020,793,80);
        Digit(vh,speed%10,1131,793,80);
        int tenth = Mathf.FloorToInt(rpm*10+.5f);
        Digit(vh,tenth/10,669,640,35);
        Digit(vh,tenth%10,746,640,35);
        Quad(vh,Ivory,new(696,663),new(708,663),new(708,675),new(696,675));
        for (int i=0;i<Cells.Length;i++)
        {
            float fill = Mathf.Clamp01(reserve*Cells.Length-i);
            if (fill<=0) break;
            Vector2 a = Cells[i];
            Vector2 line = (Cells[Mathf.Min(11,i+1)]-Cells[Mathf.Max(0,i-1)]).normalized;
            Vector2 width = Vector2.Perpendicular(line)*19;
            Vector2 b = a+line*17;
            a=b-line*(34*fill);
            Quad(vh,car && car.IsBoosting ? Color.white : Aqua,a-width,b-width,b+width,a+width);
        }
    }
}
