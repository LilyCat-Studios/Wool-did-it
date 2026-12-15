using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

[Category("Player Input")]
[Category("Baah Wheel")]
public class BaahWheelInputTests : InputTestFixture
{
    private const string _ScenePath = "Assets/Level/Scenes/TestScenes/BaahWheelScene.unity";
    private const float _spawnTimeoutSeconds = 10f;
    private const float _timeoutSeconds = 2f;
    private const float _mouseStepPerFrame = 40f;

    private Keyboard _keyboard;
    private Mouse _mouse;

    private BaahWheelInputManager _inputManager;
    private BaahWheelController _controller;
    private BaahWheelView _view;
    private PlayerInput _playerInput;

    private IEnumerator Load()
    {
        _inputManager = null;
        _keyboard = InputSystem.AddDevice<Keyboard>();
        _mouse = InputSystem.AddDevice<Mouse>();

#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(_ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;

        float timeout = Time.realtimeSinceStartup + _spawnTimeoutSeconds;
        while (_inputManager == null && Time.realtimeSinceStartup < timeout)
        {
            foreach (BaahWheelInputManager manager in Object.FindObjectsByType<BaahWheelInputManager>(FindObjectsSortMode.None))
            {
                if (manager.isOwner && manager.Controller != null)
                {
                    _inputManager = manager;
                    break;
                }
            }

            yield return null;
        }

        Assert.That(_inputManager, Is.Not.Null, "No owned BaahWheelInputManager with a controller. Is Sheep_BaahWheelTest spawned and is BaahWheelCanvas in the scene?");

        _controller = _inputManager.Controller;
        _view = _controller._view;
        _playerInput = _inputManager.GetComponent<PlayerInput>();

        _playerInput.SwitchCurrentControlScheme("Keyboard&Mouse", _keyboard, _mouse);
    }

    private IEnumerator OpenWheel()
    {
        Press(_keyboard.fKey);

        yield return new WaitUntil(
            () => _controller.IsOpen,
            System.TimeSpan.FromSeconds(_timeoutSeconds),
            () => Assert.Fail("Wheel did not open after pressing F."));
    }

    private IEnumerator MovePointerToSlot(int slotIndex)
    {
        BaahWheelTarget expected = BaahWheelTarget.Slot(slotIndex);
        Vector2 direction = RadialSelection.GetSlotDirection(slotIndex);

        float timeout = Time.realtimeSinceStartup + _timeoutSeconds;
        while (_controller.CurrentTarget != expected && Time.realtimeSinceStartup < timeout)
        {
            Set(_mouse.delta, direction * _mouseStepPerFrame);
            yield return null;
        }

        Set(_mouse.delta, Vector2.zero);
        Assert.That(_controller.CurrentTarget, Is.EqualTo(expected), $"Pointer never reached slot {slotIndex}, ended at {_controller.Pointer}.");
    }

    private IEnumerator ClickButton(ButtonControl button)
    {
        Press(button);
        yield return null;
        Release(button);
        yield return null;
    }

    private int FindSelectableWordSlot()
    {
        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            BaahWheelSlot slot = _controller.State.Slots[i];

            if (slot.Kind == BaahWheelSlotKind.Word && _view.IsSlotSelectable(i) && !BaahSentence.IsPunctuation(slot.Label))
            {
                return i;
            }
        }

