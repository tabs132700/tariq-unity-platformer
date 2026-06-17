using UnityEngine;

public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [SerializeField] Vector2 offset;
    [SerializeField] Transform target;
    [SerializeField] float horizontalSmoothTime = 0.16f;
    [SerializeField] float verticalSmoothTime = 0.2f;
    [SerializeField] float lookAheadDistance = 2.2f;
    [SerializeField] float lookAheadResponsiveness = 7f;
    [SerializeField] float maxTrackedVelocity = 9f;
    [SerializeField] float shakeDecay = 1.6f;
    [SerializeField] Vector2 maxShakeOffset = new Vector2(0.28f, 0.2f);
    [SerializeField] float maxShakeRotation = 1.8f;

    Rigidbody2D targetRigidbody2D;
    Vector3 followVelocity;
    float currentLookAhead;
    float trauma;

    void Awake()
    {
        Instance = this;
        CacheTargetComponents();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void LateUpdate()
    {
        EnsureTarget();
        if (target == null)
            return;

        float trackedVelocity = targetRigidbody2D != null ? targetRigidbody2D.velocity.x : 0f;
        float desiredLookAhead = Mathf.Clamp(trackedVelocity / maxTrackedVelocity, -1f, 1f) * lookAheadDistance;
        currentLookAhead = Mathf.Lerp(currentLookAhead, desiredLookAhead, 1f - Mathf.Exp(-lookAheadResponsiveness * Time.deltaTime));

        Vector3 desiredPosition = target.position;
        desiredPosition.x += offset.x + currentLookAhead;
        desiredPosition.y += offset.y;
        desiredPosition.z = -10f;

        float x = Mathf.SmoothDamp(transform.position.x, desiredPosition.x, ref followVelocity.x, horizontalSmoothTime);
        float y = Mathf.SmoothDamp(transform.position.y, desiredPosition.y, ref followVelocity.y, verticalSmoothTime);

        trauma = Mathf.Max(trauma - shakeDecay * Time.deltaTime, 0f);
        float shakeAmount = trauma * trauma;
        Vector2 shakeOffset = Random.insideUnitCircle;
        shakeOffset.Scale(maxShakeOffset * shakeAmount);
        float shakeRotation = Random.Range(-maxShakeRotation, maxShakeRotation) * shakeAmount;

        transform.position = new Vector3(x + shakeOffset.x, y + shakeOffset.y, -10f);
        transform.rotation = Quaternion.Euler(0f, 0f, shakeRotation);
    }

    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    public void SnapToTarget()
    {
        EnsureTarget();
        if (target == null)
            return;

        float trackedVelocity = targetRigidbody2D != null ? targetRigidbody2D.velocity.x : 0f;
        currentLookAhead = Mathf.Clamp(trackedVelocity / maxTrackedVelocity, -1f, 1f) * lookAheadDistance;
        followVelocity = Vector3.zero;
        transform.position = GetDesiredPosition();
        transform.rotation = Quaternion.identity;
    }

    void EnsureTarget()
    {
        if (target != null)
            return;

        PlayerController player = FindObjectOfType<PlayerController>();
        if (player == null)
            return;

        target = player.transform;
        CacheTargetComponents();
    }

    void CacheTargetComponents()
    {
        targetRigidbody2D = target != null ? target.GetComponent<Rigidbody2D>() : null;
    }

    Vector3 GetDesiredPosition()
    {
        Vector3 desiredPosition = target.position;
        desiredPosition.x += offset.x + currentLookAhead;
        desiredPosition.y += offset.y;
        desiredPosition.z = -10f;
        return desiredPosition;
    }
}
