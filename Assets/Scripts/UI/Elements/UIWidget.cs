using Fusion;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Base of the UI scripts that need scene objects. They live in prefabs, so UIMain gives them the references.
    /// </summary>
    public class UIWidget : MonoBehaviour
    {
        public UIMain UIMain { get; private set; }
        public GameManager GameManager { get; private set; }
        public NetworkRunner Runner => GameManager.Runner;

        /// <summary>
        /// Called by UIMain in its Awake, also for widgets that are inactive.
        /// </summary>
        public void Initialize(UIMain uiMain, GameManager gameManager)
        {
            UIMain = uiMain;
            GameManager = gameManager;
        }
    }
}
