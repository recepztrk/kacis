using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public Transform player;

    [Header("Detection Settings")]
    public float detectionRange = 12f;
    public float loseRange = 18f;
    public float catchRange = 0.8f;

    [Header("Line Of Sight")]
    public LayerMask obstacleMask;
    public float enemyEyeHeight = 1.5f;
    public float playerEyeHeight = 1.2f;

    [Header("Random Patrol")]
    public float patrolRadius = 10f;
    public float patrolWaitTime = 2f;

    [Header("Animation")]
    public Animator animator;
    public string runParameterName = "";
    public string walkParameterName = "";
    public string attackTriggerName = "";

    [Header("Ambient Voice")]
    public AudioClip ambientVoiceClip;
    public float voiceMinInterval = 8f;
    public float voiceMaxInterval = 18f;
    [Range(0f, 1f)] public float voiceVolume = 0.85f;
    public float voiceMaxDistance = 18f;
    public bool playVoiceWhileChasing = true;

    private NavMeshAgent agent;
    private AudioSource voiceAudioSource;
    private bool gameOverTriggered = false;
    private bool chasing = false;
    private float patrolTimer = 0f;
    private float nextVoiceTime = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponent<Animator>();

        SetupAmbientVoice();
        ScheduleNextVoice();

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
            else
                Debug.LogError("Player bulunamadı. Oyuncu objesine Player tag ver.");
        }

        GoToRandomPoint();
    }

    void Update()
    {
        if (gameOverTriggered || player == null || agent == null)
            return;

        UpdateAmbientVoice();

        float distance = Vector3.Distance(transform.position, player.position);
        bool canSeePlayer = CanSeePlayer();

        if (distance <= detectionRange && canSeePlayer)
        {
            chasing = true;
        }

        if (distance > loseRange || !canSeePlayer)
        {
            chasing = false;
        }

        if (chasing)
        {
            ChasePlayer();
        }
        else
        {
            RandomPatrol();
        }

        CheckGameOver();
    }

    void ChasePlayer()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);

        SetAnimation(run: true, walk: false);
    }

    void RandomPatrol()
    {
        agent.isStopped = false;

        SetAnimation(run: false, walk: true);

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            patrolTimer += Time.deltaTime;

            if (patrolTimer >= patrolWaitTime)
            {
                patrolTimer = 0f;
                GoToRandomPoint();
            }
        }
    }

    void GoToRandomPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * patrolRadius;
        randomDirection += transform.position;

        NavMeshHit hit;

        if (NavMesh.SamplePosition(randomDirection, out hit, patrolRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    bool CanSeePlayer()
    {
        Vector3 enemyEye = transform.position + Vector3.up * enemyEyeHeight;
        Vector3 playerEye = player.position + Vector3.up * playerEyeHeight;

        Vector3 direction = playerEye - enemyEye;
        float distance = direction.magnitude;

        if (Physics.Raycast(enemyEye, direction.normalized, distance, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    void CheckGameOver()
    {
        float distance = Vector3.Distance(transform.position, player.position);

        if (distance > catchRange)
            return;

        if (!CanSeePlayer())
            return;

        if (agent.pathPending)
            return;

        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
            return;

        if (agent.remainingDistance > catchRange + 0.3f)
            return;

        GameOver();
    }

    void GameOver()
    {
        gameOverTriggered = true;

        if (agent != null)
            agent.isStopped = true;

        if (voiceAudioSource != null)
            voiceAudioSource.Stop();

        if (animator != null && attackTriggerName != "")
            animator.SetTrigger(attackTriggerName);

        Debug.Log("GAME OVER");

        if (GameOverVideoController.Instance != null)
        {
            GameOverVideoController.Instance.PlayGameOver();
        }
        else
        {
            Debug.LogError("GameOverVideoController sahnede yok!");
        }
    }

    void SetAnimation(bool run, bool walk)
    {
        if (animator == null)
            return;

        if (runParameterName != "")
            animator.SetBool(runParameterName, run);

        if (walkParameterName != "")
            animator.SetBool(walkParameterName, walk);
    }

    void SetupAmbientVoice()
    {
        if (ambientVoiceClip == null)
            return;

        voiceAudioSource = gameObject.AddComponent<AudioSource>();
        voiceAudioSource.playOnAwake = false;
        voiceAudioSource.loop = false;
        voiceAudioSource.spatialBlend = 1f;
        voiceAudioSource.rolloffMode = AudioRolloffMode.Linear;
        voiceAudioSource.maxDistance = voiceMaxDistance;
        voiceAudioSource.volume = voiceVolume;
    }

    void UpdateAmbientVoice()
    {
        if (ambientVoiceClip == null || voiceAudioSource == null)
            return;

        if (!playVoiceWhileChasing && chasing)
            return;

        if (Time.time < nextVoiceTime || voiceAudioSource.isPlaying)
            return;

        voiceAudioSource.clip = ambientVoiceClip;
        voiceAudioSource.volume = voiceVolume;
        voiceAudioSource.maxDistance = voiceMaxDistance;
        voiceAudioSource.Play();
        ScheduleNextVoice();
    }

    void ScheduleNextVoice()
    {
        float min = Mathf.Max(0.5f, voiceMinInterval);
        float max = Mathf.Max(min, voiceMaxInterval);
        nextVoiceTime = Time.time + Random.Range(min, max);
    }
}
