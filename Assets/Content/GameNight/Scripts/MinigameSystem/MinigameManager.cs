using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
public class MinigameManager : MonoBehaviour
{
    public int currentSceneIndex = 0;
    private bool isRepeat = false; //small variable to check for duplicate scenes, to make sure you can't get the same minigame twice
    //TO:DO - Proper sorter and scrambler to avoid this all together and make it IMPOSSIBLE to get the same minigame in a given sequence length
    [SerializeField]
    private UnityEngine.Object[] minigames;

    [SerializeField]
    private TextMeshProUGUI sceneNameText, ScoreUI, LivesUI;


    private MinigameObject activeMinigame;
    private MinigameTimer minigameTimer;

    public static MinigameManager ActiveManager;
    public System.Action StartMinigame;
    public System.Action OnMinigameLose;

    private Animator _animator;

    [SerializeField]
    private bool _pauseSceneSwap = false;
    [SerializeField]
    private bool _disableTimerTimeout = false;

    //Difficulty increases based on completed games compared to difficulty scale
    private float _difficulty = 1f;
    //How hard should the difficulty scale off of completed games?
    private float _difficultyScale;
    private float _completedGames = 0;

    private int _currentGameIndex = 0;
    private bool finishedScoring = false;
    private bool resultDidWin = false;

    public float Difficulty => _difficulty;
    void OnEnable()
    {
        if(ActiveManager == null)
        {
            ActiveManager = this;
        }
        else
        {
            //Immediately get rid of any duped minigame managers, should only be one
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(this);
        minigameTimer = GetComponentInChildren<MinigameTimer>();
        SceneManager.sceneLoaded += OnSceneLoaded;

        MinigameTimer.TimerExpired += OnTimerExpired;
        //GlobalInstance.OnGameWin += StartMinigameShuffle;
        GlobalInstance.OnGameLose += OnGameLose;

        MinigameCMD.AfterMinigamePointScored += FinishScoring;
        MinigameCMD.OnMinigameTaskComplete += HandleMinigameResult;
        MinigameCMD.OnSkipMinigame += LoadNextMinigameInOrder;
        //minigameTimer.StartTimer();
        _animator = GetComponentInChildren<Animator>();
    }

    private void HandleMinigameResult(bool obj)
    {
        resultDidWin = obj;
        if(resultDidWin)
        {
            Debug.Log("Minigame win");
            //Win minigame sequence
        }
        else
        {
            //Fail minigame sequence
            Debug.Log("Minigame lose");
        }
        StartCoroutine(ChangeMinigameSequence());
    }



    //Placing here for later for tracking things on scene load and changes
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneNameText.text = scene.name;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        LoadMinigameSet("Minigame_Pack_01");

        //StartMinigameShuffle();
    }

    public void StartMinigameShuffle()
    {
        StartCoroutine(ChangeMinigameSequence());
    }

    /// <summary>
    /// Loads ALL minigames within the Minigames folder, regardless of specific set
    /// Use ONLY if we want bulk testing for minigames of all kinds
    /// </summary>
    public void LoadAllMinigames()
    {
        minigames = Resources.LoadAll("Minigames", typeof(MinigameObject));
    }

    /// <summary>
    /// Load a specific minigame set by folder name. Folder MUST be preset in order to work.
    /// Will load no minigames if none preset
    /// </summary>
    /// <param name="setName"></param>
    public void LoadMinigameSet(string setName)
    {
        string setPath = "Minigames/"+setName;
        minigames = Resources.LoadAll(setPath, typeof(MinigameObject));
    }

    public void RandomSceneSelector()
    {

        int newScene = UnityEngine.Random.Range(0, minigames.Length);
        //If there are more than 2 minigames in the collection, proceed with duplicate protection
        if(minigames.Length > 2)
        {
            if(newScene == currentSceneIndex)
            {
                Debug.LogWarning("Found a repeat, scene. Looping till no repeat");
                isRepeat = true;
                while (isRepeat)
                {
                    newScene = UnityEngine.Random.Range(0, minigames.Length);
                    isRepeat = newScene == currentSceneIndex;
                }
            }

        }
        else if(minigames.Length == 2) //There are 2 or less games, so just follow the randomness and don't account for duplicates
        {
            //Alternate between the 2 possible scenes
            //Current scene is 1, new scene is 0
            if(currentSceneIndex > 0)
            {
                newScene = 0;
            }
            else
            {
                newScene = 1;
            }
        }

        currentSceneIndex = newScene;
        Debug.Log(newScene);
        OnMinigameSelected(minigames[newScene] as MinigameObject);

    }