        return -1;
    }

    private IEnumerator OpenFirstCategoryWithMouse()
    {
        yield return OpenWheel();

        yield return MovePointerToSlot(0);
        yield return ClickButton(_mouse.leftButton);

        yield return new WaitUntil(
            () => _controller.State.Mode == BaahWheelState.WheelMode.Words,
            System.TimeSpan.FromSeconds(_timeoutSeconds),
            () => Assert.Fail("Left click on a category did not open it."));
    }

    private IEnumerator AddFirstWordWithMouse(System.Action<string> onWordAdded)
    {
        int wordSlot = FindSelectableWordSlot();
        Assert.That(wordSlot, Is.Not.EqualTo(-1), "Category has no selectable words.");

        string expected = BaahSentence.Build(new[] { _controller.State.Slots[wordSlot].Label });

        yield return MovePointerToSlot(wordSlot);
        yield return ClickButton(_mouse.leftButton);

        yield return new WaitUntil(
            () => _controller.SentenceText == expected,
            System.TimeSpan.FromSeconds(_timeoutSeconds),
            () => Assert.Fail($"Sentence is '{_controller.SentenceText}', expected '{expected}'."));

        onWordAdded?.Invoke(expected);
    }

    public override void Setup()
    {
        base.Setup();

        // InputTestFixture enables an internal self-check of the Input System's value caching.
        InputSystem.settings.SetInternalFeatureFlag("PARANOID_READ_VALUE_CACHING_CHECKS", false);
    }

    public override void TearDown()
    {
        foreach (PlayerInput playerInput in Object.FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
        {
            playerInput.enabled = false;
        }
        
        
        _inputManager = null;
        _controller = null;
        _view = null;
        _playerInput = null;
        _keyboard = null;
        _mouse = null;

        base.TearDown();
    }

    [UnityTearDown]
    public IEnumerator StopNetwork()
    {
        yield return NetworkTestCleanup.StopNetwork();
    }

    [UnityTest]
    public IEnumerator NoInput_WheelStaysClosed()
    {
        yield return Load();
        yield return null;

        Assert.That(_controller.IsOpen, Is.False);
        Assert.That(_view.IsVisible, Is.False);
    }

    [UnityTest]
    public IEnumerator PressF_OpensWheel()
    {
        yield return Load();
        yield return OpenWheel();

        Assert.That(_view.IsVisible, Is.True);
        Assert.That(_controller.State.Mode, Is.EqualTo(BaahWheelState.WheelMode.Categories));
    }

    [UnityTest]
    public IEnumerator ReleaseF_ClosesWheel()
    {
        yield return Load();
        yield return OpenWheel();

        Release(_keyboard.fKey);

        yield return new WaitUntil(
            () => !_controller.IsOpen,
            System.TimeSpan.FromSeconds(_timeoutSeconds),
            () => Assert.Fail("Wheel did not close after releasing F."));

        Assert.That(_view.IsVisible, Is.False);
    }

    [UnityTest]
    public IEnumerator OpenWheel_BlocksHoldAndReleaseUnblocks()
    {
        yield return Load();

        InputAction holdAction = _playerInput.actions.FindAction("Hold");
        Assert.That(holdAction, Is.Not.Null, "No 'Hold' action in the input actions.");
        Assert.That(holdAction.enabled, Is.True, "Hold was already disabled before opening.");

        yield return OpenWheel();
        Assert.That(holdAction.enabled, Is.False, "Hold is still enabled while the wheel is open.");

        Release(_keyboard.fKey);
        yield return new WaitUntil(() => !_controller.IsOpen, System.TimeSpan.FromSeconds(_timeoutSeconds), () => Assert.Fail("Wheel did not close."));

        Assert.That(holdAction.enabled, Is.True, "Hold was not enabled again after closing.");
    }

    [UnityTest]
    public IEnumerator PressF_PromptShowsCurrentBindings()
    {
        yield return Load();
        yield return OpenWheel();

        InputAction openAction = _playerInput.actions.FindAction("SelectorWheel");
        InputAction undoAction = _playerInput.actions.FindAction("WheelUndo");
        InputBinding.DisplayStringOptions options = InputBinding.DisplayStringOptions.DontIncludeInteractions;

        Assert.That(_view._confirmKeyText.text, Is.Not.Empty);
        Assert.That(_view._confirmKeyText.text, Is.EqualTo(openAction.GetBindingDisplayString(0, options)));
        Assert.That(_view._undoKeyText.text, Is.EqualTo(undoAction.GetBindingDisplayString(0, options)));
    }

    [UnityTest]
    public IEnumerator MoveMouse_HighlightsSlotInThatDirection()
    {
        yield return Load();
        yield return OpenWheel();

        yield return MovePointerToSlot(2);

        Assert.That(_view.CurrentTarget, Is.EqualTo(BaahWheelTarget.Slot(2)));
    }

    [UnityTest]
    public IEnumerator LeftClick_OnCategory_ShowsWordsWithBack()
    {
        yield return Load();
        yield return OpenFirstCategoryWithMouse();

        Assert.That(_view._centerLabel.text, Is.EqualTo(_view._backText));
    }

    [UnityTest]
    public IEnumerator LeftClick_OnWord_AddsWordToSentence()
    {
        yield return Load();
        yield return OpenFirstCategoryWithMouse();
        yield return AddFirstWordWithMouse(null);

        Assert.That(_view._sentenceText.text, Is.EqualTo(_controller.SentenceText));
    }

    [UnityTest]
    public IEnumerator RightClick_UndoesLastWord()
    {
        yield return Load();
        yield return OpenFirstCategoryWithMouse();
        yield return AddFirstWordWithMouse(null);

        yield return ClickButton(_mouse.rightButton);

        yield return new WaitUntil(
            () => string.IsNullOrEmpty(_controller.SentenceText),
            System.TimeSpan.FromSeconds(_timeoutSeconds),
            () => Assert.Fail("Right click did not undo the word."));

        Assert.That(_controller.IsOpen, Is.True);
    }

    [UnityTest]
    public IEnumerator ReleaseF_WithSentence_ShowsMessageAboveSheep()
    {
        yield return Load();

        PlayerMessage playerMessage = _inputManager.GetComponent<PlayerMessage>();
        Assert.That(playerMessage, Is.Not.Null, "No PlayerMessage on the sheep.");
        Canvas messageCanvas = playerMessage._canvasGroup.GetComponentInParent<Canvas>();

        string sentence = null;
        yield return OpenFirstCategoryWithMouse();
        yield return AddFirstWordWithMouse(text => sentence = text);

        Release(_keyboard.fKey);

        yield return new WaitUntil(
            () => messageCanvas.enabled && playerMessage._messageText.text == sentence,
            System.TimeSpan.FromSeconds(_timeoutSeconds),
            () => Assert.Fail($"Message never appeared. Canvas enabled: {messageCanvas.enabled}, text: '{playerMessage._messageText.text}'."));

        Assert.That(_controller.IsOpen, Is.False);
    }

    [UnityTest]
    public IEnumerator ReleaseF_WithoutSentence_ShowsNoMessage()
    {
        yield return Load();

        PlayerMessage playerMessage = _inputManager.GetComponent<PlayerMessage>();
        Canvas messageCanvas = playerMessage._canvasGroup.GetComponentInParent<Canvas>();

        yield return OpenWheel();
        Release(_keyboard.fKey);

        yield return new WaitForSeconds(0.5f);

        Assert.That(messageCanvas.enabled, Is.False);
    }
}