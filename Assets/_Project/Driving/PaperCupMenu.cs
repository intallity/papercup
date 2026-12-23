using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public sealed class PaperCupMenu : MonoBehaviour
{
    bool starting;
    GUIStyle title, subtitle, button;

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) StartDrive();
    }

    void StartDrive()
    {
        if (starting) return;
        starting = true;
        SceneManager.LoadScene("Sandbox_Drive");
    }

    void OnGUI()
    {
        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { fontSize = 63, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(.93f,.90f,.82f);
            subtitle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            subtitle.normal.textColor = new Color(.93f,.70f,.35f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 22, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 8, 8, 8) };
        }
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-960*scale)*.5f,(Screen.height-540*scale)*.5f,0), Quaternion.identity, Vector3.one*scale);
        GUI.color = new Color(.035f,.055f,.08f,.96f);
        GUI.DrawTexture(new Rect(0,0,960,540),Texture2D.whiteTexture);
        GUI.color = new Color(.85f,.48f,.16f);
        GUI.DrawTexture(new Rect(82,138,84,4),Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(76,144,700,95),"papercup",title);
        GUI.Label(new Rect(84,230,680,38),"夜の街   /   BAY QUARTER",subtitle);
        if (GUI.Button(new Rect(84,320,280,52),"FREE DRIVE   > ",button)) StartDrive();
        if (GUI.Button(new Rect(84,382,280,52),"QUIT",button)) Application.Quit();
        GUI.Label(new Rect(84,470,700,30),"ENTER  /  START",subtitle);
        GUI.matrix = old;
    }
}
