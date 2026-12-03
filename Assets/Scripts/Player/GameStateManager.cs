//#define DODEBUG
using NUnit.Framework;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameStateManager : Singleton<GameStateManager>
{
    public HashSet<GameObject> pursuersList = new HashSet<GameObject>();

    public enum GameState
    {
        PEACEFUL,           // Player is not being pursued
        PURSUED,            // Player is being actively pursed by an enemy
        PURSUED_BY_APEX,    // Player is being actively chased by an Apex
    }

    [SerializeField] private GameState currentState = GameState.PEACEFUL;
    protected override void Awake()
    {
        DontDestroyOnLoad(gameObject);
        base.Awake();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Pursuers from the old scene were destroyed without leaving their chase state, so they would keep the
    // player PURSUED (and the combat music on) forever.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        GameState prevState = currentState;
        PrunePursuers();
        NotifyIfChanged(prevState);
    }

    /// <summary>
    /// Drops pursuers that were destroyed without calling PEACEFUL, and goes PEACEFUL if none are left.
    /// </summary>
    private void PrunePursuers()
    {
        pursuersList.RemoveWhere(p => p == null);
        if (pursuersList.Count == 0)
        {
            currentState = GameState.PEACEFUL;
        }
    }

    private void NotifyIfChanged(GameState prevState)
    {
        if (currentState != prevState && MusicManager.Instance != null)
        {
            MusicManager.Instance.GameStateChanged();
        }
    }

    public GameState getGameState()
    {
        return currentState;
    }

    public bool canSaveGame()
    {
        // If in danger, don't save
        return currentState.Equals(GameState.PEACEFUL);
    }


    /// <summary>
    /// Change the game state and handle the pursuers list. If pursuer tries to set state to PEACEFUL, it is
    /// removed from the pursuers list, but the state is only changed to PEACEFUL if there are no pursuers.
    /// </summary>
    /// <param name="state">GameState to change to</param>
    /// <param name="initiator">Which GameObject called to set the state</param>
    /// <returns></returns>
    public bool attemptSetState(GameState state, GameObject initiator)
    {
        GameState prevState = currentState;
        pursuersList.RemoveWhere(p => p == null);
        // A way to keep track of all the pursuers

        switch (state)
        {
            // Peaceful
            case GameState.PEACEFUL:
                if (pursuersList.Contains(initiator))
                {
                    pursuersList.Remove(initiator);
#if DODEBUG
                    Debug.Log("removed pursuer " + pursuersList.Count + " " + initiator);
#endif

                    if (pursuersList.Count == 0) {
#if DODEBUG
                        Debug.Log("set to peaceful by " + initiator);
#endif
                        currentState = GameState.PEACEFUL;
                    }
                }
                else if (initiator == PlayerID.Instance.gameObject)
                {
#if DODEBUG
                    Debug.Log("set to peaceful by" + initiator);
#endif
                    pursuersList.Clear();
                    currentState = state; // Occurs when player died
                }
                break;

            // Pursued and Pursued by Apex

            case GameState.PURSUED_BY_APEX:
            case GameState.PURSUED:
                // If we already aren't being pursued by this predator
                if (!pursuersList.Contains(initiator))
                {
                    if (state == GameState.PURSUED_BY_APEX) {
                        currentState = state;
                    } else if (currentState != GameState.PURSUED_BY_APEX)
                    {
                        currentState = state; // Don't allow pursued by apex to be overriden by pursued
                    }
                    pursuersList.Add(initiator);
#if DODEBUG
                    Debug.Log("added pursuer " + pursuersList.Count);
#endif
                }
                break;
        }

        // the only pursuers left may have been destroyed without leaving their chase state
        if (pursuersList.Count == 0)
        {
            currentState = GameState.PEACEFUL;
        }

        NotifyIfChanged(prevState);

        return true;
    }

}
