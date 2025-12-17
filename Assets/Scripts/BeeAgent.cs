using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BeeAgent : MonoBehaviour
{
    public static bool DrawDebugRays = false;

    public GameController gameController;
    public Transform hiveTransform;

    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float avoidTurnStrength = 1f;

    [SerializeField] private float sideRayAngle = 30f;

    [Header("Bee Avoidance")]
    [SerializeField] private LayerMask beeMask;

    [SerializeField] private float beeAvoidRange = 1.2f;

    [SerializeField] private float beeAvoidStrength = 1f;

    [Header("Flower Sensing")]
    [SerializeField] private float flowerReacquireInterval = 0.4f;
    private float flowerReacquireTimer = 0f;
    private Flower currentTargetFlower;

    [Header("Noise / Exploration")]
    [SerializeField] private float noiseChangeInterval = 0.6f;
    private float noiseTimer = 0f;
    private Vector2 noiseDir = Vector2.zero;

    [Header("Obstacle Collision Cooldown")]

    [SerializeField] private float obstacleFlipCooldown = 0.15f;

    private float obstacleCooldownTimer = 0f;

    [Header("Collision Response")]
    [SerializeField] private float bounceDuration = 0.4f;
    [SerializeField] private float bounceSpeedMultiplier = 1.2f;
    [SerializeField] private float postBounceGrace = 0.25f;
    private float postBounceTimer = 0f;

    private float bounceTimer = 0f;
    private Vector2 bounceDir;

    [Header("Genome & Fitness Function")]
    public BeeGenome beeGenome;

    [SerializeField] private Vector2 moveDir;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float wanderTime;
    [SerializeField] private float wanderInterval = 1.0f;
    private float moveSpeed;
    private float turnSpeed;
    public int nectarDepositedThisGen { get; private set; }
    public int collisionCountThisGen { get; private set; }
    public float distanceTravelledThisGen { get; private set; }
    public float timeAliveThisGen { get; private set; }
    public float timeToDepositThisGen { get; set; }
    public float fitness { get; private set; }

    private Vector3 lastPosition;

    enum State
    {
        Searching,
        Returning
    }

    State currentState;

    void Start()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }
        currentState = State.Searching;

        wanderTime = Random.Range(0f, wanderInterval);
        float turnAngle = Random.Range(0f, 360f);
        moveDir = new Vector2(Mathf.Cos(turnAngle * Mathf.Deg2Rad), Mathf.Sin(turnAngle * Mathf.Deg2Rad)).normalized;
        nectarDepositedThisGen = 0;
        collisionCountThisGen = 0;
        distanceTravelledThisGen = 0f;
        timeAliveThisGen = 0f;
        timeToDepositThisGen = 0f;

        lastPosition = transform.position;
    }

    void Update()
    {

        if (postBounceTimer > 0f)
            postBounceTimer -= Time.deltaTime;

        if (bounceTimer > 0f)
        {
            bounceTimer -= Time.deltaTime;

            float angleToTarget = Mathf.Atan2(bounceDir.y, bounceDir.x) * Mathf.Rad2Deg - 90f;
            float angle = Mathf.LerpAngle(transform.eulerAngles.z, angleToTarget, turnSpeed * Time.deltaTime / 50f);
            transform.eulerAngles = new Vector3(0, 0, angle);

            rb.velocity = transform.up * (moveSpeed * bounceSpeedMultiplier);

            return;

        }

        if (obstacleCooldownTimer > 0f)
            obstacleCooldownTimer -= Time.deltaTime;

        timeAliveThisGen += Time.deltaTime;

        if (currentState == State.Returning && nectarDepositedThisGen == 0)
        {
            timeToDepositThisGen += Time.deltaTime;

        }

        distanceTravelledThisGen += Vector3.Distance(transform.position, lastPosition);
        lastPosition = transform.position;
        if (currentState == State.Searching)
        {
            SearchingMovement();
        }
        else if (currentState == State.Returning)
        {
            ReturningMovement();
        }

    }
    public void CalculateFitness()
    {
        float nectarWeight = 10f;

        float collisionPenalty = 2f;

        float timePenalty = 1f;

        float distancePenalty = 0.05f;

        fitness = (nectarDepositedThisGen * nectarWeight) -
                  (collisionCountThisGen * collisionPenalty) -
                  (timeToDepositThisGen * timePenalty) -
                  (distanceTravelledThisGen * distancePenalty);
    }

    void SearchingMovement()
    {
        if (beeGenome == null)
            return;

        bool hasFlower;
        Vector2 flowerDir = GetFlowerDir(out hasFlower);
        Vector2 avoidDirBase = (moveDir == Vector2.zero) ? (Vector2)transform.up : moveDir.normalized;

        Vector2 desired =
            (flowerDir * beeGenome.wFlower) +
            (GetNoiseDir() * beeGenome.wNoise) +
            (avoidDirBase * 0.05f);

        desired = desired == Vector2.zero ? (Vector2)transform.up : desired.normalized;

        Vector2 targetDir = ApplyObstacleAvoidance(desired);
        targetDir = ApplyBeeAvoidance(targetDir);

        float angleToTarget = Mathf.Atan2(targetDir.y, targetDir.x) * Mathf.Rad2Deg - 90f;
        float angle = Mathf.LerpAngle(transform.eulerAngles.z, angleToTarget, turnSpeed * Time.deltaTime / 100f);
        transform.eulerAngles = new Vector3(0, 0, angle);

        rb.velocity = transform.up * moveSpeed;
    }

    void ReturningMovement()
    {
        if (beeGenome == null)
            return;

        Vector2 hiveDir = GetHiveDir();

        if (postBounceTimer > 0f)
            hiveDir = bounceDir;

        Vector2 desired =
            (hiveDir * beeGenome.wHive) +
            (GetNoiseDir() * beeGenome.wNoise);

        desired = desired == Vector2.zero ? (Vector2)transform.up : desired.normalized;

        Vector2 targetDir = ApplyObstacleAvoidance(desired);
        targetDir = ApplyBeeAvoidance(targetDir);

        float angleToTarget = Mathf.Atan2(targetDir.y, targetDir.x) * Mathf.Rad2Deg - 90f;
        float angle = Mathf.LerpAngle(transform.eulerAngles.z, angleToTarget, turnSpeed * Time.deltaTime / 100f);
        transform.eulerAngles = new Vector3(0, 0, angle);

        rb.velocity = transform.up * moveSpeed;
    }

    void OnTriggerEnter2D(Collider2D other)
    {

        if (currentState == State.Searching && other.CompareTag("Flower"))
        {

            Flower f = other.GetComponent<Flower>();
            if (f != null && f.isAvailable)
            {
                f.Collect();
                currentState = State.Returning;
            }
        }

        else if (currentState == State.Returning && other.CompareTag("Hive"))
        {
            nectarDepositedThisGen++;

            if (gameController != null)
            {
                gameController.ReportNectarCollected();
            }

            timeToDepositThisGen = 0f;

            currentState = State.Searching;

            wanderTime = 0f;
            float turnAngle = Random.Range(0f, 360f);
            moveDir = new Vector2(Mathf.Cos(turnAngle * Mathf.Deg2Rad),
                                  Mathf.Sin(turnAngle * Mathf.Deg2Rad)).normalized;
        }
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        postBounceTimer = postBounceGrace;

        if (!collision.collider.CompareTag("Obstacle")) return;

        if (obstacleCooldownTimer > 0f)
            return;

        obstacleCooldownTimer = obstacleFlipCooldown;
        collisionCountThisGen++;

        ContactPoint2D contact = collision.GetContact(0);
        bounceDir = contact.normal.normalized;
        bounceTimer = bounceDuration;

        moveDir = bounceDir;
        wanderTime = 0f;
    }

    public void SetGenome(BeeGenome genome)
    {
        beeGenome = genome;
        ApplyGenome();
    }
    private void ApplyGenome()
    {
        if (beeGenome == null) return;
        moveSpeed = beeGenome.speed;
        turnSpeed = beeGenome.turnRate;
    }

    private Vector2 ApplyBeeAvoidance(Vector2 desiredDir)
    {
        Vector2 forwardDir = desiredDir.normalized;

        RaycastHit2D hit = Physics2D.Raycast(transform.position, forwardDir, beeAvoidRange, beeMask);

        if (hit.collider == null || hit.collider.attachedRigidbody == rb)
            return desiredDir;

        Vector2 away = ((Vector2)transform.position - hit.point).normalized;

        Vector2 blended = (desiredDir + away * beeAvoidStrength).normalized;
        return blended;
    }

    private Vector2 GetHiveDir()
    {
        if (hiveTransform == null) return Vector2.zero;
        return ((Vector2)hiveTransform.position - (Vector2)transform.position).normalized;
    }

    private Vector2 GetNoiseDir()
    {
        noiseTimer += Time.deltaTime;
        if (noiseDir == Vector2.zero || noiseTimer >= noiseChangeInterval)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            noiseDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)).normalized;
            noiseTimer = 0f;
        }
        return noiseDir;
    }

    private Vector2 GetFlowerDir(out bool hasFlower)
    {
        hasFlower = false;

        if (beeGenome == null) return Vector2.zero;

        float range = Mathf.Max(0.1f, beeGenome.senseRange);

        if (currentTargetFlower != null)
        {
            if (!currentTargetFlower.isAvailable || !currentTargetFlower.gameObject.activeInHierarchy)
            {
                currentTargetFlower = null;
            }
            else
            {
                float d = Vector2.Distance(transform.position, currentTargetFlower.transform.position);
                if (d <= range)
                {
                    hasFlower = true;
                    return ((Vector2)currentTargetFlower.transform.position - (Vector2)transform.position).normalized;
                }
            }
        }

        flowerReacquireTimer -= Time.deltaTime;
        if (flowerReacquireTimer > 0f)
            return Vector2.zero;

        flowerReacquireTimer = flowerReacquireInterval;

        Flower best = null;
        float bestDist = float.MaxValue;

        GameObject[] flowerObjs = GameObject.FindGameObjectsWithTag("Flower");
        foreach (GameObject go in flowerObjs)
        {
            Flower f = go.GetComponent<Flower>();
            if (f == null) continue;
            if (!f.isAvailable || !f.gameObject.activeInHierarchy) continue;

            float d = Vector2.Distance(transform.position, f.transform.position);
            if (d <= range && d < bestDist)
            {
                best = f;
                bestDist = d;
            }
        }

        currentTargetFlower = best;

        if (currentTargetFlower != null)
        {
            hasFlower = true;
            return ((Vector2)currentTargetFlower.transform.position - (Vector2)transform.position).normalized;
        }

        return Vector2.zero;
    }

    private Vector2 ApplyObstacleAvoidance(Vector2 desiredDir)
    {
        if (beeGenome == null) return desiredDir;

        float range = Mathf.Max(0.1f, beeGenome.senseRange);
        float avoidWeight = Mathf.Clamp01(beeGenome.wAvoid);

        Vector2 forwardDir = desiredDir.normalized;

        RaycastHit2D hitForward = Physics2D.Raycast(transform.position, forwardDir, range, obstacleMask);

        if (hitForward.collider == null)
            return desiredDir;

        Vector2 leftDir = (Quaternion.Euler(0, 0, sideRayAngle) * forwardDir).normalized;
        Vector2 rightDir = (Quaternion.Euler(0, 0, -sideRayAngle) * forwardDir).normalized;

        RaycastHit2D hitLeft = Physics2D.Raycast(transform.position, leftDir, range, obstacleMask);
        RaycastHit2D hitRight = Physics2D.Raycast(transform.position, rightDir, range, obstacleMask);

        if (DrawDebugRays)
        {
            Debug.DrawRay(transform.position, forwardDir * range, Color.yellow);
            Debug.DrawRay(transform.position, leftDir * range, Color.cyan);
            Debug.DrawRay(transform.position, rightDir * range, Color.cyan);
        }

        float leftDist = (hitLeft.collider == null) ? range : hitLeft.distance;
        float rightDist = (hitRight.collider == null) ? range : hitRight.distance;

        Vector2 avoidDir = (leftDist > rightDist) ? leftDir : rightDir;

        Vector2 blended = (desiredDir + (avoidDir * (avoidTurnStrength * avoidWeight))).normalized;
        return blended;
    }

}

