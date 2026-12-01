using System.Collections;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.Lobby;
using PlayEveryWare.EpicOnlineServices;
using PurrNet;
using PurrNet.EOSTransport;
using PurrNet.Transports;
using UnityEngine;
using Attribute = Epic.OnlineServices.Lobby.Attribute;

public class MultiplayerManager : MonoBehaviour
{
    public static MultiplayerManager Instance { get; private set; }

    private const string _bucketId = "WoolDidItBucket_v0.0.1";
    private const string _gameTag = "WOOLDIDIT";
    private const string _roomCodeChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const int _roomCodeLength = 6;
    private const uint _maxPlayers = 8;

    [Header("Scenes")]
    [SerializeField] private string _gameSceneName = "GameScene";

    [Header("References")]
    [SerializeField] private LobbyBrowser _lobbyBrowser;
    [SerializeField] private NetworkManager _networkManager;
    // [SerializeField] private EOSTransport eosTransport;
    [SerializeField] private TransportSwitcher _transportSwitcher;

    private ProductUserId _localUserId;
    private string _currentLobbyId;
    private bool _isHost;
    private bool _deviceIdRetried;
    private bool _isJoiningLobby;
    private bool _isInLobby;
    private bool _userCreated;

    public bool IsLoggedIn => _localUserId != null && _localUserId.IsValid();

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
        ResolveReferences();

        if (_transportSwitcher == null)
        {
            Debug.LogError("[EOS] TransportSwitcher reference is missing.");
            yield break;
        }

        // Start the initial scene using LocalTransport.
        _transportSwitcher.StartOffline();

        // Wait for EOS to initialize.
        while (EOSManager.Instance == null ||
               EOSManager.Instance.GetEOSPlatformInterface() == null)
        {
            yield return null;
        }

