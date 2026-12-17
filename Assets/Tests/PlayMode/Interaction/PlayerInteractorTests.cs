using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// PlayMode tests for <see cref="PlayerInteractor"/>.
/// Not covered: OnSpawned (needs a spawned PurrNet object) and the isOwner / isPressed guard in
/// OnInteract (needs a real InputValue callback). Everything behind them is tested through
/// <c>HandleInteractPressed()</c>.
/// </summary>
public class PlayerInteractorTests : InteractionTestBase
{
    private static readonly Vector3 _near = new(1f, 0f, 0f);
    private static readonly Vector3 _nearer = new(0.5f, 0f, 0f);
    private static readonly Vector3 _far = new(2.5f, 0f, 0f);

    // ───────────────────────────────── Wiring ─────────────────────────────────────

    [Test]
    public void RequiredComponents_AreAddedAutomatically()
    {
        PlayerInteractor player = CreatePlayer();

        Assert.IsNotNull(player.GetComponent<PlayerInput>());
        Assert.IsNotNull(player.GetComponent<SheepMovement>());
    }

    [Test]
    public void Awake_CachesRequiredComponents()
    {
        GameObject go = Track(new GameObject("Player (test)"));
        go.SetActive(false);
        PlayerInteractor player = go.AddComponent<PlayerInteractor>();

        player.Awake();

        Assert.AreSame(go.GetComponent<PlayerInput>(), player._playerInput);
        Assert.AreSame(go.GetComponent<SheepMovement>(), player._movement);
    }

    // ─────────────────────────── GetClosestInteractable ───────────────────────────

    [Test]
    public void GetClosestInteractable_NothingInRange_ReturnsNull()
    {
        PlayerInteractor player = CreatePlayer();

        Assert.IsNull(player.GetClosestInteractable());
    }

    [Test]
    public void GetClosestInteractable_SingleInRange_ReturnsIt()
    {
        PlayerInteractor player = CreatePlayer();
        TestInteractable target = CreateInteractable(_near, priority: 0);

        Assert.AreSame(target, player.GetClosestInteractable());
    }

    [TestCase(2.5f, true)]
    [TestCase(3.5f, false)]
    public void GetClosestInteractable_RespectsRadius(float distance, bool expectedFound)
    {
        PlayerInteractor player = CreatePlayer();
        CreateInteractable(new Vector3(distance, 0f, 0f), priority: 0);

        Assert.AreEqual(expectedFound, player.GetClosestInteractable() != null);
    }

    [Test]
    public void GetClosestInteractable_RespectsPlayerPosition()
    {
        PlayerInteractor player = CreatePlayer(new Vector3(10f, 0f, 0f));
        CreateInteractable(Vector3.zero, priority: 0);

        Assert.IsNull(player.GetClosestInteractable());
    }

    [Test]
    public void GetClosestInteractable_IgnoresOtherLayers()
    {
        PlayerInteractor player = CreatePlayer();
        CreateInteractable(_near, priority: 100, layer: 0);

        Assert.IsNull(player.GetClosestInteractable());
    }

    [Test]
    public void GetClosestInteractable_SamePriority_ClosestWins()
    {
        PlayerInteractor player = CreatePlayer();
        CreateInteractable(_far, priority: 5);
        TestInteractable closest = CreateInteractable(_nearer, priority: 5);

        Assert.AreSame(closest, player.GetClosestInteractable());
    }

    [Test]
    public void GetClosestInteractable_HigherPriorityBeatsCloserLowerPriority()
    {
        PlayerInteractor player = CreatePlayer();
        CreateInteractable(_nearer, priority: 1);
        TestInteractable important = CreateInteractable(_far, priority: 20);

        Assert.AreSame(important, player.GetClosestInteractable());
    }

    [Test]
    public void GetClosestInteractable_NegativePriority_IsStillFound()
    {
        PlayerInteractor player = CreatePlayer();
        TestInteractable target = CreateInteractable(_near, priority: -5);

        Assert.AreSame(target, player.GetClosestInteractable());
    }

