using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ArcadeCarController))]
public sealed class CarKeyboardInput : MonoBehaviour
{
    ArcadeCarController car;
    void Awake() => car = GetComponent<ArcadeCarController>();

    void Update()
    {
        if (!car) return;
        // Enable this component only for the local owner in multiplayer.
        Keyboard k = Keyboard.current;
        if (k == null)
        {
            car.SetInput(0, 0, false, false);
            return;
        }
        car.SetInput(k.wKey.ReadValue() - k.sKey.ReadValue(),
            k.dKey.ReadValue() - k.aKey.ReadValue(),
            k.spaceKey.isPressed, k.leftShiftKey.isPressed);
        if (k.rKey.wasPressedThisFrame) car.ResetCar();
        if (k.escapeKey.wasPressedThisFrame)
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    void OnDisable()
    {
        if (car) car.SetInput(0, 0, false, false);
    }
}
