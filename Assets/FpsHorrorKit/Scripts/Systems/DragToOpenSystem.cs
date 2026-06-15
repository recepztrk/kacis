namespace FpsHorrorKit
{
    using System.Collections;
    using UnityEngine;
    using UnityEngine.AI;

    [RequireComponent(typeof(AudioSource))]
    public class DragToOpenSystem : MonoBehaviour, IInteractable
    {
        public enum DoorDirection { left, right, front, back }
        public enum InteractionMode { HoldMouseDrag, PressInteractToggle }

        [Header("Interaction Settings")]
        [SerializeField] private InteractionMode interactionMode = InteractionMode.HoldMouseDrag;
        [SerializeField] private string interactText = "Kapıyı aç/kapat [E]";
        [SerializeField] private float toggleRotationSpeed = 120f;

        [Header("Rotation Settings")]
        [Tooltip("Mouse hareket hassasiyeti")]
        [SerializeField] private float rotationSpeed = 5f;

        [Tooltip("Kapının kapalı konumdaki açı değeri (örn. 0)")]
        [SerializeField] private float minAngle = 0f;

        [Tooltip("Kapının tamamen açıldığı açı (örn. 90)")]
        [SerializeField] private float maxAngle = 90f;

        [Tooltip("Kapı'nın player ile etkileşim durumunu kontrol eden yön")]
        [SerializeField] private DoorDirection doorDirection = DoorDirection.left;

        [Header("Door Audio")]
        [SerializeField] private AudioSource audioSource;

        [Tooltip("Kapı açılmaya başlarken çalacak ses.")]
        [SerializeField] private AudioClip openSound;

        [Tooltip("Kapı tamamen kapanınca / kapalı konuma yaklaşınca çalacak ses.")]
        [SerializeField] private AudioClip closeSound;

        [Tooltip("Opsiyonel: Kapı sürüklenirken çalacak kısa gıcırtı sesi.")]
        [SerializeField] private AudioClip dragSound;

        [SerializeField, Range(0f, 1f)] private float audioVolume = 1f;

        [Tooltip("1 = 3D ses. Kapı sesi için 1 önerilir.")]
        [SerializeField, Range(0f, 1f)] private float spatialBlend = 1f;

        [Tooltip("Kapı bu açı farkının altına inince kapalı kabul edilir.")]
        [SerializeField] private float closedSoundThreshold = 2f;

        [Tooltip("Drag modunda gıcırtı sesinin tekrar aralığı.")]
        [SerializeField] private float dragSoundCooldown = 0.35f;

        [Header("Collider Settings")]
        [SerializeField] private bool colliderDisabledDuringInteraction = false;

        [Header("Enemy Door Block")]
        [Tooltip("Kapı kapalıyken düşman yolunu NavMeshObstacle ile kapatsın mı?")]
        [SerializeField] private bool blockEnemyWhenClosed = true;

        [Tooltip("Kapı bu açıdan fazla açılınca düşman geçebilir.")]
        [SerializeField] private float enemyCanPassAngle = 55f;

        [Tooltip("Kapıdaki NavMeshObstacle. Boş bırakırsan otomatik bulur.")]
        [SerializeField] private NavMeshObstacle navMeshObstacle;

        [Header("Intercact Text")]
        [SerializeField] Sprite interactImageUi;

        private float currentAngle = 0f;
        private float initialAngle;
        private Vector3 initialForward;
        private Collider _collider;
        private Transform player;
        private bool isOpen;
        private bool isAnimating;

        private bool wasClosed = true;
        private float nextDragSoundTime;

        void Start()
        {
            _collider = GetComponent<Collider>();

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = spatialBlend;

            if (navMeshObstacle == null)
            {
                navMeshObstacle = GetComponent<NavMeshObstacle>();
            }

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
            }

            initialAngle = transform.localEulerAngles.y;

            switch (doorDirection)
            {
                case DoorDirection.left:
                    initialForward = -transform.right;
                    break;

                case DoorDirection.right:
                    initialForward = transform.right;
                    break;

                case DoorDirection.front:
                    initialForward = transform.forward;
                    break;

                case DoorDirection.back:
                    initialForward = -transform.forward;
                    break;
            }

            wasClosed = IsDoorClosed();

            UpdateEnemyDoorBlock();
        }

        public void Interact()
        {
            if (interactionMode != InteractionMode.PressInteractToggle || isAnimating)
            {
                return;
            }

            bool willOpen = !isOpen;
            float targetAngle = isOpen ? GetClosedAngle() : GetOpenAngle();

            if (willOpen)
            {
                PlayDoorSound(openSound);
                StartCoroutine(RotateToAngle(targetAngle, false));
            }
            else
            {
                // Kapanma/çarpma sesi kapı kapalı konuma gelince çalacak.
                StartCoroutine(RotateToAngle(targetAngle, true));
            }

            isOpen = !isOpen;
        }

        public void HoldInteract()
        {
            if (interactionMode != InteractionMode.HoldMouseDrag)
            {
                return;
            }

            if (colliderDisabledDuringInteraction && _collider != null)
            {
                _collider.enabled = false;
            }

            float previousAngle = currentAngle;

            float mouseX = Input.GetAxis("Mouse X");

            float sideMultiplier = 1f;

            if (player != null)
            {
                Vector3 doorToPlayer = player.position - transform.position;

                float dot = Vector3.Dot(initialForward, doorToPlayer);

                sideMultiplier = (dot > 0) ? -1f : 1f;
            }

            currentAngle += mouseX * rotationSpeed * sideMultiplier;

            currentAngle = Mathf.Clamp(currentAngle, minAngle, maxAngle);

            float targetAngle = initialAngle + currentAngle;

            transform.localEulerAngles = new Vector3(
                transform.localEulerAngles.x,
                targetAngle,
                transform.localEulerAngles.z);

            HandleDragAudio(previousAngle);

            UpdateEnemyDoorBlock();
        }

        public void Highlight()
        {
            if (PlayerInteract.Instance == null)
            {
                return;
            }

            if (interactionMode == InteractionMode.PressInteractToggle)
            {
                PlayerInteract.Instance.ChangeInteractText(interactText);
            }
            else
            {
                PlayerInteract.Instance.ChangeInteractImage(interactImageUi);
            }
        }

        public void UnHighlight()
        {
            if (_collider != null)
            {
                _collider.enabled = true;
            }

            UpdateEnemyDoorBlock();
        }

        private float GetClosedAngle()
        {
            return Mathf.Clamp(0f, minAngle, maxAngle);
        }

        private float GetOpenAngle()
        {
            float closedAngle = GetClosedAngle();

            return Mathf.Abs(minAngle - closedAngle) >
                   Mathf.Abs(maxAngle - closedAngle)
                   ? minAngle
                   : maxAngle;
        }

        private IEnumerator RotateToAngle(float targetAngle, bool playCloseSoundAtEnd)
        {
            isAnimating = true;

            while (Mathf.Abs(currentAngle - targetAngle) > 0.1f)
            {
                currentAngle = Mathf.MoveTowards(
                    currentAngle,
                    targetAngle,
                    toggleRotationSpeed * Time.deltaTime);

                float targetY = initialAngle + currentAngle;

                transform.localEulerAngles = new Vector3(
                    transform.localEulerAngles.x,
                    targetY,
                    transform.localEulerAngles.z);

                UpdateEnemyDoorBlock();

                yield return null;
            }

            currentAngle = targetAngle;

            transform.localEulerAngles = new Vector3(
                transform.localEulerAngles.x,
                initialAngle + currentAngle,
                transform.localEulerAngles.z);

            UpdateEnemyDoorBlock();

            if (playCloseSoundAtEnd)
            {
                PlayDoorSound(closeSound);
            }

            wasClosed = IsDoorClosed();
            isAnimating = false;
        }

        private void HandleDragAudio(float previousAngle)
        {
            if (Mathf.Abs(currentAngle - previousAngle) < 0.01f)
                return;

            bool isClosedNow = IsDoorClosed();

            float closedAngle = GetClosedAngle();
            float previousDistanceFromClosed = Mathf.Abs(previousAngle - closedAngle);
            float currentDistanceFromClosed = Mathf.Abs(currentAngle - closedAngle);

            bool movingAwayFromClosed = currentDistanceFromClosed > previousDistanceFromClosed;

            // Kapı kapalıyken açılmaya başladıysa açılma sesi çal.
            if (wasClosed && !isClosedNow && movingAwayFromClosed)
            {
                PlayDoorSound(openSound);
            }
            // Kapı tekrar kapalı konuma geldiyse kapanma/çarpma sesi çal.
            else if (!wasClosed && isClosedNow)
            {
                PlayDoorSound(closeSound);
            }
            // İsteğe bağlı: sürükleme sırasında gıcırtı sesi.
            else if (dragSound != null && Time.time >= nextDragSoundTime)
            {
                PlayDoorSound(dragSound);
                nextDragSoundTime = Time.time + dragSoundCooldown;
            }

            wasClosed = isClosedNow;
        }

        private bool IsDoorClosed()
        {
            return Mathf.Abs(currentAngle - GetClosedAngle()) <= closedSoundThreshold;
        }

        private void PlayDoorSound(AudioClip clip)
        {
            if (audioSource == null || clip == null)
                return;

            audioSource.PlayOneShot(clip, audioVolume);
        }

        private void UpdateEnemyDoorBlock()
        {
            if (!blockEnemyWhenClosed)
            {
                return;
            }

            bool doorOpenEnough = Mathf.Abs(currentAngle) >= enemyCanPassAngle;

            if (navMeshObstacle != null)
            {
                navMeshObstacle.enabled = !doorOpenEnough;
            }
        }
    }
}
