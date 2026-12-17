using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PurrNet;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Shared script for PlayerInteractor / WorldCanvasInteract tests.
///
/// Rules that keep these tests deterministic:
///  - Players and canvases are created INACTIVE: Awake/OnEnable/Start never run unless a test
///    activates the object, so PurrNet and SheepMovement start-up code never executes.
///  - The only active objects are the PlayerInput (with a generated Player/UI action asset),
///    colliders used for physics queries, and cameras a test explicitly activates.
///  - Teardown stops PurrNet, destroys everything (GameObjects first, then assets), waits until
///    it is really gone, restores the cursor and asserts nothing leaked.
/// </summary>
public abstract class InteractionTestBase
{
    protected const int _testLayer = 30;
    private const float _timeoutSeconds = 3f;
    private const float _pollSeconds = 0.02f;

    private readonly List<GameObject> _spawned = new();
    private readonly List<ScriptableObject> _assets = new();

    private CursorLockMode _savedLockState;
    private bool _savedCursorVisible;

    /// <summary>False when the environment (e.g. unfocused Game view) does not preserve cursor state.</summary>
    protected bool CursorStateReadable { get; private set; }

    // ───────────────────────────── Set up / tear down ─────────────────────────────

    [UnitySetUp]
    public IEnumerator BaseSetUp()
    {
        _savedLockState = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;

        yield return TearDownEverything();

        CursorStateReadable = ProbeCursor();
    }

    [UnityTearDown]
    public IEnumerator BaseTearDown()
    {
        try
        {
            yield return TearDownEverything();
        }
        finally
        {
            Cursor.lockState = _savedLockState;
            Cursor.visible = _savedCursorVisible;
        }

        Assert.AreEqual(0, FindAll<PlayerInteractor>().Length, "PlayerInteractor leaked.");
        Assert.AreEqual(0, FindAll<WorldCanvasInteract>().Length, "WorldCanvasInteract leaked.");
        Assert.AreEqual(0, FindAll<TestInteractable>().Length, "TestInteractable leaked.");
        Assert.AreEqual(0, FindAll<CinemachineCamera>().Length, "CinemachineCamera leaked.");
        Assert.AreEqual(0, FindAll<CinemachineBrain>().Length, "CinemachineBrain leaked.");
        Assert.AreEqual(0, FindAll<PlayerInput>().Length, "PlayerInput leaked.");
        Assert.AreEqual(0, FindAll<NetworkManager>().Length, "NetworkManager leaked.");
    }

    private IEnumerator TearDownEverything()
    {
        // 1. Stop PurrNet client/server before destroying anything.
        yield return NetworkTestCleanup.StopNetwork();

        // 2. Destroy GameObjects first (PlayerInput must disable while its asset still exists).
        List<GameObject> objects = new(_spawned);
        _spawned.Clear();

        foreach (GameObject go in objects)
        {
            if (go != null)
                Object.Destroy(go);
        }

        DestroyLeftovers<PlayerInteractor>();
        DestroyLeftovers<WorldCanvasInteract>();
        DestroyLeftovers<TestInteractable>();
        DestroyLeftovers<CinemachineCamera>();
        DestroyLeftovers<CinemachineBrain>();
        DestroyLeftovers<PlayerInput>();
        DestroyLeftovers<NetworkManager>();

        yield return WaitUntilRealtime(
            () => objects.TrueForAll(go => go == null)
                && FindAll<PlayerInteractor>().Length == 0
                && FindAll<WorldCanvasInteract>().Length == 0
                && FindAll<TestInteractable>().Length == 0
                && FindAll<CinemachineCamera>().Length == 0
                && FindAll<CinemachineBrain>().Length == 0
                && FindAll<PlayerInput>().Length == 0
                && FindAll<NetworkManager>().Length == 0,
            "Objects were not destroyed during teardown.");

        // 3. Now the assets.
        List<ScriptableObject> assets = new(_assets);
        _assets.Clear();

        foreach (ScriptableObject asset in assets)
        {
            if (asset != null)
                Object.Destroy(asset);
        }

        yield return WaitUntilRealtime(
            () => assets.TrueForAll(asset => asset == null),
            "Assets were not destroyed during teardown.");
    }

    private static void DestroyLeftovers<T>() where T : Component
    {
        foreach (T component in FindAll<T>())
            Object.Destroy(component.gameObject);
    }

    // ─────────────────────────────── Object builders ──────────────────────────────

    protected GameObject Track(GameObject go)
    {
        _spawned.Add(go);
        return go;
    }

