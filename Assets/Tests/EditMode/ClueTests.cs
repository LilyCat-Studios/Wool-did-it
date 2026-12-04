using NUnit.Framework;
using UnityEngine;

public class ClueTests
{
    private GameObject _gameObject;
    private Clue _clue;
    private Rigidbody _rigidbody;
    private BoxCollider _collider;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("Test Clue");

        _rigidbody = _gameObject.AddComponent<Rigidbody>();
        _collider = _gameObject.AddComponent<BoxCollider>();

        _clue = _gameObject.AddComponent<Clue>();

        // Initialize the clue in its dropped state.
        _clue.ApplyHeldState(null);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_gameObject);
    }

    // --------------------------------------------------
    // Initialization
    // --------------------------------------------------

    [Test]
    public void Initialize_SetsClueId()
    {
        _clue.Initialize(42, null);

        Assert.AreEqual(42, _clue.ClueId);
    }

    [Test]
    public void Initialize_SetsClueBase()
    {
        ClueBase data = ScriptableObject.CreateInstance<ClueBase>();

        _clue.Initialize(10, data);

        Assert.AreSame(data, _clue.Data);

        Object.DestroyImmediate(data);
    }

    [Test]
    public void Initialize_CanBeCalledMultipleTimes()
    {
        ClueBase first = ScriptableObject.CreateInstance<ClueBase>();
        ClueBase second = ScriptableObject.CreateInstance<ClueBase>();

        _clue.Initialize(1, first);
        _clue.Initialize(2, second);

        Assert.AreEqual(2, _clue.ClueId);
        Assert.AreSame(second, _clue.Data);

        Object.DestroyImmediate(first);
        Object.DestroyImmediate(second);
    }

    // --------------------------------------------------
    // Initial state
    // --------------------------------------------------

    [Test]
    public void Initially_IsNotHeld()
    {
        Assert.IsFalse(_clue.IsHeld);
    }

    [Test]
    public void Initially_HasNoFirstFinder()
    {
        Assert.IsFalse(_clue.HasFirstFinder);
        Assert.IsNull(_clue.FirstFinderId);
    }

    [Test]
    public void InteractionPriority_IsZero()
    {
        Assert.AreEqual(0, _clue.InteractionPriority);
    }

    // --------------------------------------------------
    // Interaction
    // --------------------------------------------------

    [Test]
    public void Interact_WithNullPlayer_DoesNothing()
    {
        Assert.DoesNotThrow(() => _clue.Interact(null));
    }

    [Test]
    public void Interact_WithNullClueBase_DoesNothing()
    {
        _clue.Initialize(1, null);

        Assert.DoesNotThrow(() => _clue.Interact(null));
    }

    // --------------------------------------------------
    // Held state / physics
    // --------------------------------------------------

    [Test]
    public void ApplyHeldState_WhenDropped_RigidbodyIsNotKinematic()
    {
        _clue.ApplyHeldState(null);

        Assert.IsFalse(_rigidbody.isKinematic);
    }

    [Test]
    public void ApplyHeldState_WhenDropped_ColliderIsEnabled()
    {
        _clue.ApplyHeldState(null);

        Assert.IsTrue(_collider.enabled);
    }

    [Test]
    public void ApplyHeldState_WhenDropped_ClearsVelocity()
    {
        // Ensure the Rigidbody is dynamic.
        _clue.ApplyHeldState(null);

        _rigidbody.linearVelocity = Vector3.one;
        _rigidbody.angularVelocity = Vector3.one;

        // Apply dropped state again.
        _clue.ApplyHeldState(null);

        Assert.AreEqual(Vector3.zero, _rigidbody.linearVelocity);
        Assert.AreEqual(Vector3.zero, _rigidbody.angularVelocity);
    }
}
