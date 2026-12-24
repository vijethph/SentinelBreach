using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class TrackATests
{
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly List<ScriptableObject> assets = new List<ScriptableObject>();
    private readonly Dictionary<string, object> singletons = new Dictionary<string, object>();
    private float previousTimeScale;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousTimeScale = Time.timeScale;
        Time.timeScale = 5f;
        ClearSingleton("NarrativeState");
        ClearSingleton("RunFeedbackManager");
        ClearSingleton("SentinelEncounterController");
        ClearSingleton("SentinelManager");
        ClearSingleton("CollectibleManager");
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
        foreach (string name in new[] { "NarrativeState", "RunFeedbackManager", "SentinelEncounterController", "SentinelManager", "CollectibleManager" })
            RestoreSingleton(name);
        Time.timeScale = previousTimeScale;
    }

    [Test]
    public void SameSeed_ProducesSameSequence()
    {
        object first = MakeDirector(1234);
        object second = MakeDirector(1234);
        var firstRun = new List<string>();
        var secondRun = new List<string>();
        for (int i = 0; i < 100; i++)
        {
            firstRun.Add(NameOf(Next(first, 500f, 2)));
            secondRun.Add(NameOf(Next(second, 500f, 2)));
        }
        Assert.That(secondRun, Is.EqualTo(firstRun));
    }

    [Test]
    public void NoUnfairImmediateRepeat()
    {
        object director = MakeDirector(77);
        string previous = null;
        for (int i = 0; i < 100; i++)
        {
            string current = NameOf(Next(director, 500f, 2));
            Assert.That(current, Is.Not.EqualTo(previous), "Director must not repeat the same segment back-to-back when alternatives exist.");
            previous = current;
        }
    }

    [Test]
    public void EveryHazardSequenceHasRecoveryWindow()
    {
        object director = MakeDirector(99);
        int hazardStreak = 0;
        for (int i = 0; i < 200; i++)
        {
            object config = Next(director, 500f, 3);
            bool isRecovery = GetField<bool>(config, "isRecoverySegment");
            bool isHazard = GetField<bool>(config, "isHazardSegment");
            if (isHazard)
            {
                hazardStreak++;
                Assert.That(hazardStreak, Is.LessThanOrEqualTo(3),
                    "After three hazard segments the director must insert a recovery segment.");
            }
            else if (isRecovery)
            {
                hazardStreak = 0;
            }
        }
    }

    [UnityTest]
    public IEnumerator EncounterStartsAtGuaranteedMilestone()
    {
        Component controller = CreateComponent("SentinelEncounterController", "TestEncounter");
        yield return null;

        float nextDistance = (float)controller.GetType().GetProperty("NextEncounterDistance").GetValue(controller);
        Assert.That(nextDistance, Is.InRange(400f, 600f));

        controller.GetType().GetMethod("BeginEncounter").Invoke(controller, null);
        Assert.That(controller.GetType().GetProperty("IsEncounterActive").GetValue(controller), Is.EqualTo(true));
    }

    [Test]
    public void EveryAttackHasMinimumTelegraph()
    {
        Component controller = CreateComponent("SentinelEncounterController", "TestEncounter");
        controller.GetType().GetMethod("BeginEncounter").Invoke(controller, null);
        float telegraph = (float)controller.GetType().GetProperty("TelegraphDuration").GetValue(controller);
        Assert.That(telegraph, Is.GreaterThanOrEqualTo(0.8f));

        object result = controller.GetType().GetMethod("TryCounter").Invoke(controller, new object[] { "emp" });
        Assert.That((bool)result, Is.False, "EMP cannot counter before the telegraph window has elapsed.");

        controller.GetType().GetMethod("AdvanceTime").Invoke(controller, new object[] { telegraph + 0.01f });
        Assert.That(controller.GetType().GetProperty("Phase").GetValue(controller).ToString(), Is.EqualTo("CounterWindow"));
    }

    [Test]
    public void EmpOpensCounterWindow()
    {
        Component controller = CreateComponent("SentinelEncounterController", "TestEncounter");
        controller.GetType().GetMethod("BeginEncounter").Invoke(controller, null);
        float telegraph = (float)controller.GetType().GetProperty("TelegraphDuration").GetValue(controller);
        controller.GetType().GetMethod("AdvanceTime").Invoke(controller, new object[] { telegraph + 0.01f });

        bool opened = (bool)controller.GetType().GetMethod("TryCounter").Invoke(controller, new object[] { "emp" });

        Assert.That(opened, Is.True);
        Assert.That((int)controller.GetType().GetProperty("CyclesCompleted").GetValue(controller), Is.EqualTo(1));
    }

    [Test]
    public void EncounterEndRestoresNormalSpawning()
    {
        Component controller = CreateComponent("SentinelEncounterController", "TestEncounter");
        var sentinel = NewObject("TestSentinelManager").AddComponent(GameType("SentinelManager"));
        SetField(sentinel, "currentTier", 1);
        controller.GetType().GetMethod("BeginEncounter").Invoke(controller, null);

        for (int cycle = 0; cycle < 3; cycle++)
        {
            float telegraph = (float)controller.GetType().GetProperty("TelegraphDuration").GetValue(controller);
            controller.GetType().GetMethod("AdvanceTime").Invoke(controller, new object[] { telegraph + 0.01f });
            bool opened = (bool)controller.GetType().GetMethod("TryCounter").Invoke(controller, new object[] { cycle == 1 ? "timeslow" : "emp" });
            Assert.That(opened, Is.True);
        }

        Assert.That(controller.GetType().GetProperty("IsEncounterActive").GetValue(controller), Is.EqualTo(false));
        Assert.That(controller.GetType().GetProperty("Phase").GetValue(controller).ToString(), Is.EqualTo("Idle"));
        Assert.That(GetField<int>(sentinel, "currentTier"), Is.EqualTo(2), "Completing the encounter escalates the endless run.");
        float next = (float)controller.GetType().GetProperty("NextEncounterDistance").GetValue(controller);
        Assert.That(next, Is.GreaterThan(600f));
    }

    [UnityTest]
    public IEnumerator PickupFeedback_ReturnsScaleBaseline()
    {
        Component feedback = CreateComponent("RunFeedbackManager", "TestFeedback");
        GameObject target = NewObject("FeedbackTarget");
        target.transform.localScale = new Vector3(2f, 3f, 4f);
        yield return null;

        feedback.GetType().GetMethod("PlayPickupPop").Invoke(feedback, new object[] { target.transform });
        yield return new WaitForSecondsRealtime(0.6f);

        Assert.That(target.transform.localScale, Is.EqualTo(new Vector3(2f, 3f, 4f)));
    }

    [UnityTest]
    public IEnumerator MilestoneFeedback_DoesNotBlockInput()
    {
        Component feedback = CreateComponent("RunFeedbackManager", "TestFeedback");
        yield return null;
        float before = Time.timeScale;

        feedback.GetType().GetMethod("ShowMilestone").Invoke(feedback, new object[] { "SENTINEL SURGE" });

        Assert.That(Time.timeScale, Is.EqualTo(before));
        Assert.That(GetProperty(feedback, "IsMilestoneVisible"), Is.True);

        yield return new WaitForSecondsRealtime(2f);
        Assert.That(GetProperty(feedback, "IsMilestoneVisible"), Is.False);
        Assert.That(Time.timeScale, Is.EqualTo(before));
    }

    [Test]
    public void VolumeSliderMapping_IsSquaredDecibels()
    {
        Type audioType = GameType("AudioManager");
        MethodInfo method = audioType.GetMethod("SliderToDb", StaticFlags);
        Assert.That(method, Is.Not.Null);
        Assert.That((float)method.Invoke(null, new object[] { 1f }), Is.EqualTo(0f).Within(0.001f));
        Assert.That((float)method.Invoke(null, new object[] { 0.5f }), Is.EqualTo(-12.0412f).Within(0.01f));
        Assert.That((float)method.Invoke(null, new object[] { 0f }), Is.EqualTo(-80f).Within(0.001f));
    }

    private object MakeDirector(int seed)
    {
        Type configType = GameType("SegmentConfig");
        var configs = new List<object>();
        configs.Add(MakeConfig("HazardA", isHazard: true));
        configs.Add(MakeConfig("HazardB", isHazard: true));
        configs.Add(MakeConfig("HazardC", isHazard: true));
        configs.Add(MakeConfig("RecoveryOpen", isRecovery: true));
        Array array = Array.CreateInstance(configType, configs.Count);
        for (int i = 0; i < configs.Count; i++) array.SetValue(configs[i], i);

        Type directorType = GameType("SegmentDirector");
        return Activator.CreateInstance(directorType, array, seed);
    }

    private ScriptableObject MakeConfig(string configName, bool isHazard = false, bool isRecovery = false)
    {
        GameObject prefab = NewObject(configName + "Prefab");
        prefab.SetActive(false);
        var config = ScriptableObject.CreateInstance(GameType("SegmentConfig"));
        assets.Add(config);
        config.name = configName;
        SetField(config, "segmentPrefab", prefab);
        SetField(config, "spawnWeight", 50);
        SetField(config, "minDistance", 0f);
        SetField(config, "minSentinelTier", 1);
        SetField(config, "isHazardSegment", isHazard);
        SetField(config, "isRecoverySegment", isRecovery);
        return config;
    }

    private static object Next(object director, float distance, int tier) =>
        director.GetType().GetMethod("NextSegment").Invoke(director, new object[] { distance, tier });

    private static string NameOf(object config) => ((UnityEngine.Object)config).name;

    private Component CreateComponent(string typeName, string objectName) => NewObject(objectName).AddComponent(GameType(typeName));

    private GameObject NewObject(string name)
    {
        var go = new GameObject(name);
        objects.Add(go);
        return go;
    }

    private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    private static object GetProperty(Component component, string name) =>
        component.GetType().GetProperty(name, InstanceFlags).GetValue(component);

    private static T GetField<T>(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected field " + name);
        return (T)field.GetValue(target);
    }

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
