using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Input Settings")]
    [Tooltip("Input Action for movement (Vector2)")]
    [SerializeField] private InputActionReference m_MoveAction;
    [Tooltip("Input Action for jumping (Button)")]
    [SerializeField] private InputActionReference m_JumpAction;
    [Tooltip("Input Action for dashing (Button)")]
    [SerializeField] private InputActionReference m_DashAction;

    [Header("Movement Settings")]
    [SerializeField] private float m_Speed = 5f;
    
    [Header("Jump Settings")]
    [SerializeField] private float m_JumpForce = 5f;
    [SerializeField] private float m_GroundCheckDistance = 0.2f;
    [SerializeField] private LayerMask m_GroundLayer;

    [Header("Dash Settings")]
    [SerializeField] private float m_DashForce = 10f;
    [SerializeField] private float m_DashDuration = 0.2f;
    [SerializeField] private float m_DashCooldown = 1f;

    private Rigidbody m_Rigidbody;
    private bool m_IsGrounded;
    private bool m_IsDashing;
    private float m_DashTimer;
    private float m_DashCooldownTimer;
    private Vector3 m_DashDirection;

    #region Unity Lifecycle

    private void Awake()
    {
        m_Rigidbody = GetComponent<Rigidbody>();
        
        // Ensure Rigidbody settings are correct for a character
        if (m_Rigidbody != null)
        {
            m_Rigidbody.freezeRotation = true;
            m_Rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void OnEnable()
    {
        // Enable input actions if they are assigned
        if (m_MoveAction != null) m_MoveAction.action.Enable();
        if (m_JumpAction != null) m_JumpAction.action.Enable();
        if (m_DashAction != null) m_DashAction.action.Enable();
    }

    private void OnDisable()
    {
        // Disable input actions
        if (m_MoveAction != null) m_MoveAction.action.Disable();
        if (m_JumpAction != null) m_JumpAction.action.Disable();
        if (m_DashAction != null) m_DashAction.action.Disable();
    }

    private void Update()
    {
        HandleInput();
        CheckGroundStatus();
        HandleDashTimers();
    }

    private void FixedUpdate()
    {
        if (!m_IsDashing)
        {
            Move();
        }
        else
        {
            DashMovement();
        }
    }

    #endregion

    #region Private Methods

    private void HandleInput()
    {
        if (m_IsDashing) return;

        // Jump Input
        if (m_JumpAction != null && m_JumpAction.action.WasPressedThisFrame() && m_IsGrounded)
        {
            Jump();
        }

        // Dash Input
        if (m_DashAction != null && m_DashAction.action.WasPressedThisFrame() && m_DashCooldownTimer <= 0)
        {
            StartDash();
        }
    }

    private void Move()
    {
        if (m_MoveAction == null) return;

        Vector2 input = m_MoveAction.action.ReadValue<Vector2>();
        
        // Convert 2D input to 3D movement (assuming Isometric view where Up is +Z and Right is +X)
        // Adjust this Vector3 construction if camera is rotated differently. 
        // For a standard isometric view, input.y often maps to Z.
        Vector3 movement = new Vector3(input.x, 0, input.y);

        // Normalize to prevent faster diagonal movement
        if (movement.magnitude > 1f)
        {
            movement.Normalize();
        }

        // Apply Velocity
        Vector3 targetVelocity = movement * m_Speed;
        targetVelocity.y = m_Rigidbody.linearVelocity.y; // Preserve gravity
        m_Rigidbody.linearVelocity = targetVelocity;

    // Rotation
        if (input.x > 0.01f)
        {
            transform.rotation = Quaternion.Euler(0, 0, 0); 
        }
        else if (input.x < -0.01f)
        {
            transform.rotation = Quaternion.Euler(0, 180, 0);
        }
    }

    private void Jump()
    {
        // Reset vertical velocity for consistent jump height
        Vector3 velocity = m_Rigidbody.linearVelocity;
        velocity.y = 0;
        m_Rigidbody.linearVelocity = velocity;
        
        m_Rigidbody.AddForce(Vector3.up * m_JumpForce, ForceMode.Impulse);
    }

    private void StartDash()
    {
        m_IsDashing = true;
        m_DashTimer = m_DashDuration;
        m_DashCooldownTimer = m_DashCooldown;

        // Dash in current movement direction, or forward if standing still
        Vector2 input = m_MoveAction.action.ReadValue<Vector2>();
        if (input.sqrMagnitude > 0.01f)
        {
            m_DashDirection = new Vector3(input.x, 0, input.y).normalized;
        }
        else
        {
            m_DashDirection = transform.forward;
        }
    }

    private void DashMovement()
    {
        // Apply high velocity in dash direction
        Vector3 dashVelocity = m_DashDirection * m_DashForce;
        // Keep vertical velocity 0 during dash for "ground dash", or assume gravity affects it? 
        // Let's keep gravity affecting it slightly or just override y. 
        // Usually dash is horizontal.
        dashVelocity.y = 0f; 
        m_Rigidbody.linearVelocity = dashVelocity;
    }

    private void HandleDashTimers()
    {
        if (m_DashCooldownTimer > 0)
        {
            m_DashCooldownTimer -= Time.deltaTime;
        }

        if (m_IsDashing)
        {
            m_DashTimer -= Time.deltaTime;
            if (m_DashTimer <= 0)
            {
                m_IsDashing = false;
                // Stop momentum at end of dash? Or let it carry? 
                // Let's briefly dampen it to avoid sliding excessively
                Vector3 velocity = m_Rigidbody.linearVelocity;
                velocity.x *= 0.1f;
                velocity.z *= 0.1f;
                m_Rigidbody.linearVelocity = velocity;
            }
        }
    }

    private void CheckGroundStatus()
    {
        // Simple Raycast from center downwards
        // Adjust origin slightly up to avoid self-collision at feet if origin is at bottom
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        m_IsGrounded = Physics.Raycast(origin, Vector3.down, m_GroundCheckDistance + 0.1f, m_GroundLayer);
    }

    #endregion

    #region Editor Debugging
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        // Draw ground check ray
        Gizmos.color = Color.green;
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        Gizmos.DrawLine(origin, origin + Vector3.down * (m_GroundCheckDistance + 0.1f));
    }
#endif
    #endregion
}
