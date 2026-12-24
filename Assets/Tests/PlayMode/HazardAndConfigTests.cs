using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class HazardAndConfigTests
{
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly Dictionary<string, object> singletons = new Dictionary<string, object>();
    private float previousTimeScale;
    private int previousLevel;
    private bool hadLevel;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousTimeScale = Time.timeScale;
        Time.timeScale = 5f;
        hadLevel = PlayerPrefs.HasKey("CipherLevel");
        previousLevel = PlayerPrefs.GetInt("CipherLevel", 1);
        ClearSingleton("DifficultyManager");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (GameObject go in objects)
            if (go != null) UnityEngine.Object.Destroy(go);
        objects.Clear();
        yield return null;
        RestoreSingleton("DifficultyManager");
        if (hadLevel) PlayerPrefs.SetInt("CipherLevel", previousLevel);
        else PlayerPrefs.DeleteKey("CipherLevel");
        Time.timeScale = previousTimeScale;
    }

    [UnityTest]
    public IEnumerator DroneMotionPreservesPhaseFrequencyBobAndOrigin()
    {
        GameObject segment = NewObject("HazardTestSegment");
        segment.transform.position = new Vector3(10f, 0f, 0f);
        GameObject droneObject = NewChild(segment, "HazardTestDrone");
        droneObject.transform.localPosition = new Vector3(4f, 2f, 3f);
        Component drone = droneObject.AddComponent(GameType("DronePatrol"));
        SetField(drone, "amplitude", 1f);
        SetField(drone, "frequency", 1.5f);
        SetField(drone, "patrolSpeed", 1.2f);
        SetField(drone, "baseAmplitude", 1f);
        SetField(drone, "basePatrolSpeed", 1.2f);
        SetField(drone, "baseHeight", 2f);
        InvokePrivate(drone, "Start");
        yield return null;

        drone.GetType().GetMethod("Update", InstanceFlags).Invoke(drone, null);

        Vector3 local = droneObject.transform.localPosition;
        Assert.That(local.x, Is.InRange(3f, 5f), "Drone X must be origin-based, not overwritten by a second local-space assignment.");
        Assert.That(local.z, Is.EqualTo(3f).Within(0.001f));
        Assert.That(local.y, Is.InRange(1.7f, 2.3f), "Bob must move Y around the patrol height without discarding it.");
    }

    [UnityTest]
    public IEnumerator DronesOutsideRangeDoNotFire()
    {
        GameObject player = NewObject("HazardTestPlayer");
        player.tag = "Player";
        player.transform.position = new Vector3(100f, 0f, 100f);

        GameObject projectilePrefab = NewObject("HazardTestProjectilePrefab");
        projectilePrefab.AddComponent<SphereCollider>();
        projectilePrefab.AddComponent(GameType("DroneProjectile"));
        projectilePrefab.SetActive(false);

        GameObject droneObject = NewObject("HazardTestDrone");
        Component drone = droneObject.AddComponent(GameType("DronePatrol"));
        SetField(drone, "projectilePrefab", projectilePrefab);
        SetField(drone, "player", player.transform);
        SetField(drone, "attackRange", 12f);
        int before = UnityEngine.Object.FindObjectsOfType(GameType("DroneProjectile")).Length;

        drone.GetType().GetMethod("FireAtPlayer", InstanceFlags).Invoke(drone, null);
        yield return null;

        int after = UnityEngine.Object.FindObjectsOfType(GameType("DroneProjectile")).Length;
        Assert.That(after, Is.EqualTo(before), "A drone far from the player must not instantiate projectiles.");
    }

    [UnityTest]
    public IEnumerator TurretDoesNotFireBeforeAimAlignment()
    {
        GameObject player = NewObject("HazardTestPlayer");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 1f, 10f);
        Component health = player.AddComponent(GameType("PlayerHealth"));
        SetAutoProperty(health, "CurrentHP", 100);
        SetField(health, "maxHP", 100);

        GameObject turretObject = NewObject("HazardTestTurret");
        GameObject headObject = NewChild(turretObject, "Head");
        headObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // facing away from player
        GameObject muzzleObject = NewChild(headObject, "Muzzle");
        Component turret = turretObject.AddComponent(GameType("TurretController"));
        SetField(turret, "turretHead", headObject.transform);
        SetField(turret, "muzzle", muzzleObject.transform);
        SetField(turret, "player", player.transform);
        SetField(turret, "detectionRange", 20f);
        SetField(turret, "fireInterval", 1f);
        SetField(turret, "fireTimer", 0f);
        SetField(turret, "rotationSpeed", 0f); // head cannot swing into alignment this frame
        InvokePrivate(turret, "Start");
        yield return null;

        SetField(turret, "fireTimer", 0f);
        turret.GetType().GetMethod("Update", InstanceFlags).Invoke(turret, null);

        Assert.That(GetAutoProperty<int>(health, "CurrentHP"), Is.EqualTo(100),
            "Turret must wait for tracking alignment instead of firing along the player direction regardless of head aim.");
    }

    [Test]
    public void LaserLevelsProduceDistinctReadableHeights()
    {
        Component difficulty = NewObject("HazardTestDifficulty").AddComponent(GameType("DifficultyManager"));
        var heights = new HashSet<float>();
        foreach (int level in new[] { 1, 4, 6, 8, 10 })
        {
            PlayerPrefs.SetInt("CipherLevel", level);
            float height = (float)difficulty.GetType().GetProperty("LaserHeight").GetValue(difficulty);
            heights.Add(Mathf.Round(height * 100f) / 100f);
            Assert.That(height, Is.InRange(0.4f, 1.5f), $"Level {level} laser height must be a readable positive offset.");
        }
        Assert.That(heights.Count, Is.GreaterThanOrEqualTo(2));
    }

    [UnityTest]
    public IEnumerator FastProjectileCannotSkipThinTarget()
    {
        GameObject wall = NewObject("HazardTestWall");
        wall.transform.position = new Vector3(0f, 0f, 2f);
        wall.AddComponent<BoxCollider>().size = new Vector3(4f, 4f, 0.1f);

        GameObject projectileObject = NewObject("HazardTestProjectile");
        projectileObject.AddComponent<SphereCollider>().radius = 0.1f;
        Component projectile = projectileObject.AddComponent(GameType("DroneProjectile"));
        SetField(projectile, "launchSpeed", 1000f);
        SetField(projectile, "gravity", 0f);
        SetField(projectile, "lifetime", 5f);
        projectile.GetType().GetMethod("Launch", InstanceFlags).Invoke(projectile, new object[] { Vector3.forward, 0f });
        yield return null;

        projectile.GetType().GetMethod("Update", InstanceFlags).Invoke(projectile, null);

        Assert.That(GetField<bool>(projectile, "hasHit"), Is.True,
            "Projectile movement must sweep last-to-next position so thin targets cannot be tunneled through.");
    }

    [Test]
    public void AndroidJsonAppliesSameOverrides()
    {
        GameObject configObject = NewObject("HazardTestSegmentConfig");
        configObject.SetActive(false);
        var config = ScriptableObject.CreateInstance(GameType("SegmentConfig"));
        objects.Add(configObject);
        SetField(config, "spawnWeight", 50);
        SetField(config, "minDistance", 0f);

        Component spawner = NewObject("HazardTestSpawner").AddComponent(GameType("SegmentSpawner"));
        Array configs = Array.CreateInstance(GameType("SegmentConfig"), 1);
        configs.SetValue(config, 0);
        SetField(spawner, "segmentConfigs", configs);

        string json = "{\"overrides\":[{\"configName\":\"" + config.name + "\",\"spawnWeight\":7,\"minDistance\":42}]}";
        MethodInfo apply = spawner.GetType().GetMethod("ApplyJSONOverrides", InstanceFlags);
        Assert.That(apply, Is.Not.Null, "SegmentSpawner must expose one JSON parsing path used by PC and Android loaders.");
        apply.Invoke(spawner, new object[] { json });

        Assert.That(GetField<int>(config, "spawnWeight"), Is.EqualTo(7));
        Assert.That(GetField<float>(config, "minDistance"), Is.EqualTo(42f));
        UnityEngine.Object.Destroy(config);
    }

    [UnityTest]
    public IEnumerator InvalidSegmentConfigDoesNotInfiniteLoop()
    {
        GameObject player = NewObject("HazardTestPlayer");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0f, 500f);

        Component spawner = NewObject("HazardTestSpawner").AddComponent(GameType("SegmentSpawner"));
        SetField(spawner, "segmentConfigs", Array.CreateInstance(GameType("SegmentConfig"), 0));
        SetField(spawner, "player", player.transform);
        SetField(spawner, "nextSpawnZ", 0f);
        SetField(spawner, "segmentsAhead", 1);
        SetField(spawner, "segmentLength", 30f);
        yield return null;

        spawner.GetType().GetMethod("Update", InstanceFlags).Invoke(spawner, null);

        Assert.That(GetField<float>(spawner, "nextSpawnZ"), Is.GreaterThan(500f),
            "With no valid segment, spawning must advance (and stop) instead of looping forever at the same Z.");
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

    private static object InvokePrivate(Component component, string methodName)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, InstanceFlags);
        Assert.That(method, Is.Not.Null, "Expected method " + methodName);
        return method.Invoke(component, null);
    }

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

    private static T GetAutoProperty<T>(Component component, string name)
    {
        FieldInfo field = component.GetType().GetField("<" + name + ">k__BackingField", InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected auto-property " + name);
        return (T)field.GetValue(component);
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
