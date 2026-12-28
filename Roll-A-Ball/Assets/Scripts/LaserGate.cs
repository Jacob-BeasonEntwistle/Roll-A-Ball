using TMPro;
using UnityEngine;

public class LaserGate : MonoBehaviour
{
    public Transform ground;

    public Transform groundCheck;
    public float groundDistance;
    public LayerMask groundMask;
    public bool isGrounded;
    private bool wasGrounded;

    public bool shouldReturn = false;
    public float moveSpeed = 0.5f;

    Vector3 moveDirection;

    private GameManager gameManager;

    private void Start()
    {
        groundDistance = 0.4f;

        if (ground == null)
        {
            ground = GameObject.Find("GroundMesh").transform;
        }

        // Store the launcher's direction relative to the ground (local-space instead of world-space)
        moveDirection = ground.InverseTransformDirection(this.transform.forward);

        gameManager = FindFirstObjectByType<GameManager>();
    }

    // Update is called once per frame
    void Update()
    {
        if (!gameManager.gameStarted) return;

        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);

        if (shouldReturn && (wasGrounded && !isGrounded))
        {
            moveDirection *= -1f;
        }
        else if (!shouldReturn && (wasGrounded && !isGrounded))
        {
            gameManager.SpawnNewLaser();
            Destroy(gameObject);
        }

        wasGrounded = isGrounded;

        // Move the projectile in world-space after calculating the direction
        Vector3 currentDirection = ground.TransformDirection(moveDirection).normalized;

        transform.position += currentDirection * moveSpeed * Time.deltaTime;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
    }

    // Increase the speed of laser depending on the level
    public void SetSpeed(int difficultyLevel)
    {
        // (float) ensures difficulty level doesn't get rounded
        moveSpeed = 0.5f + (float)difficultyLevel / 2.0f;
    }
}
