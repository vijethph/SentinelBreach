using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ProgressionTests
{
    private static readonly BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private static readonly string[] IntegerPreferenceKeys =
    {
        "CipherXP", "CipherLevel", "TotalShards", "Skill_hackrange", "Skill_knockbackres",
        "GhostChipsEnabled", "GhostSkinUnlocked"
    };
    private readonly Dictionary<string, SavedInt> savedIntegers = new Dictionary<string, SavedInt>();
    private readonly List<GameObject> testObjects = new List<GameObject>();
    private readonly List<ScriptableObject> testAssets = new List<ScriptableObject>();
    private readonly List<BehaviourState> disabledBehaviours = new List<BehaviourState>();
    private readonly List<GameObjectState> playerStates = new List<GameObjectState>();
    private readonly Dictionary<string, object> previousSingletons = new Dictionary<string, object>();

    private GameObject playerRoot;
    private CharacterController characterController;
    private Behaviour playerController;
    private Component progression;
    private float previousBestDistance;
    private bool hadBestDistance;
    private float previousTimeScale;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousTimeScale = Time.timeScale;
        Time.timeScale = 5f;
        SavePlayerPrefs();
        DisableExistingGameplayBehaviours();
        DisableExistingPlayers();
        ClearSingletons("ProgressionManager", "GameManager", "PauseManager", "QuestManager", "GadgetManager",
            "SkillTree", "CollectibleManager", "NarrativeChoiceUI");

        foreach (string key in IntegerPreferenceKeys)
            PlayerPrefs.SetInt(key, 0);
        PlayerPrefs.SetInt("CipherLevel", 1);
        PlayerPrefs.SetFloat("BestDistance", 0f);

        playerRoot = NewObject("ProgressionTestPlayer");
        playerRoot.SetActive(false);
        playerRoot.tag = "Player";
        characterController = playerRoot.AddComponent<CharacterController>();
        characterController.height = 2f;
        characterController.center = new Vector3(0f, 1f, 0f);
        Type playerControllerType = GameType("PlayerController");
        playerController = (Behaviour)playerRoot.AddComponent(playerControllerType);
        playerController.enabled = false;
        SetField(playerController, "cc", characterController);
        SetField(playerController, "runSpeed", 8f);
        SetField(playerController, "gravity", -25f);
        SetField(playerController, "jumpForce", 12f);
        playerRoot.SetActive(true);

        GameObject progressionObject = NewObject("ProgressionTestManager");
        progression = progressionObject.AddComponent(GameType("ProgressionManager"));
        ((Behaviour)progression).enabled = false;
        Invoke(progression, "Start");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (GameObject testObject in testObjects)
        {
            if (testObject != null)
                UnityEngine.Object.Destroy(testObject);
        }
        foreach (ScriptableObject testAsset in testAssets)
        {
            if (testAsset != null)
                UnityEngine.Object.Destroy(testAsset);
        }
        yield return null;

        foreach (GameObjectState state in playerStates)
        {
            if (state.GameObject != null)
                state.GameObject.SetActive(state.Active);
        }
        foreach (BehaviourState state in disabledBehaviours)
        {
            if (state.Behaviour != null)
                state.Behaviour.enabled = state.Enabled;
        }

        RestoreSingletons();
        RestorePlayerPrefs();
        Time.timeScale = previousTimeScale;
    }

    [UnityTest]
    public IEnumerator DistanceXp_AccumulatesAcrossFrames()
    {
        Time.timeScale = 100f;
        yield return null;
        float deltaTime = Time.deltaTime;
        Assert.That(deltaTime, Is.GreaterThan(0f));
        const float targetDistance = 100f;
        int steps = Mathf.CeilToInt(targetDistance / (playerController.GetType().GetField("runSpeed", InstanceFlags).GetValue(playerController) is float speed ? speed * deltaTime : 8f * deltaTime));

        for (int i = 0; i < steps; i++)
            Invoke(progression, "Update");

        Assert.That(GetIntProperty(progression, "GetXPEarnedThisRun"), Is.EqualTo(10),
            "At 8 m/s, each frame must contribute to the 10 XP earned over 100 m.");
    }

    [Test]
    public void CommitXP_ReturnsEarnedAndIsIdempotent()
    {
        Invoke(progression, "OnQuestXP", 40);

        int firstCommit = (int)Invoke(progression, "CommitXP");
        int secondCommit = (int)Invoke(progression, "CommitXP");

        Assert.That(firstCommit, Is.EqualTo(40));
        Assert.That(secondCommit, Is.EqualTo(0));
        Assert.That(PlayerPrefs.GetInt("CipherXP"), Is.EqualTo(40));
    }

    [Test]
    public void RunFinalization_CommitsExactlyOnceAndStoresBestDistance()
    {
        Invoke(progression, "OnQuestXP", 35);
        SetAutoProperty(playerController, "DistanceRun", 250f);
        Component gameManager = CreateComponent("GameManager", "ProgressionTestGameManager");
        ((Behaviour)gameManager).enabled = false;
        SetField(gameManager, "playerController", playerController);

        MethodInfo finalize = gameManager.GetType().GetMethod("FinalizeRunProgress", InstanceFlags);
        Assert.That(finalize, Is.Not.Null, "GameManager must expose one run-progress finalization path.");
        int firstCommit = (int)finalize.Invoke(gameManager, null);
        int secondCommit = (int)finalize.Invoke(gameManager, null);

        Assert.That(firstCommit, Is.EqualTo(35));
        Assert.That(secondCommit, Is.EqualTo(0));
        Assert.That(PlayerPrefs.GetInt("CipherXP"), Is.EqualTo(35));
        Assert.That(PlayerPrefs.GetFloat("BestDistance"), Is.EqualTo(250f));
    }

    [Test]
    public void QuitToMenu_CommitsExactlyOnce()
    {
        Invoke(progression, "OnQuestXP", 25);
        Component gameManager = CreateComponent("GameManager", "ProgressionTestGameManager");
        ((Behaviour)gameManager).enabled = false;
        SetField(gameManager, "playerController", playerController);
        Component pauseManager = CreateComponent("PauseManager", "ProgressionTestPauseManager");
        ((Behaviour)pauseManager).enabled = false;

        MethodInfo finalize = pauseManager.GetType().GetMethod("FinalizeProgressBeforeQuit", InstanceFlags);
        Assert.That(finalize, Is.Not.Null, "PauseManager must finalize the run before navigating to the menu.");
        Assert.That((int)finalize.Invoke(pauseManager, null), Is.EqualTo(25));
        Assert.That((int)finalize.Invoke(pauseManager, null), Is.EqualTo(0));
        Assert.That(PlayerPrefs.GetInt("CipherXP"), Is.EqualTo(25));
    }

    [Test]
    public void RunFinalization_FlushesPendingShardSave()
    {
        Component collectibleManager = CreateComponent("CollectibleManager", "ProgressionTestCollectibleManager");
        collectibleManager.GetType().GetMethod("Collect", InstanceFlags).Invoke(collectibleManager,
            new[] { Enum.ToObject(GameType("CollectibleType"), 0), (object)playerRoot });
        Assert.That(GetField<bool>(collectibleManager, "shardSavePending"), Is.True);

        Component gameManager = CreateComponent("GameManager", "ProgressionTestGameManager");
        ((Behaviour)gameManager).enabled = false;
        SetField(gameManager, "playerController", playerController);
        Invoke(gameManager, "FinalizeRunProgress");

        Assert.That(GetField<bool>(collectibleManager, "shardSavePending"), Is.False,
            "Run finalization saves the current PlayerPrefs snapshot and cancels the queued shard write.");
    }

    [Test]
    public void GameOver_DisplaysSameXpAsCommitted()
    {
        Invoke(progression, "OnQuestXP", 45);
        Component gameManager = CreateComponent("GameManager", "ProgressionTestGameManager");
        ((Behaviour)gameManager).enabled = false;
        SetField(gameManager, "playerController", playerController);
        MethodInfo finalize = gameManager.GetType().GetMethod("FinalizeRunProgress", InstanceFlags);
        Assert.That(finalize, Is.Not.Null);
        int committed = (int)finalize.Invoke(gameManager, null);

        MethodInfo format = gameManager.GetType().GetMethod("FormatRunXP", StaticFlags);
        Assert.That(format, Is.Not.Null, "Game-over XP text must be formatted from the finalized XP value.");
        string displayed = (string)format.Invoke(null, new object[] { PlayerPrefs.GetInt("CipherLevel", 1), committed });
        Assert.That(displayed, Does.Contain("+45 XP"));
    }

    [Test]
    public void ShardPickup_PersistsExactlyOnceImmediately()
    {
        Component manager = CreateComponent("CollectibleManager", "ProgressionTestCollectibleManager");
        object dataShard = Enum.ToObject(GameType("CollectibleType"), 0);

        manager.GetType().GetMethod("Collect", InstanceFlags).Invoke(manager, new[] { dataShard, (object)playerRoot });

        Assert.That(PlayerPrefs.GetInt("TotalShards"), Is.EqualTo(10));
        Assert.That(GetIntProperty(manager, "TotalShards"), Is.EqualTo(10));
    }

    [Test]
    public void PaidPerksChangeGameplayValues()
    {
        PlayerPrefs.SetInt("Skill_hackrange", 1);
        PlayerPrefs.SetInt("Skill_knockbackres", 1);
        Component skillTree = CreateComponent("SkillTree", "ProgressionTestSkillTree");
        var skillGo = skillTree.gameObject;

        GameObject pickup = NewObject("ProgressionTestPickup");
        SphereCollider trigger = pickup.AddComponent<SphereCollider>();
        trigger.radius = 1f;
        pickup.AddComponent(GameType("Collectible"));

        Component health = (Component)playerRoot.AddComponent(GameType("PlayerHealth"));
        SetField(health, "playerController", playerController);
        SetField(health, "knockbackForce", 10f);
        SetAutoProperty(health, "CurrentHP", 100);
        health.GetType().GetMethod("TakeDamage", InstanceFlags).Invoke(health, new object[] { 1, Vector3.left });
        Vector3 knockback = GetField<Vector3>(playerController, "knockbackVelocity");

        Assert.That(trigger.radius, Is.EqualTo(2f).Within(0.001f), "Hack Range must expand pickup reach by its purchased value.");
        Assert.That(knockback.magnitude, Is.EqualTo(8f).Within(0.01f), "Knockback Resistance must reduce the applied force.");
        Assert.That(skillGo != null, Is.True);
    }

    [UnityTest]
    public IEnumerator LockedEmpQuestCannotRoll()
    {
        PlayerPrefs.SetInt("CipherLevel", 1);
        var quest = CreateQuest("empenemies", 7, 1, 50, 25);
        Component questManager = CreateQuestManager(quest);
        yield return null;

        Assert.That(GetProperty(questManager, "GetQuest", 0), Is.Null,
            "An EMP quest cannot be selected before the EMP slot unlocks at level 2.");
    }

    [UnityTest]
    public IEnumerator EmpQuest_RequiresThreeActiveEnemies()
    {
        PlayerPrefs.SetInt("CipherLevel", 2);
        var quest = CreateQuest("empenemies", 7, 1, 50, 25);
        Component questManager = CreateQuestManager(quest);
        yield return null;
        Assert.That(GetProperty(questManager, "GetQuest", 0), Is.Not.Null);

        MethodInfo notify = questManager.GetType().GetMethod("NotifyEMPUsed", InstanceFlags);
        Assert.That(notify, Is.Not.Null, "QuestManager must accept the count of enemies affected by EMP.");
        notify.Invoke(questManager, new object[] { 2 });
        Assert.That(GetIntProperty(questManager, "GetProgress", 0), Is.EqualTo(0));
        notify.Invoke(questManager, new object[] { 3 });
        Assert.That(GetProperty(questManager, "IsCompleted", 0), Is.True);
    }

    [Test]
    public void TerminalIsNotAnExfilReward()
    {
        Component terminal = CreateComponent("TerminalTrigger", "ProgressionTestTerminal");
        terminal.GetType().GetMethod("OnTriggerEnter", InstanceFlags).Invoke(terminal, new object[] { characterController });

        Assert.That(GetIntProperty(progression, "GetXPEarnedThisRun"), Is.EqualTo(25));
    }

    [Test]
    public void ExistingProfile_UnlocksExpectedGadgetSlots()
    {
        PlayerPrefs.SetInt("CipherLevel", 5);
        Component gadgetManager = CreateComponent("GadgetManager", "ProgressionTestGadgetManager");
        ((Behaviour)gadgetManager).enabled = false;
        Invoke(gadgetManager, "Start");

        MethodInfo isUnlocked = gadgetManager.GetType().GetMethod("IsUnlocked", InstanceFlags);
        Assert.That(isUnlocked, Is.Not.Null);
        Assert.That((bool)isUnlocked.Invoke(gadgetManager, new object[] { 1 }), Is.True);
        Assert.That((bool)isUnlocked.Invoke(gadgetManager, new object[] { 2 }), Is.True);
    }

    private Component CreateQuestManager(ScriptableObject quest)
    {
        GameObject questObject = NewObject("ProgressionTestQuestManager");
        questObject.SetActive(false);
        Component manager = questObject.AddComponent(GameType("QuestManager"));
        Array quests = Array.CreateInstance(GameType("QuestData"), 1);
        quests.SetValue(quest, 0);
        SetField(manager, "allQuests", quests);
        SetField(manager, "questsPerRun", 3);
        questObject.SetActive(true);
        return manager;
    }

    private ScriptableObject CreateQuest(string id, int type, int target, int xp, int shards)
    {
        Type questType = GameType("QuestData");
        var quest = ScriptableObject.CreateInstance(questType);
        SetField(quest, "questId", id);
        SetField(quest, "description", "Test quest");
        SetField(quest, "questType", Enum.ToObject(questType.GetField("questType", InstanceFlags).FieldType, type));
        SetField(quest, "targetCount", target);
        SetField(quest, "xpReward", xp);
        SetField(quest, "shardBonus", shards);
        testAssets.Add(quest);
        return quest;
    }

    private Component CreateComponent(string typeName, string objectName)
    {
        GameObject go = NewObject(objectName);
        return go.AddComponent(GameType(typeName));
    }

    private GameObject NewObject(string objectName)
    {
        var go = new GameObject(objectName);
        testObjects.Add(go);
        return go;
    }

    private void SavePlayerPrefs()
    {
        foreach (string key in IntegerPreferenceKeys)
            savedIntegers[key] = new SavedInt(PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key));
        hadBestDistance = PlayerPrefs.HasKey("BestDistance");
        previousBestDistance = PlayerPrefs.GetFloat("BestDistance");
    }

    private void RestorePlayerPrefs()
    {
        foreach (KeyValuePair<string, SavedInt> entry in savedIntegers)
        {
            if (entry.Value.HadValue) PlayerPrefs.SetInt(entry.Key, entry.Value.Value);
            else PlayerPrefs.DeleteKey(entry.Key);
        }
        if (hadBestDistance) PlayerPrefs.SetFloat("BestDistance", previousBestDistance);
        else PlayerPrefs.DeleteKey("BestDistance");
        PlayerPrefs.Save();
    }

    private void DisableExistingGameplayBehaviours()
    {
        string[] names = { "ProgressionManager", "GameManager", "PauseManager", "QuestManager", "GadgetManager", "SkillTree", "CollectibleManager" };
        foreach (string name in names)
        {
            Type type = GameType(name);
            foreach (UnityEngine.Object candidate in Resources.FindObjectsOfTypeAll(type))
            {
                if (!(candidate is Behaviour behaviour) || !behaviour.gameObject.scene.IsValid() || !behaviour.enabled)
                    continue;
                disabledBehaviours.Add(new BehaviourState(behaviour, behaviour.enabled));
                behaviour.enabled = false;
            }
        }
    }

    private void DisableExistingPlayers()
    {
        foreach (GameObject existingPlayer in GameObject.FindGameObjectsWithTag("Player"))
        {
            playerStates.Add(new GameObjectState(existingPlayer, existingPlayer.activeSelf));
            existingPlayer.SetActive(false);
        }
    }

    private void ClearSingletons(params string[] names)
    {
        foreach (string name in names)
        {
            Type type = GameType(name);
            FieldInfo field = type.GetField("<Instance>k__BackingField", StaticFlags);
            if (field == null)
                continue;
            previousSingletons[name] = field.GetValue(null);
            field.SetValue(null, null);
        }
    }

    private void RestoreSingletons()
    {
        foreach (KeyValuePair<string, object> entry in previousSingletons)
        {
            Type type = GameType(entry.Key);
            FieldInfo field = type.GetField("<Instance>k__BackingField", StaticFlags);
            if (field != null)
                field.SetValue(null, entry.Value);
        }
    }

    private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    private static object Invoke(Component component, string methodName, params object[] args)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, InstanceFlags);
        Assert.That(method, Is.Not.Null, "Expected method " + methodName);
        return method.Invoke(component, args);
    }

    private static object GetProperty(Component component, string memberName, params object[] args)
    {
        PropertyInfo property = component.GetType().GetProperty(memberName, InstanceFlags);
        if (property != null && args.Length == 0)
            return property.GetValue(component);

        MethodInfo method = component.GetType().GetMethod(memberName, InstanceFlags);
        Assert.That(method, Is.Not.Null, "Expected property or method " + memberName);
        return method.Invoke(component, args);
    }

    private static int GetIntProperty(Component component, string methodName, params object[] args) => (int)GetProperty(component, methodName, args);

    private static T GetField<T>(Component component, string fieldName)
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

    private static void SetAutoProperty(Component component, string propertyName, object value)
    {
        FieldInfo field = component.GetType().GetField("<" + propertyName + ">k__BackingField", InstanceFlags);
        Assert.That(field, Is.Not.Null, "Expected auto-property backing field for " + propertyName);
        field.SetValue(component, value);
    }

    private class SavedInt
    {
        public bool HadValue;
        public int Value;
        public SavedInt(bool hadValue, int value) { HadValue = hadValue; Value = value; }
    }

    private class BehaviourState
    {
        public Behaviour Behaviour;
        public bool Enabled;
        public BehaviourState(Behaviour behaviour, bool enabled) { Behaviour = behaviour; Enabled = enabled; }
    }

    private class GameObjectState
    {
        public GameObject GameObject;
        public bool Active;
        public GameObjectState(GameObject gameObject, bool active) { GameObject = gameObject; Active = active; }
    }
}
