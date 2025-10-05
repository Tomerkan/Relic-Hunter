using System.Collections;
using UnityEngine;

public class Outside_guard_script : MonoBehaviour
{
    [Header("AI Movement")]
    public float moveSpeed = 6;
    public float rotationSpeed = 1;
    private int minDistance = 5;
    private Transform target;

    [Header("Waypoint Patrol")]
    public Transform[] waypoints;
    public float patrolSpeed = 3;
    public float waitTimeAtWaypoint = 2f;
    int currentWaypoint;
    private bool isWaiting = false;

    [Header("Player Detection")]
    public float detectionRadius = 10f;
    public float closeDetectionDistance = 2f; // Always detect within 2 meters
    public float losePlayerDistance = 15f; // Stop chasing if player gets too far
    public float losePlayerTime = 5f; // Time before returning to patrol after losing player

    [Header("Chase Settings")]
    public float chaseSpeed = 8f;

    // AI states
    public enum AIState
    {
        Patrol,
        Pursuit,
        SearchLastKnown
    }
    private AIState currentState = AIState.Patrol;

    // Private variables
    private Transform player;
    private Player_script playerScript;
    private Vector3 lastKnownPlayerPosition;
    private Coroutine losePlayerCoroutine;

    // Animation variables
    private Animator animator;
    private Vector3 lastPosition;

    void Start()
    {
        // Get the Animator component
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogWarning($"{gameObject.name}: No Animator component found!");
        }

        // Initialize position tracking
        lastPosition = transform.position;

