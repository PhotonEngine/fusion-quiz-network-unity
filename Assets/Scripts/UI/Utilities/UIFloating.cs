using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Gently bobs and sways a decorative UI element around its initial position and rotation.
    /// Every instance starts at a random phase, so multiple elements do not move in unison.
    /// </summary>
    public sealed class UIFloating : MonoBehaviour
    {
        [Header("Setup")]
        public float BobHeight = 6f;
        public float BobPeriod = 3.2f;
        [Tooltip("Maximum rotation in degrees to each side.")]
        public float SwayAngle = 3f;
        public float SwayPeriod = 4.5f;

        private RectTransform _rectTransform;
        private Vector2 _initialPosition;
        private float _initialAngle;
        private float _phase;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            _initialPosition = _rectTransform.anchoredPosition;
            _initialAngle = _rectTransform.localEulerAngles.z;
            _phase = Random.Range(0f, 100f);
        }

        private void Update()
        {
            float time = Time.time + _phase;

            float bob = Mathf.Sin(time * 2f * Mathf.PI / BobPeriod) * BobHeight;
            float sway = Mathf.Sin(time * 2f * Mathf.PI / SwayPeriod) * SwayAngle;

            _rectTransform.anchoredPosition = _initialPosition + new Vector2(0f, bob);
            _rectTransform.localRotation = Quaternion.Euler(0f, 0f, _initialAngle + sway);
        }
    }
}