    [Test]
    public void GetClosestInteractable_FindsInteractableOnParentOfCollider()
    {
        PlayerInteractor player = CreatePlayer();

        GameObject root = Track(new GameObject("Root"));
        TestInteractable target = root.AddComponent<TestInteractable>();

        GameObject child = new("Collider child");
        child.transform.SetParent(root.transform);
        child.layer = _testLayer;
        child.transform.position = _near;
        child.AddComponent<SphereCollider>().radius = 0.1f;
        Physics.SyncTransforms();

        Assert.AreSame(target, player.GetClosestInteractable());
    }

    [Test]
    public void GetClosestInteractable_IgnoresCollidersWithoutInteractable()
    {
        PlayerInteractor player = CreatePlayer();

        GameObject decoy = Track(new GameObject("Decoy"));
        decoy.layer = _testLayer;
        decoy.transform.position = _nearer;
        decoy.AddComponent<SphereCollider>().radius = 0.1f;
        TestInteractable target = CreateInteractable(_far, priority: 0);

        Assert.AreSame(target, player.GetClosestInteractable());
    }

    // ─────────────────────────────── HandleInteractPressed ────────────────────────

    [TestCase(20)]
    [TestCase(1)]
    [TestCase(0)]
    [TestCase(-5)]
    public void HandleInteractPressed_InteractsOnceWithClosest_RegardlessOfPriority(int priority)
    {
        PlayerInteractor player = CreatePlayer();
        TestInteractable target = CreateInteractable(_near, priority);

        player.HandleInteractPressed();

        Assert.AreEqual(1, target.InteractCount);
        Assert.AreSame(player, target.LastPlayer);
    }

    [Test]
    public void HandleInteractPressed_OnlyInteractsWithBestCandidate()
    {
        PlayerInteractor player = CreatePlayer();
        TestInteractable lowPriority = CreateInteractable(_nearer, priority: 1);
        TestInteractable highPriority = CreateInteractable(_far, priority: 20);

        player.HandleInteractPressed();

        Assert.AreEqual(1, highPriority.InteractCount);
        Assert.AreEqual(0, lowPriority.InteractCount);
    }

    [Test]
    public void HandleInteractPressed_NothingInRange_DoesNothing()
    {
        PlayerInteractor player = CreatePlayer();

        Assert.DoesNotThrow(() => player.HandleInteractPressed());
    }

    [Test]
    public void HandleInteractPressed_WithActiveInteractable_ExitsItInsteadOfInteractingWithClosest()
    {
        PlayerInteractor player = CreatePlayer();
        TestInteractable active = CreateInteractable(new Vector3(100f, 0f, 0f), priority: 20);
        TestInteractable nearby = CreateInteractable(_near, priority: 20);
        player._activeCanvas = active;

        player.HandleInteractPressed();

        Assert.AreEqual(1, active.InteractCount);
        Assert.AreSame(player, active.LastPlayer);
        Assert.AreEqual(0, nearby.InteractCount);
    }

    // ────────────────────────────── SetActiveCanvas ─────────────────────────

    [Test]
    public void SetActiveCanvas_Lock_EntersUiMode()
    {
        PlayerInteractor player = CreatePlayer();
        player._camInputController = CreateCamInputController();
        player._camInputController.enabled = true;
        TestInteractable interactable = CreateInteractable(_near, priority: 20);

        player.SetActiveCanvas(interactable, lockPlayer: true);

        Assert.AreSame(interactable, player._activeCanvas);
        Assert.IsFalse(player._movement.InputEnabled);
        Assert.IsFalse(player._camInputController.enabled);
        Assert.AreEqual("UI", player._playerInput.currentActionMap.name);
        AssertCursorFree(true);
    }

