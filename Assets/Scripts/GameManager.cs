using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    #region Singleton
    public static GameManager Instance { get; private set; }
    #endregion

    #region Constants
    private const string SCENE_START_MENU = "Start Menu";
    private const string SCENE_CHARACTER_SELECTION = "Character Selection";
    private const string PLAYER_PANEL_PREFIX = "Player ";
    private const string PRESS_TO_JOIN_TEXT_NAME = "Press to Join";
    private const string CHARACTER_VISUAL_NAME = "CharacterVisual";
    private const string RESOURCES_CHARACTERS_PATH = "Characters";

    private const int MAX_PLAYERS = 2;
    private const int UI_LAYER = 5;
    private const int SORTING_ORDER_BASE = 10;
    
    // UI Visual Adjustments
    private readonly Vector3 VISUAL_LOCAL_POSITION = new Vector3(0, -50, 0);
    private readonly Vector3 VISUAL_LOCAL_SCALE = new Vector3(70, 70, 1);
    #endregion

    #region Fields
    [Header("Assets")]
    [SerializeField] private GameObject[] m_CharacterPrefabs;

    // Devices registered to players. Index 0 = Player 1, Index 1 = Player 2.
    private List<InputDevice> m_RegisteredDevices = new List<InputDevice>();
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        InitializeSingleton();
        AutoLoadCharacters();
    }

    private void Start()
    {
        InputSystem.onAnyButtonPress.CallOnce(HandleAnyInput);
    }
    
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    #endregion

    #region Event Handlers
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == SCENE_START_MENU)
        {
            m_RegisteredDevices.Clear();
        }
        
        // Re-subscribe to input
        InputSystem.onAnyButtonPress.CallOnce(HandleAnyInput);
    }

    private void HandleAnyInput(InputControl control)
    {
        if (!Application.isPlaying) return;

        InputDevice device = control.device;
        if (device == null)
        {
            InputSystem.onAnyButtonPress.CallOnce(HandleAnyInput);
            return;
        }

        string currentScene = SceneManager.GetActiveScene().name;

        // 1. Try to register the device (or find existing player index)
        int playerIndex = RegisterOrGetPlayerIndex(device);

        // 2. Handle Scene Logic based on result
        if (playerIndex != -1)
        {
            if (currentScene == SCENE_START_MENU)
            {
                // Any registered input triggers transition
                SceneManager.LoadScene(SCENE_CHARACTER_SELECTION);
            }
            else if (currentScene == SCENE_CHARACTER_SELECTION)
            {
                // Ensure visual is spawned for this player
                SpawnCharacterVisualForPlayer(playerIndex + 1); // 1-based for UI
            }
        }

        // Keep listening
        InputSystem.onAnyButtonPress.CallOnce(HandleAnyInput);
    }
    #endregion

    #region Core Logic
    private void InitializeSingleton()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void AutoLoadCharacters()
    {
        m_CharacterPrefabs = Resources.LoadAll<GameObject>(RESOURCES_CHARACTERS_PATH);
    }

    /// <summary>
    /// Registers a new device if slots are available, or returns the index of an existing one.
    /// Handles unifying Keyboard and Mouse as a single logical player.
    /// </summary>
    /// <returns>Player Index (0-based) or -1 if full/ignored.</returns>
    private int RegisterOrGetPlayerIndex(InputDevice device)
    {
        bool isKeyboardOrMouse = (device is Keyboard || device is Mouse);

        // Check if device is already directly registered
        if (m_RegisteredDevices.Contains(device))
        {
            return m_RegisteredDevices.IndexOf(device);
        }

        // Check for Keyboard/Mouse pair unification
        if (isKeyboardOrMouse)
        {
            for (int i = 0; i < m_RegisteredDevices.Count; i++)
            {
                if (m_RegisteredDevices[i] is Keyboard || m_RegisteredDevices[i] is Mouse)
                {
                    // Found existing Keyboard/Mouse player -> Return their index
                    return i;
                }
            }
        }

        // New Device: Check Max Players
        if (m_RegisteredDevices.Count >= MAX_PLAYERS)
        {
            return -1;
        }

        // Register New Player
        m_RegisteredDevices.Add(device);
        return m_RegisteredDevices.Count - 1;
    }

    private void SpawnCharacterVisualForPlayer(int uiPlayerIndex)
    {
        GameObject panelObj = GameObject.Find($"{PLAYER_PANEL_PREFIX}{uiPlayerIndex}");
        if (panelObj == null) return;

        // 1. Hide Join Prompt
        Transform joinText = panelObj.transform.Find(PRESS_TO_JOIN_TEXT_NAME);
        if (joinText) joinText.gameObject.SetActive(false);

        // 2. Check if already spawned
        if (panelObj.transform.Find(CHARACTER_VISUAL_NAME)) return;

        // 3. Find Prefab (Warrior by default)
        GameObject prefabToSpawn = GetWarriorPrefab();
        if (prefabToSpawn == null) return;

        // 4. Instantiate and Setup
        GameObject characterVisual = Instantiate(prefabToSpawn, panelObj.transform);
        SetupCharacterVisual(characterVisual);
    }

    private GameObject GetWarriorPrefab()
    {
        if (m_CharacterPrefabs == null || m_CharacterPrefabs.Length == 0) return null;

        // Prefer "Warrior", fallback to first
        foreach (var p in m_CharacterPrefabs)
        {
            if (p.name.Contains("Warrior")) return p;
        }
        return m_CharacterPrefabs[0];
    }

    private void SetupCharacterVisual(GameObject visual)
    {
        visual.name = CHARACTER_VISUAL_NAME;
        visual.transform.localPosition = VISUAL_LOCAL_POSITION;
        visual.transform.localScale = VISUAL_LOCAL_SCALE;

        // Physics
        var rb = visual.GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = true;

        // Layer
        SetLayerRecursively(visual, UI_LAYER);

        // Sorting Order
        AdjustSortingOrder(visual);
    }

    private void AdjustSortingOrder(GameObject visual)
    {
        var sr = visual.GetComponent<SpriteRenderer>();
        if (sr) sr.sortingOrder = SORTING_ORDER_BASE;

        foreach (var childSr in visual.GetComponentsInChildren<SpriteRenderer>())
        {
            childSr.sortingOrder += SORTING_ORDER_BASE;
        }
    }
    
    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
    #endregion
}