    /// <summary>
    /// A PlayerInteractor wired for tests. The object stays inactive, so its Awake/OnSpawned never run;
    /// the cached components are assigned directly instead.
    /// </summary>
    protected PlayerInteractor CreatePlayer(Vector3 position = default)
    {
        GameObject go = Track(new GameObject("Player (test)"));
        go.SetActive(false);
        go.transform.position = position;

        PlayerInteractor interactor = go.AddComponent<PlayerInteractor>();

        interactor._playerInput = CreatePlayerInput();
        interactor._movement = go.GetComponent<SheepMovement>();
        interactor._interactLayer = 1 << _testLayer;
        interactor._interactRadius = 3f;

        Assert.IsNotNull(interactor._movement, "RequireComponent should have added SheepMovement.");
        return interactor;
    }

    /// <summary>An enabled PlayerInput with "Player" (default) and "UI" action maps.</summary>
    protected PlayerInput CreatePlayerInput()
    {
        InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
        _assets.Add(asset);
        AddMap(asset, "Player");
        AddMap(asset, "UI");
        AddMap(asset, "Cinematic");

        GameObject go = Track(new GameObject("PlayerInput (test)"));
        go.SetActive(false);

        PlayerInput input = go.AddComponent<PlayerInput>();
        input.actions = asset;
        input.defaultActionMap = "Player";

        go.SetActive(true);
        return input;
    }

    private static void AddMap(InputActionAsset asset, string mapName)
    {
        InputActionMap map = asset.AddActionMap(mapName);
        map.AddAction($"{mapName}Action", InputActionType.Button, "<Keyboard>/space");
    }

    /// <summary>A trigger-free sphere collider object on the interaction layer, with a TestInteractable.</summary>
    protected TestInteractable CreateInteractable(Vector3 position, int priority, int layer = _testLayer)
    {
        GameObject go = Track(new GameObject("Interactable (test)"));
        go.layer = layer;
        go.transform.position = position;
        go.AddComponent<SphereCollider>().radius = 0.1f;

        TestInteractable interactable = go.AddComponent<TestInteractable>();
        interactable.Priority = priority;

        Physics.SyncTransforms();
        return interactable;
    }

    /// <summary>A CinemachineCamera on its own object, active or inactive as requested.</summary>
    protected CinemachineCamera CreateCinemachineCamera(bool active)
    {
        GameObject go = Track(new GameObject("VCam (test)"));
        go.SetActive(false);
        CinemachineCamera camera = go.AddComponent<CinemachineCamera>();
        go.SetActive(active);
        return camera;
    }

    /// <summary>An input axis controller on an inactive camera object (only its enabled flag is used).</summary>
    protected CinemachineInputAxisController CreateCamInputController()
    {
        GameObject go = Track(new GameObject("VCam input (test)"));
        go.SetActive(false);
        go.AddComponent<CinemachineCamera>();
        return go.AddComponent<CinemachineInputAxisController>();
    }

    /// <summary>A CinemachineBrain on an inactive object (only DefaultBlend is used).</summary>
    protected CinemachineBrain CreateBrain()
    {
        GameObject go = Track(new GameObject("Brain (test)"));
        go.SetActive(false);
        return go.AddComponent<CinemachineBrain>();
    }

    // ───────────────────────────────── Assertions ─────────────────────────────────

    /// <summary>Asserts the cursor is free (UI mode) or locked (gameplay mode), if the environment preserves it.</summary>
    protected void AssertCursorFree(bool expectedFree)
    {
        if (!CursorStateReadable)
            return;

        Assert.AreEqual(expectedFree, Cursor.visible, "Cursor.visible");
        Assert.AreEqual(
            expectedFree ? CursorLockMode.None : CursorLockMode.Locked,
            Cursor.lockState,
            "Cursor.lockState");
    }

    private static bool ProbeCursor()
    {
        CursorLockMode savedLock = Cursor.lockState;
        bool savedVisible = Cursor.visible;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        bool lockedOk = Cursor.lockState == CursorLockMode.Locked && !Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        bool freeOk = Cursor.lockState == CursorLockMode.None && Cursor.visible;

        Cursor.lockState = savedLock;
        Cursor.visible = savedVisible;
        return lockedOk && freeOk;
    }

    // ───────────────────────────────────── Waiting ────────────────────────────────

    protected static T[] FindAll<T>() where T : Object =>
        Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    protected static IEnumerator WaitUntilRealtime(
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
}