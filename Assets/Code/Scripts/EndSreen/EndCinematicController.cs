using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

public class EndCinematicController : MonoBehaviour
{
    [SerializeField] StatsPanel _statsPanel;         // left side UI
    // [SerializeField] NotebookView _notebook;            // motive page + map page
    [SerializeField] Image _skipFill;                   // radial fill for hold-E
    [SerializeField] float _skipHoldTime = 1.5f;

    private PlayableDirector _director;
    private bool _running;
    private float _held;
    private static bool _skipPressed;
    private Camera _mainCamera;
    private int _sheepLayerMask;

    public static void SetSkipPressed(bool pressed) => _skipPressed = pressed;

    public event Action Finished;                      // fires once, on natural end OR skip

    // public void Play(EndGameResult result)
    public void Play(PersonalEndGameStats stats)
    {
        if (_running) return;
        _running = true;
        _held = 0f;

        gameObject.SetActive(true);

        if (_mainCamera != null)
            _mainCamera.cullingMask &= ~_sheepLayerMask;       // hide sheep during cinematic

        if (_statsPanel != null)
            _statsPanel.Show(stats);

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

    private void Awake()
    {
        _director = GetComponent<PlayableDirector>();
        _mainCamera = Camera.main;
        _sheepLayerMask = LayerMask.GetMask("Sheep");
    }
}