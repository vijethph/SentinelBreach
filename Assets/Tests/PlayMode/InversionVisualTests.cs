using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class InversionVisualTests
{
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private GameObject playerRoot;
    private GameObject overlayObject;
    private Transform visualRoot;
    private Component inversion;
    private Type inversionType;
    private object previousInstance;
    private FieldInfo instanceField;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        inversionType = Type.GetType("GravityInversion, Assembly-CSharp", true);
        var instanceProperty = inversionType.GetProperty("Instance", StaticFlags);
        instanceField = inversionType.GetField("<Instance>k__BackingField", StaticFlags);
        Assert.That(instanceField, Is.Not.Null, "Expected GravityInversion.Instance to use its current auto-property backing field.");
        previousInstance = instanceProperty.GetValue(null);
        instanceField.SetValue(null, null);

        playerRoot = new GameObject("InversionTestPlayer");
        playerRoot.SetActive(false);
        playerRoot.AddComponent<CharacterController>();
        var controllerType = Type.GetType("PlayerController, Assembly-CSharp", true);
        var controller = (Behaviour)playerRoot.AddComponent(controllerType);
        controller.enabled = false;

        var visualObject = new GameObject("Cipher");
        visualRoot = visualObject.transform;
        visualRoot.SetParent(playerRoot.transform, false);

        inversion = playerRoot.AddComponent(inversionType);
        SetField(inversion, "flipTweenDuration", 0.25f);
        SetField(inversion, "invertDuration", 0.15f);
        SetFieldIfPresent(inversion, "visualRoot", visualRoot);

        overlayObject = new GameObject("InversionTestOverlay");
        overlayObject.AddComponent(Type.GetType("UnityEngine.UI.Image, UnityEngine.UI", true));
        overlayObject.SetActive(false);
        SetFieldIfPresent(inversion, "invertOverlay", overlayObject.GetComponent(Type.GetType("UnityEngine.UI.Image, UnityEngine.UI", true)));

        playerRoot.SetActive(true);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (playerRoot != null)
            UnityEngine.Object.Destroy(playerRoot);
        if (overlayObject != null)
            UnityEngine.Object.Destroy(overlayObject);
        yield return null;
        if (instanceField != null)
            instanceField.SetValue(null, previousInstance);
    }

    [UnityTest]
    public IEnumerator Activate_RollsOnlyCipherVisualRoot()
    {
        var originalPlayerRotation = playerRoot.transform.localRotation;
        var activate = inversionType.GetMethod("Activate", InstanceFlags);
        activate.Invoke(inversion, null);

        yield return null;
        yield return null;

        Assert.That(Quaternion.Angle(originalPlayerRotation, playerRoot.transform.localRotation), Is.LessThan(0.01f),
            "Gravity inversion must never rotate the player root or CharacterController.");
        Assert.That(Quaternion.Angle(Quaternion.identity, visualRoot.localRotation), Is.GreaterThan(0.01f),
            "The Cipher visual child should be partway through its roll.");
    }

    [UnityTest]
    public IEnumerator ReactivateDuringRoll_ExtendsInversionAndRestoresOverlay()
    {
        var activate = inversionType.GetMethod("Activate", InstanceFlags);
        var isInverted = inversionType.GetProperty("IsInverted", InstanceFlags);
        activate.Invoke(inversion, null);
        yield return new WaitForSeconds(0.05f);
        activate.Invoke(inversion, null);

        yield return new WaitForSeconds(0.35f);
        Assert.That((bool)isInverted.GetValue(inversion), Is.True, "The retriggered inversion should still be active.");
        Assert.That(Quaternion.Angle(Quaternion.Euler(0f, 0f, 180f), visualRoot.localRotation), Is.LessThan(0.5f),
            "The visual must finish its roll without restarting or stranding at an intermediate angle.");
        Assert.That(overlayObject.activeSelf, Is.True, "The inversion overlay should be active during the hold.");

        yield return new WaitForSeconds(0.5f);
        Assert.That((bool)isInverted.GetValue(inversion), Is.False);
        Assert.That(Quaternion.Angle(Quaternion.identity, visualRoot.localRotation), Is.LessThan(0.01f));
        Assert.That(overlayObject.activeSelf, Is.False, "The inversion overlay must be cleared at expiry.");
        Assert.That(Quaternion.Angle(Quaternion.identity, playerRoot.transform.localRotation), Is.LessThan(0.01f));
    }

    [UnityTest]
    public IEnumerator ReactivateDuringReturnRoll_ReentersInvertedStateWithoutRotatingRoot()
    {
        SetField(inversion, "invertDuration", 0.6f);
        var activate = inversionType.GetMethod("Activate", InstanceFlags);
        var isInverted = inversionType.GetProperty("IsInverted", InstanceFlags);
        activate.Invoke(inversion, null);

        yield return new WaitForSeconds(0.9f);
        activate.Invoke(inversion, null);
        yield return new WaitForSeconds(0.5f);

        Assert.That((bool)isInverted.GetValue(inversion), Is.True,
            "A pickup during the return roll must extend the hold instead of letting cleanup strand the effect.");
        Assert.That(Quaternion.Angle(Quaternion.Euler(0f, 0f, 180f), visualRoot.localRotation), Is.LessThan(0.5f));
        Assert.That(Quaternion.Angle(Quaternion.identity, playerRoot.transform.localRotation), Is.LessThan(0.01f));

        yield return new WaitForSeconds(1f);
        Assert.That((bool)isInverted.GetValue(inversion), Is.False);
        Assert.That(Quaternion.Angle(Quaternion.identity, visualRoot.localRotation), Is.LessThan(0.01f));
    }

    private static void SetField(Component component, string name, object value)
    {
        var field = component.GetType().GetField(name, InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected field " + name);
        field.SetValue(component, value);
    }

    private static void SetFieldIfPresent(Component component, string name, object value)
    {
        var field = component.GetType().GetField(name, InstanceFlags);
        if (field != null)
            field.SetValue(component, value);
    }
}
