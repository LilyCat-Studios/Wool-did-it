using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PurrNet;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class EndSequenceManagerTests
{
    private readonly List<GameObject> _spawned = new();
    private readonly List<Object> _assets = new();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        EndCinematicController.SetSkipPressed(false);

        foreach (GameObject gameObject in _spawned)
            if (gameObject != null)
                Object.Destroy(gameObject);
        _spawned.Clear();

        foreach (Object asset in _assets)
            if (asset != null)
                Object.Destroy(asset);
        _assets.Clear();

        yield return null;
    }

    [Test]
    public void BeginEndSequence_WhenNotServer_DoesNothing()
    {
        EndSequenceManager manager = CreateManager();
        SetField(manager, "_waiting", true);
        HashSet<PlayerID> watchers = GetField<HashSet<PlayerID>>(manager, "_stillWatching");
        watchers.Add(default);

        manager.BeginEndSequence();

        Assert.IsTrue(GetField<bool>(manager, "_waiting"));
        Assert.AreEqual(1, watchers.Count);
    }

    [Test]
    public void CheckAllInBarn_WithRemainingPlayers_KeepsWaiting()
    {
        EndSequenceManager manager = CreateManager();
        SetField(manager, "_waiting", true);
        GetField<HashSet<PlayerID>>(manager, "_stillWatching").Add(default);

        InvokePrivate(manager, "CheckAllInBarn");

        Assert.IsTrue(GetField<bool>(manager, "_waiting"));
    }

    [Test]
    public void CheckAllInBarn_WithNoRemainingPlayers_EndsWaiting()
    {
        EndSequenceManager manager = CreateManager();
        SetField(manager, "_waiting", true);

        InvokePrivate(manager, "CheckAllInBarn");

        Assert.IsFalse(GetField<bool>(manager, "_waiting"));
    }

    [Test]
    public void OnPlayerLeft_WhenNotServer_KeepsPlayerInWatcherSet()
    {
        EndSequenceManager manager = CreateManager();
        SetField(manager, "_waiting", true);
        HashSet<PlayerID> watchers = GetField<HashSet<PlayerID>>(manager, "_stillWatching");
        watchers.Add(default);

        InvokePrivate(manager, "OnPlayerLeft", default(PlayerID), true);

        Assert.AreEqual(1, watchers.Count);
        Assert.IsTrue(GetField<bool>(manager, "_waiting"));
    }

    [Test]
    public void ForceStop_DoesNotRaiseFinished_AndDeactivatesCinematic()
    {
        EndCinematicController cinematic = CreateCinematic();
        int finishedCount = 0;
        cinematic.Finished += () => finishedCount++;

        cinematic.Play(default, default);
        cinematic.ForceStop();

        Assert.IsFalse(cinematic.gameObject.activeSelf);
        Assert.AreEqual(0, finishedCount);
    }

    [Test]
    public void DirectorStopped_RaisesFinishedOnce_AndDeactivatesCinematic()
    {
        EndCinematicController cinematic = CreateCinematic();
        int finishedCount = 0;
        cinematic.Finished += () => finishedCount++;
        cinematic.Play(default, default);

        cinematic.GetComponent<PlayableDirector>().Stop();

        Assert.IsFalse(cinematic.gameObject.activeSelf);
        Assert.AreEqual(1, finishedCount);
    }

    [UnityTest]
    public IEnumerator StatsPanel_ShowRendersEntriesAndTotal_AndHideClearsRows()
    {
        GameObject panelObject = Track(new GameObject("StatsPanel (test)"));
        Transform rowsParent = new GameObject("Rows").transform;
        rowsParent.SetParent(panelObject.transform);

        StatRowView rowPrefab = CreateStatRow(panelObject.transform, "Row prefab");
        StatRowView totalRow = CreateStatRow(panelObject.transform, "Total row");
        StatsPanel panel = panelObject.AddComponent<StatsPanel>();
        SetField(panel, "_rowsParent", rowsParent);
        SetField(panel, "_rowPrefab", rowPrefab);
        SetField(panel, "_totalRow", totalRow);

        PersonalEndGameStats stats = new()
        {
            TasksCompleted = new StatEntry("Tasks Completed", 2),
            EggsDestroyed = new StatEntry("Eggs Destroyed", 1),
            TimesDraggedByDog = new StatEntry("Dragged by Dog", 1),
            CluesPickedUp = new StatEntry("Clues Picked Up", 1)
        };

        panel.Show(stats);

        Assert.IsTrue(panelObject.activeSelf);
        Assert.AreEqual(4, rowsParent.childCount);
        Assert.AreEqual("Total", GetField<TextMeshProUGUI>(totalRow, "_labelText").text);
        Assert.AreEqual("25", GetField<TextMeshProUGUI>(totalRow, "_pointsText").text);

        panel.Hide();
        Assert.IsFalse(panelObject.activeSelf);

        yield return null;

        Assert.AreEqual(0, rowsParent.childCount);
    }

    private EndSequenceManager CreateManager()
    {
        GameObject gameObject = Track(new GameObject("EndSequenceManager (test)"));
        gameObject.SetActive(false);
        return gameObject.AddComponent<EndSequenceManager>();
    }

    private EndCinematicController CreateCinematic()
    {
        GameObject gameObject = Track(new GameObject("EndCinematicController (test)"));
        gameObject.SetActive(false);

        PlayableDirector director = gameObject.AddComponent<PlayableDirector>();
        EndSequenceTestPlayableAsset playableAsset =
            ScriptableObject.CreateInstance<EndSequenceTestPlayableAsset>();
        _assets.Add(playableAsset);
        director.playableAsset = playableAsset;

        EndCinematicController cinematic = gameObject.AddComponent<EndCinematicController>();
        GameObject fillObject = Track(new GameObject("SkipFill"));
        fillObject.transform.SetParent(gameObject.transform);
        SetField(cinematic, "_skipFill", fillObject.AddComponent<Image>());

        gameObject.SetActive(true);
        return cinematic;
    }

    private StatRowView CreateStatRow(Transform parent, string name)
    {
        GameObject rowObject = new(name);
        rowObject.transform.SetParent(parent);
        rowObject.SetActive(false);

        StatRowView row = rowObject.AddComponent<StatRowView>();
        SetField(row, "_labelText", CreateText(rowObject.transform, "Label"));
        SetField(row, "_amountText", CreateText(rowObject.transform, "Amount"));
        SetField(row, "_pointsText", CreateText(rowObject.transform, "Points"));
        return row;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name)
    {
        GameObject textObject = new(name);
        textObject.transform.SetParent(parent);
        return textObject.AddComponent<TextMeshProUGUI>();
    }

    private GameObject Track(GameObject gameObject)
    {
        _spawned.Add(gameObject);
        return gameObject;
    }

    private static T GetField<T>(object instance, string name)
    {
        FieldInfo field = instance.GetType().GetField(
            name,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, $"Field {name} was not found.");
        return (T)field.GetValue(instance);
    }

    private static void SetField(object instance, string name, object value)
    {
        FieldInfo field = instance.GetType().GetField(
            name,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, $"Field {name} was not found.");
        field.SetValue(instance, value);
    }

    private static void InvokePrivate(object instance, string name, params object[] parameters)
    {
        MethodInfo method = instance.GetType().GetMethod(
            name,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method, $"Method {name} was not found.");
        method.Invoke(instance, parameters);
    }

}

public class EndSequenceTestPlayableAsset : PlayableAsset
{
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) =>
        Playable.Create(graph);
}
