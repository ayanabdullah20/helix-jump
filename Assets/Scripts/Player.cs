using UnityEngine;

public class Player : MonoBehaviour
{
    public float speed = 5f;
    public float bounceheight=2f;
    private Rigidbody rb;
    public Vector3 initialposition;
    public bool isGameOver = false;
    private bool isMovingDown = true;

    [Header("Smash combo")]
    [Tooltip("Stacks to fall through without bouncing before the ball can smash the next one.")]
    public int stacksForSmash = 3;
    public Color smashColor = new Color(1f, 0.35f, 0.1f);

    // Stacks passed since the last bounce.
    public int ComboCount { get; private set; }
    public int ComboMultiplier => Mathf.Max(1, ComboCount);
    public bool SmashReady => ComboCount >= stacksForSmash;

    private HelixController helix;
    private Renderer ballRenderer;
    private Material normalMaterial, smashMaterial;
    private Stack lastSmashed;
    private float lastSmashTime;

    void Awake()
    {
        // The chosen ball skin, applied before anything else reads the ball's material.
        Skins.ApplyTo(GetComponent<Renderer>());
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        initialposition = transform.position;
        rb.useGravity = false;
        // Move through physics: smooth on screen between physics steps, and no missed collisions at high speed.
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        helix = FindAnyObjectByType<HelixController>();
        ballRenderer = GetComponent<Renderer>();
        normalMaterial = ballRenderer.sharedMaterial;
        smashMaterial = new Material(normalMaterial) { color = smashColor };
    }

    void OnDestroy()
    {
        if (smashMaterial) Destroy(smashMaterial);
    }

    void FixedUpdate()
    {
        if(isGameOver) return;
        if (isMovingDown)
        {
            rb.linearVelocity = Vector3.down * speed;
        }
        else if(rb.position.y < initialposition.y + bounceheight)
        {
            rb.linearVelocity = Vector3.up * speed;
        }
        else
        {
            isMovingDown    = true;
            initialposition = rb.position;
            rb.linearVelocity = Vector3.down * speed;
        }
    }

    // Called by the helix each time the ball falls past a stack.
    public void OnStackPassed()
    {
        ComboCount++;
        if (SmashReady) ballRenderer.sharedMaterial = smashMaterial;
    }

    void ResetCombo()
    {
        ComboCount = 0;
        ballRenderer.sharedMaterial = normalMaterial;
    }

    void OnCollisionEnter(Collision collision)
    {
        if(isGameOver) return;
        // collision.collider is the slice that was hit. collision.gameObject would be the helix,
        // because the helix now has a Rigidbody.
        var hit = collision.collider;
        var stack = hit.GetComponentInParent<Stack>();
        Vector3 contact = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;

        // Several slices of one stack can report a hit in the same physics step; ignore the rest after a smash.
        if (stack && stack == lastSmashed && Time.time - lastSmashTime < 0.25f) return;

        if (hit.CompareTag("Finish"))
        {
            isGameOver = true;
            rb.linearVelocity = Vector3.zero;
            if (GameFeel.Instance) GameFeel.Instance.OnBounce(transform, contact, hit.transform);
            GameManager.instance?.OnLevelComplete();
            return;
        }

        if (SmashReady && stack && (hit.CompareTag("Safe") || hit.CompareTag("Danger")))
        {
            lastSmashed = stack;
            lastSmashTime = Time.time;
            if (GameFeel.Instance) GameFeel.Instance.OnSmash();
            helix.SmashStack(stack);
            ResetCombo();
            return; // keep falling
        }

        if(hit.CompareTag("Safe"))
        {
            isMovingDown = false;
            initialposition = rb.position;
            ResetCombo();
            if (GameFeel.Instance) GameFeel.Instance.OnBounce(transform, contact, hit.transform);
        }
        if(hit.CompareTag("Danger"))
        {
            isGameOver = true;
            GameManager.instance?.ongameover();
            rb.linearVelocity = Vector3.zero;
            if (GameFeel.Instance) GameFeel.Instance.OnDeath();
        }

    }

}
