using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Initializes game systems (ScoreManager, GameHUD).
/// Auto-initializes when game scene loads - no manual setup required.
/// </summary>
public class GameSetup : MonoBehaviour
{
    private static GameSetup _instance;

    private GameHUD _hud;
    private ScoreManager _scoreManager;

    /// <summary>
    /// Auto-initialize when any scene loads
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnSceneLoaded()
    {
        // Check if we're in a game scene (has Canvas)
        var canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) return;

        // Check if GameSetup already exists
        if (_instance != null) return;

        // Create GameSetup object
        var setupObj = new GameObject("GameSetup");
        _instance = setupObj.AddComponent<GameSetup>();
        DontDestroyOnLoad(setupObj);

        Debug.Log("[GameSetup] Auto-initialized");
    }

    private void Awake()
    {
        // 60 fps from the first frame: the boot screen and the hangar ran at the
        // mobile default of 30 until a plane spawned (plan 33 W5).
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        // Create ScoreManager
        CreateScoreManager();
    }

    private void Start()
    {
        // Find Canvas and create HUD
        var canvas = FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            CreateHUD(canvas);
        }
        else
        {
            Debug.LogError("[GameSetup] No Canvas found in scene!");
        }
    }

    private void CreateScoreManager()
    {
        // Check if ScoreManager already exists
        _scoreManager = FindObjectOfType<ScoreManager>();
        if (_scoreManager != null)
        {
            Debug.Log("[GameSetup] ScoreManager already exists");
            return;
        }

        // Create ScoreManager
        var scoreManagerObj = new GameObject("ScoreManager");
        _scoreManager = scoreManagerObj.AddComponent<ScoreManager>();
        DontDestroyOnLoad(scoreManagerObj);
        Debug.Log("[GameSetup] ScoreManager created");

        // Create MatchManager (round flow: kill target / time limit / restart)
        if (FindObjectOfType<MatchManager>() == null)
        {
            var matchManagerObj = new GameObject("MatchManager");
            matchManagerObj.AddComponent<MatchManager>();
            DontDestroyOnLoad(matchManagerObj);
            Debug.Log("[GameSetup] MatchManager created");
        }

        // Warm-up bot (server-only lifecycle; ticked by MatchManager)
        if (FindObjectOfType<BotManager>() == null)
        {
            var botManagerObj = new GameObject("BotManager");
            botManagerObj.AddComponent<BotManager>();
            DontDestroyOnLoad(botManagerObj);
            Debug.Log("[GameSetup] BotManager created");
        }

#if DOODLEBUGS_IAP
        // Plane skin entitlements (store init is best-effort - IAPManager
        // falls back to its PlayerPrefs cache if Unity IAP isn't configured yet)
        IAPManager.GetOrCreate();
#endif
    }

    private void CreateHUD(Canvas canvas)
    {
        // Check if HUD already exists
        _hud = FindObjectOfType<GameHUD>();
        if (_hud != null)
        {
            Debug.Log("[GameSetup] GameHUD already exists");
            return;
        }

        // Create HUD programmatically
        _hud = GameHUD.CreateHUD(canvas);
        Debug.Log("[GameSetup] GameHUD created");

        // Phone controls and the settings door: their own classes over the
        // same canvas (ROADMAP §3.9 - GameHUD stops growing). Both are inert
        // on desktop except the settings overlay itself.
        TouchControls.Create(canvas);
        SoloControls.Create(canvas);   // in-battle HOME corner (Prompts/27 WP5)
        NearbyToast.Create(canvas);    // 'PILOT NEARBY - JOIN' during solo (WP6)

        // Phone-first menus (Prompts/30): own canvas, own scale
        ThemeSettings.Boot();      // Prompts/31: the saved UI theme, before any screen is built
        MenuCanvas.Create();
        HangarScreen.Create();
        SettingsOverlay.Create();
        ServiceRecordScreen.Create();   // Prompts/38

        FlightTuning.Boot();
        WeaponProfile.Validate();
        UiThemeCatalog.Validate();
    }
}
