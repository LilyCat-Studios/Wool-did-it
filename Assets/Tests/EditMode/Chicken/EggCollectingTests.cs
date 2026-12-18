using System.Reflection;
using NUnit.Framework;
using PurrNet;
using UnityEngine;

public class EggCollectingTests
{
    private GameObject _basketObject;
    private GameObject _eggObject;
    private GameObject _depositObject;
    private GameObject _managerObject;
    private GameObject _sheepObject;

    private Basket _basket;
    private Egg _egg;
    private EggDeposit _deposit;
    private EggManager _eggManager;
    private SheepController _sheep;

    [SetUp]
    public void SetUp()
    {
        _basketObject = new GameObject("Basket");
        _basket = _basketObject.AddComponent<Basket>();
        _basketObject.AddComponent<Rigidbody>();

        _eggObject = new GameObject("Egg");
        _egg = _eggObject.AddComponent<Egg>();

        _depositObject = new GameObject("EggDeposit");
        _deposit = _depositObject.AddComponent<EggDeposit>();

        _managerObject = new GameObject("EggManager");
        _eggManager = _managerObject.AddComponent<EggManager>();

        _sheepObject = new GameObject("Sheep");
        _sheep = _sheepObject.AddComponent<SheepController>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_basketObject);
        Object.DestroyImmediate(_eggObject);
        Object.DestroyImmediate(_depositObject);
        Object.DestroyImmediate(_managerObject);
        Object.DestroyImmediate(_sheepObject);
    }

    [Test]
    public void Basket_CanAddEgg_UsesConfiguredMaximum()
    {
        SetPrivateField(_basket, "maxEggs", 2);
        SetSyncVarValue(_basket, "_eggCount", 1);

        Assert.That(_basket.CanAddEgg, Is.True);

        SetSyncVarValue(_basket, "_eggCount", 2);
        Assert.That(_basket.CanAddEgg, Is.False);
    }

    [Test]
    public void Basket_WhenNotServer_CannotAddOrDepositEggs()
    {
        SetSyncVarValue(_basket, "_eggCount", 1);

        Assert.That(InvokeInternalMethod(_basket, "AddEggToBasketServer"), Is.False);
        Assert.That(InvokeInternalMethod(_basket, "DepositEggsServer"), Is.EqualTo(0));
        Assert.That(_basket.EggCount, Is.EqualTo(1));
    }

    [Test]
    public void Basket_ApplyHeldState_DisablesPhysicsAndCollidersWhenHeld()
    {
        Collider collider = _basketObject.AddComponent<BoxCollider>();

        _basket.ApplyHeldState(_sheep);

        Assert.That(_basketObject.GetComponent<Rigidbody>().isKinematic, Is.True);
        Assert.That(collider.enabled, Is.False);
    }

    [Test]
    public void Basket_ApplyHeldState_RestoresPhysicsAndCollidersWhenDropped()
    {
        Rigidbody rigidbody = _basketObject.GetComponent<Rigidbody>();
        Collider collider = _basketObject.AddComponent<BoxCollider>();
        rigidbody.isKinematic = true;
        collider.enabled = false;

        _basket.ApplyHeldState(null);

        Assert.That(rigidbody.isKinematic, Is.False);
        Assert.That(collider.enabled, Is.True);
    }

    [Test]
    public void Egg_WhenCreated_CanBePickedUp()
    {
        Assert.That(_egg.CanBePickedUp, Is.True);
    }

    [Test]
    public void Egg_WhenNotServer_PickUpFailsWithoutChangingState()
    {
        _egg.Initialize(_eggManager);

        Assert.That(InvokeInternalMethod(_egg, "PickUpServer"), Is.False);
        Assert.That(_egg.CanBePickedUp, Is.True);
    }

    [Test]
    public void EggDeposit_WhenNotServer_DoesNotChangeEggCount()
    {
        InvokeInternalMethod(_deposit, "AddEggsServer", 3);

        Assert.That(_deposit.EggCount, Is.EqualTo(0));
    }

    [Test]
    public void EggDeposit_WithNonPositiveCount_DoesNotChangeEggCount()
    {
        InvokeInternalMethod(_deposit, "AddEggsServer", 0);
        InvokeInternalMethod(_deposit, "AddEggsServer", -2);

        Assert.That(_deposit.EggCount, Is.EqualTo(0));
    }

    [Test]
    public void Egg_Interact_WithNullPlayer_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _egg.Interact(null));
    }

    [Test]
    public void EggDeposit_Interact_WithNullPlayer_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _deposit.Interact(null));
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        Assert.That(field, Is.Not.Null);
        field.SetValue(target, value);
    }

    private static void SetSyncVarValue(object target, string fieldName, int value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        Assert.That(field, Is.Not.Null);
        SyncVar<int> syncVar = (SyncVar<int>)field.GetValue(target);
        syncVar.value = value;
    }

    private static object InvokeInternalMethod(object target, string methodName, params object[] parameters)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        Assert.That(method, Is.Not.Null);
        return method.Invoke(target, parameters);
    }
}
