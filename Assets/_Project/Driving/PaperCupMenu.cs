using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PaperCupMenu : MonoBehaviour
{
    [SerializeField] Button driveButton;
    [SerializeField] Button quitButton;
    [SerializeField] Button[] menuButtons;
    readonly List<Button> items = new();
    bool starting;

    void Awake()
    {
        items.Clear();
        if (menuButtons != null && menuButtons.Length > 0)
        {
            for (int i = 0; i < menuButtons.Length; i++)
                if (menuButtons[i] && menuButtons[i].gameObject.activeInHierarchy) items.Add(menuButtons[i]);
        }
        if (items.Count == 0)
        {
            if (driveButton) items.Add(driveButton);
            if (quitButton) items.Add(quitButton);
        }
    }

    void Start()
    {
        if (items.Count > 0 && items[0]) items[0].Select();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || starting || items.Count == 0) return;

        int move = 0;
        if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) move = 1;
        else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) move = -1;

        var selectedObj = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        int currentIndex = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] && items[i].gameObject == selectedObj) { currentIndex = i; break; }
        }

        if (move != 0)
        {
            int nextIndex = currentIndex < 0 ? 0 : (currentIndex + move + items.Count) % items.Count;
            if (items[nextIndex])
            {
                items[nextIndex].Select();
                currentIndex = nextIndex;
            }
        }

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            int index = currentIndex >= 0 ? currentIndex : 0;
            if (items[index] && items[index].IsInteractable() && items[index].gameObject.activeInHierarchy)
                items[index].onClick.Invoke();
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
