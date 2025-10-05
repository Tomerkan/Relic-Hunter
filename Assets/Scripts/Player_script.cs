using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Player_script : MonoBehaviour
{
    [Header("Movement")]
    CharacterController controller;
    public Transform cameraTransform;
    public float playerSpeed = 5;
    public float mouseSensative = 3;
    Vector2 look;
    public Vector3 velocity;
    float mass = 1f;
    public float jumpSpeed = 5f;

    [Header("Stealth")]
    public float stealthSpeedMultiplier = 0.3f;
    public bool isStealth = false;
    private float currentSpeedMultiplier = 1f;

    [Header("Key Collection")]
    public int keysCollected = 0;
    public int totalKeys = 4;
    public Text keyCounterText;
    public Text keyAcquiredText;
    public float messageDisplayTime = 2f;

    // Animation variables
    private Animator animator;
    private Vector3 lastPosition;

    // Events for future enemy integration
    public static event Action<bool> OnStealthStateChanged;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        if (animator == null)
        {
            Debug.LogWarning("Player: No Animator component found!");
        }

        lastPosition = transform.position;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        UpdateKeyCounter();

        if (keyAcquiredText != null)
        {
            keyAcquiredText.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        UpdateLook();
        UpdateStealth();
        UpdateMovement();
        UpdateGravity();
        UpdateAnimations();
    }

    private void UpdateLook()
    {
        look.x += Input.GetAxis("Mouse X") * mouseSensative;
        look.y += Input.GetAxis("Mouse Y") * mouseSensative;
        look.y = Mathf.Clamp(look.y, -90, 90);
        cameraTransform.localRotation = Quaternion.Euler(-look.y, 0, 0);
        transform.localRotation = Quaternion.Euler(0, look.x, 0);
    }

    private void UpdateStealth()
    {
        bool wasInStealth = isStealth;
        isStealth = Input.GetKey(KeyCode.Q);
        currentSpeedMultiplier = isStealth ? stealthSpeedMultiplier : 1f;

        if (wasInStealth != isStealth)
        {
            OnStealthStateChanged?.Invoke(isStealth);
            Debug.Log(isStealth ? "Entered Stealth Mode" : "Exited Stealth Mode");
        }
    }

    private void UpdateMovement()
    {
        var x = Input.GetAxis("Horizontal");
        var z = Input.GetAxis("Vertical");
        var input = new Vector3();
        input += transform.forward * z;
        input += transform.right * x;
        input = Vector3.ClampMagnitude(input, 1);

        if (Input.GetButtonDown("Jump") && controller.isGrounded)
        {
            velocity.y += jumpSpeed;
        }

        float effectiveSpeed = playerSpeed * currentSpeedMultiplier;
        controller.Move((input * effectiveSpeed + velocity) * Time.deltaTime);
    }

    private void UpdateGravity()
    {
        var gravity = Physics.gravity * mass * Time.deltaTime;
        velocity.y = controller.isGrounded ? -1 : velocity.y + gravity.y;
    }

    private void UpdateAnimations()
    {
        if (animator == null) return;

        var x = Input.GetAxis("Horizontal");
        var z = Input.GetAxis("Vertical");
        bool hasInput = Mathf.Abs(x) > 0.1f || Mathf.Abs(z) > 0.1f;

        if (isStealth)
        {
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsCrouching", true);
        }
        else if (hasInput)
        {
            animator.SetBool("IsWalking", true);
            animator.SetBool("IsCrouching", false);
        }
        else
        {
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsCrouching", false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Key"))
        {
            CollectKey(other.gameObject);
        }
    }

    private void CollectKey(GameObject keyObject)
    {
        keysCollected++;
        UpdateKeyCounter();
        ShowKeyAcquiredMessage();

        // Destroy the key object so it can't be collected again
        Destroy(keyObject);

        Debug.Log($"Key collected! Total keys: {keysCollected}/{totalKeys}");
    }

    private void UpdateKeyCounter()
    {
        if (keyCounterText != null)
        {
            keyCounterText.text = $"Keys: {keysCollected}/{totalKeys}";
        }
    }

    private void ShowKeyAcquiredMessage()
    {
        if (keyAcquiredText != null)
        {
            keyAcquiredText.text = "Key Acquired!";
            keyAcquiredText.gameObject.SetActive(true);
            StartCoroutine(HideMessageAfterDelay());
        }
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSeconds(messageDisplayTime);
        if (keyAcquiredText != null)
        {
            keyAcquiredText.gameObject.SetActive(false);
        }
    }

    public bool IsInStealth()
    {
        return isStealth;
    }

    public float GetCurrentMovementSpeed()
    {
        var x = Input.GetAxis("Horizontal");
        var z = Input.GetAxis("Vertical");
        var inputMagnitude = new Vector2(x, z).magnitude;
        return playerSpeed * currentSpeedMultiplier * Mathf.Clamp01(inputMagnitude);
    }

    public bool HasAllKeys()
    {
        return keysCollected >= totalKeys;
    }

    public int GetKeysCollected()
    {
        return keysCollected;
    }
}