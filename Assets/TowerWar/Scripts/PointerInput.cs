#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define TOWERWAR_NEW_INPUT
#endif
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if TOWERWAR_NEW_INPUT
using UnityEngine.InputSystem;
#endif

namespace TowerWar
{
    /// <summary>
    /// Fare ve tek parmak dokunmayi tek bir isaretciye indirger.
    /// Eski Input Manager ile de yeni Input System ile de calisir (Player Settings'e gore secilir).
    /// </summary>
    public class PointerInput
    {
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private bool wasPressed;

        public Vector2 ScreenPosition { get; private set; }
        public bool IsPressed { get; private set; }
        public bool PressedThisFrame { get; private set; }
        public bool ReleasedThisFrame { get; private set; }
        public bool RightClicked { get; private set; }

        public void Poll()
        {
            bool pressed;
#if TOWERWAR_NEW_INPUT
            Pointer pointer = Pointer.current;
            pressed = pointer != null && pointer.press.isPressed;
            // Parmak kalkinca konum sifirlanabilir; birakma aninda son basili konum korunur.
            if (pointer != null && (pressed || !wasPressed)) ScreenPosition = pointer.position.ReadValue();
            RightClicked = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#else
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                pressed = touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
                ScreenPosition = touch.position;
                RightClicked = false;
            }
            else
            {
                pressed = Input.GetMouseButton(0);
                if (pressed || !wasPressed) ScreenPosition = Input.mousePosition;
                RightClicked = Input.GetMouseButtonDown(1);
                if (RightClicked) ScreenPosition = Input.mousePosition;
            }
#endif
            PressedThisFrame = pressed && !wasPressed;
            ReleasedThisFrame = !pressed && wasPressed;
            IsPressed = pressed;
            wasPressed = pressed;
        }

        public bool IsOverUI()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            PointerEventData data = new PointerEventData(eventSystem) { position = ScreenPosition };
            Hits.Clear();
            eventSystem.RaycastAll(data, Hits);
            return Hits.Count > 0;
        }
    }
}
