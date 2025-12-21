using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities; // Required for onAnyButtonPress
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Assets")]
    [SerializeField] private GameObject[] m_CharacterPrefabs;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        // Auto-load characters
        m_CharacterPrefabs = Resources.LoadAll<GameObject>("Characters");
        Debug.Log($"GameManager: Loaded {m_CharacterPrefabs.Length} character prefabs from Resources/Characters.");
    }

    private void Start()
    {
        // Start listening regardless of scene (simplification)
        ListenForInput();
    }
    
    // Check scene load to re-trigger listening if we go back to menu
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Re-arm listener on new scene
        ListenForInput();
    }

    private void ListenForInput()
    {
        // Configure a one-time callback for any button press
        InputSystem.onAnyButtonPress.CallOnce(OnAnyInput);
    }

    private void OnAnyInput(InputControl control)
    {
        if (!Application.isPlaying) return; // Prevent Editor errors

        string currentScene = SceneManager.GetActiveScene().name;
        // Debug.Log($"Input received in {currentScene} from: {control.device.displayName}");

        if (currentScene == "Start Menu")
        {
            Debug.Log("Loading Character Selection...");
            SceneManager.LoadScene("Character Selection");
        }
        else if (currentScene == "Character Selection")
        {
            HandleSelectionJoin();
        }
    }

    private void HandleSelectionJoin()
    {
        // Simple logic: Find Player 1 panel and spawn Warrior (Reference 0)
        GameObject p1Panel = GameObject.Find("Player 1");
        if (p1Panel)
        {
            // 1. Hide 'Press to Join' text (assuming it's a child named 'Press to Join')
            Transform pressText = p1Panel.transform.Find("Press to Join");
            if (pressText) pressText.gameObject.SetActive(false);

            // 2. Spawn Character if not already there
            if (m_CharacterPrefabs != null && m_CharacterPrefabs.Length > 0)
            {
                // Check if we already spawned it to avoid duplicates
                if (p1Panel.transform.Find("CharacterVisual") == null) 
                {
                    // Find Warrior specifically or just use first one
                    GameObject prefabToSpawn = m_CharacterPrefabs[0]; 
                    foreach(var p in m_CharacterPrefabs) if(p.name.Contains("Warrior")) prefabToSpawn = p;

                    GameObject go = Instantiate(prefabToSpawn, p1Panel.transform);
                    go.name = "CharacterVisual";
                    
                    // User-defined manual fixes for visibility:
                    go.transform.localPosition = new Vector3(0, -50, 0); 
                    go.transform.localScale = new Vector3(70, 70, 1);
                    
                    // 3. Disable Physics
                    var rb = go.GetComponent<Rigidbody>();
                    if (rb) rb.isKinematic = true;
                    
                    // 4. Set Layer to UI (5)
                    SetLayerRecursively(go, 5); 

                    // 5. Fix Sprite Sorting (Ensure it draws on top of UI elements if they are on the same Z plane)
                    var sr = go.GetComponent<SpriteRenderer>();
                    if (sr)
                    {
                        sr.sortingOrder = 10; // Value > 0 to likely pop in front of default canvas elements
                        // sr.sortingLayerName = "UI"; // Optional: Uncomment if you have a specific UI sorting layer
                    }
                    // Also check children for sprites (e.g. shadows, weapons)
                    foreach(var childSr in go.GetComponentsInChildren<SpriteRenderer>())
                    {
                        childSr.sortingOrder += 10;
                    }

                    Debug.Log($"Character spawned for Player 1 at {go.transform.position}");
                }
            }
            else
            {
                Debug.LogError("No Character Prefabs found in Resources/Characters!");
            }
        }
        else
        {
            Debug.LogError("Could not find 'Player 1' GameObject in scene.");
        }
        
        // Re-listen for potential Player 2 join (future proofing) or just keep listening
        ListenForInput();
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}
