using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class TimeScaleAndInputTests
{
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly List<ScriptableObject> assets = new List<ScriptableObject>();
    private readonly Dictionary<string, object> singletons = new Dictionary<string, object>();
    private float previousTimeScale;
    private float previousFixedDelta;
    private Component timeScaleManager;
    private Type timeScaleType;
    private Type channelType;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousTimeScale = Time.timeScale;
        previousFixedDelta = Time.fixedDeltaTime;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        ClearSingleton("TimeScaleManager");
        ClearSingleton("PauseManager");
        ClearSingleton("NarrativeChoiceUI");
        ClearSingleton("NarrativeState");
        ClearSingleton("GadgetManager");
        ClearSingleton("GadgetUI");

        timeScaleType = GameType("TimeScaleManager");
        channelType = GameType("TimeScaleChannel");
        GameObject go = NewObject("TestTimeScaleManager");
        timeScaleManager = go.AddComponent(timeScaleType);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (GameObject go in objects)
            if (go != null) UnityEngine.Object.Destroy(go);
        objects.Clear();
        foreach (ScriptableObject asset in assets)
            if (asset != null) UnityEngine.Object.Destroy(asset);
        assets.Clear();
        yield return null;
        foreach (string name in new[] { "TimeScaleManager", "PauseManager", "NarrativeChoiceUI", "NarrativeState", "GadgetManager", "GadgetUI" })
            RestoreSingleton(name);
        Time.timeScale = previousTimeScale;
        Time.fixedDeltaTime = previousFixedDelta;
    }

    [Test]
    public void ResumeDuringTimeSlow_KeepsTimeSlow()
    {
        Request("TimeSlow", 0.3f);
        Request("Pause", 0f);
        Release("Pause");
        Assert.That(Time.timeScale, Is.EqualTo(0.3f).Within(0.001f));
    }

    [Test]
    public void TimeSlowEndingDuringPause_DoesNotUnpause()
    {
        Request("TimeSlow", 0.3f);
        Request("Pause", 0f);
        Release("TimeSlow");
        Assert.That(Time.timeScale, Is.EqualTo(0f));
        Release("Pause");
        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }

    [Test]
    public void ExfilEndingDuringTerminalChoice_KeepsTerminalScale()
    {
        Request("Terminal", 0.35f);
        Request("Exfil", 0.5f);
        Assert.That(Time.timeScale, Is.EqualTo(0.35f).Within(0.001f));
        Release("Exfil");
        Assert.That(Time.timeScale, Is.EqualTo(0.35f).Within(0.001f));
    }

    [Test]
    public void ReleaseLastRequest_RestoresBaseFixedDeltaTime()
    {
        Request("HitStop", 0.05f);
        Assert.That(Time.fixedDeltaTime, Is.EqualTo(0.001f).Within(0.0001f));
        Release("HitStop");
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        Assert.That(Time.fixedDeltaTime, Is.EqualTo(0.02f).Within(0.0001f));
    }

    [UnityTest]
    public IEnumerator TerminalDoesNotPauseRun()
    {
        Component ui = CreateComponent("NarrativeChoiceUI", "TestNarrativeChoiceUI");
        GameObject panel = NewObject("TestChoicePanel");
        SetField(ui, "choicePanel", panel);
        SetField(ui, "autoChoiceTimeout", 10f);
        yield return null;

        ui.GetType().GetMethod("ShowChoice", InstanceFlags).Invoke(ui, null);

        Assert.That(panel.activeSelf, Is.True);
        Assert.That(Time.timeScale, Is.GreaterThan(0f));
        Assert.That(Time.timeScale, Is.EqualTo(0.35f).Within(0.001f));
        Assert.That(GetProperty(ui, "IsChoiceActive"), Is.True);
    }

    [UnityTest]
    public IEnumerator TerminalTimeoutHasNoFreeReward()
    {
        Component state = CreateComponent("NarrativeState", "TestNarrativeState");
        Component ui = CreateComponent("NarrativeChoiceUI", "TestNarrativeChoiceUI");
        GameObject panel = NewObject("TestChoicePanel");
        SetField(ui, "choicePanel", panel);
        SetField(ui, "autoChoiceTimeout", 0.05f);
        yield return null;

        ui.GetType().GetMethod("ShowChoice", InstanceFlags).Invoke(ui, null);
        yield return new WaitForSecondsRealtime(0.35f);

        Assert.That(panel.activeSelf, Is.False);
        Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f));
        Assert.That(GetProperty(state, "CurrentRoute").ToString(), Is.EqualTo("None"),
            "A timed-out terminal prompt must grant no free Stealth reward.");
        Assert.That(GetProperty(state, "ChoiceCount"), Is.EqualTo(0));
    }

    [Test]
    public void GameplayGadgetBlockedWhilePaused()
    {
        Component pause = CreateComponent("PauseManager", "TestPauseManager");
        SetAutoProperty(pause, "IsPaused", true);

        Component gadgets = CreateComponent("GadgetManager", "TestGadgetManager");
        var dash = ScriptableObject.CreateInstance(GameType("GadgetData"));
        assets.Add(dash);
        SetField(dash, "gadgetId", "dash");
        SetField(dash, "baseCooldown", 1f);
        SetField(dash, "force", 5f);
        SetField(dash, "duration", 1f);
        Array data = Array.CreateInstance(GameType("GadgetData"), 1);
        data.SetValue(dash, 0);
        SetField(gadgets, "gadgetData", data);
        InvokePrivate(gadgets, "Start");

        gadgets.GetType().GetMethod("Activate", InstanceFlags).Invoke(gadgets, new object[] { 0 });

        object used = gadgets.GetType().GetProperty("TotalGadgetsUsed", InstanceFlags).GetValue(gadgets);
        Assert.That((int)used, Is.EqualTo(0));
    }

    [UnityTest]
    public IEnumerator AndroidSlotsUpdateIndependently()
    {
        Component gadgets = CreateComponent("GadgetManager", "TestGadgetManager");
        Type slotUiType = GameType("GadgetUI").GetNestedType("GadgetSlotUI", BindingFlags.Public | BindingFlags.NonPublic);
        object[] desktop = MakeSlots(slotUiType, "Desktop");
        object[] android = MakeSlots(slotUiType, "Android");

        Component ui = CreateComponent("GadgetUI", "TestGadgetUI");
        SetField(ui, "slots", ToArray(slotUiType, desktop));
        SetField(ui, "androidSlots", ToArray(slotUiType, android));
        yield return null;

        // GadgetManager.Start has run by now and reset its arrays; set fixture state after Start.
        SetField(gadgets, "unlockedSlots", 3);
        SetField(gadgets, "cooldownTimers", new[] { 0.5f, 0f, 0f });
        SetField(gadgets, "onCooldown", new[] { true, false, false });
        SetField(gadgets, "gadgetData", Array.CreateInstance(GameType("GadgetData"), 3));

        InvokePrivate(ui, "Update");

        Image androidOverlay = GetPublicField<Image>(android[0], "cooldownOverlay");
        Image desktopOverlay = GetPublicField<Image>(desktop[0], "cooldownOverlay");
        Assert.That(androidOverlay.fillAmount, Is.GreaterThan(0f), "Android slot 0 must show its own cooldown fill.");
        Assert.That(desktopOverlay.fillAmount, Is.GreaterThan(0f));
    }

    [Test]
    public void SwipeDoesNotAlsoTap()
    {
        Component handler = CreateComponent("AndroidInputHandler", "TestAndroidInput");
        SetField(handler, "swipeThreshold", 50f);
        SetField(handler, "maxSwipeTime", 0.4f);
        MethodInfo classify = handler.GetType().GetMethod("ClassifyTouch", InstanceFlags);
        Assert.That(classify, Is.Not.Null, "Touch classification must be a single decision point (swipe XOR tap).");

        string swipe = (string)classify.Invoke(handler, new object[] { new Vector2(120f, 0f), 0.1f });
        string tap = (string)classify.Invoke(handler, new object[] { new Vector2(5f, 0f), 0.1f });
        string drag = (string)classify.Invoke(handler, new object[] { new Vector2(120f, 0f), 1f });

        Assert.That(swipe, Is.EqualTo("swipe"));
        Assert.That(tap, Is.EqualTo("tap"));
        Assert.That(drag, Is.EqualTo("none"));
    }

    [Test]
    public void UiHitTestUsesTouchFingerId()
    {
        Component handler = CreateComponent("AndroidInputHandler", "TestAndroidInput");
        MethodInfo method = handler.GetType().GetMethod("IsPointerOverUI", InstanceFlags, null, new[] { typeof(Vector2), typeof(int) }, null);
        Assert.That(method, Is.Not.Null, "UI hit-testing must accept the touch fingerId instead of a hardcoded pointer id.");
        object result = method.Invoke(handler, new object[] { new Vector2(10f, 10f), 12345 });
        Assert.That((bool)result, Is.False);
    }

    private object[] MakeSlots(Type slotType, string prefix)
    {
        var slots = new object[3];
        for (int i = 0; i < slots.Length; i++)
        {
            object slot = Activator.CreateInstance(slotType);
            GameObject root = NewObject(prefix + "Slot" + i);
            GameObject iconGo = new GameObject("Icon");
            objects.Add(iconGo);
            iconGo.transform.SetParent(root.transform, false);
            Image icon = iconGo.AddComponent<Image>();
            GameObject overlayGo = new GameObject("Overlay");
            objects.Add(overlayGo);
            overlayGo.transform.SetParent(root.transform, false);
            Image overlay = overlayGo.AddComponent<Image>();
            overlay.type = Image.Type.Filled;
            SetPublicField(slot, "slotRoot", root);
            SetPublicField(slot, "iconBG", icon);
            SetPublicField(slot, "cooldownOverlay", overlay);
            slots[i] = slot;
        }
        return slots;
    }

    private static Array ToArray(Type elementType, object[] items)
    {
        Array array = Array.CreateInstance(elementType, items.Length);
        for (int i = 0; i < items.Length; i++) array.SetValue(items[i], i);
        return array;
    }

    private void Request(string channel, float scale) =>
        timeScaleType.GetMethod("Request").Invoke(timeScaleManager, new object[] { Enum.Parse(channelType, channel), scale });

    private void Release(string channel) =>
        timeScaleType.GetMethod("Release").Invoke(timeScaleManager, new object[] { Enum.Parse(channelType, channel) });

    private Component CreateComponent(string typeName, string objectName) => NewObject(objectName).AddComponent(GameType(typeName));

    private GameObject NewObject(string name)
    {
        var go = new GameObject(name);
        objects.Add(go);
        return go;
    }

    private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    private static object InvokePrivate(Component component, string methodName)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, InstanceFlags);
        Assert.That(method, Is.Not.Null, "Expected method " + methodName);
        return method.Invoke(component, null);
    }

    private static object GetProperty(Component component, string name) =>
        component.GetType().GetProperty(name, InstanceFlags).GetValue(component);

    private static T GetPublicField<T>(object target, string name) =>
        (T)target.GetType().GetField(name).GetValue(target);

    private static void SetPublicField(object target, string name, object value) =>
        target.GetType().GetField(name).SetValue(target, value);

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected field " + name);
        field.SetValue(target, value);
    }

    private static void SetAutoProperty(Component component, string name, object value)
    {
        FieldInfo field = component.GetType().GetField("<" + name + ">k__BackingField", InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected auto-property " + name);
        field.SetValue(component, value);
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
