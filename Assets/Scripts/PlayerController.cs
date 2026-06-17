using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [SerializeField] GameObject shape;
    [SerializeField] Projectile projectilePrefabRight;
    [SerializeField] Projectile projectilePrefabLeft;
    [SerializeField] float movementSpeed;
    [SerializeField] float groundAcceleration = 70f;
    [SerializeField] float groundDeceleration = 90f;
    [SerializeField] float airAcceleration = 50f;
    [SerializeField] float airDeceleration = 38f;
    [SerializeField] float jumpForce;
    [SerializeField] float coyoteTime = 0.12f;
    [SerializeField] float jumpBufferTime = 0.14f;
    [SerializeField] float jumpCutGravityMultiplier = 2.3f;
    [SerializeField] float fallGravityMultiplier = 2.8f;
    [SerializeField] float maxFallSpeed = 24f;
    [SerializeField] float groundDetectionRange;
    [SerializeField] int damage;
    [SerializeField] int health;
    [SerializeField] LayerMask groundMask;
    [SerializeField] int maxJumpCount;
    [SerializeField] KeyCode jumpKey;
    [SerializeField] KeyCode alternateJumpKey = KeyCode.W;
    [SerializeField] KeyCode alternateJumpKeyTwo = KeyCode.UpArrow;
    [SerializeField] float deathHeight;
    [SerializeField] Animator animator;

    Rigidbody2D rb;
    int _jumpCount;
    int initialHealth;
    bool isOnGround;
    bool isRight = true;
    bool isHittable;
    bool hasEnded;
    bool controlsEnabled;
    float coyoteTimer;
    float jumpBufferTimer;
    float horizontalInput;
    Vector3 defaultShapeScale;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        defaultShapeScale = shape.transform.localScale;
        initialHealth = health;
        isHittable = true;
        controlsEnabled = true;
    }

    void Start()
    {
        if (HUDController.instance != null)
            HUDController.instance.Repaint(health);
    }

    void Update()
    {
        if (hasEnded || !controlsEnabled)
            return;

        CheckHeightDeath();
        if (hasEnded)
            return;

        horizontalInput = GetHorizontalInput();
        GroundDetection();
        UpdateJumpBuffer();
        MoveLogic(horizontalInput);
        FlipCheck(horizontalInput);
        TryJump();
        ApplyBetterGravity();
        if (Input.GetMouseButtonDown(0))
            Shoot();
    }

    private void Shoot()
    {
        if (isRight)
        {
            var projectile = Instantiate(projectilePrefabRight, transform.position, Quaternion.identity);
            projectile.Shoot(isRight ? 1 : -1, damage, isRight);
        }
        else
        {
            var projectile = Instantiate(projectilePrefabLeft, transform.position, Quaternion.identity);
            projectile.Shoot(isRight ? 1 : -1, damage, isRight);
        }

        GameAudio.PlayPlayerShoot();
        AddCameraTrauma(0.03f);
    }

    private void CheckHeightDeath()
    {
        if (transform.position.y < deathHeight)
            Die();
    }
    public void GetHit(int damage)
    {
        if (hasEnded || !controlsEnabled)
            return;

        if (!isHittable)
            return;

        if (health <= 0)
            return;

        health = Mathf.Max(health - damage, 0);
        if (HUDController.instance != null)
            HUDController.instance.Repaint(health);

        if (health <= 0)
            Die();
        else
        {
            GameAudio.PlayPlayerHit();
            AddCameraTrauma(0.18f);
            StartCoroutine(StartInvulnerability());
        }
    }
    public void GetHealth(int givenHealth)
    {
        if (hasEnded || !controlsEnabled || health >= initialHealth)
            return;

        var previousHealth = health;
        health = Mathf.Min(health + givenHealth, initialHealth);
        if (health == previousHealth)
            return;

        if (HUDController.instance != null)
            HUDController.instance.Repaint(health);
        GameAudio.PlayPickup();
    }
    private IEnumerator StartInvulnerability()
    {
        isHittable = false;
        for (int i = 0; i < 3; i++)
        {
            shape.SetActive(false);
            yield return new WaitForSeconds(.2f);
            shape.SetActive(true);
            yield return new WaitForSeconds(.2f);
        }
        isHittable = true;
    }

    public void Die()
    {
        if (hasEnded)
            return;

        hasEnded = true;
        controlsEnabled = false;
        rb.velocity = Vector2.zero;
        GameAudio.PlayPlayerDeath();
        AddCameraTrauma(0.35f);
        if (GameFlowManager.HasInstance)
        {
            GameFlowManager.Instance.HandleLose();
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void CompleteLevel()
    {
        if (hasEnded)
            return;

        hasEnded = true;
        controlsEnabled = false;
        rb.velocity = Vector2.zero;
        GameAudio.PlayVictory();
        AddCameraTrauma(0.12f);
        if (GameFlowManager.HasInstance)
        {
            GameFlowManager.Instance.HandleLevelComplete();
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ResetForLevel(Vector3 spawnPoint, bool restoreFullHealth)
    {
        StopAllCoroutines();
        hasEnded = false;
        controlsEnabled = false;
        isHittable = true;
        isOnGround = false;
        _jumpCount = 0;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        horizontalInput = 0f;
        isRight = true;
        shape.transform.localScale = defaultShapeScale;
        shape.SetActive(true);
        transform.position = spawnPoint;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        if (restoreFullHealth)
            health = initialHealth;

        if (HUDController.instance != null)
            HUDController.instance.Repaint(health);
    }

    public void SetControlsEnabled(bool enabled)
    {
        controlsEnabled = enabled;
        if (!enabled)
            rb.velocity = Vector2.zero;
    }

    public int MaxHealth => initialHealth;

    private void FlipCheck(float input)
    {
        if (input < 0 && isRight)
            Flip();
        else if (input > 0 && !isRight)
            Flip();
    }

    private void Flip()
    {
        var scale = shape.transform.localScale;
        scale.x *= -1;
        shape.transform.localScale = scale;
        isRight = !isRight;
    }

    private void GroundDetection()
    {
        var hit = Physics2D.Raycast(transform.position, Vector2.down, groundDetectionRange, groundMask);
        if (!isOnGround && hit)
        {
            _jumpCount = 0;
        }
        isOnGround = hit;
        if (isOnGround)
            coyoteTimer = coyoteTime;
        else
            coyoteTimer = Mathf.Max(coyoteTimer - Time.deltaTime, 0f);
    }

    private void MoveLogic(float input)
    {
        animator.SetBool("isMoving", Mathf.Abs(input) > 0.05f);
        var v = rb.velocity;
        float rate = Mathf.Abs(input) > 0.05f
            ? (isOnGround ? groundAcceleration : airAcceleration)
            : (isOnGround ? groundDeceleration : airDeceleration);
        v.x = Mathf.MoveTowards(v.x, input * movementSpeed, rate * Time.deltaTime);
        rb.velocity = v;
    }

    private float GetHorizontalInput()
    {
        float axisInput = Input.GetAxisRaw("Horizontal");
        bool moveLeft = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        bool moveRight = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);

        if (moveLeft == moveRight)
            return axisInput;

        return moveLeft ? -1f : 1f;
    }

    private void UpdateJumpBuffer()
    {
        if (IsJumpPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer = Mathf.Max(jumpBufferTimer - Time.deltaTime, 0f);
    }

    private void TryJump()
    {
        bool canUseGroundJump = _jumpCount == 0 && coyoteTimer > 0f;
        bool canUseAirJump = _jumpCount > 0 && _jumpCount < maxJumpCount;
        if (jumpBufferTimer <= 0f || (!canUseGroundJump && !canUseAirJump))
            return;

        var v = rb.velocity;
        v.y = jumpForce;
        rb.velocity = v;
        _jumpCount++;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        GameAudio.PlayJump();
        AddCameraTrauma(0.05f);
    }

    private void ApplyBetterGravity()
    {
        var v = rb.velocity;
        float gravityStep = Physics2D.gravity.y * rb.gravityScale * Time.deltaTime;
        if (v.y > 0f && !IsJumpHeld())
            v.y += gravityStep * (jumpCutGravityMultiplier - 1f);
        else if (v.y < 0f)
            v.y += gravityStep * (fallGravityMultiplier - 1f);

        v.y = Mathf.Max(v.y, -maxFallSpeed);
        rb.velocity = v;
    }

    private bool IsJumpPressedThisFrame()
    {
        return Input.GetKeyDown(jumpKey)
            || Input.GetKeyDown(alternateJumpKey)
            || Input.GetKeyDown(alternateJumpKeyTwo);
    }

    private bool IsJumpHeld()
    {
        return Input.GetKey(jumpKey)
            || Input.GetKey(alternateJumpKey)
            || Input.GetKey(alternateJumpKeyTwo);
    }

    void AddCameraTrauma(float amount)
    {
        if (CameraController.Instance != null)
            CameraController.Instance.AddTrauma(amount);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.black;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * groundDetectionRange);
    }
}
