using System;
using System.Collections;
using System.Collections.Generic;
using PurrNet;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

public class EndCinematicController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] StatsPanel _statsPanel;
    [SerializeField] Image _skipFill;
    [SerializeField] float _skipHoldTime = 1.5f;

    [Header("Cinematic Puppets")]
    [Tooltip("The puppet already in the scene with SheepPuppetAppearance attached.")]
    [SerializeField] private SheepPuppetAppearance _votedOutSheepPuppet;
    [Tooltip("Local puppet prefab with SheepPuppetAppearance attached.")]
    [SerializeField] private SheepPuppetAppearance _puppetPrefab;
    [Tooltip("Spawn points ordered from left to right.")]
    [SerializeField] private Transform[] _puppetSpawnPoints;

    private static bool _skipPressed;
    private readonly List<GameObject> _spawnedPuppets = new();
    private readonly Dictionary<PlayerID, (int skin, int hat)> _appearances = new();
    private readonly List<KeyValuePair<PlayerID, (int skin, int hat)>> _remaining = new();

    private PlayableDirector _director;
    private Camera _mainCamera;
    private int _sheepLayerMask;
    private bool _running;
    private float _held;

    public static void SetSkipPressed(bool pressed) => _skipPressed = pressed;
    public event Action Finished;

    public void Play(PersonalEndGameStats stats, PlayerID votedOutSheepId)
    {
        if (_running) return;
        _running = true;
        _held = 0f;
        LoadingScreen.Instance.FadeThroughBlack(() => BeginCinematic(stats, votedOutSheepId));
    }

    private void BeginCinematic(PersonalEndGameStats stats, PlayerID votedOutSheepId)
    {
        if (!_running) return;

        gameObject.SetActive(true);

        if (_mainCamera) _mainCamera.cullingMask &= ~_sheepLayerMask;
        if (_statsPanel) _statsPanel.Show(stats);

        SetupCinematicPuppets(votedOutSheepId);

        _director.stopped += OnDirectorStopped;
        _director.time = 0;
        _director.Play();
    }

    private void SetupCinematicPuppets(PlayerID votedOutSheepId)
    {
        CleanupPuppets();
        _appearances.Clear();
        _remaining.Clear();

        foreach (SheepSkinCustomiser skin in FindObjectsByType<SheepSkinCustomiser>(FindObjectsSortMode.None))
            if (skin.owner.HasValue)
                _appearances[skin.owner.Value] = (skin.CurrentSkinIndex, 0);

        foreach (SheepHatCustomiser hat in FindObjectsByType<SheepHatCustomiser>(FindObjectsSortMode.None))
            if (hat.owner.HasValue && _appearances.TryGetValue(hat.owner.Value, out (int skin, int hat) look))
                _appearances[hat.owner.Value] = (look.skin, hat.CurrentHatIndex);

        if (_votedOutSheepPuppet)
        {
            (int skin, int hat) votedLook = default;
            bool hasVotedOut = votedOutSheepId != default &&
                _appearances.TryGetValue(votedOutSheepId, out votedLook);

            if (hasVotedOut) _votedOutSheepPuppet.ApplyAppearance(votedLook.skin, votedLook.hat);
        }

        if (!_puppetPrefab || _puppetSpawnPoints == null || _puppetSpawnPoints.Length == 0) return;

        foreach (KeyValuePair<PlayerID, (int skin, int hat)> kvp in _appearances)
            if (votedOutSheepId == default || kvp.Key != votedOutSheepId)
                _remaining.Add(kvp);

        _remaining.Sort((a, b) => a.Key.id.ToString().CompareTo(b.Key.id.ToString()));

        int count = Mathf.Min(_remaining.Count, _puppetSpawnPoints.Length);
        for (int i = 0; i < count; i++)
        {
            Transform point = _puppetSpawnPoints[i];
            if (!point) continue;

            (int skin, int hat) look = _remaining[i].Value;
            SheepPuppetAppearance puppet = Instantiate(_puppetPrefab, point.position, point.rotation, point);
            puppet.ApplyAppearance(look.skin, look.hat);
            _spawnedPuppets.Add(puppet.gameObject);
        }
    }

    private void CleanupPuppets()
    {
        for (int i = 0; i < _spawnedPuppets.Count; i++)
            if (_spawnedPuppets[i]) Destroy(_spawnedPuppets[i]);
        _spawnedPuppets.Clear();
    }

    public void ForceStop()
    {
        Finished = null;
        Finish();
    }

    private void Update()
    {
        if (!_running) return;

        _held = _skipPressed ? _held + Time.unscaledDeltaTime : 0f;
        float progress = Mathf.Clamp01(_held / _skipHoldTime);

        _skipFill.fillAmount = progress;
        _skipFill.color = Color.Lerp(Color.yellow, Color.red, progress);
        if (_held >= _skipHoldTime) Finish();
    }

    private void OnDirectorStopped(PlayableDirector _) => Finish();

    private void Finish()
    {
        if (!_running) return;
        _running = false;
        _skipPressed = false;

        LoadingScreen.Instance.FadeThroughBlack(FinishWhileBlack);
    }

    private void FinishWhileBlack()
    {
        // Show the "Sheep" layer again when the cinematic ends
        if (_mainCamera != null)
            _mainCamera.cullingMask |= _sheepLayerMask;

        if (_director != null)
        {
            _director.stopped -= OnDirectorStopped;
            _director.Stop();
        }

        CleanupPuppets();

        if (_statsPanel != null)
            _statsPanel.Hide();

        gameObject.SetActive(false);
        Finished?.Invoke();
    }

    private void Awake()
    {
        _director = GetComponent<PlayableDirector>();
        _mainCamera = Camera.main;
        _sheepLayerMask = LayerMask.GetMask("Sheep");
    }
}
