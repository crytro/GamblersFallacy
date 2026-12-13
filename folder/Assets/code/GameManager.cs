using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public bool play;
    private static readonly WaitForSeconds _waitForSeconds1 = new(1f);
    public TextMeshProUGUI timertext;
    public TextMeshProUGUI playScore;
    public TextMeshProUGUI endScore;
    public TextMeshProUGUI cranksUI;
    public Slider bgmSlider;
    public Slider sfxSlider;

    public float timer;
    public List<float> CrankUpTime = new() { 7f, 10f, 15f, 20f, 25f, 30f, 40f, 50f };
    public float cranks;
    public float score;
    public GameObject start_ui;
    public GameObject end_ui;
    public GameObject play_ui;


    public float camShake;

    [Header("Crank 11 RGB Effect")]
    public float rgbCycleSpeed = 0.8f;

    Color defaultCranksColor = Color.yellow;

    [Header("Pause Settings")]
    public GameObject pausePanel;
    private bool isPaused = false;
    private bool wasPlayingBeforePause = false;




    public void TogglePause()
    {
        if (!play && !isPaused) return;

        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        wasPlayingBeforePause = play;
        play = false;
        Time.timeScale = 0f; // Freezes all coroutines, timers, and animations

        if (pausePanel != null) pausePanel.SetActive(true);
        if (AudioManager.Instance != null)
        {
            if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(AudioManager.Instance.musicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.Instance.sfxVolume);
        }

    }

    public void ResumeGame()
    {
        isPaused = false;
        play = wasPlayingBeforePause;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
    }


    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        start_ui.SetActive(true);

        if (Instance != null && Instance != this)
        {

            Destroy(gameObject);
            return;
        }


        Instance = this;

    }



    public void OnStart()
    {

        cranks = 0f;
        score = 0f;
        timer = 60f;
        start_ui.SetActive(false);
        end_ui.SetActive(false);
        play_ui.SetActive(true);
        play = true;
        StartCoroutine(UpdateTimer());

    }

    private IEnumerator UpdateTimer()
    {
        while (timer > 1f)
        {
            if (!play) break;
            UpdateTimerUI();
            UpdateScoreUI();
            foreach (float i in CrankUpTime)
            {
                if (timer == i)
                {
                    cranks++;
                    UpdateCranksUI();
                }
            }
            yield return _waitForSeconds1;
            timer--;
        }
        UpdateTimerUI();
        if (play) endRun(0f);
        yield return null;


        yield return null;
    }

    void UpdateTimerUI()
    {
        if (timertext != null)
        {
            timertext.SetText(timer.ToString());
        }
    }

    void UpdateScoreUI()
    {
        if (playScore != null)
        {
            playScore.SetText(score.ToString());
        }
    }


    void UpdateCranksUI()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.crankUpClip, 0.9f, 0f, 0f);

        if (cranksUI == null) return;

        if (cranks >= 11f)
        {
            cranksUI.text = "MAX";
        }
        else
        {

            cranksUI.color = defaultCranksColor;
            cranksUI.text = string.Concat(System.Linq.Enumerable.Repeat("<sprite=0>", Mathf.RoundToInt(cranks)));
        }
    }
    public void endRun(float cause)
    {
        play = false;
        play_ui.SetActive(false);
        end_ui.SetActive(true);
        if (cause == 1) endScore.text = "(skill issue)Score: " + score.ToString();
        else endScore.text = "(ohoho till the end)Score: " + score.ToString();

        if (cause == 1f)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayGameOver();
        }
        else
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayWin();
        }

    }

    public void restartrun()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        PlayerFigthing.Instance.restart();
        EnemyManager.Instance.ResetEnemies();
        Instance.OnStart();
    }



    public float GetChaosIntensity()
    {
        if (cranks < 7f)
        {

            return 4f + (cranks - 1f) * 1f;
        }
        else if (cranks < 9f)
        {

            return 13f;
        }
        else if (cranks < 11f)
        {

            return 20f;
        }
        else
        {

            return 32f;
        }
    }


    void Update()
    {
        if (play && cranks >= 11f && cranksUI != null)
        {

            float hue = Mathf.Repeat(Time.time * rgbCycleSpeed, 1f);
            cranksUI.color = Color.HSVToRGB(hue, 1f, 1f);
        }
    }


}
