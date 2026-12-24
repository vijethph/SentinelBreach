using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MovementAndCameraTests
{
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

    private GameObject playerRoot;
    private GameObject floor;
    private GameObject ceiling;
    private GameObject cameraTargetObject;
    private CharacterController characterController;
    private Behaviour playerController;
    private Component gravityInversion;
    private Type inversionType;
    private object previousInversionInstance;
    private FieldInfo inversionInstanceField;
    private float previousTimeScale;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousTimeScale = Time.timeScale;
        Time.timeScale = 5f;
        inversionType = Type.GetType("GravityInversion, Assembly-CSharp", true);
        var instanceProperty = inversionType.GetProperty("Instance", StaticFlags);
        inversionInstanceField = inversionType.GetField("<Instance>k__BackingField", StaticFlags);
        previousInversionInstance = instanceProperty.GetValue(null);
        inversionInstanceField.SetValue(null, null);

        floor = new GameObject("MovementTestFloor");
        floor.transform.position = new Vector3(0f, -0.25f, 0f);
        floor.AddComponent<BoxCollider>().size = new Vector3(20f, 0.5f, 200f);

        ceiling = new GameObject("MovementTestCeiling");
        ceiling.transform.position = new Vector3(0f, 4.25f, 0f);
        ceiling.AddComponent<BoxCollider>().size = new Vector3(20f, 0.5f, 200f);
        Physics.SyncTransforms();

        playerRoot = new GameObject("MovementTestPlayer");
        playerRoot.SetActive(false);
        characterController = playerRoot.AddComponent<CharacterController>();
        characterController.height = 2f;
        characterController.center = new Vector3(0f, 1f, 0f);
        characterController.minMoveDistance = 0f;
        var controllerType = Type.GetType("PlayerController, Assembly-CSharp", true);
        playerController = (Behaviour)playerRoot.AddComponent(controllerType);
        playerController.enabled = false;
        SetField(playerController, "cc", characterController);
        SetField(playerController, "runSpeed", 0f);
        SetField(playerController, "gravity", -25f);
        SetField(playerController, "jumpForce", 12f);
        SetField(playerController, "laneWidth", 2f);
        SetField(playerController, "laneSwitchSpeed", 10f);
        SetField(playerController, "targetX", 0f);

        var visual = new GameObject("Cipher").transform;
        visual.SetParent(playerRoot.transform, false);
        gravityInversion = playerRoot.AddComponent(inversionType);
        SetField(gravityInversion, "visualRoot", visual);
        SetField(gravityInversion, "flipTweenDuration", 0f);
        SetField(gravityInversion, "invertDuration", 8f);

        playerRoot.SetActive(true);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (cameraTargetObject != null)
            UnityEngine.Object.Destroy(cameraTargetObject);
        if (playerRoot != null)
            UnityEngine.Object.Destroy(playerRoot);
        if (floor != null)
            UnityEngine.Object.Destroy(floor);
        if (ceiling != null)
            UnityEngine.Object.Destroy(ceiling);
        yield return null;
        Time.timeScale = previousTimeScale;
        if (inversionInstanceField != null)
            inversionInstanceField.SetValue(null, previousInversionInstance);
    }

    [UnityTest]
    public IEnumerator NormalSupport_AllowsUpwardJump()
    {
        for (var i = 0; i < 4; i++)
        {
            Invoke(playerController, "ApplyMovement");
            yield return new WaitForSeconds(0.01f);
        }

        Assert.That(GetProperty(playerController, "IsGrounded"), Is.True, "The floor should be detected as active support.");
        Invoke(playerController, "SwipeJump");
        yield return null;

        Assert.That(GetField<float>(playerController, "verticalVelocity"), Is.GreaterThan(0f));
    }

    [UnityTest]
    public IEnumerator InvertedSupport_AllowsDownwardJump()
    {
        ActivateInversion();
        yield return ReachInvertedCeiling();

        Invoke(playerController, "SwipeJump");
        yield return null;

        Assert.That(GetField<float>(playerController, "verticalVelocity"), Is.LessThan(0f),
            "Jumping from ceiling support must launch down toward the corridor floor.");
    }

    [UnityTest]
    public IEnumerator Expire_DownwardVelocityIsNotAccumulatedAgainstCeiling()
    {
        ActivateInversion();
        yield return ReachInvertedCeiling();

        for (var i = 0; i < 20; i++)
        {
            Invoke(playerController, "ApplyMovement");
            yield return new WaitForSeconds(0.01f);
        }

        Assert.That(GetField<float>(playerController, "verticalVelocity"), Is.InRange(0f, 2.1f),
            "Ceiling contact must cancel accumulated velocity into the active support surface.");
    }

    [UnityTest]
    public IEnumerator SlideBoost_AffectsImmediateMovementStep()
    {
        SetField(playerController, "runSpeed", 8f);
        SetField(playerController, "isSliding", true);
        SetField(playerController, "slideExtraSpeed", 3f);
        yield return null;

        float directBefore = playerRoot.transform.position.z;
        characterController.Move(Vector3.forward * 0.1f);
        float directDistance = playerRoot.transform.position.z - directBefore;
        Assert.That(directDistance, Is.GreaterThan(0f),
            "The test CharacterController must move before measuring the controller's speed path. active=" +
            playerRoot.activeInHierarchy + ", cc.enabled=" + characterController.enabled +
            ", pc.enabled=" + playerController.enabled + ", dt=" + Time.deltaTime +
            ", timeScale=" + Time.timeScale + ", position=" + playerRoot.transform.position +
            ", cc.velocity=" + characterController.velocity + ", minMove=" + characterController.minMoveDistance);
        playerRoot.transform.position = new Vector3(0f, 0f, 0f);
        Physics.SyncTransforms();

        float before = playerRoot.transform.position.z;
        float deltaTime = Time.deltaTime;
        Invoke(playerController, "ApplyMovement");
        float speedThisStep = (playerRoot.transform.position.z - before) / deltaTime;

        Assert.That(speedThisStep, Is.GreaterThan(10.5f),
            "The slide boost must be included before CharacterController.Move on the first sliding frame. " +
            "before=" + before + ", after=" + playerRoot.transform.position.z + ", dt=" + deltaTime +
            ", timeScale=" + Time.timeScale + ", controller=" + playerController.enabled +
            ", characterController=" + characterController.enabled + ", runSpeed=" + GetField<float>(playerController, "runSpeed"));
    }

    [UnityTest]
    public IEnumerator CameraTarget_StaysBelowCorridorCeilingDuringInversion()
    {
        ActivateInversion();

        cameraTargetObject = new GameObject("MovementTestCameraTarget");
        cameraTargetObject.SetActive(false);
        var targetType = Type.GetType("CameraTarget, Assembly-CSharp", true);
        var target = cameraTargetObject.AddComponent(targetType);
        SetField(target, "cipherTransform", playerRoot.transform);
        SetField(target, "minY", 0.5f);
        SetField(target, "maxY", 1.4f);
        SetFieldIfPresent(target, "invertedMinY", 0.8f);
        SetFieldIfPresent(target, "invertedMaxY", 1.8f);
        SetField(target, "yFollowSpeed", 1000f);
        SetField(target, "xFollowSpeed", 1000f);
        cameraTargetObject.SetActive(true);
        yield return null;

        playerRoot.transform.position = new Vector3(0f, 10f, 0f);
        Invoke(target, "LateUpdate");

        Assert.That(cameraTargetObject.transform.position.y, Is.InRange(0.8f, 1.8f),
            "The inverted target must use its own corridor-safe bounds, not a blanket upward offset.");
        Assert.That(cameraTargetObject.transform.position.y + 1.6f, Is.LessThan(3.65f),
            "The target plus the 1.6 m follow offset must remain below the ceiling camera limit.");
    }

    private IEnumerator ReachInvertedCeiling()
    {
        for (var i = 0; i < 100 && !(bool)GetProperty(playerController, "IsGrounded"); i++)
        {
            Invoke(playerController, "ApplyMovement");
            yield return new WaitForSeconds(0.01f);
        }

        Assert.That(GetProperty(playerController, "IsGrounded"), Is.True,
            "CharacterController.Move collision flags should recognize ceiling contact as inverted support. " +
            "y=" + playerRoot.transform.position.y + ", velocity=" + GetField<float>(playerController, "verticalVelocity") +
            ", dt=" + Time.deltaTime + ", timeScale=" + Time.timeScale + ", flags=" + characterController.collisionFlags +
            ", characterController=" + characterController.enabled);
    }

    private void ActivateInversion()
    {
        inversionType.GetMethod("Activate", InstanceFlags).Invoke(gravityInversion, null);
        Assert.That(GetProperty(gravityInversion, "IsInverted"), Is.True);
    }

    private static object Invoke(Component component, string methodName)
    {
        var method = component.GetType().GetMethod(methodName, InstanceFlags);
        Assert.That(method, Is.Not.Null, "Expected method " + methodName);
        return method.Invoke(component, null);
    }

    private static object GetProperty(Component component, string propertyName)
    {
        var property = component.GetType().GetProperty(propertyName, InstanceFlags);
        Assert.That(property, Is.Not.Null, "Expected property " + propertyName);
        return property.GetValue(component);
    }

    private static T GetField<T>(Component component, string name)
    {
        var field = component.GetType().GetField(name, InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected field " + name);
        return (T)field.GetValue(component);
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
