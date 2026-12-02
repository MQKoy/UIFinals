using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    enum State { Boot, MainMenu, Tutorial, Gameplay, Paused, Options, Credits }
    enum TutorialReturn { Gameplay, MainMenu, Pause }

    public ScreenPanel mainMenu;
    public ScreenPanel tutorial;
    public ScreenPanel gameplay;
    public ScreenPanel pause;
    public ScreenPanel options;
    public ScreenPanel credits;

    public MaskedTransition transition;
    public MainMenuController menuController;
    public TutorialController tutorialController;
    public HUDController hud;

    public Button playButton;
    public Button howToPlayButton;
    public Button menuOptionsButton;
    public Button creditsButton;
    public Button quitButton;

    public Button pauseButton;
    public Button resumeButton;
    public Button restartButton;
    public Button pauseHowToPlayButton;
    public Button pauseOptionsButton;
    public Button pauseMainMenuButton;

    public Button optionsBackButton;
    public Button creditsBackButton;

    const string TutorialSeenKey = "te_tutorial_seen";

    State state = State.Boot;
    State optionsReturn = State.MainMenu;
    TutorialReturn tutorialReturn = TutorialReturn.Gameplay;

    void Awake()
    {
        Time.timeScale = 1f;

        playButton.onClick.AddListener(OnPlay);
        howToPlayButton.onClick.AddListener(() => OpenTutorialFromMenu());
        menuOptionsButton.onClick.AddListener(() => OpenOptions(State.MainMenu));
        creditsButton.onClick.AddListener(OpenCredits);
        quitButton.onClick.AddListener(OnQuit);

        pauseButton.onClick.AddListener(PauseGame);
        resumeButton.onClick.AddListener(ResumeGame);
        restartButton.onClick.AddListener(RestartGame);
        pauseHowToPlayButton.onClick.AddListener(OpenTutorialFromPause);
        pauseOptionsButton.onClick.AddListener(() => OpenOptions(State.Paused));
        pauseMainMenuButton.onClick.AddListener(ReturnToMainMenu);

        optionsBackButton.onClick.AddListener(CloseOptions);
        creditsBackButton.onClick.AddListener(CloseCredits);

        tutorialController.Finished += OnTutorialFinished;
    }

    void Start()
    {
        mainMenu.Hide(true);
        tutorial.Hide(true);
        gameplay.Hide(true);
        pause.Hide(true);
        options.Hide(true);
        credits.Hide(true);

        transition.Boot(() =>
        {
            mainMenu.Show(true);
            menuController.PlayEntrance();
            state = State.MainMenu;
        });
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (transition.IsPlaying) return;
        if (!InputCompat.Pressed(InputCompat.Act.Pause)) return;

        switch (state)
        {
            case State.Gameplay: PauseGame(); break;
            case State.Paused: ResumeGame(); break;
            case State.Options: CloseOptions(); break;
            case State.Credits: CloseCredits(); break;
        }
    }

    void OnPlay()
    {
        if (transition.IsPlaying || state != State.MainMenu) return;

        bool seen = PlayerPrefs.GetInt(TutorialSeenKey, 0) == 1;
        transition.Play(() =>
        {
            mainMenu.Hide(true);
            if (seen) StartGameplay();
            else
            {
                tutorialReturn = TutorialReturn.Gameplay;
                ShowTutorial(true);
            }
        });
    }

    void OpenTutorialFromMenu()
    {
        if (transition.IsPlaying || state != State.MainMenu) return;
        transition.Play(() =>
        {
            mainMenu.Hide(true);
            tutorialReturn = TutorialReturn.MainMenu;
            ShowTutorial(true);
        });
    }

    void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ShowTutorial(bool instant)
    {
        state = State.Tutorial;
        tutorial.Show(instant);
        tutorialController.Begin();
    }

    void OpenTutorialFromPause()
    {
        if (state != State.Paused) return;
        tutorialReturn = TutorialReturn.Pause;
        pause.Hide(false);
        ShowTutorial(false);
    }

    void OnTutorialFinished()
    {
        if (state != State.Tutorial || transition.IsPlaying) return;
        PlayerPrefs.SetInt(TutorialSeenKey, 1);
        PlayerPrefs.Save();

        switch (tutorialReturn)
        {
            case TutorialReturn.Gameplay:
                transition.Play(() =>
                {
                    tutorial.Hide(true);
                    StartGameplay();
                });
                break;
            case TutorialReturn.MainMenu:
                transition.Play(() =>
                {
                    tutorial.Hide(true);
                    ShowMainMenu();
                });
                break;
            case TutorialReturn.Pause:
                tutorial.Hide(false);
                pause.Show(false);
                state = State.Paused;
                break;
        }
    }

    void StartGameplay()
    {
        Time.timeScale = 1f;
        hud.ResetState();
        gameplay.Show(true);
        hud.Begin();
        state = State.Gameplay;
    }

    void PauseGame()
    {
        if (state != State.Gameplay || transition.IsPlaying) return;
        state = State.Paused;
        hud.Halt();
        Time.timeScale = 0f;
        pause.Show(false);
    }

    void ResumeGame()
    {
        if (state != State.Paused) return;
        state = State.Gameplay;
        pause.Hide(false, () =>
        {
            Time.timeScale = 1f;
            hud.Resume();
        });
    }

    void RestartGame()
    {
        if (state != State.Paused) return;
        state = State.Gameplay;
        pause.Hide(false, () =>
        {
            Time.timeScale = 1f;
            hud.ResetState();
            hud.Begin();
        });
    }

    void ReturnToMainMenu()
    {
        if (state != State.Paused || transition.IsPlaying) return;
        transition.Play(() =>
        {
            pause.Hide(true);
            gameplay.Hide(true);
            hud.Halt();
            Time.timeScale = 1f;
            ShowMainMenu();
        });
    }

    void ShowMainMenu()
    {
        mainMenu.Show(true);
        menuController.PlayEntrance();
        state = State.MainMenu;
    }

    void OpenOptions(State from)
    {
        if (transition.IsPlaying) return;
        if (state != State.MainMenu && state != State.Paused) return;
        optionsReturn = from;
        state = State.Options;
        options.Show(false);
    }

    void CloseOptions()
    {
        if (state != State.Options) return;
        state = optionsReturn;
        options.Hide(false);
    }

    void OpenCredits()
    {
        if (transition.IsPlaying || state != State.MainMenu) return;
        state = State.Credits;
        credits.Show(false);
    }

    void CloseCredits()
    {
        if (state != State.Credits) return;
        state = State.MainMenu;
        credits.Hide(false);
    }
}
