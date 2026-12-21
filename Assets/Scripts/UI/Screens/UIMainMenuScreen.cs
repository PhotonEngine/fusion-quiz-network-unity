using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace QuizNetwork
{
    /// <summary>
    /// Main menu. Connects the player to a Shared mode session in the chosen region and handles leaving it.
    /// Leaving reloads the scene, which resets all scene objects to their initial state.
    /// </summary>
    public sealed class UIMainMenuScreen : UIWidget
    {
        /// <summary>
        /// Photon Cloud region the player can pick in the region dropdown.
        /// </summary>
        [Serializable]
        public struct RegionOption
        {
            [Tooltip("Photon Cloud region code, for example eu or us.")]
            public string Code;
            [Tooltip("Name shown in the region dropdown.")]
            public string Name;
        }

        private const string RegionPrefsKey = "Region";

        [Header("Setup")]
        [Tooltip("Prefab with NetworkRunner and NetworkEvents components.")]
        public NetworkRunner RunnerPrefab;
        [Tooltip("First option of the region dropdown. It connects to the region with the lowest ping.")]
        public string BestRegionOption = "Best Region";
        [Tooltip("Regions the player can choose from. Regions not allowed for the AppId in the Photon Dashboard fail to connect.")]
        public RegionOption[] Regions;

        [Header("References")]
        public TMP_InputField NicknameInput;
        [Tooltip("Accepts only digits. Its character limit is the length of the room numbers. Empty joins a random public room, a number joins or creates a private room.")]
        public TMP_InputField RoomNameInput;
        [Tooltip("Rooms exist only in the region where they were created, so players who want to play together have to be in the same region.")]
        public TMP_Dropdown RegionDropdown;
        public GameObject StartGameButton;
        [Tooltip("Replaces the Start Game button while connecting, so the player can cancel the connection.")]
        public GameObject DisconnectButton;
        public TextMeshProUGUI StatusText;
        [Tooltip("Shows the local player's avatar. The avatar is chosen in the lobby.")]
        public UIAvatar AvatarPreview;
        [Tooltip("Quits the application. Shown only on desktop, other platforms have their own way to close the game.")]
        public Button QuitButton;
        [Tooltip("Shows the application version, so players and testers can tell which build is running.")]
        public TextMeshProUGUI VersionText;

        // Static so the reason of an unexpected disconnect survives the scene reload and can be shown in the menu
        private static string _shutdownStatus;

        private NetworkRunner _runner;
        private bool _isLeaving;

        private string _roomNameHint => $"Enter {RoomNameInput.characterLimit} digits for a private room\nLeave empty for a public room";

        // The first option is the best region, which is an empty region code
        private string _selectedRegion => RegionDropdown.value == 0 ? string.Empty : Regions[RegionDropdown.value - 1].Code;

        public void StartGame()
        {
            // An empty room name joins a random open room or creates a new one
            JoinSession(RoomNameInput.text, _selectedRegion);
        }

        /// <summary>
        /// Joins or creates the session with the given name in the given region. An empty region connects to the region with the lowest ping.
        /// Also used by Multiplayer Play Mode Virtual Players to follow the main Editor.
        /// </summary>
        public async void JoinSession(string sessionName, string region)
        {
            if (_runner != null)
                return;

            if (sessionName.Length != 0 && sessionName.Length != RoomNameInput.characterLimit)
            {
                StatusText.text = $"Room number must have {RoomNameInput.characterLimit} digits";
                return;
            }

            // Player reads the nickname when it spawns
            PlayerPrefs.SetString(Player.NicknamePrefsKey, NicknameInput.text);

            SetConnecting(true);
            StatusText.text = "Connecting...";

            _runner = Instantiate(RunnerPrefab);

            // Scene info is needed so scene objects (GameManager) are registered with the runner
            var sceneInfo = new NetworkSceneInfo();
            sceneInfo.AddSceneRef(SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex));

            // A copy, so the region does not change the global settings. Photon Voice follows the region of the session by itself.
            FusionAppSettings appSettings = PhotonAppSettings.Global.AppSettings.GetCopy();
            appSettings.FixedRegion = region;

            var startGameArgs = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = sessionName,
                // Rooms with a chosen number are private: random matchmaking skips them, so only players who know the number can join
                IsVisible = sessionName.Length == 0,
                // Rooms created by random matchmaking get a short number players can tell each other, instead of the default GUID
                SessionNameGenerator = GenerateRoomName,
                PlayerCount = GameManager.MaxPlayers,
                Scene = sceneInfo,
                CustomPhotonAppSettings = appSettings,
            };

            StartGameResult result = await _runner.StartGame(startGameArgs);

            // Player disconnected while connecting, LeaveGame reloads the scene
            if (_isLeaving)
                return;

            if (result.Ok == false)
            {
                // The runner shuts down and destroys itself when the start fails
                _runner = null;
                SetConnecting(false);
                StatusText.text = $"Connection failed: {result.ShutdownReason}";
                return;
            }

            // Listen only after a successful start, any shutdown from now on is unexpected (e.g. lost connection)
            _runner.GetComponent<NetworkEvents>().OnShutdown.AddListener(OnShutdown);

            StatusText.text = string.Empty;

            // Let Multiplayer Play Mode Virtual Players join the same session. The best region could differ for them, so they get the actual one.
            FusionMppm.MainEditor?.Send(new MppmJoinCommand { SessionName = _runner.SessionInfo.Name, Region = _runner.SessionInfo.Region });
        }

        /// <summary>
        /// Shuts down the runner and reloads the scene. Called by the Disconnect button and by the leave buttons of the other screens.
        /// </summary>
        public async void LeaveGame()
        {
            if (_runner == null || _isLeaving)
                return;

            _isLeaving = true;
            StatusText.text = "Disconnecting...";

            // Leaving on purpose is not reported as a disconnect
            _runner.GetComponent<NetworkEvents>().OnShutdown.RemoveListener(OnShutdown);

            await _runner.Shutdown();

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void Awake()
        {
            // Every player starts with a random avatar that can be changed in the lobby
            if (PlayerPrefs.HasKey(Player.AvatarShapePrefsKey) == false)
            {
                PlayerPrefs.SetInt(Player.AvatarShapePrefsKey, Random.Range(0, AvatarPreview.Shapes.Length));
                PlayerPrefs.SetInt(Player.AvatarColorPrefsKey, Random.Range(0, AvatarPreview.Colors.Length));
            }

            NicknameInput.text = PlayerPrefs.GetString(Player.NicknamePrefsKey);

            InitializeRegions();

            // The input field silently ignores anything but digits, so tell the player what it expects while typing
            RoomNameInput.onSelect.AddListener(_ => StatusText.text = _roomNameHint);
            RoomNameInput.onDeselect.AddListener(_ => ClearRoomNameHint());

            StatusText.text = _shutdownStatus;
            _shutdownStatus = null;

            SetConnecting(false);

            // Browser and mobile players cannot or should not quit themselves
            QuitButton.gameObject.SetActive(Application.isMobilePlatform == false && Application.platform != RuntimePlatform.WebGLPlayer);
            QuitButton.onClick.AddListener(UIMain.LeavePopup.ShowQuitGame);

            VersionText.text = $"v{Application.version}";
        }

        private void OnEnable()
        {
            // The avatar could change in the lobby
            AvatarPreview.SetAvatar(PlayerPrefs.GetInt(Player.AvatarShapePrefsKey), PlayerPrefs.GetInt(Player.AvatarColorPrefsKey));
        }

        private void InitializeRegions()
        {
            var options = new List<string>(Regions.Length + 1) { BestRegionOption };
            foreach (RegionOption region in Regions)
            {
                options.Add(region.Name);
            }

            RegionDropdown.ClearOptions();
            RegionDropdown.AddOptions(options);

            // A saved region that is not in the list anymore shows as the best region
            string savedRegion = PlayerPrefs.GetString(RegionPrefsKey);
            RegionDropdown.SetValueWithoutNotify(Array.FindIndex(Regions, region => region.Code == savedRegion) + 1);

            RegionDropdown.onValueChanged.AddListener(_ => PlayerPrefs.SetString(RegionPrefsKey, _selectedRegion));
        }

        private void ClearRoomNameHint()
        {
            // Keep any other status, e.g. a validation error shown by Start Game
            if (StatusText.text == _roomNameHint)
            {
                StatusText.text = string.Empty;
            }
        }

        private void SetConnecting(bool isConnecting)
        {
            StartGameButton.SetActive(isConnecting == false);
            DisconnectButton.SetActive(isConnecting);

            NicknameInput.interactable = isConnecting == false;
            RoomNameInput.interactable = isConnecting == false;
            RegionDropdown.interactable = isConnecting == false;
        }

        private string GenerateRoomName()
        {
            string roomName = string.Empty;
            for (int i = 0; i < RoomNameInput.characterLimit; i++)
            {
                roomName += Random.Range(0, 10);
            }

            return roomName;
        }

        private void OnShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            _shutdownStatus = $"Disconnected: {reason}";
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
