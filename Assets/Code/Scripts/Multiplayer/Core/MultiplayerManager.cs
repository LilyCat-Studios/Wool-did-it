using System;
using System.Collections;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.Lobby;
using PlayEveryWare.EpicOnlineServices;
using PurrNet;
using PurrNet.Transports;
using UnityEngine;
using Attribute = Epic.OnlineServices.Lobby.Attribute;

public class MultiplayerManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LobbyBrowser _lobbyBrowser;
    [SerializeField] private NetworkManager _networkManager;
    [SerializeField] private TransportSwitcher _transportSwitcher;

    public static MultiplayerManager Instance { get; private set; }

    /// <summary>
    /// Test seam. When true, IsLoggedIn reports true without a real EOS login.
    /// Only use it in tests that return before the first EOS call. 
    /// Never set it in production code.
    /// </summary>
    internal bool _loggedInOverride;
    public bool IsLoggedIn => 
        _loggedInOverride || (_localUserId != null && _localUserId.IsValid());

    private const string _bucketId = "WoolDidItBucket_v0.0.1";
    private const string _gameTag = "WOOLDIDIT";
    internal const string _roomCodeChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    internal const int _roomCodeLength = 6;
    private const uint _maxPlayers = 8;
    private const uint _maxBrowserResults = 25;

    private const string _hostPuidKey = "HOST_PUID";
    private const string _lobbyNameKey = "LOBBY_NAME";
    private const string _roomCodeKey = "ROOM_CODE";
    private const string _gameTagKey = "GAME_TAG";

    internal ProductUserId _localUserId;
    internal string _currentLobbyId;

    internal bool _isHost;
    internal bool _isInLobby;
    internal bool _isJoiningLobby;
    internal bool _isSearchingRoomCode;
    private bool _isStartingHost;
    private bool _deviceIdRetried;
    private bool _userCreated;
    private bool _isWaitingForPlayerSpawn;

    private static ConnectInterface Connect => EOSManager.Instance.GetEOSConnectInterface();
    private static LobbyInterface Lobby => EOSManager.Instance.GetEOSLobbyInterface();

    // ───────────────────────────── Public methods ─────────────────────────────

    public bool IsInLobby => _isInLobby;
    public event Action OnLobbyStateChanged;

    public void SetLobbyBrowser(LobbyBrowser browser)
    {
        _lobbyBrowser = browser;

        if (IsLoggedIn)
            RefreshLobbies();
    }

    public void CreateDefaultLobby()
    {
        if (!IsLoggedIn)
        {
            Debug.LogWarning("[EOS] Not logged in yet.");
            return;
        }

        if (_isInLobby)
        {
            Debug.LogWarning("[EOS] Already hosting or in a lobby.");
            return;
        }

        if (!ValidateReferences())
            return;

        string roomCode = GenerateRoomCode();

        CreateLobbyOptions options = new()
        {
            LocalUserId = _localUserId,
            MaxLobbyMembers = _maxPlayers,
            PermissionLevel = LobbyPermissionLevel.Publicadvertised,
            PresenceEnabled = false,
            BucketId = _bucketId,
            AllowInvites = true
        };

        Lobby.CreateLobby(ref options, null, (ref CreateLobbyCallbackInfo info) =>
        {
            if (info.ResultCode != Result.Success)
            {
                Debug.LogError($"[EOS] CreateLobby failed: {info.ResultCode}");
                return;
            }

            _currentLobbyId = info.LobbyId;
            _isHost = true;
            SetLobbyState(true);

            SetLobbyAttributes(info.LobbyId, "Wool Did It Room", roomCode);
        });
    }

    public void RefreshLobbies()
    {
        if (_lobbyBrowser == null || !IsLoggedIn)
            return;

        if (!TryCreateSearch(_maxBrowserResults, out LobbySearch search))
            return;

        SetSearchParameter(search, _gameTagKey, _gameTag);

        FindLobbies(search, success =>
        {
            if (success && _lobbyBrowser != null)
                PopulateBrowser(search);
        });
    }

    public void JoinLobby(string lobbyId)
    {
        if (!IsLoggedIn)
            return;

        if (_isJoiningLobby || _isInLobby)
        {
            Debug.LogWarning("[EOS] Already joining or in a lobby!");
            return;
        }

        if (!ValidateReferences() || !TryCreateSearch(1, out LobbySearch search))
            return;

        _isJoiningLobby = true;

        LobbySearchSetLobbyIdOptions idOptions = new() { LobbyId = lobbyId };
        search.SetLobbyId(ref idOptions);

        FindLobbies(search, success =>
        {
            if (success && TryCopyResult(search, 0, out LobbyDetails details))
                JoinFoundLobby(lobbyId, details);
            else
                _isJoiningLobby = false;
        });
    }

    public void JoinLobbyByRoomCode(string roomCode)
    {
        if (!IsLoggedIn)
        {
            Debug.LogWarning("[EOS] Not logged in.");
            return;
        }

        if (_isJoiningLobby || _isInLobby || _isSearchingRoomCode)
        {
            Debug.LogWarning("[EOS] Already joining, searching, or in a lobby.");
            return;
        }

        if (string.IsNullOrWhiteSpace(roomCode))
        {
            Debug.LogWarning("[EOS] Please enter a room code.");
            return;
        }

        roomCode = roomCode.Trim().ToUpperInvariant();

        if (!TryCreateSearch(1, out LobbySearch search))
        {
            Debug.LogError("[EOS] Failed to create room code search.");
            return;
        }

        _isSearchingRoomCode = true;

        SetSearchParameter(search, _gameTagKey, _gameTag);
        SetSearchParameter(search, _roomCodeKey, roomCode);

        FindLobbies(search, success =>
        {
            _isSearchingRoomCode = false;

            if (success && TryGetFirstLobbyId(search, out string foundLobbyId))
            {
                Debug.Log($"[EOS] Found room with code {roomCode}. Joining...");
                JoinLobby(foundLobbyId);
            }
            else
            {
                Debug.LogWarning($"[EOS] No lobby found with room code: {roomCode}");
            }
        });
    }

    public void LeaveCurrentLobby()
    {
        if (!_isInLobby)
        return;

        Debug.Log("[EOS] Leaving lobby.");

        // Save the information before resetting the state.
        string lobbyId = _currentLobbyId;
        bool wasHost = _isHost;

        // Reset local lobby state first.
        _currentLobbyId = null;
        _isHost = false;
        _isJoiningLobby = false;
        SetLobbyState(false);

        // Leave or destroy the EOS lobby.
        if (!string.IsNullOrEmpty(lobbyId) &&
            IsLoggedIn &&
            EOSManager.Instance != null)
        {
            if (wasHost)
            {
                DestroyLobbyOptions options = new()
                {
                    LobbyId = lobbyId,
                    LocalUserId = _localUserId
                };

                Lobby.DestroyLobby(
                    ref options,
                    null,
                    (ref DestroyLobbyCallbackInfo info) =>
                    {
                        Debug.Log($"[EOS] Lobby destroyed: {info.ResultCode}");
                    });
            }
            else
            {
                LeaveLobbyOptions options = new()
                {
                    LobbyId = lobbyId,
                    LocalUserId = _localUserId
                };

                Lobby.LeaveLobby(
                    ref options,
                    null,
                    (ref LeaveLobbyCallbackInfo info) =>
                    {
                        Debug.Log($"[EOS] Left lobby: {info.ResultCode}");
                    });
            }
        }

        // Return to LocalTransport.
        if (_transportSwitcher != null)
        {
            Debug.Log("[Network] Switching back to LocalTransport.");
            StartTransportWithFade(_transportSwitcher.StartOffline);
        }
    }

    // ───────────────────────────── Unity methods ──────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        ResolveReferences();
    }

    private IEnumerator Start()
    {
        if (!ValidateReferences())
            yield break;
        
        _transportSwitcher.OnDisconnected += HandleNetworkDisconnected;

        // Start the initial scene using LocalTransport.
        _transportSwitcher.StartOffline();

        yield return new WaitUntil(() =>
            EOSManager.Instance != null && 
            EOSManager.Instance.GetEOSPlatformInterface() != null);

        CreateDeviceId();
    }

    internal void OnApplicationQuit() => LeaveCurrentLobby();

    private void OnDestroy()
    {
        ClearPlayerSpawnTransition();

        if (_transportSwitcher != null)
            _transportSwitcher.OnDisconnected -= HandleNetworkDisconnected;

        if (Instance == this)
            Instance = null;
    }

    // ──────────────────────────── Private methods ─────────────────────────────

    // References

    private void ResolveReferences()
    {
        if (_networkManager == null)
            _networkManager = FindFirstObjectByType<NetworkManager>();

        if (_transportSwitcher == null)
            _transportSwitcher = FindFirstObjectByType<TransportSwitcher>();
    }

    private bool ValidateReferences()
    {
        ResolveReferences();

        if (_networkManager == null)
            Debug.LogError("[EOS] NetworkManager reference is missing.");

        if (_transportSwitcher == null)
            Debug.LogError("[EOS] TransportSwitcher reference is missing.");

        return _networkManager != null && _transportSwitcher != null;
    }

    // Login

    private void CreateDeviceId()
    {
        CreateDeviceIdOptions options = new() { DeviceModel = SystemInfo.deviceModel };

        Connect.CreateDeviceId(ref options, null, (ref CreateDeviceIdCallbackInfo info) =>
        {
            if (info.ResultCode is Result.Success or Result.DuplicateNotAllowed)
                ConnectLogin();
            else
                Debug.LogError($"[EOS] CreateDeviceId failed: {info.ResultCode}");
        });
    }

    private void ConnectLogin()
    {
        // Log in via EOSManager so the plugin registers the user.
        // The PurrNet EOSTransport only reads packets when HasLoggedInWithConnect() is true.

        EOSManager.Instance.StartConnectLoginWithDeviceToken($"Player_{UnityEngine.Random.Range(1000, 9999)}", info =>
        {
            switch (info.ResultCode)
            {
                case Result.Success:
                    OnLoggedIn(info.LocalUserId);
                    break;

                case Result.InvalidUser when info.ContinuanceToken != null && !_userCreated:
                    CreateUser(info.ContinuanceToken);   // first launch on this device
                    break;

                case Result.NotFound when !_deviceIdRetried:
                    ResetDeviceId();
                    break;

                default:
                    Debug.LogError($"[EOS] Connect Login failed: {info.ResultCode}");
                    break;
            }
        });
    }

    private void CreateUser(ContinuanceToken token)
    {
        _userCreated = true;
        CreateUserOptions options = new() { ContinuanceToken = token };

        Connect.CreateUser(ref options, null, (ref CreateUserCallbackInfo info) =>
        {
            if (info.ResultCode == Result.Success)
                ConnectLogin();
            else
                Debug.LogError($"[EOS] CreateUser failed: {info.ResultCode}");
        });
    }

    private void ResetDeviceId()
    {
        _deviceIdRetried = true;
        Debug.LogWarning("[EOS] Device ID not found. Recreating it...");

        DeleteDeviceIdOptions options = new();
        Connect.DeleteDeviceId(ref options, null, (ref DeleteDeviceIdCallbackInfo _) =>
            CreateDeviceId());
    }

    private void OnLoggedIn(ProductUserId userId)
    {
        _localUserId = userId;
        Debug.Log($"[EOS] Logged in: {_localUserId}");
        Debug.Log($"HasLoggedInWithConnect = {EOSManager.Instance.HasLoggedInWithConnect()}");
        RefreshLobbies();
    }

    private void HandleNetworkDisconnected()
    {
        if (_isWaitingForPlayerSpawn)
            CancelPlayerSpawnTransition();

        // Only automatically leave if we were a client in an EOS lobby.
        if (!_isInLobby || _isHost)
            return;

        Debug.Log("[EOS] Host disconnected. Returning to local transport.");

        LeaveCurrentLobby();
    }

    // Hosting

    private void SetLobbyAttributes(string lobbyId, string lobbyName, string roomCode)
    {
        UpdateLobbyModificationOptions modOptions = new()
        {
            LobbyId = lobbyId,
            LocalUserId = _localUserId
        };

        if (Lobby.UpdateLobbyModification(ref modOptions, out LobbyModification mod) != Result.Success)
            return;

        AddAttribute(mod, _hostPuidKey, _localUserId.ToString());
        AddAttribute(mod, _lobbyNameKey, lobbyName);
        AddAttribute(mod, _roomCodeKey, roomCode);
        AddAttribute(mod, _gameTagKey, _gameTag);

        UpdateLobbyOptions updateOptions = new() { LobbyModificationHandle = mod };

        Lobby.UpdateLobby(ref updateOptions, null, (ref UpdateLobbyCallbackInfo info) =>
        {
            mod.Release();

            if (info.ResultCode != Result.Success)
            {
                Debug.LogError($"[EOS] UpdateLobby failed: {info.ResultCode}");
                LeaveCurrentLobby();
                return;
            }

            Debug.Log($"[EOS] Lobby ready ({roomCode}). Starting host...");
            StartHost();
        });
    }

    private void StartHost()
    {
        if (!ValidateReferences())
            return;

        if (_isStartingHost || (_networkManager.isServer && _transportSwitcher.IsUsingEOS))
        {
            Debug.LogWarning("[EOS] Host is already starting or running.");
            return;
        }

        _isStartingHost = true;

        Debug.Log("[EOS] Switching to EOS and starting host.");
        StartTransportWithFade(_transportSwitcher.StartEOSHost);
    }

    // Search & join

    private bool TryCreateSearch(uint maxResults, out LobbySearch search)
    {
        CreateLobbySearchOptions options = new() { MaxResults = maxResults };
        return Lobby.CreateLobbySearch(ref options, out search) == Result.Success;
    }

    private static void SetSearchParameter(LobbySearch search, string key, string value)
    {
        LobbySearchSetParameterOptions options = new()
        {
            ComparisonOp = ComparisonOp.Equal,
            Parameter = CreateAttributeData(key, value)
        };
        search.SetParameter(ref options);
    }

    // Runs the search, invokes "onComplete" while results are still valid,
    // then releases the search handle.
    private void FindLobbies(LobbySearch search, System.Action<bool> onComplete)
    {
        LobbySearchFindOptions options = new() { LocalUserId = _localUserId };

        search.Find(ref options, null, (ref LobbySearchFindCallbackInfo info) =>
        {
            onComplete(info.ResultCode == Result.Success);
            search.Release();
        });
    }

    private void PopulateBrowser(LobbySearch search)
    {
        _lobbyBrowser.ClearList();

        LobbySearchGetSearchResultCountOptions countOptions = new();
        uint count = search.GetSearchResultCount(ref countOptions);

        for (uint i = 0; i < count; i++)
        {
            if (!TryCopyResult(search, i, out LobbyDetails details))
                continue;

            AddToBrowser(details);
            details.Release();
        }
    }

    private void AddToBrowser(LobbyDetails details)
    {
        if (!TryGetLobbyInfo(details, out LobbyDetailsInfo info))
            return;

        int maxPlayers = (int)info.MaxMembers;
        int currentPlayers = maxPlayers - (int)info.AvailableSlots;

        _lobbyBrowser.AddLobby(
            info.LobbyId,
            GetAttribute(details, _lobbyNameKey, "Unnamed Room"),
            GetAttribute(details, _roomCodeKey, "------"),
            currentPlayers,
            maxPlayers);
    }

    private void JoinFoundLobby(string lobbyId, LobbyDetails details)
    {
        string hostPuid = GetAttribute(details, _hostPuidKey, string.Empty);

        JoinLobbyOptions options = new()
        {
            LobbyDetailsHandle = details,
            LocalUserId = _localUserId,
            PresenceEnabled = false
        };

        Lobby.JoinLobby(ref options, null, (ref JoinLobbyCallbackInfo info) =>
        {
            details.Release();
            _isJoiningLobby = false;

            if (info.ResultCode != Result.Success || string.IsNullOrWhiteSpace(hostPuid))
            {
                Debug.LogError($"[EOS] JoinLobby failed: {info.ResultCode}");
                return;
            }

            _currentLobbyId = lobbyId;
            _isHost = false;
            SetLobbyState(true);

            Debug.Log($"[EOS] Joined lobby {lobbyId} (host PUID: {hostPuid}). Starting client.");
            StartTransportWithFade(() => _transportSwitcher.StartEOSClient(hostPuid));
        });
    }

    private void StartTransportWithFade(Action startTransport)
    {
        LoadingScreen loadingScreen = LoadingScreen.Instance;
        if (loadingScreen == null)
        {
            Debug.LogError("[Network] LoadingScreen instance is missing; switching transport without a fade.");
            StartTransport(startTransport);
            return;
        }

        loadingScreen.FadeToBlack(() => StartTransport(startTransport));
    }

    private void StartTransport(Action startTransport)
    {
        _isWaitingForPlayerSpawn = true;
        SheepController.LocalPlayerSpawned += HandleLocalPlayerSpawned;
        _transportSwitcher.OnConnectionFailed += HandleTransportStartFailed;
        startTransport();
    }

    private void HandleLocalPlayerSpawned()
    {
        if (!_isWaitingForPlayerSpawn)
            return;

        ClearPlayerSpawnTransition();
        if (LoadingScreen.Instance != null)
            LoadingScreen.Instance.FadeFromBlack();
    }

    private void HandleTransportStartFailed(string reason)
    {
        Debug.LogError($"[Network] Transport failed to start: {reason}");
        CancelPlayerSpawnTransition();
        if (_isInLobby)
            LeaveCurrentLobby();
    }

    private void CancelPlayerSpawnTransition()
    {
        ClearPlayerSpawnTransition();
        if (LoadingScreen.Instance != null)
            LoadingScreen.Instance.FadeFromBlack();
    }

    private void ClearPlayerSpawnTransition()
    {
        _isWaitingForPlayerSpawn = false;
        _isStartingHost = false;

        SheepController.LocalPlayerSpawned -= HandleLocalPlayerSpawned;

        if (_transportSwitcher != null)
            _transportSwitcher.OnConnectionFailed -= HandleTransportStartFailed;
    }

    private static bool TryCopyResult(LobbySearch search, uint index, out LobbyDetails details)
    {
        LobbySearchCopySearchResultByIndexOptions options = new() { LobbyIndex = index };
        return search.CopySearchResultByIndex(ref options, out details) == Result.Success;
    }

    private static bool TryGetLobbyInfo(LobbyDetails details, out LobbyDetailsInfo info)
    {
        LobbyDetailsCopyInfoOptions options = new();

        if (details.CopyInfo(ref options, out LobbyDetailsInfo? result) == Result.Success && result.HasValue)
        {
            info = result.Value;
            return true;
        }

        info = default;
        return false;
    }

    private static bool TryGetFirstLobbyId(LobbySearch search, out string lobbyId)
    {
        lobbyId = null;

        if (!TryCopyResult(search, 0, out LobbyDetails details))
            return false;

        if (TryGetLobbyInfo(details, out LobbyDetailsInfo info))
            lobbyId = info.LobbyId;

        details.Release();
        return !string.IsNullOrEmpty(lobbyId);
    }

    // Attributes & helpers

    private static AttributeData CreateAttributeData(string key, string value) => new()
    {
        Key = key,
        Value = new AttributeDataValue { AsUtf8 = value }
    };

    private static void AddAttribute(LobbyModification mod, string key, string value)
    {
        LobbyModificationAddAttributeOptions options = new()
        {
            Attribute = CreateAttributeData(key, value),
            Visibility = LobbyAttributeVisibility.Public
        };
        mod.AddAttribute(ref options);
    }

    private static string GetAttribute(LobbyDetails details, string key, string fallback)
    {
        LobbyDetailsCopyAttributeByKeyOptions options = new() { AttrKey = key };

        return details.CopyAttributeByKey(ref options, out Attribute? attr) == Result.Success
            ? attr?.Data?.Value.AsUtf8 ?? fallback
            : fallback;
    }

    internal static string GenerateRoomCode()
    {
        char[] code = new char[_roomCodeLength];

        for (int i = 0; i < code.Length; i++)
            code[i] = _roomCodeChars[UnityEngine.Random.Range(0, _roomCodeChars.Length)];

        return new string(code);
    }

    private void SetLobbyState(bool isInLobby)
    {
        if (_isInLobby == isInLobby)
            return;

        _isInLobby = isInLobby;

        OnLobbyStateChanged?.Invoke();
    }
}