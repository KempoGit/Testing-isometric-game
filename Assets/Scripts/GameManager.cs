using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities; // Required for onAnyButtonPress
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Only if we are in Start Menu, listen for any key
        if (SceneManager.GetActiveScene().name == "Start Menu")
        {
            ListenForInput();
        }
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
        if (scene.name == "Start Menu")
        {
            ListenForInput();
        }
    }

    private void ListenForInput()
    {
        // Configure a one-time callback for any button press
        InputSystem.onAnyButtonPress.CallOnce(OnAnyInput);
    }

    private void OnAnyInput(InputControl control)
    {
        Debug.Log($"Input received from: {control.device.displayName}. Loading Character Selection...");
        SceneManager.LoadScene("Character Selection");
    }
}
