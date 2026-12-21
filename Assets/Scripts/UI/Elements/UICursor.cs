using UnityEngine;
using UnityEngine.InputSystem;

namespace QuizNetwork
{
    /// <summary>
    /// Replaces the system mouse cursor with UI images that follow the mouse.
    /// Hardware cursors are shown at different sizes on each platform, UI images scale with the rest of the UI.
    /// Each image has its pivot at the click point, size and look are set up in the Cursor prefab.
    /// Where a press would start a line of the player's drawing, the cursor turns into a pencil.
    /// </summary>
    public sealed class UICursor : UIWidget
    {
        [Header("References")]
        public GameObject Point;
        [Tooltip("Shown over interactable UI elements.")]
        public GameObject Clickable;
        [Tooltip("Shown while an interactable UI element is pressed.")]
        public GameObject Clicked;
        [Tooltip("Shown where the player can draw and while drawing.")]
        public GameObject Draw;

        private void Start()
        {
            // The WebGL player shows the system cursor again after loading the first scene but Cursor.visible stays false,
            // so it is shown first for the hide to take effect.
            Cursor.visible = true;
            Cursor.visible = false;
        }

        private void Update()
        {
            // Without a mouse there is no cursor to draw
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                SetCursor(null);
                return;
            }

            Vector2 mousePosition = mouse.position.ReadValue();

            RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform, mousePosition, UIMain.Ink.canvas.worldCamera, out Vector3 position);
            transform.position = position;

            // Outside the window and on touch devices the cursor is not drawn. Phones can report a mouse, but touches only move it.
            bool isVisible = Application.isMobilePlatform == false && new Rect(0f, 0f, Screen.width, Screen.height).Contains(mousePosition);
            bool isOverClickable = isVisible && UIMain.Ink.IsOverButton(mousePosition);
            bool isPressed = mouse.leftButton.isPressed;
            // A line that was started continues over buttons
            bool canDraw = isVisible && (UIMain.Ink.IsDrawing || (isOverClickable == false && UIMain.Ink.IsDrawingArea(mousePosition)));

            if (isVisible == false)
            {
                SetCursor(null);
            }
            else if (canDraw)
            {
                SetCursor(Draw);
            }
            else if (isOverClickable)
            {
                SetCursor(isPressed ? Clicked : Clickable);
            }
            else
            {
                SetCursor(Point);
            }
        }

        private void SetCursor(GameObject cursor)
        {
            Point.SetActive(cursor == Point);
            Clickable.SetActive(cursor == Clickable);
            Clicked.SetActive(cursor == Clicked);
            Draw.SetActive(cursor == Draw);
        }
    }
}
