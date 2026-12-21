using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Avatar made of a shape and a color. Shape and color indices are synchronized as Player.AvatarShape and Player.AvatarColor.
    /// </summary>
    public sealed class UIAvatar : MonoBehaviour
    {
        [Header("Setup")]
        public Sprite[] Shapes;
        public Color[] Colors;
        [Tooltip("Shortest time in seconds the speaking mouth holds one shape.")]
        public float MinMouthHoldTime = 0.06f;
        [Tooltip("Longest time in seconds the speaking mouth holds one shape.")]
        public float MaxMouthHoldTime = 0.18f;

        [Header("References")]
        public Image Shape;
        [Tooltip("Parent of the eyes and mouth.")]
        public RectTransform Face;
        [Tooltip("Parent of the mouths shown by the expressions, hidden while the speaking mouth is open.")]
        public GameObject Mouth;
        [Tooltip("Open mouth shown in turns with the expression mouth while the player speaks. Animations must not control it.")]
        public GameObject SpeakingMouth;
        public Animator Animator;

        private bool _isSpeaking;
        private bool _isMouthOpen;
        private float _mouthTimer;

        public void SetAvatar(int shapeIndex, int colorIndex)
        {
            Shape.sprite = Shapes[shapeIndex];
            Shape.color = Colors[colorIndex];
        }

        public void PlayExpression(int triggerHash)
        {
            if (Animator.isActiveAndEnabled == false)
                return;

            Animator.SetTrigger(triggerHash);
        }

        public void SetSpeaking(bool isSpeaking)
        {
            _isSpeaking = isSpeaking;
        }

        private void Update()
        {
            if (_isSpeaking == false)
            {
                if (_isMouthOpen)
                {
                    SetMouthOpen(false);
                    _mouthTimer = 0f;
                }

                return;
            }

            _mouthTimer -= Time.deltaTime;
            if (_mouthTimer > 0f)
                return;

            SetMouthOpen(Random.value > 0.5f);
            _mouthTimer = Random.Range(MinMouthHoldTime, MaxMouthHoldTime);
        }

        private void SetMouthOpen(bool isOpen)
        {
            if (isOpen == _isMouthOpen)
                return;

            _isMouthOpen = isOpen;
            Mouth.SetActive(isOpen == false);
            SpeakingMouth.SetActive(isOpen);
        }

        private void OnEnable()
        {
            // The idle state uses this parameter as its cycle offset, so avatars shown together do not move in unison.
            // Unlike a random start time, the offset also holds when all avatars return to idle after an expression.
            // It is set here because the animator resets its parameters when disabled.
            if (Animator.isActiveAndEnabled)
            {
                Animator.SetFloat(AnimatorId.AvatarIdleOffset, Random.value);
            }
        }
    }
}