    void LoadNextMinigameInOrder()
    {

        Debug.Log(_currentGameIndex + " is the current game index: "+ minigames[_currentGameIndex].name);

        OnMinigameSelected(minigames[_currentGameIndex] as MinigameObject);
        _currentGameIndex++;

        if(_currentGameIndex == minigames.Length)
        {
            _currentGameIndex = 0;
        }
    }

    private void OnMinigameSelected(MinigameObject minigame)
    {
        activeMinigame = minigame;
        string sceneName = minigame.minigameScene.sceneName;
        sceneNameText.text = sceneName;
        LivesUI.text = "Lives: " + GlobalInstance.lives;
        ScoreUI.text = "Score: " + GlobalInstance.score;
        if(minigame.OverrideTimer)
        {
            minigameTimer.UpdateTimerValues(minigame.timerDuration, minigame.timerCountdown);
        }


            SceneManager.LoadScene(sceneName);
    }


    IEnumerator ChangeMinigameSequence()
    {
        minigameTimer.StopTimer();
        yield return new WaitForSeconds(3);
        //Close the curtains
        _animator.Play("EndRound");

        if(resultDidWin)
        {
            Debug.Log("Starting win sequence");
            yield return StartCoroutine(RunMinigameWinSequence());
        }
        //else
        //{
        //    yield return null;
        //}
        //yield return new WaitForSeconds(3);
        //Show if the point was awarded
        //Either lose a life or increase the number of the round
        //Wait a few seconds 
        //Load next minigame
            //RandomSceneSelector();
        LoadNextMinigameInOrder();
        yield return StartCoroutine(StartNextMinigameSequence());
        

    }
    IEnumerator StartNextMinigameSequence()
    {
        _animator.Play("StartRound");
        yield return new WaitForSeconds(1);
        MinigameCMD.TriggerMinigameIntro(); //Show the text instructions, reveal the minigame, start stuff
        //Wait for the intro to finsh, then start the minigame
        StartMinigame?.Invoke();
        //Lock out player input until after the countdown
        MinigameCMD.TriggerAfterMinigameIntro(); // Starting the minigame, enabling the player input, starting the timer
        minigameTimer.StartTimer();
        Debug.Log("Minigame has started");
    }

    IEnumerator RunMinigameFailSequence()
    {
        //MinigameCMD.FailMinigame(); // Remove lives, player losing animation, 
        //yield return WaitUntil()
        yield return null;
    }

    IEnumerator RunMinigameWinSequence()
    {
        MinigameCMD.TriggerBeforeScore();
        //In mingame win animations (taunts, cheers, sounds, etc)
        //Play the transition to the scoring screen
        //Wait for finishing the scoring screen animations and similar
        Debug.Log("Waiting for scoring to finish");
        StartCoroutine(RunScoringSequence());
        yield return new WaitUntil(() => finishedScoring == true); // Wait until the after score sequence is complete, animations and similar to finish from the minigame
        finishedScoring = false;
        Debug.Log("Scoring finished");
        yield return null;
    }

    IEnumerator RunScoringSequence()
    {
        //Set animation to scoring animation
        UpdateScore();
        yield return new WaitForSeconds(3);
        Debug.Log("Yay Yay scoring done");
        MinigameCMD.TriggerAfterScore();
        //yield return new WaitUntil(()=> _animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1 && _animator.IsInTransition(0) == false);
    }

    private void UpdateScore()
    {
        GlobalInstance.AddScore();
    }
    private void WinMinigame()
    {
        minigameTimer.StopTimer();
        StartCoroutine(RunMinigameWinSequence());
    }

    /// <summary>
    /// Internal function for setting the "finishedScoring" flag to parse after a minigame
    /// </summary>
    private void FinishScoring()
    {
        finishedScoring = true;
    }

    private void OnGameLose()
    {
        //Make sure the game doesn't shuffle again
        minigameTimer.StopTimer();
    }

    private void OnTimerExpired()
    {
        if(_disableTimerTimeout)
        {
            return;
        }
        if (activeMinigame.LoseOnTimeout)
        {
            //Send out the event that the game is lost
            GlobalInstance.RemoveLives();
            //GlobalInstance.OnGameLose?.Invoke();
            //When the timer expires, start the sequence to change the minigame
            StartCoroutine(ChangeMinigameSequence());
        }
        else
        {
            GlobalInstance.AddScore();
            StartCoroutine(ChangeMinigameSequence());
        }

    }
}
