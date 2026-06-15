namespace FpsHorrorKit
{
    using System;
    using System.Collections;
    using UnityEngine;
    using UnityEngine.AI;

    public class HidingSystem : MonoBehaviour, IInteractable
    {
        [Header("Transform References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform outPoint;
        [SerializeField] private Transform hidingPoint;

        [Header("Door Settings")]
        [SerializeField] private AudioSource doorAudioSource;
        [SerializeField][Tooltip("Kapının dönme açısı")] private float endRotation;
        [SerializeField][Tooltip("Bu değişken kamera değişim hızı ile aynı olmalıdır")] private float hidingSpeed = 1f;
        [SerializeField][Tooltip("Kapının menteşe etrafında dönme hızı")] private float rotationSpeed = 100f;

        [Header("UI")]
        [SerializeField] private string interactText = "Saklan / çık [E]";

        [Header("Hide Trap")]
        [SerializeField] private bool killTargetAfterHiding = false;
        [SerializeField] private GameObject targetToKill;
        [SerializeField] private string fallbackTargetName = "Mutated1";
        [SerializeField] private float killDelay = 3f;
        [SerializeField] private bool requireStillHidden = true;
        [SerializeField] private bool deactivateTargetOnKill = true;
        [SerializeField] private string deathTriggerName = "";
        [SerializeField] private string killMessage = "";

        private bool isInteract;
        private bool isHidden;
        private bool targetKilled;
        private FpsController _fpsController;
        private Collider _collider;
        private float startRotation;
        private Coroutine delayedKillCoroutine;

        private void Start()
        {
            startRotation = transform.localEulerAngles.y;
            _collider = GetComponent<Collider>();
            _fpsController = FindAnyObjectByType<FpsController>();
        }

        public void Interact()
        {
            StopAllCoroutines();
            delayedKillCoroutine = null;

            if (!isInteract)
            {
                StartCoroutine(HandleInteraction(hidingSpeed, Hiding, hidingPoint));
            }
            else
            {
                StartCoroutine(HandleInteraction(hidingSpeed, ComeOut, outPoint));
            }
            isInteract = !isInteract;
        }

        public void Highlight()
        {
            PlayerInteract.Instance.ChangeInteractText(interactText);
        }

        private void ComeOut()
        {
            isHidden = false;
            delayedKillCoroutine = null;
            DisableCollider();
            _fpsController.isInteracting = false;
            StartCoroutine(MovePlayerSmoothly(outPoint, hidingSpeed));
            EnableCollider();
        }

        private void Hiding()
        {
            isHidden = true;
            DisableCollider();
            _fpsController.isInteracting = true;
            StartCoroutine(MovePlayerSmoothly(hidingPoint, hidingSpeed));
            StartDelayedTargetKill();
        }

        private void StartDelayedTargetKill()
        {
            if (!killTargetAfterHiding || targetKilled)
                return;

            delayedKillCoroutine = StartCoroutine(KillTargetAfterDelay());
        }

        private IEnumerator KillTargetAfterDelay()
        {
            yield return new WaitForSeconds(Mathf.Max(0f, killDelay));
            delayedKillCoroutine = null;

            if (requireStillHidden && !isHidden)
                yield break;

            KillTarget();
        }

        private void KillTarget()
        {
            GameObject target = ResolveTargetToKill();
            if (target == null)
            {
                Debug.LogWarning("[HidingSystem] Hide trap target not found for " + name);
                return;
            }

            targetKilled = true;

            foreach (global::EnemyAI enemy in target.GetComponentsInChildren<global::EnemyAI>(true))
            {
                if (enemy != null)
                    enemy.enabled = false;
            }

            foreach (NavMeshAgent agent in target.GetComponentsInChildren<NavMeshAgent>(true))
            {
                if (agent == null)
                    continue;

                if (agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }

                agent.enabled = false;
            }

            foreach (Collider targetCollider in target.GetComponentsInChildren<Collider>(true))
            {
                if (targetCollider != null)
                    targetCollider.enabled = false;
            }

            Animator animator = target.GetComponentInChildren<Animator>(true);
            if (animator != null && !string.IsNullOrWhiteSpace(deathTriggerName))
                animator.SetTrigger(deathTriggerName);

            if (deactivateTargetOnKill)
                target.SetActive(false);

            if (!string.IsNullOrWhiteSpace(killMessage) && InteractMessageScript.Instance != null)
                InteractMessageScript.Instance.ShowMessage(killMessage, 3f);

            Debug.Log("[HidingSystem] Hide trap killed target: " + target.name);
        }

        private GameObject ResolveTargetToKill()
        {
            if (targetToKill != null)
                return targetToKill;

            if (!string.IsNullOrWhiteSpace(fallbackTargetName))
            {
                foreach (Transform sceneTransform in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (sceneTransform != null && sceneTransform.name.IndexOf(fallbackTargetName, StringComparison.OrdinalIgnoreCase) >= 0)
                        return sceneTransform.gameObject;
                }
            }

            global::EnemyAI closestEnemy = null;
            float closestDistance = float.MaxValue;

            foreach (global::EnemyAI enemy in FindObjectsByType<global::EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (enemy == null)
                    continue;

                float distance = Vector3.Distance(transform.position, enemy.transform.position);
                if (distance < closestDistance)
                {
                    closestEnemy = enemy;
                    closestDistance = distance;
                }
            }

            return closestEnemy != null ? closestEnemy.gameObject : null;
        }

        private IEnumerator HandleInteraction(float delay, Action interactionAction, Transform targetPoint)
        {
            interactionAction();
            StartCoroutine(OpenDoor(startRotation, endRotation));

            yield return new WaitForSeconds(delay);
        }

        private IEnumerator MovePlayerSmoothly(Transform targetTransform, float duration)
        {
            Vector3 startPosition = playerTransform.position;
            Quaternion startRotation = playerTransform.rotation;
            float elapsedTime = 0f;

            while (elapsedTime < duration)
            {
                float t = elapsedTime / duration;
                playerTransform.position = Vector3.Lerp(startPosition, targetTransform.position, t);
                playerTransform.rotation = Quaternion.Slerp(startRotation, targetTransform.rotation, t);

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            playerTransform.position = targetTransform.position;
            playerTransform.rotation = targetTransform.rotation;
        }

        private IEnumerator OpenDoor(float initialRotation, float targetRotation)
        {
            PlayDoorAudio();
            yield return RotateDoor(initialRotation, targetRotation);
            yield return RotateDoor(targetRotation, initialRotation);
            EnableCollider();
        }

        private void PlayDoorAudio()
        {
            if (doorAudioSource != null)
                doorAudioSource.Play();
        }

        private IEnumerator RotateDoor(float fromRotation, float toRotation)
        {
            while (Mathf.Abs(Mathf.DeltaAngle(transform.localEulerAngles.y, toRotation)) > 0.1f)
            {
                float step = rotationSpeed * Time.deltaTime;
                float newY = Mathf.MoveTowardsAngle(transform.localEulerAngles.y, toRotation, step);
                transform.localEulerAngles = new Vector3(transform.localEulerAngles.x, newY, transform.localEulerAngles.z);
                yield return null;
            }
            transform.localEulerAngles = new Vector3(transform.localEulerAngles.x, toRotation, transform.localEulerAngles.z);
        }

        private void EnableCollider()
        {
            if (_collider != null)
            {
                _collider.enabled = true;
            }
        }

        private void DisableCollider()
        {
            if (_collider != null)
            {
                _collider.enabled = false;
            }
        }

        public void HoldInteract() { }
        public void UnHighlight() { }
    }
}