    [Test]
    public void SetActiveCanvas_Unlock_RestoresGameplayMode()
    {
        PlayerInteractor player = CreatePlayer();
        player._camInputController = CreateCamInputController();
        TestInteractable interactable = CreateInteractable(_near, priority: 20);
        player.SetActiveCanvas(interactable, lockPlayer: true);

        player.SetActiveCanvas(interactable, lockPlayer: false);

        Assert.IsNull(player._activeCanvas);
        Assert.IsTrue(player._movement.InputEnabled);
        Assert.IsTrue(player._camInputController.enabled);
        Assert.AreEqual("Player", player._playerInput.currentActionMap.name);
        AssertCursorFree(false);
    }

    [Test]
    public void SetActiveCanvas_NoLock_DoesNotStoreInteractable()
    {
        PlayerInteractor player = CreatePlayer();
        TestInteractable interactable = CreateInteractable(_near, priority: 20);

        player.SetActiveCanvas(interactable, lockPlayer: false);

        Assert.IsNull(player._activeCanvas);
    }

    [Test]
    public void SetCinematic_Active_DisablesMovementAndSelectsCinematicMap()
    {
        PlayerInteractor player = CreatePlayer();
        player._camInputController = CreateCamInputController();
        player._camInputController.enabled = true;

        player.SetCinematic(true);

        Assert.IsFalse(player._movement.InputEnabled);
        Assert.IsFalse(player._camInputController.enabled);
        Assert.AreEqual("Cinematic", player._playerInput.currentActionMap.name);
    }

    [Test]
    public void SetCinematic_Inactive_RestoresMovementAndPlayerMap()
    {
        PlayerInteractor player = CreatePlayer();
        player._camInputController = CreateCamInputController();
        player.SetCinematic(true);

        player.SetCinematic(false);

        Assert.IsTrue(player._movement.InputEnabled);
        Assert.IsTrue(player._camInputController.enabled);
        Assert.AreEqual("Player", player._playerInput.currentActionMap.name);
    }

    [Test]
    public void SetCinematic_Active_ExitsAnOpenCanvas()
    {
        PlayerInteractor player = CreatePlayer();
        TestInteractable canvas = CreateInteractable(_near, priority: 20);
        player._activeCanvas = canvas;

        player.SetCinematic(true);

        Assert.AreEqual(1, canvas.InteractCount);
        Assert.AreSame(player, canvas.LastPlayer);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SetActiveCanvas_WithoutCameraInputController_DoesNotThrow(bool lockPlayer)
    {
        PlayerInteractor player = CreatePlayer();
        player._camInputController = null;
        TestInteractable interactable = CreateInteractable(_near, priority: 20);

        Assert.DoesNotThrow(() => player.SetActiveCanvas(interactable, lockPlayer));
        Assert.AreEqual(!lockPlayer, player._movement.InputEnabled);
    }

    // ─────────────────────────────── SetCameraBlendSpeed ──────────────────────────

    [Test]
    public void SetCameraBlendSpeed_UpdatesDefaultBlendTime()
    {
        PlayerInteractor player = CreatePlayer();
        player._cinemachineBrain = CreateBrain();

        player.SetCameraBlendSpeed(1.25f);

        Assert.AreEqual(1.25f, player._cinemachineBrain.DefaultBlend.Time, 1e-5f);
    }

    [Test]
    public void SetCameraBlendSpeed_KeepsBlendStyle()
    {
        PlayerInteractor player = CreatePlayer();
        player._cinemachineBrain = CreateBrain();
        player._cinemachineBrain.DefaultBlend =
            new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Linear, 0.1f);

        player.SetCameraBlendSpeed(2f);

        Assert.AreEqual(CinemachineBlendDefinition.Styles.Linear, player._cinemachineBrain.DefaultBlend.Style);
        Assert.AreEqual(2f, player._cinemachineBrain.DefaultBlend.Time, 1e-5f);
    }

    [Test]
    public void SetCameraBlendSpeed_WithoutBrain_DoesNotThrow()
    {
        PlayerInteractor player = CreatePlayer();
        player._cinemachineBrain = null;

        Assert.DoesNotThrow(() => player.SetCameraBlendSpeed(1f));
    }
}