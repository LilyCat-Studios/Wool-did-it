using System.Collections.Generic;
using PurrNet;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class EndSequenceManager : NetworkBehaviour
{
    [SerializeField] private EndCinematicController _cinematic;
    [SerializeField] private Transform[] _barnSpawnPoints;
    [SerializeField] private float _timeout = 60f;               // cinematic length + buffer

    // SERVER ONLY
    private readonly HashSet<PlayerID> _stillWatching = new();
    private float _timer;
    private bool _waiting;

    // ---------- server ----------

    public void BeginEndSequence()
    {
        if (!isServer) return;

        GameManager gm = GameManager.Instance;
        _stillWatching.Clear();

        foreach (PlayerID p in networkManager.players)
        {
            _stillWatching.Add(p);

            PersonalEndGameStats personalStats = gm.GetPersonalStatsForPlayer(p);
            Target_StartCinematic(p, personalStats);
        }

        _timer = _timeout;
        _waiting = true;
    }

    [ServerRpc(requireOwnership: false)]
    private void Rpc_ImInBarn(RPCInfo info = default)
    {
        _stillWatching.Remove(info.sender);
        CheckAllInBarn();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
        {
            BeginEndSequence();
        }


        if (!isServer || !_waiting) return;

        _timer -= Time.deltaTime;
        if (_timer <= 0f) { _stillWatching.Clear(); CheckAllInBarn(); }
    }

    // private void OnPlayerLeft(PlayerID id)
    // {
    //     if (!isServer) return;
    //     _stillWatching.Remove(id);
    //     CheckAllInBarn();
    // }

    private void CheckAllInBarn()
    {
        if (!_waiting || _stillWatching.Count > 0) return;
        _waiting = false;
        // UnloadAndReloadMap();                            // your scene logic, server side
    }

    // Optional: for a "3/5 in barn" UI, expose stillWatching.Count through a SyncVar<int>.

    // ---------- clients ----------

    // [ObserversRpc(runLocally: true)]
    // private void Rpc_StartCinematic(EndGameResult result)
    // {
    //     SheepController.Instance.GetComponent<PlayerInteractor>().SetCinematic(true);

    //     _cinematic.Finished += OnLocalCinematicFinished;
    //     _cinematic.Play(result);                          // disable local input here too
    // }

    [TargetRpc]
    private void Target_StartCinematic(PlayerID target, PersonalEndGameStats myStats)
    {
        SheepController.Instance.GetComponent<PlayerInteractor>().SetCinematic(true);
        
        _cinematic.Finished += OnLocalCinematicFinished;
        _cinematic.Play(myStats);
    }

    private void OnLocalCinematicFinished()
    {
        _cinematic.Finished -= OnLocalCinematicFinished;

        TeleportLocalPlayerToBarn();                     // owner does this, see below
        SheepController.Instance.GetComponent<PlayerInteractor>().SetCinematic(false);

        Rpc_ImInBarn();
    }

    private void TeleportLocalPlayerToBarn()
    {
        SheepController player = SheepController.Instance;
        if (player == null || !player.owner.HasValue) return;

        // your reference to the local player
        int i = (int)(player.owner.Value.id % (uint)_barnSpawnPoints.Length);
        player.Teleport(_barnSpawnPoints[i].position, _barnSpawnPoints[i].rotation);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (_cinematic) _cinematic.ForceStop();
    }
}