        // Find the player in the scene
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerScript = playerObject.GetComponent<Player_script>();
            target = player;
        }
        else
        {
            Debug.LogWarning("Player not found! Make sure the player GameObject has the 'Player' tag.");
        }

        // Subscribe to stealth state changes
        Player_script.OnStealthStateChanged += OnPlayerStealthChanged;

        // Initialize patrol if waypoints exist
        if (waypoints.Length > 0)
        {
            currentState = AIState.Patrol;
            moveSpeed = patrolSpeed;
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        Player_script.OnStealthStateChanged -= OnPlayerStealthChanged;
    }

    void Update()
    {
        if (player == null) return;

        // Check for player detection first
        CheckPlayerDetection();

        // Execute current AI state
        switch (currentState)
        {
            case AIState.Patrol:
                Patrol();
                break;
            case AIState.Pursuit:
                Pursuit();
                break;
            case AIState.SearchLastKnown:
                SearchLastKnown();
                break;
        }

        // Update animations
        UpdateAnimations();
    }

    private void UpdateAnimations()
    {
        if (animator == null) return;

        // Check if the guard is moving
        Vector3 currentPosition = transform.position;
        Vector3 movementThisFrame = currentPosition - lastPosition;
        movementThisFrame.y = 0; // Ignore vertical movement

        bool isMoving = movementThisFrame.magnitude > 0.01f;

        // Determine animation state based on AI state and movement
        if (!isMoving || isWaiting)
        {
            // Not moving or waiting at waypoint - play Idle
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsRunning", false);
        }
        else if (currentState == AIState.Patrol || currentState == AIState.SearchLastKnown)
        {
            // Moving during patrol or searching - play Walking
            animator.SetBool("IsWalking", true);
            animator.SetBool("IsRunning", false);
        }
        else if (currentState == AIState.Pursuit)
        {
            // Chasing player - play Running
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsRunning", true);
        }

        // Update last position for next frame
        lastPosition = currentPosition;
    }

    private void CheckPlayerDetection()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        bool playerInStealth = playerScript != null ? playerScript.IsInStealth() : false;

        // Always detect if player is within close detection distance
        bool closeDetection = distanceToPlayer <= closeDetectionDistance;

        // Normal detection: within radius and not in stealth
        bool normalDetection = distanceToPlayer <= detectionRadius && !playerInStealth;

        // Start chasing if either detection condition is met
        if ((closeDetection || normalDetection) && currentState == AIState.Patrol)
        {
            StartPursuit();
        }

        // Stop chasing if player gets too far away
        if (currentState == AIState.Pursuit && distanceToPlayer > losePlayerDistance)
        {
            LosePlayer();
        }

        // Update last known position if we can see the player
        if (closeDetection || normalDetection)
        {
            lastKnownPlayerPosition = player.position;

            // If we were searching and found the player again, resume pursuit
            if (currentState == AIState.SearchLastKnown)
            {
                currentState = AIState.Pursuit;
                moveSpeed = chaseSpeed;
                target = player;
            }
        }
    }

    void Patrol()
    {
        if (waypoints.Length == 0 || isWaiting) return;

        Vector3 targetWaypoint = waypoints[currentWaypoint].position;
        Vector3 direction = targetWaypoint - transform.position;
        direction.y = 0;

        // Rotate towards waypoint
        if (direction.magnitude > 0.1f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
        }

        // Move towards waypoint
        if (direction.magnitude > 1f)
        {
            Vector3 moveVector = direction.normalized * patrolSpeed * Time.deltaTime;
            transform.position += moveVector;
        }
        else
        {
            // Reached waypoint, wait and then move to next
            StartCoroutine(WaitAtWaypoint());
        }
    }

    void Pursuit()
    {
        int iterationAhead = 30;
        Vector3 targetSpeed = GetPlayerVelocity();

        Vector3 targetFuturePosition = target.transform.position + (targetSpeed * iterationAhead);
        Vector3 direction = targetFuturePosition - transform.position;
        direction.y = 0;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
        if (direction.magnitude > minDistance)
        {
            Vector3 moveVector = direction.normalized * moveSpeed * Time.deltaTime;
            transform.position += moveVector;
        }
    }

    void SearchLastKnown()
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0;
        float distance = direction.magnitude;

        // Use arrive behavior to smoothly approach last known position
        float decelerationFactor = distance / 5;
        float speed = moveSpeed * decelerationFactor;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
        Vector3 moveVector = direction.normalized * Time.deltaTime * speed;
        transform.position += moveVector;
    }

    // Helper method to estimate player velocity
    private Vector3 GetPlayerVelocity()
    {
        // Simple estimation - you can enhance this by tracking player movement over time
        if (playerScript != null)
        {
            return playerScript.GetCurrentMovementSpeed() * transform.forward; // Basic estimation
        }
        return Vector3.zero;
    }

    private void StartPursuit()
    {
        currentState = AIState.Pursuit;
        moveSpeed = chaseSpeed;
        target = player;

        // Stop any waypoint waiting
        StopAllCoroutines();
        isWaiting = false;

        Debug.Log($"{gameObject.name}: Started pursuing player!");
    }

    private void LosePlayer()
    {
        if (currentState == AIState.Pursuit)
        {
            currentState = AIState.SearchLastKnown;
            Debug.Log($"{gameObject.name}: Lost sight of player, searching last known position...");

            // Create a temporary target at last known position
            GameObject tempTarget = new GameObject("TempSearchTarget");
            tempTarget.transform.position = lastKnownPlayerPosition;
            target = tempTarget.transform;

            // Start coroutine to return to patrol after some time
            if (losePlayerCoroutine == null)
            {
                losePlayerCoroutine = StartCoroutine(ReturnToPatrolAfterTime(tempTarget));
            }
        }
    }

    private void OnPlayerStealthChanged(bool inStealth)
    {
        if (inStealth && currentState == AIState.Pursuit)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, player.position);

            // Only lose player if they're not within close detection range
            if (distanceToPlayer > closeDetectionDistance)
            {
                LosePlayer();
            }
        }
    }

    private IEnumerator WaitAtWaypoint()
    {
        isWaiting = true;
        yield return new WaitForSeconds(waitTimeAtWaypoint);

        // Move to next waypoint
        currentWaypoint = (currentWaypoint + 1) % waypoints.Length;
        isWaiting = false;
    }

    private IEnumerator ReturnToPatrolAfterTime(GameObject tempTarget)
    {
        yield return new WaitForSeconds(losePlayerTime);

        if (currentState == AIState.SearchLastKnown)
        {
            currentState = AIState.Patrol;
            moveSpeed = patrolSpeed;
            target = player; // Reset target back to player for detection

            Debug.Log($"{gameObject.name}: Returning to patrol");

            // Clean up temporary target
            if (tempTarget != null)
            {
                DestroyImmediate(tempTarget);
            }

            // Find nearest waypoint to resume patrol
            FindNearestWaypoint();
        }

        losePlayerCoroutine = null;
    }

    private void FindNearestWaypoint()
    {
        if (waypoints.Length == 0) return;

        float nearestDistance = Mathf.Infinity;
        int nearestIndex = 0;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] != null)
            {
                float distance = Vector3.Distance(transform.position, waypoints[i].position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }
        }

        currentWaypoint = nearestIndex;
    }

    // Public methods for other scripts
    public bool IsChasing()
    {
        return currentState == AIState.Pursuit;
    }

    public AIState GetCurrentState()
    {
        return currentState;
    }
}