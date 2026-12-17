using NUnit.Framework;
using UnityEngine;

public class SheepControllerTests
{
    private GameObject _sheepObject;
    private SheepController _sheep;

    [SetUp]
    public void SetUp()
    {
        _sheepObject = new GameObject("Test Sheep");
        _sheep = _sheepObject.AddComponent<SheepController>();
    }

    [TearDown]
    public void TearDown()
    {
        if (_sheepObject != null)
            Object.DestroyImmediate(_sheepObject);
    }

    #region Initial State
    [Test]
    public void Sheep_WhenCreated_HasNoCarriedClue()
    {
        Assert.That(_sheep.Carried, Is.Null);
    }

    #endregion

    #region Interaction Requests

    [Test]
    public void RequestPickupClue_WithNullClue_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _sheep.RequestPickupClue(null));
    }

    [Test]
    public void RequestDestroyClue_WithNullClue_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _sheep.RequestDestroyClue(null));
    }

    [Test]
    public void RequestCheckClue_WithNullClue_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _sheep.RequestCheckClue(null));
    }

    [Test]
    public void RequestDropItem_WhenNothingIsCarried_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _sheep.RequestDropItem());
    }

    [Test]
    public void RequestPickupBasket_WithNullBasket_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _sheep.RequestPickupBasket(null));
    }

    [Test]
    public void RequestDropBasket_WithNullBasket_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _sheep.RequestDropBasket(null));
    }

    [Test]
    public void RequestCollectEgg_WithNullBasketOrEgg_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _sheep.RequestCollectEgg(null, null));
    }

    [Test]
    public void RequestDepositEggs_WithNullBasketOrDeposit_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _sheep.RequestDepositEggs(null, null));
    }

    #endregion
}
