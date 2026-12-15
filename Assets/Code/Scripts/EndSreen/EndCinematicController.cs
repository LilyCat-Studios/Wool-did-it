using System;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

public class EndCinematicController : MonoBehaviour
{
    [SerializeField] StatsPanel _statsPanel;         // left side UI
    // [SerializeField] NotebookView _notebook;            // motive page + map page
    [SerializeField] Image _skipFill;                   // radial fill for hold-E
    [SerializeField] float _skipHoldTime = 1.5f;

    // [Header("Puppets")]
    // [SerializeField] private PuppetSheep _puppetPrefab;
    // [SerializeField] private Transform[] _circleSlots;
    // [SerializeField] private PuppetSheep _killerSheepPuppet;

    // private readonly List<PuppetSheep> _spawnedPuppets = new();

    private PlayableDirector _director;
    private bool _running;
    private float _held;
    private static bool _skipPressed;
    private Camera _mainCamera;
    private int _sheepLayerMask;

    public static void SetSkipPressed(bool pressed) => _skipPressed = pressed;

    public event Action Finished;                      // fires once, on natural end OR skip

    // public void Play(EndGameResult result)
    public void Play(EndGameResult result)
    {
        if (_running) return;
        _running = true;
        _held = 0f;

        gameObject.SetActive(true);

        if (_mainCamera != null)
            _mainCamera.cullingMask &= ~_sheepLayerMask;       // hide sheep during cinematic

        if (_statsPanel != null)
            _statsPanel.Show(result.StatRows, result.TotalPoints);

        // _notebook.Setup(result.motive, result.paths);
        // SpawnCirclePuppets(result.Players, _killerSheepPuppet != null ? _killerSheepPuppet.transform : null);

        _director.stopped += OnDirectorStopped;
        _director.time = 0;
        _director.Play();
    }

    // Manager calls this on disconnect/teardown. Same cleanup, no event.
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

        // Show the "Sheep" layer again when the cinematic ends
        if (_mainCamera != null)
            _mainCamera.cullingMask |= _sheepLayerMask;

        _director.stopped -= OnDirectorStopped;
        _director.Stop();

        // CleanupPuppets();

        if (_statsPanel != null)
            _statsPanel.Hide();

        gameObject.SetActive(false);

        Finished?.Invoke();
    }

    // private void SpawnCirclePuppets(List<PlayerPuppetData> players, Transform lookTarget)
    // {
    //     CleanupPuppets();
    //     if (players == null) return;

    //     int slotIndex = 0;
    //     foreach (var player in players)
    //     {
    //         if (player.IsKiller)
    //         {
    //             if (_killerSheepPuppet != null)
    //                 _killerSheepPuppet.Setup(player.AppearanceId, player.PlayerName);
    //             continue;
    //         }

    //         if (_puppetPrefab == null || slotIndex >= _circleSlots.Length)
    //             continue;

    //         Transform slot = _circleSlots[slotIndex++];
    //         PuppetSheep puppet = Instantiate(_puppetPrefab, slot.position, slot.rotation, slot);
    //         puppet.Setup(player.AppearanceId, player.PlayerName);

    //         if (lookTarget != null)
    //         {
    //             Vector3 dir = lookTarget.position - puppet.transform.position;
    //             dir.y = 0f;
    //             if (dir.sqrMagnitude > 0.001f)
    //                 puppet.transform.rotation = Quaternion.LookRotation(dir);
    //         }

    //         _spawnedPuppets.Add(puppet);
    //     }
    // }

    // private void CleanupPuppets()
    // {
    //     foreach (var puppet in _spawnedPuppets)
    //     {
    //         if (puppet != null)
    //             Destroy(puppet.gameObject);
    //     }
    //     _spawnedPuppets.Clear();
    // }


    private void Awake()
    {
        _director = GetComponent<PlayableDirector>();
        _mainCamera = Camera.main;
        _sheepLayerMask = LayerMask.GetMask("Sheep");
    }
}