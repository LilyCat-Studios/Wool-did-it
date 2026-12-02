using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PurrNet;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// PlayMode tests for MultiplayerManager.
///
/// Design rules that keep these tests deterministic:
///  - Managers are created INACTIVE, so Awake/Start never run unless a test activates them.
///    Tests can then set state and call one method in isolation.
///  - "Logged in" is faked through MultiplayerManager._loggedInOverride, so no EOS SDK is needed.
///    Every logged-in test returns before the first EOS call.
///  - Expected errors are declared with LogAssert.Expect (an unmet expectation fails the test,
///    an unexpected error also fails it). Warnings are checked through captured logs.
///  - Waits use real time (WaitForSecondsRealtime + wall-clock deadline), never frame counts.
///  - Teardown stops PurrNet, destroys everything, waits until it is really gone and asserts it.
/// </summary>
public class MultiplayerManagerTests
{
    private const float _timeoutSeconds = 3f;
    private const float _pollSeconds = 0.02f;

    private const string _networkManagerMissing = "[EOS] NetworkManager reference is missing.";
    private const string _transportSwitcherMissing = "[EOS] TransportSwitcher reference is missing.";

    private readonly List<GameObject> _spawned = new();
    private readonly List<(LogType Type, string Message)> _logs = new();

    // ───────────────────────────── Set up / tear down ─────────────────────────────

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // Clean slate even if a previous fixture leaked something.
        yield return TearDownEverything();

        _logs.Clear();
        Application.logMessageReceived += OnLog;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Application.logMessageReceived -= OnLog;

        yield return TearDownEverything();

