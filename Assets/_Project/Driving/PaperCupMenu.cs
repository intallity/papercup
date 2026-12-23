using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PaperCupMenu : MonoBehaviour
{
    [SerializeField] Button driveButton;
    [SerializeField] Button quitButton;
    bool starting;

    void Start()
    {
        if (driveButton) driveButton.Select();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || starting) return;

        if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
        {
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            var next = driveButton && selected == driveButton.gameObject ? quitButton : driveButton;
            if (next) next.Select();
        }

        if (keyboard.enterKey.wasPressedThisFrame)
        {
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (quitButton && selected == quitButton.gameObject) Quit();
            else StartDrive();
        }
    }

    public void StartDrive()
    {
        if (starting) return;
        starting = true;
        SceneManager.LoadScene("Sandbox_Drive");
    }

    public void Quit() => Application.Quit();
}
