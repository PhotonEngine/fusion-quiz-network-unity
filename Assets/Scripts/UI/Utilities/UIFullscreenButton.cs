using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Switches between fullscreen and windowed mode. Hidden in the Editor, where it would do nothing, and on mobile devices,
    /// where web builds already fill the browser window and iPhones don't support fullscreen for web pages.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class UIFullscreenButton : MonoBehaviour, IPointerDownHandler
    {
        [Header("Setup")]
        public Sprite EnterFullscreenIcon;
        public Sprite ExitFullscreenIcon;

        [Header("References")]
        public Image Icon;

        private bool _isFullscreenShown;

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            // Browsers allow fullscreen only during an input event, so web builds send the request with the next one.
            // Switching on press lets the release complete it, a click would need a second click.
            Screen.fullScreen = !Screen.fullScreen;
        }

        private void Awake()
        {
            if (Application.isEditor || Application.isMobilePlatform)
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            // Players can also leave fullscreen with Esc or the window controls
            if (Screen.fullScreen == _isFullscreenShown)
                return;

            _isFullscreenShown = Screen.fullScreen;
            Icon.sprite = _isFullscreenShown ? ExitFullscreenIcon : EnterFullscreenIcon;
        }
    }
}
