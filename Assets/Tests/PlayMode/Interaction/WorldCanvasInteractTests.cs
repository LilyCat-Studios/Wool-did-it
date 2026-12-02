using System.Collections;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for WorldCanvasInteract, using a real PlayerInteractor
/// (built by InteractionTestBase.CreatePlayer) as the interacting player.
/// </summary>
public class WorldCanvasInteractTests : InteractionTestBase
{
    private sealed class Rig
    {
        public WorldCanvasInteract Canvas;
        public CinemachineCamera Camera;
        public BoxCollider Collider;
    }

    // ─────────────────────────────────── Basics ───────────────────────────────────

    [Test]
    public void InteractionPriority_IsTwenty()
    {
        Rig rig = CreateRig(activate: false);

        Assert.AreEqual(20, rig.Canvas.InteractionPriority);
    }

    // ─────────────────────────────────── Start ────────────────────────────────────

    [UnityTest]
    public IEnumerator Start_DisablesCanvasCamera()
    {
        Rig rig = CreateRig(activate: false, cameraActive: true);
        Assert.IsTrue(rig.Camera.gameObject.activeSelf);

        rig.Canvas.gameObject.SetActive(true);

        yield return WaitUntilRealtime(
            () => !rig.Camera.gameObject.activeSelf,
            "Start() did not disable the canvas camera.");
    }

    [UnityTest]
    public IEnumerator Start_WithoutCamera_DoesNotLogErrors()
    {
        Rig rig = CreateRig(activate: false, withCamera: false);

        rig.Canvas.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(0.1f); // always spans at least one frame

        LogAssert.NoUnexpectedReceived();
    }

    // ─────────────────────────────────── Interact ─────────────────────────────────

    [Test]
    public void Interact_FirstCall_EntersCanvas()
    {
        Rig rig = CreateRig(activate: false);
        PlayerInteractor player = CreatePlayer();

        rig.Canvas.Interact(player);

        Assert.IsTrue(rig.Camera.gameObject.activeSelf);
        Assert.AreEqual(20, rig.Camera.Priority.Value);
        Assert.IsFalse(rig.Collider.enabled, "Collider must be disabled so clicks reach the UI.");
        Assert.AreSame(rig.Canvas, player._activeInteractable);
        Assert.IsFalse(player._movement.InputEnabled);
        AssertCursorFree(true);
    }

    [Test]
    public void Interact_SecondCall_ExitsCanvas()
    {
        Rig rig = CreateRig(activate: false);
        PlayerInteractor player = CreatePlayer();
        rig.Canvas.Interact(player);

        rig.Canvas.Interact(player);

        Assert.IsFalse(rig.Camera.gameObject.activeSelf);
        Assert.AreEqual(0, rig.Camera.Priority.Value);
        Assert.IsTrue(rig.Collider.enabled);
        Assert.IsNull(player._activeInteractable);
        Assert.IsTrue(player._movement.InputEnabled);
        AssertCursorFree(false);
    }

    [Test]
    public void Interact_UsesConfiguredPriorities()
    {
        Rig rig = CreateRig(activate: false);
        rig.Canvas._activePriority = 42;
        rig.Canvas._inactivePriority = 3;
        PlayerInteractor player = CreatePlayer();

        rig.Canvas.Interact(player);
        Assert.AreEqual(42, rig.Camera.Priority.Value);

        rig.Canvas.Interact(player);
        Assert.AreEqual(3, rig.Camera.Priority.Value);
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(5)]
    [TestCase(6)]
    public void Interact_RepeatedToggles_StayConsistent(int toggles)
    {
        Rig rig = CreateRig(activate: false);
        PlayerInteractor player = CreatePlayer();
        bool expectedInteracting = toggles % 2 == 1;

        for (int i = 0; i < toggles; i++)
            rig.Canvas.Interact(player);

        Assert.AreEqual(expectedInteracting, rig.Camera.gameObject.activeSelf);
        Assert.AreEqual(!expectedInteracting, rig.Collider.enabled);
        Assert.AreEqual(expectedInteracting, player._activeInteractable != null);
        Assert.AreEqual(!expectedInteracting, player._movement.InputEnabled);
    }

    [Test]
    public void Interact_WithoutCamera_StillLocksPlayerAndTogglesCollider()
    {
        Rig rig = CreateRig(activate: false, withCamera: false);
        PlayerInteractor player = CreatePlayer();

        Assert.DoesNotThrow(() => rig.Canvas.Interact(player));

        Assert.IsFalse(rig.Collider.enabled);
        Assert.AreSame(rig.Canvas, player._activeInteractable);
    }

    [Test]
    public void Interact_WithoutCollider_StillTogglesCameraAndLocksPlayer()
    {
        Rig rig = CreateRig(activate: false, withCollider: false);
        PlayerInteractor player = CreatePlayer();

        Assert.DoesNotThrow(() => rig.Canvas.Interact(player));

        Assert.IsTrue(rig.Camera.gameObject.activeSelf);
        Assert.AreSame(rig.Canvas, player._activeInteractable);
    }

    // ─────────────────────── Player + canvas together (integration) ───────────────

    [UnityTest]
    public IEnumerator PressInteract_EntersCanvasThenExitsIt()
    {
        Rig rig = CreateRig(activate: true, cameraActive: true, position: new Vector3(1f, 0f, 0f));
        PlayerInteractor player = CreatePlayer();

        // Let Start() run first (it deactivates the camera) so ordering is deterministic.
        yield return WaitUntilRealtime(
            () => !rig.Camera.gameObject.activeSelf, "Start() did not run on the canvas.");
        Physics.SyncTransforms();

        // First press: the canvas is the closest interactable, so we enter it.
        player.HandleInteractPressed();

        Assert.AreSame(rig.Canvas, player._activeInteractable);
        Assert.IsTrue(rig.Camera.gameObject.activeSelf);
        Assert.IsFalse(rig.Collider.enabled);

        // Second press: the active interactable is exited even though its collider is disabled.
        player.HandleInteractPressed();

        Assert.IsNull(player._activeInteractable);
        Assert.IsFalse(rig.Camera.gameObject.activeSelf);
        Assert.IsTrue(rig.Collider.enabled);
        Assert.IsTrue(player._movement.InputEnabled);
    }

    // ─────────────────────────────────── Helpers ──────────────────────────────────

    private Rig CreateRig(
        bool activate,
        bool withCamera = true,
        bool withCollider = true,
        bool cameraActive = false,
        Vector3 position = default)
    {
        Rig rig = new();

        GameObject go = Track(new GameObject("WorldCanvas (test)"));
        go.SetActive(false); // Start() does not run until a test activates it.
        go.layer = _testLayer;
        go.transform.position = position;

        if (withCollider)
            rig.Collider = go.AddComponent<BoxCollider>();

        rig.Canvas = go.AddComponent<WorldCanvasInteract>();

        if (withCamera)
            rig.Camera = CreateCinemachineCamera(cameraActive);

        rig.Canvas._canvasCamera = rig.Camera;
        rig.Canvas._interactionCollider = rig.Collider;

        if (activate)
        {
            go.SetActive(true);
            Physics.SyncTransforms();
        }

        return rig;
    }
}