        Assert.IsNull(MultiplayerManager.Instance, "MultiplayerManager.Instance leaked.");
        Assert.AreEqual(0, FindAll<MultiplayerManager>().Length, "MultiplayerManager leaked.");
        Assert.AreEqual(0, FindAll<NetworkManager>().Length, "NetworkManager leaked.");
        Assert.AreEqual(0, FindAll<TransportSwitcher>().Length, "TransportSwitcher leaked.");
    }

    private IEnumerator TearDownEverything()
    {
        // 1. Stop PurrNet client/server before destroying anything.
        yield return NetworkTestCleanup.StopNetwork();

        // 2. Destroy what the test created, then anything left over
        //    (includes DontDestroyOnLoad objects and inactive ones).
        foreach (GameObject spawned in _spawned)
        {
            if (spawned != null)
                Object.Destroy(spawned);
        }
        _spawned.Clear();

        foreach (MultiplayerManager manager in FindAll<MultiplayerManager>())
            Object.Destroy(manager.gameObject);

        foreach (NetworkManager networkManager in FindAll<NetworkManager>())
            Object.Destroy(networkManager.gameObject);

        foreach (TransportSwitcher switcher in FindAll<TransportSwitcher>())
            Object.Destroy(switcher.gameObject);

        // 3. Wait in real time until Unity has actually finished destroying them.
        yield return WaitUntilRealtime(
            () => MultiplayerManager.Instance == null
                && FindAll<MultiplayerManager>().Length == 0
                && FindAll<NetworkManager>().Length == 0
                && FindAll<TransportSwitcher>().Length == 0,
            "Objects were not destroyed during teardown.");
    }

    // ───────────────────────────────── Singleton ──────────────────────────────────

    [UnityTest]
    public IEnumerator Awake_SetsInstance_AndMovesToDontDestroyOnLoad()
    {
        GameObject parent = Track(new GameObject("Parent"));
        MultiplayerManager manager = CreateManager();
        manager.transform.SetParent(parent.transform);

        ExpectStartErrors();
        manager.gameObject.SetActive(true); // Awake runs synchronously here.

        Assert.AreSame(manager, MultiplayerManager.Instance);
        Assert.IsNull(manager.transform.parent, "Manager should detach from its parent.");
        Assert.AreEqual("DontDestroyOnLoad", manager.gameObject.scene.name);

        yield return WaitForStartErrors();
    }

    [UnityTest]
    public IEnumerator Awake_DuplicateInstance_IsDestroyed_AndOriginalSurvives()
    {
        MultiplayerManager first = CreateManager();
        yield return ActivateAndWaitForStart(first);

        MultiplayerManager duplicate = CreateManager();
        duplicate.gameObject.SetActive(true);   // Awake destroys the duplicate...
        duplicate.gameObject.SetActive(false);  // ...and Start can no longer run on it.

        yield return WaitUntilRealtime(() => duplicate == null, "Duplicate was not destroyed.");

        Assert.AreSame(first, MultiplayerManager.Instance,
            "Destroying a duplicate must not clear the real singleton.");
    }

    [UnityTest]
    public IEnumerator OnDestroy_ClearsInstance()
    {
        MultiplayerManager manager = CreateManager();
        yield return ActivateAndWaitForStart(manager);
        Assert.AreSame(manager, MultiplayerManager.Instance);

        Object.Destroy(manager.gameObject);

        yield return WaitUntilRealtime(
            () => MultiplayerManager.Instance == null, "Instance was not cleared on destroy.");
    }

    // ────────────────────────────────── Start ─────────────────────────────────────

    [UnityTest]
    public IEnumerator Start_MissingReferences_LogsErrors_AndStaysLoggedOut()
    {
        MultiplayerManager manager = CreateManager();

        yield return ActivateAndWaitForStart(manager);

        Assert.IsFalse(manager.IsLoggedIn);
        Assert.IsFalse(manager._isInLobby);
    }

    // ───────────────────────────── Logged out (default) ───────────────────────────

    [Test]
    public void IsLoggedIn_IsFalse_ByDefault()
    {
        Assert.IsFalse(CreateManager().IsLoggedIn);
    }

    [Test]
    public void CreateDefaultLobby_WhenLoggedOut_WarnsAndDoesNothing()
    {
        MultiplayerManager manager = CreateManager();

        manager.CreateDefaultLobby();

        AssertLogged(LogType.Warning, "[EOS] Not logged in yet.");
        Assert.IsFalse(manager._isInLobby);
        Assert.IsFalse(manager._isHost);
    }

    [Test]
    public void JoinLobby_WhenLoggedOut_DoesNothing()
    {
        MultiplayerManager manager = CreateManager();

        manager.JoinLobby("lobby");

        Assert.IsFalse(manager._isJoiningLobby);
        Assert.IsFalse(manager._isInLobby);
    }

    [Test]
    public void JoinLobbyByRoomCode_WhenLoggedOut_Warns()
    {
        MultiplayerManager manager = CreateManager();

        manager.JoinLobbyByRoomCode("ABC123");

        AssertLogged(LogType.Warning, "[EOS] Not logged in.");
        Assert.IsFalse(manager._isSearchingRoomCode);
    }

    [Test]
    public void RefreshLobbies_WhenLoggedOut_DoesNotThrow()
    {
        MultiplayerManager manager = CreateManager();

        Assert.DoesNotThrow(() => manager.RefreshLobbies());
    }

    // ─────────────────────────────── Logged in (faked) ────────────────────────────

    [Test]
    public void CreateDefaultLobby_WhenAlreadyInLobby_WarnsAndKeepsState()
    {
        MultiplayerManager manager = CreateLoggedInManager();
        manager._isInLobby = true;

        manager.CreateDefaultLobby();

        AssertLogged(LogType.Warning, "[EOS] Already hosting or in a lobby.");
        Assert.IsTrue(manager._isInLobby);
        Assert.IsFalse(manager._isHost);
    }

    [Test]
    public void CreateDefaultLobby_WithMissingReferences_LogsErrors_AndDoesNotEnterLobby()
    {
        MultiplayerManager manager = CreateLoggedInManager();
        ExpectStartErrors();

        manager.CreateDefaultLobby();

        Assert.IsFalse(manager._isInLobby);
        Assert.IsFalse(manager._isHost);
        Assert.IsNull(manager._currentLobbyId);
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void JoinLobby_WhenBusy_WarnsAndKeepsState(bool isJoining, bool isInLobby)
    {
        MultiplayerManager manager = CreateLoggedInManager();
        manager._isJoiningLobby = isJoining;
        manager._isInLobby = isInLobby;

        manager.JoinLobby("lobby");

        AssertLogged(LogType.Warning, "[EOS] Already joining or in a lobby!");
        Assert.AreEqual(isJoining, manager._isJoiningLobby);
        Assert.AreEqual(isInLobby, manager._isInLobby);
    }

    [Test]
    public void JoinLobby_WithMissingReferences_LogsErrors_AndDoesNotGetStuckJoining()
    {
        MultiplayerManager manager = CreateLoggedInManager();
        ExpectStartErrors();

        manager.JoinLobby("lobby");

        Assert.IsFalse(manager._isJoiningLobby);
        Assert.IsFalse(manager._isInLobby);
    }

    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(false, false, true)]
    public void JoinLobbyByRoomCode_WhenBusy_Warns(
        bool isJoining, bool isInLobby, bool isSearching)
    {
        MultiplayerManager manager = CreateLoggedInManager();
        manager._isJoiningLobby = isJoining;
        manager._isInLobby = isInLobby;
        manager._isSearchingRoomCode = isSearching;

        manager.JoinLobbyByRoomCode("ABC123");

        AssertLogged(LogType.Warning, "[EOS] Already joining, searching, or in a lobby.");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void JoinLobbyByRoomCode_WithBlankCode_Warns_AndDoesNotSearch(string code)
    {
        MultiplayerManager manager = CreateLoggedInManager();

        manager.JoinLobbyByRoomCode(code);

        AssertLogged(LogType.Warning, "[EOS] Please enter a room code.");
        Assert.IsFalse(manager._isSearchingRoomCode);
    }

    // ───────────────────────────── Leaving / quitting ─────────────────────────────

    // Intentionally uses a logged-OUT manager: with a lobby id set, a logged-in manager
    // would reach the real EOS leave/destroy calls.
    [Test]
    public void LeaveCurrentLobby_ResetsAllLobbyState()
    {
        MultiplayerManager manager = CreateManager();
        manager._isHost = true;
        manager._isInLobby = true;
        manager._isJoiningLobby = true;
        manager._currentLobbyId = "lobby";

        Assert.DoesNotThrow(() => manager.LeaveCurrentLobby());

        Assert.IsFalse(manager._isHost);
        Assert.IsFalse(manager._isInLobby);
        Assert.IsFalse(manager._isJoiningLobby);
        Assert.IsNull(manager._currentLobbyId);
    }

    [Test]
    public void LeaveCurrentLobby_CalledTwice_IsSafe()
    {
        MultiplayerManager manager = CreateManager();

        Assert.DoesNotThrow(() =>
        {
            manager.LeaveCurrentLobby();
            manager.LeaveCurrentLobby();
        });
    }

    [Test]
    public void LeaveCurrentLobby_AllowsHostingAgain()
    {
        MultiplayerManager manager = CreateLoggedInManager();
        manager._isInLobby = true;

        manager.LeaveCurrentLobby();
        _logs.Clear();
        ExpectStartErrors();
        manager.CreateDefaultLobby();

        // The "already in lobby" guard no longer fires; we reach reference validation instead.
        AssertNotLogged(LogType.Warning, "[EOS] Already hosting or in a lobby.");
    }

    [Test]
    public void OnApplicationQuit_LeavesLobby()
    {
        MultiplayerManager manager = CreateManager();
        manager._isHost = true;
        manager._isInLobby = true;

        manager.OnApplicationQuit();

        Assert.IsFalse(manager._isInLobby);
        Assert.IsFalse(manager._isHost);
    }

    // ───────────────────────────────── Room codes ─────────────────────────────────

    [Test]
    public void GenerateRoomCode_HasValidLengthAndAlphabet()
    {
        for (int i = 0; i < 500; i++)
        {
            string code = MultiplayerManager.GenerateRoomCode();

            Assert.AreEqual(MultiplayerManager._roomCodeLength, code.Length);
            foreach (char character in code)
                Assert.IsTrue(
                    MultiplayerManager._roomCodeChars.Contains(character),
                    $"Unexpected character '{character}' in '{code}'.");
        }
    }

    [Test]
    public void GenerateRoomCode_ProducesVariety()
    {
        HashSet<string> codes = new();
        for (int i = 0; i < 200; i++)
            codes.Add(MultiplayerManager.GenerateRoomCode());

        // 36^6 possible codes: a collision among 200 draws is practically impossible.
        Assert.Greater(codes.Count, 190);
    }

    // ─────────────────────────────────── Helpers ──────────────────────────────────

    private MultiplayerManager CreateManager()
    {
        GameObject gameObject = Track(new GameObject("MultiplayerManager (test)"));
        gameObject.SetActive(false); // Awake/Start do not run until a test activates it.
        return gameObject.AddComponent<MultiplayerManager>();
    }

    private MultiplayerManager CreateLoggedInManager()
    {
        MultiplayerManager manager = CreateManager();
        manager._loggedInOverride = true;
        Assert.IsTrue(manager.IsLoggedIn);
        return manager;
    }

    private GameObject Track(GameObject gameObject)
    {
        _spawned.Add(gameObject);
        return gameObject;
    }

    private static T[] FindAll<T>() where T : Object =>
        Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    // Start() with no NetworkManager/TransportSwitcher logs exactly these two errors, in order.
    private static void ExpectStartErrors()
    {
        LogAssert.Expect(LogType.Error, _networkManagerMissing);
        LogAssert.Expect(LogType.Error, _transportSwitcherMissing);
    }

    private IEnumerator ActivateAndWaitForStart(MultiplayerManager manager)
    {
        ExpectStartErrors();
        manager.gameObject.SetActive(true);
        yield return WaitForStartErrors();
    }

    // Wait (real time) until it has logged its errors,
    // so the LogAssert expectations are satisfied before the test ends.
    private IEnumerator WaitForStartErrors() =>
        WaitUntilRealtime(
            () => IsLogged(LogType.Error, _transportSwitcherMissing),
            "Start() did not run / did not log its reference errors.");

    private static IEnumerator WaitUntilRealtime(
        Func<bool> condition, string failureMessage, float timeoutSeconds = _timeoutSeconds)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + timeoutSeconds;

        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble > deadline)
                Assert.Fail($"{failureMessage} (timed out after {timeoutSeconds:0.##}s)");

            yield return new WaitForSecondsRealtime(_pollSeconds);
        }
    }

    private void OnLog(string condition, string stackTrace, LogType type) =>
        _logs.Add((type, condition));

    private bool IsLogged(LogType type, string message) =>
        _logs.Exists(log => log.Type == type && log.Message == message);

    private void AssertLogged(LogType type, string message) =>
        Assert.IsTrue(
            IsLogged(type, message),
            $"Expected {type} log: \"{message}\"\nCaptured:\n{DumpLogs()}");

    private void AssertNotLogged(LogType type, string message) =>
        Assert.IsFalse(IsLogged(type, message), $"Unexpected {type} log: \"{message}\"");

    private string DumpLogs() =>
        string.Join("\n", _logs.ConvertAll(log => $"[{log.Type}] {log.Message}"));
}