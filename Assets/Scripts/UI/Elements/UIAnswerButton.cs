using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Visual state of an answer button. Values match the AnswerState conditions in AnswerButton.controller.
    /// </summary>
    public enum EAnswerButtonState
    {
        None,
        Selected,
        Correct,
        Wrong,
        Dimmed,
    }

    /// <summary>
    /// Answer button in the game screen. Its animator shows the selected, correct and wrong answers.
    /// </summary>
    public sealed class UIAnswerButton : MonoBehaviour
    {
        [Header("References")]
        public Button Button;
        public TextMeshProUGUI Label;
        public Animator Animator;

        public void SetState(EAnswerButtonState state)
        {
            Animator.SetInteger(AnimatorId.AnswerState, (int)state);
        }
    }
}
