using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class ReviewFixTests
{
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly Dictionary<string, object> singletons = new Dictionary<string, object>();
    private float previousTimeScale;
    private float previousFixedDelta;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousTimeScale = Time.timeScale;
        previousFixedDelta = Time.fixedDeltaTime;
        Time.timeScale = 5f;
        Time.fixedDeltaTime = 0.02f;
        foreach (string name in new[] { "TimeScaleManager", "SentinelEncounterController", "SegmentSpawner", "GadgetManager" })
            ClearSingleton(name);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (GameObject go in objects)
            if (go != null) UnityEngine.Object.Destroy(go);
        objects.Clear();
        yield return null;
        foreach (string name in new[] { "TimeScaleManager", "SentinelEncounterController", "SegmentSpawner", "GadgetManager" })
            RestoreSingleton(name);
        Time.timeScale = previousTimeScale;
        Time.fixedDeltaTime = previousFixedDelta;
    }

    [UnityTest]
    public IEnumerator PooledLaserToggle_RestartsTiming()
    {
        GameObject laserObject = NewObject("ReviewLaserToggle");
        LineRenderer line = laserObject.AddComponent<LineRenderer>();
        BoxCollider box = laserObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        Component laser = laserObject.AddComponent(GameType("LaserToggle"));
        SetField(laser, "laserBeam", line);
        SetField(laser, "laserCollider", box);
        SetField(laser, "onDuration", 0.05f);
        SetField(laser, "offDuration", 0.05f);
        yield return new WaitForSeconds(0.3f);

        laserObject.SetActive(false);
        yield return null;
        Type poolType = GameType("IPoolResettable");
        Assert.That(poolType.IsAssignableFrom(laser.GetType()), Is.True, "LaserToggle must implement IPoolResettable.");
        poolType.GetMethod("OnPoolGet").Invoke(laser, null);
        laserObject.SetActive(true);
        yield return new WaitForSeconds(0.35f);

        Assert.That(line.enabled, Is.True, "A recycled LaserToggle must resume toggling instead of freezing.");
    }

    [Test]
    public void EncounterAbort_RestoresIdleState()
    {
        Component controller = CreateComponent("SentinelEncounterController", "ReviewEncounter");
        controller.GetType().GetMethod("BeginEncounter").Invoke(controller, null);
        Assert.That(controller.GetType().GetProperty("IsEncounterActive").GetValue(controller), Is.EqualTo(true));

        MethodInfo abort = controller.GetType().GetMethod("AbortEncounter");
        Assert.That(abort, Is.Not.Null, "Encounter must have an abort path for death/disable.");
        abort.Invoke(controller, null);

        Assert.That(controller.GetType().GetProperty("IsEncounterActive").GetValue(controller), Is.EqualTo(false));
        Assert.That(controller.GetType().GetProperty("Phase").GetValue(controller).ToString(), Is.EqualTo("Idle"));
    }

    [Test]
    public void CounterWindowTimeout_ReturnsToTelegraph()
    {
        Component controller = CreateComponent("SentinelEncounterController", "ReviewEncounter");
        controller.GetType().GetMethod("BeginEncounter").Invoke(controller, null);
        float telegraph = (float)controller.GetType().GetProperty("TelegraphDuration").GetValue(controller);
        controller.GetType().GetMethod("AdvanceTime").Invoke(controller, new object[] { telegraph + 0.01f });
        Assert.That(controller.GetType().GetProperty("Phase").GetValue(controller).ToString(), Is.EqualTo("CounterWindow"));

        controller.GetType().GetMethod("AdvanceTime").Invoke(controller, new object[] { 10f });

        Assert.That(controller.GetType().GetProperty("Phase").GetValue(controller).ToString(), Is.EqualTo("Telegraph"),
            "A missed counter window must retry the telegraph instead of soft-locking the encounter.");
    }

    [UnityTest]
    public IEnumerator TimeScaleManagerDestroy_RestoresBaseline()
    {
        GameObject go = NewObject("ReviewTimeScaleManager");
        Component manager = go.AddComponent(GameType("TimeScaleManager"));
        yield return null;
        Enum pause = (Enum)Enum.Parse(GameType("TimeScaleChannel"), "Pause");
        manager.GetType().GetMethod("Request").Invoke(manager, new object[] { pause, 0f });
        Assert.That(Time.timeScale, Is.EqualTo(0f));

        UnityEngine.Object.Destroy(go);
        yield return null;

        Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f));
        Assert.That(Time.fixedDeltaTime, Is.EqualTo(0.02f).Within(0.0001f));
    }

    [Test]
    public void GadgetActivate_WithNullGadgetData_DoesNotThrow()
    {
        Component gadgets = CreateComponent("GadgetManager", "ReviewGadgetManager");
        ((Behaviour)gadgets).enabled = false;
        gadgets.GetType().GetMethod("Start", InstanceFlags).Invoke(gadgets, null);
        // gadgetData stays null; cooldown arrays are initialised by Start.
        Assert.DoesNotThrow(() =>
            gadgets.GetType().GetMethod("Activate", InstanceFlags).Invoke(gadgets, new object[] { 0 }));
    }

    private Component CreateComponent(string typeName, string objectName) => NewObject(objectName).AddComponent(GameType(typeName));

    private GameObject NewObject(string name)
    {
        var go = new GameObject(name);
        objects.Add(go);
        return go;
    }

    private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected field " + name);
        field.SetValue(target, value);
    }

    private void ClearSingleton(string typeName)
    {
        Type type = GameType(typeName);
        FieldInfo field = type.GetField("<Instance>k__BackingField", StaticFlags);
        if (field == null) return;
        singletons[typeName] = field.GetValue(null);
        field.SetValue(null, null);
    }

    private void RestoreSingleton(string typeName)
    {
        if (!singletons.TryGetValue(typeName, out object value)) return;
        Type type = GameType(typeName);
        FieldInfo field = type.GetField("<Instance>k__BackingField", StaticFlags);
        if (field != null) field.SetValue(null, value);
    }
}
