using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Makes an avatar look around by glancing with its face to the sides from time to time.
    /// The glance is an offset added to the face position after the avatar animation is applied.
    /// </summary>
    [RequireComponent(typeof(UIAvatar))]
    public sealed class UIAvatarLookAround : MonoBehaviour
    {
        [Header("Setup")]
        [Tooltip("Maximum face offset from its animated position.")]
        public Vector2 LookRange = new Vector2(5f, 2.5f);
        public float MinLookDuration = 0.8f;
        public float MaxLookDuration = 2.5f;
        public float LookSmoothTime = 0.1f;

        private RectTransform _face;
        private Vector2 _targetOffset;
        private Vector2 _offset;
        private Vector2 _offsetVelocity;
        private Vector2 _lastFacePosition;
        private float _nextLookTime;

        private void Awake()
        {
            _face = GetComponent<UIAvatar>().Face;
            _lastFacePosition = _face.anchoredPosition;
        }

        private void LateUpdate()
        {
            if (Time.time >= _nextLookTime)
            {
                // Glance left or right, or look back to the center
                float direction = Random.value < 0.4f ? 0f : Mathf.Sign(Random.value - 0.5f);
                _targetOffset = new Vector2(direction * LookRange.x, Random.Range(-1f, 1f) * LookRange.y);
                _nextLookTime = Time.time + Random.Range(MinLookDuration, MaxLookDuration);
            }

            Vector2 previousOffset = _offset;
            _offset = Vector2.SmoothDamp(_offset, _targetOffset, ref _offsetVelocity, LookSmoothTime);

            // The avatar animator rewrites the face position every frame. When it did not (e.g. the animator is disabled),
            // the position still contains the previous offset that needs to be removed first.
            Vector2 facePosition = _face.anchoredPosition;
            if (facePosition == _lastFacePosition)
            {
                facePosition -= previousOffset;
            }

            _lastFacePosition = facePosition + _offset;
            _face.anchoredPosition = _lastFacePosition;
        }
    }
}