        CreateDeviceId(EOSManager.Instance.GetEOSConnectInterface());
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        // Clean up if this object is destroyed mid-connection
        if (_networkManager != null)
        {
            _networkManager.onServerConnectionState -= OnServerConnectionState;
        }
    }

    private void OnApplicationQuit()
    {
        LeaveCurrentLobby();
    }

    public void SetLobbyBrowser(LobbyBrowser browser)
    {
        _lobbyBrowser = browser;
        if (IsLoggedIn)
            RefreshLobbies();
    }

    private void ResolveReferences()
    {
        if (_networkManager == null)
            _networkManager = FindFirstObjectByType<NetworkManager>();

        // if (eosTransport == null)
        //     eosTransport = FindFirstObjectByType<EOSTransport>();

        if (_transportSwitcher == null)
            _transportSwitcher = FindFirstObjectByType<TransportSwitcher>();
    }

    #region Login

    private void CreateDeviceId(ConnectInterface connect)
    {
        CreateDeviceIdOptions options = new() { DeviceModel = SystemInfo.deviceModel };

        connect.CreateDeviceId(ref options, null, (ref CreateDeviceIdCallbackInfo info) =>
        {
            if (info.ResultCode is Result.Success or Result.DuplicateNotAllowed)
                ConnectLogin(connect);
            else
                Debug.LogError($"[EOS] CreateDeviceId failed: {info.ResultCode}");
        });
    }

    private void ConnectLogin(ConnectInterface connect)
    {
        // Log in via EOSManager (not connect.Login) so the plugin registers the user.
        // The PurrNet EOSTransport only reads packets when HasLoggedInWithConnect() is true.
        EOSManager.Instance.StartConnectLoginWithDeviceToken($"Player_{Random.Range(1000, 9999)}", info =>
        {
            switch (info.ResultCode)
            {
                case Result.Success:
                    OnLoggedIn(info.LocalUserId);
                    break;

                case Result.InvalidUser when info.ContinuanceToken != null && !_userCreated:
                    CreateUser(connect, info.ContinuanceToken);   // first launch on this device
                    break;

                case Result.NotFound when !_deviceIdRetried:
                    ResetDeviceId(connect);
                    break;

                default:
                    Debug.LogError($"[EOS] Connect Login failed: {info.ResultCode}");
                    break;
            }
        });
    }

    private void CreateUser(ConnectInterface connect, ContinuanceToken token)
    {
        _userCreated = true;
        CreateUserOptions options = new() { ContinuanceToken = token };

        connect.CreateUser(ref options, null, (ref CreateUserCallbackInfo info) =>
        {
            if (info.ResultCode == Result.Success)
                ConnectLogin(connect);   // log in again through EOSManager
            else
                Debug.LogError($"[EOS] CreateUser failed: {info.ResultCode}");
        });
    }

    private void ResetDeviceId(ConnectInterface connect)
    {
        _deviceIdRetried = true;
        Debug.LogWarning("[EOS] Device ID not found. Recreating it...");

        DeleteDeviceIdOptions options = new();
        connect.DeleteDeviceId(ref options, null, (ref DeleteDeviceIdCallbackInfo _) => CreateDeviceId(connect));
    }

    private void OnLoggedIn(ProductUserId userId)
    {
        _localUserId = userId;
        Debug.Log($"[EOS] Logged in: {_localUserId}");
        Debug.Log($"HasLoggedInWithConnect = {EOSManager.Instance.HasLoggedInWithConnect()}");
        RefreshLobbies();
    }

    #endregion

    #region Host

    public void CreateDefaultLobby()
    {
        if (!IsLoggedIn)
        {
            Debug.LogWarning("[EOS] Not logged in yet.");
            return;
        }

        ResolveReferences();

        if (_networkManager == null)
        {
            Debug.LogError("[EOS] NetworkManager reference is missing.");
            return;
        }

        string roomCode = GenerateRoomCode();
        LobbyInterface lobby = EOSManager.Instance.GetEOSLobbyInterface();

        CreateLobbyOptions options = new()
        {
            LocalUserId = _localUserId,
            MaxLobbyMembers = _maxPlayers,
            PermissionLevel = LobbyPermissionLevel.Publicadvertised,
            PresenceEnabled = false,
            BucketId = _bucketId,
            AllowInvites = true
        };

        lobby.CreateLobby(ref options, null, (ref CreateLobbyCallbackInfo info) =>
        {
            if (info.ResultCode != Result.Success)
            {
                Debug.LogError($"[EOS] CreateLobby failed: {info.ResultCode}");
                return;
            }

            _currentLobbyId = info.LobbyId;
            _isHost = true;
            SetLobbyAttributes(lobby, info.LobbyId, "Wool Did It Room", roomCode);
        });
    }

    private void SetLobbyAttributes(LobbyInterface lobby, string lobbyId, string lobbyName, string roomCode)
    {
        UpdateLobbyModificationOptions modOptions = new()
        {
            LobbyId = lobbyId,
            LocalUserId = _localUserId
        };

        if (lobby.UpdateLobbyModification(ref modOptions, out LobbyModification mod) != Result.Success)
            return;

        AddAttribute(mod, "HOST_PUID", _localUserId.ToString());
        AddAttribute(mod, "LOBBY_NAME", lobbyName);
        AddAttribute(mod, "ROOM_CODE", roomCode);
        AddAttribute(mod, "GAME_TAG", _gameTag);

        UpdateLobbyOptions updateOptions = new() { LobbyModificationHandle = mod };

        lobby.UpdateLobby(ref updateOptions, null, (ref UpdateLobbyCallbackInfo info) =>
        {
            mod.Release();

            if (info.ResultCode != Result.Success)
            {
                Debug.LogError($"[EOS] UpdateLobby failed: {info.ResultCode}");
                return;
            }

            Debug.Log($"[EOS] Lobby ready ({roomCode}). Starting host...");
            StartHostSafe();
        });
    }

    private bool _isStartingHost = false;

    private void StartHostSafe()
    {
        ResolveReferences();

        if (_transportSwitcher == null || _networkManager == null)
        {
            Debug.LogError("[EOS] TransportSwitcher or NetworkManager is missing.");
            return;
        }

        if (_isStartingHost)
        {
            Debug.LogWarning("[EOS] Host is already starting or running.");
            return;
        }

        if (_networkManager.isServer && _transportSwitcher.IsUsingEOS)
        {
            Debug.LogWarning("[EOS] EOS host is already running.");
            return;
        }

        _isStartingHost = true;

        _networkManager.onServerConnectionState -= OnServerConnectionState;
        _networkManager.onServerConnectionState += OnServerConnectionState;

        Debug.Log("[EOS] Switching to EOS and starting host.");

        _transportSwitcher.StartEOSHost();


        // if (_networkManager == null)
        // {
        //     Debug.LogError("[EOS] Cannot start host: NetworkManager is null.");
        //     return;
        // }

        // if (_isStartingHost || _networkManager.isServer)
        // {
        //     Debug.LogWarning("[EOS] Host is already starting or running.");
        //     return;
        // }

        // if (string.IsNullOrWhiteSpace(_gameSceneName))
        // {
        //     Debug.LogError("[EOS] Cannot start host: gameSceneName is empty.");
        //     return;
        // }

        // _isStartingHost = true;

        // // Ensure we don't accidentally double-subscribe
        // _networkManager.onServerConnectionState -= OnServerConnectionState;
        // _networkManager.onServerConnectionState += OnServerConnectionState;

        // Debug.Log("[HOST] Calling StartHost()");
        // _networkManager.StartHost();
    }

    private void OnServerConnectionState(ConnectionState state)
    {
        Debug.Log($"[HOST] Server state: {state}");

        if (state == ConnectionState.Connecting)
            return;

        _networkManager.onServerConnectionState -= OnServerConnectionState;
        _isStartingHost = false;

        if (state == ConnectionState.Connected)
        {
            Debug.Log("[HOST] Server is running!");
            Debug.Log($"[HOST] Loading scene: {_gameSceneName}");

            _networkManager.sceneModule.LoadSceneAsync(_gameSceneName);
        }
        else
        {
            Debug.LogError($"[HOST] Server stopped: {state}");
        }
    }


    private static void AddAttribute(LobbyModification mod, string key, string value)
    {
        LobbyModificationAddAttributeOptions options = new()
        {
            Attribute = new AttributeData
            {
                Key = key,
                Value = new AttributeDataValue { AsUtf8 = value }
            },
            Visibility = LobbyAttributeVisibility.Public
        };
        mod.AddAttribute(ref options);
    }

    #endregion

    #region Search & Join

    public void RefreshLobbies()
    {
        if (_lobbyBrowser == null || !IsLoggedIn)
            return;

        LobbyInterface lobby = EOSManager.Instance.GetEOSLobbyInterface();
        CreateLobbySearchOptions searchOptions = new() { MaxResults = 25 };

        if (lobby.CreateLobbySearch(ref searchOptions, out LobbySearch search) != Result.Success)
            return;

        LobbySearchSetParameterOptions paramOptions = new()
        {
            ComparisonOp = ComparisonOp.Equal,
            Parameter = new AttributeData
            {
                Key = "GAME_TAG",
                Value = new AttributeDataValue { AsUtf8 = _gameTag }
            }
        };
        search.SetParameter(ref paramOptions);

        LobbySearchFindOptions findOptions = new() { LocalUserId = _localUserId };

        search.Find(ref findOptions, null, (ref LobbySearchFindCallbackInfo info) =>
        {
            if (info.ResultCode == Result.Success && _lobbyBrowser != null)
                PopulateBrowser(search);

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
            LobbySearchCopySearchResultByIndexOptions copyOptions = new() { LobbyIndex = i };
            if (search.CopySearchResultByIndex(ref copyOptions, out LobbyDetails details) != Result.Success)
                continue;

            AddToBrowser(details);
            details.Release();
        }
    }

    private void AddToBrowser(LobbyDetails details)
    {
        LobbyDetailsCopyInfoOptions infoOptions = new();
        if (details.CopyInfo(ref infoOptions, out LobbyDetailsInfo? info) != Result.Success || !info.HasValue)
            return;

        int maxPlayers = (int)info.Value.MaxMembers;
        int currentPlayers = maxPlayers - (int)info.Value.AvailableSlots;

        _lobbyBrowser.AddLobby(
            info.Value.LobbyId,
            GetAttribute(details, "LOBBY_NAME", "Unnamed Room"),
            GetAttribute(details, "ROOM_CODE", "------"),
            currentPlayers,
            maxPlayers);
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

        _isJoiningLobby = true;

        ResolveReferences();

        // if (_networkManager == null || eosTransport == null)
        // {
        //     Debug.LogError("[EOS] NetworkManager or EOSTransport reference is missing.");
        //     return;
        // }

        if (_transportSwitcher == null)
        {
            Debug.LogError("[EOS] TransportSwitcher reference is missing.");
            _isJoiningLobby = false;
            return;
        }

        LobbyInterface lobby = EOSManager.Instance.GetEOSLobbyInterface();
        CreateLobbySearchOptions searchOptions = new() { MaxResults = 1 };

        if (lobby.CreateLobbySearch(ref searchOptions, out LobbySearch search) != Result.Success)
            return;

        LobbySearchSetLobbyIdOptions idOptions = new() { LobbyId = lobbyId };
        search.SetLobbyId(ref idOptions);

        LobbySearchFindOptions findOptions = new() { LocalUserId = _localUserId };

        search.Find(ref findOptions, null, (ref LobbySearchFindCallbackInfo findInfo) =>
        {
            LobbySearchCopySearchResultByIndexOptions copyOptions = new() { LobbyIndex = 0 };

            if (findInfo.ResultCode != Result.Success ||
                search.CopySearchResultByIndex(ref copyOptions, out LobbyDetails details) != Result.Success)
            {
                search.Release();
                return;
            }

            string hostPuid = GetAttribute(details, "HOST_PUID", string.Empty);

            JoinLobbyOptions joinOptions = new()
            {
                LobbyDetailsHandle = details,
                LocalUserId = _localUserId,
                PresenceEnabled = false
            };

            lobby.JoinLobby(ref joinOptions, null, (ref JoinLobbyCallbackInfo joinInfo) =>
            {
                details.Release();
                search.Release();

                if (joinInfo.ResultCode != Result.Success || string.IsNullOrEmpty(hostPuid))
                {
                    Debug.LogError($"[EOS] JoinLobby failed: {joinInfo.ResultCode}");
                    return;
                }

                _currentLobbyId = lobbyId;
                _isHost = false;
                _isInLobby = true;
                _isJoiningLobby = false;

                Debug.Log($"[EOS] Joined lobby: {lobbyId}");
                Debug.Log($"[EOS] Host PUID: {hostPuid}");

                // eosTransport.remoteProductUserId = hostPuid;

                // // Listen for PurrNet connection status
                // _networkManager.onClientConnectionState -= OnClientConnectionState;
                // _networkManager.onClientConnectionState += OnClientConnectionState;

                // Debug.Log("[PurrNet] Starting client...");

                // _networkManager.StartClient();

                Debug.Log("[EOS] Starting client through TransportSwitcher.");

                _transportSwitcher.StartEOSClient(hostPuid);
            });
        });
    }

    // private void OnClientConnectionState(ConnectionState state)
    // {
    //     Debug.Log($"[PurrNet] Client state: {state}");

    //     if (state == ConnectionState.Connected)
    //     {
    //         Debug.Log("[PurrNet] Successfully connected to host!");
    //     }
    //     else if (state == ConnectionState.Disconnected)
    //     {
    //         Debug.LogError("[PurrNet] Client disconnected!");
    //     }
    // }

    #endregion

    #region Cleanup

    public void LeaveCurrentLobby()
    {
        if (_transportSwitcher != null)
            _transportSwitcher.StopNetworking();

        if (string.IsNullOrEmpty(_currentLobbyId) ||
            !IsLoggedIn ||
            EOSManager.Instance == null)
        {
            return;
        }

        LobbyInterface lobby = EOSManager.Instance.GetEOSLobbyInterface();

        if (lobby == null) return;

        if (_isHost)
        {
            DestroyLobbyOptions options = new()
            {
                LobbyId = _currentLobbyId,
                LocalUserId = _localUserId
            };

            lobby.DestroyLobby(ref options, null,
                (ref DestroyLobbyCallbackInfo _) => { });
        }
        else
        {
            LeaveLobbyOptions options = new()
            {
                LobbyId = _currentLobbyId,
                LocalUserId = _localUserId
            };

            lobby.LeaveLobby(ref options, null,
                (ref LeaveLobbyCallbackInfo _) => { });
        }

        _currentLobbyId = null;
        _isHost = false;
        _isInLobby = false;
        _isJoiningLobby = false;
    }

    #endregion

    #region Helpers

    private static string GetAttribute(LobbyDetails details, string key, string fallback)
    {
        LobbyDetailsCopyAttributeByKeyOptions options = new() { AttrKey = key };

        if (details.CopyAttributeByKey(ref options, out Attribute? attr) == Result.Success
            && attr.HasValue
            && attr.Value.Data.HasValue)
        {
            return attr.Value.Data.Value.Value.AsUtf8 ?? fallback;
        }

        return fallback;
    }

    private static string GenerateRoomCode()
    {
        char[] code = new char[_roomCodeLength];
        for (int i = 0; i < code.Length; i++)
            code[i] = _roomCodeChars[Random.Range(0, _roomCodeChars.Length)];

        return new string(code);
    }

    #endregion
}