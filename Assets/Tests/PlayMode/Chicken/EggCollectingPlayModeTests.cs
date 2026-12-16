using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class EggCollectingPlayModeTests : InteractionTestBase
{
    [Test]
    public void ApplyHeldState_AttachesBasketAndDisablesPhysicsUntilDropped()
    {
        PlayerInteractor player = CreatePlayer();
        player.Awake();

        GameObject carryPoint = Track(new GameObject("Basket carry point"));
        carryPoint.transform.position = new Vector3(2f, 1f, 3f);
        carryPoint.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        SetPrivateField(player.Sheep, "_carryPointBasket", carryPoint.transform);

        GameObject basketObject = Track(new GameObject("Basket"));
        Rigidbody rigidbody = basketObject.AddComponent<Rigidbody>();
        BoxCollider collider = basketObject.AddComponent<BoxCollider>();
        Basket basket = basketObject.AddComponent<Basket>();

        basket.ApplyHeldState(player.Sheep);

        Assert.That(rigidbody.isKinematic, Is.True);
        Assert.That(collider.enabled, Is.False);
        Assert.That(basketObject.transform.position, Is.EqualTo(carryPoint.transform.position));
        Assert.That(basketObject.transform.rotation, Is.EqualTo(carryPoint.transform.rotation));

        basket.ApplyHeldState(null);

        Assert.That(rigidbody.isKinematic, Is.False);
        Assert.That(collider.enabled, Is.True);
        Assert.That(rigidbody.linearVelocity, Is.EqualTo(Vector3.zero));
        Assert.That(rigidbody.angularVelocity, Is.EqualTo(Vector3.zero));
    }

    [Test]
    public void InteractWithEggWhileHoldingBasket_DoesNotCollectWithoutNetworkAuthority()
    {
        PlayerInteractor player = CreatePlayer();
        player.Awake();

        GameObject basketObject = Track(new GameObject("Basket"));
        Basket basket = basketObject.AddComponent<Basket>();
        player.SetActiveHoldTarget(basket);

        GameObject eggObject = Track(new GameObject("Egg"));
        Egg egg = eggObject.AddComponent<Egg>();

        egg.Interact(player);

        Assert.That(egg.CanBePickedUp, Is.True);
        Assert.That(eggObject, Is.Not.Null);
    }

    [Test]
    public void InteractWithDepositWhileHoldingBasket_DoesNotDepositWithoutNetworkAuthority()
    {
        PlayerInteractor player = CreatePlayer();
        player.Awake();

        GameObject basketObject = Track(new GameObject("Basket"));
        Basket basket = basketObject.AddComponent<Basket>();
        player.SetActiveHoldTarget(basket);

        GameObject depositObject = Track(new GameObject("Egg deposit"));
        EggDeposit deposit = depositObject.AddComponent<EggDeposit>();

        deposit.Interact(player);

        Assert.That(deposit.EggCount, Is.EqualTo(0));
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
}
