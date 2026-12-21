using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Plays a click sound when the button on the same GameObject is clicked.
    /// The default sound and mixer group are assigned in the script import settings, so they are filled in
    /// automatically when the component is added in the Editor.
    /// All buttons share one AudioSource that survives scene loads, so the sound is not cut off
    /// when the click reloads the scene or hides the button.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class UIButtonClick : MonoBehaviour
    {
        [Header("Setup")]
        public AudioClip ClickSound;
        [Range(0f, 1f)]
        public float Volume = 1f;
        [Tooltip("Output of the shared AudioSource. Taken from the first button that plays a sound.")]
        public AudioMixerGroup MixerGroup;

        private static AudioSource _audioSource;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(PlayClickSound);
        }

        private void PlayClickSound()
        {
            if (ClickSound == null)
                return;

            if (_audioSource == null)
            {
                var audioObject = new GameObject(nameof(UIButtonClick));
                DontDestroyOnLoad(audioObject);

                _audioSource = audioObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.outputAudioMixerGroup = MixerGroup;
            }

            _audioSource.PlayOneShot(ClickSound, Volume);
        }
    }
}
