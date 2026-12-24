using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PoolResetTests
{
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly Dictionary<string, object> singletons = new Dictionary<string, object>();
    private float previousTimeScale;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousTimeScale = Time.timeScale;
        Time.timeScale = 5f;
        ClearSingleton("CollectibleManager");
        ClearSingleton("AudioManager");
        ClearSingleton("SkillTree");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (GameObject go in objects)
            if (go != null) UnityEngine.Object.Destroy(go);
        objects.Clear();
        yield return null;
        RestoreSingleton("CollectibleManager");
        RestoreSingleton("AudioManager");
        RestoreSingleton("SkillTree");
        Time.timeScale = previousTimeScale;
    }

    [UnityTest]
    public IEnumerator CollectedPickup_ReappearsOnLaterSpawn()
    {
        GameObject segment = NewObject("PoolTestSegment");
        GameObject pickup = NewChild(segment, "Pickup");
        SphereCollider trigger = pickup.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        Component collectible = pickup.AddComponent(GameType("Collectible"));
        pickup.transform.position = new Vector3(5f, 2f, 7f);
        pickup.SetActive(false);

        InvokePool(collectible, pickup, true);

        Assert.That(pickup.activeSelf, Is.True);
        Assert.That(GetField<Vector3>(collectible, "startPos"), Is.EqualTo(new Vector3(5f, 2f, 7f)));
        yield return null;
    }

    [UnityTest]
    public IEnumerator RecycledLaser_RestartsTiming()
    {
        GameObject laserObject = NewObject("PoolTestLaser");
        LineRenderer line = laserObject.AddComponent<LineRenderer>();
        line.positionCount = 2;
        BoxCollider box = laserObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        Type laserType = GameType("LaserGridController");
        Component laser = laserObject.AddComponent(laserType);
        SetField(laser, "onDuration", 0.05f);
        SetField(laser, "offDuration", 0.05f);
        SetField(laser, "startOffset", 0f);
        InvokePrivate(laser, "Awake");
        yield return null;

        InvokePool(laser, laserObject, true);
        yield return new WaitForSeconds(0.12f);
        bool beamWasOn = (bool)GetField<bool>(laser, "isOn");

        InvokePool(laser, laserObject, false);
        InvokePool(laser, laserObject, true);
        yield return new WaitForSeconds(0.12f);

        Assert.That(beamWasOn, Is.True);
        Assert.That((bool)GetField<bool>(laser, "isOn"), Is.True, "A recycled laser must restart its timing routine.");
        Assert.That(line.enabled, Is.True);
    }

    [UnityTest]
    public IEnumerator TriggeredTerminal_CanTriggerOnLaterSpawn()
    {
        GameObject terminalObject = NewObject("PoolTestTerminal");
        Component terminal = terminalObject.AddComponent(GameType("TerminalTrigger"));
        SetField(terminal, "triggered", true);

        InvokePool(terminal, terminalObject, true);
        yield return null;

        Assert.That(GetField<bool>(terminal, "triggered"), Is.False);
    }

    [UnityTest]
    public IEnumerator DisabledObstacle_ReturnsWithAuthoredState()
    {
        GameObject droneObject = NewObject("PoolTestDrone");
        Component drone = droneObject.AddComponent(GameType("DronePatrol"));
        SetField(drone, "isDisabled", true);
        SetField(drone, "damageTimer", 5f);

        InvokePool(drone, droneObject, true);
        yield return null;

        Assert.That(GetField<bool>(drone, "isDisabled"), Is.False);
        Assert.That(GetField<float>(drone, "damageTimer"), Is.EqualTo(0f));
    }

    [UnityTest]
    public IEnumerator ExfilOverlay_ActivatesOnCheckpoint()
    {
        GameObject overlay = NewObject("PoolTestExfilOverlay");
        overlay.SetActive(false);
        GameObject checkpointObject = NewObject("PoolTestExfilCheckpoint");
        Component checkpoint = checkpointObject.AddComponent(GameType("ExfilCheckpoint"));
        SetField(checkpoint, "exfilOverlayPanel", overlay);
        SetField(checkpoint, "triggered", false);

        GameObject player = NewObject("PoolTestPlayer");
        player.tag = "Player";
        player.AddComponent<CharacterController>();
        yield return null;
        Component trigger = checkpointObject.AddComponent<BoxCollider>();
        checkpoint.GetType().GetMethod("OnTriggerEnter", InstanceFlags).Invoke(checkpoint, new object[] { player.GetComponent<Collider>() });

        Assert.That(overlay.activeSelf, Is.True);
    }

    [UnityTest]
    public IEnumerator HitFlash_ReusesMaterialsAcrossHits()
    {
        GameObject player = NewObject("PoolTestHitFlashPlayer");
        GameObject meshObject = NewChild(player, "Mesh");
        MeshRenderer renderer = meshObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(Shader.Find("Standard"));
        Component hitFlash = player.AddComponent(GameType("HitFlash"));
        SetField(hitFlash, "flashDuration", 10f);
        InvokePrivate(hitFlash, "Start");
        yield return null;

        hitFlash.GetType().GetMethod("Flash", InstanceFlags).Invoke(hitFlash, null);
        Material firstFlashMaterial = renderer.materials[0];
        object firstCache = ((System.Collections.IList)GetField<object>(hitFlash, "flashMats"))[0];
        InvokePrivate(hitFlash, "OnPoolRelease");

        hitFlash.GetType().GetMethod("Flash", InstanceFlags).Invoke(hitFlash, null);
        Material secondFlashMaterial = renderer.materials[0];
        object secondCache = ((System.Collections.IList)GetField<object>(hitFlash, "flashMats"))[0];
        InvokePrivate(hitFlash, "OnPoolRelease");

        Assert.That(secondCache, Is.SameAs(firstCache), "HitFlash cache array must be reused (ids " +
            firstFlashMaterial.GetInstanceID() + " vs " + secondFlashMaterial.GetInstanceID() + ").");
    }

    [UnityTest]
    public IEnumerator NewRunMusicPitchStartsAtBaseline()
    {
        GameObject audioObject = NewObject("PoolTestAudio");
        Component audio = audioObject.AddComponent(GameType("AudioManager"));
        ((Behaviour)audio).enabled = false;
        InvokePrivate(audio, "Start");
        AudioSource music = GetField<AudioSource>(audio, "musicSource");
        music.pitch = 1.4f;
        SetField(audio, "musicVolume", 0.33f);

        audio.GetType().GetMethod("ResetRunAudio", InstanceFlags).Invoke(audio, null);
        yield return null;

        Assert.That(music.pitch, Is.EqualTo(1f));
        Assert.That(GetField<float>(audio, "musicVolume"), Is.EqualTo(0.33f));
    }

    [Test]
    public void PlayerPrefab_HasSingleHealthComponent()
    {
#if UNITY_EDITOR
        GameObject prefab = null;
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("PF_CIPHER2 t:Prefab"))
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            break;
        }

        Assert.That(prefab, Is.Not.Null, "PF_CIPHER2 prefab must exist for the health-component check.");
        int directHealthComponents = prefab.GetComponents(GameType("PlayerHealth")).Length;
        Assert.That(directHealthComponents, Is.EqualTo(1));
#else
        Assert.Ignore("Prefab asset inspection requires the Editor.");
#endif
    }

    private GameObject NewObject(string name)
    {
        var go = new GameObject(name);
        objects.Add(go);
        return go;
    }

    private GameObject NewChild(GameObject parent, string name)
    {
        var go = new GameObject(name);
        objects.Add(go);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    private static void InvokePool(Component component, GameObject go, bool get)
    {
        Type contract = GameType("IPoolResettable");
        MethodInfo method = contract.GetMethod(get ? "OnPoolGet" : "OnPoolRelease");
        method.Invoke(component, null);
        if (get) go.SetActive(true);
    }

    private static object InvokePrivate(Component component, string methodName)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, InstanceFlags);
        Assert.That(method, Is.Not.Null, "Expected method " + methodName);
        return method.Invoke(component, null);
    }

    private static T GetField<T>(object component, string fieldName)
    {
        FieldInfo field = component.GetType().GetField(fieldName, InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected field " + fieldName);
        return (T)field.GetValue(component);
    }

    private static void SetField(object component, string fieldName, object value)
    {
        FieldInfo field = component.GetType().GetField(fieldName, InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected field " + fieldName);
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
