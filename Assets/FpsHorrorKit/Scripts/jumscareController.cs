using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class JumpScareController : MonoBehaviour
{
    [Header("Jumpscare UI")]
    public GameObject jumpScareImageObject;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip[] jumpScareSounds;
    [Range(0f, 1f)] public float soundVolume = 1f;

    [Header("Settings")]
    public float showTime = 1.5f;
    public bool triggerOnce = true;
    public bool freezeDuringJumpScare = true;

    private bool hasTriggered = false;
    private Image jumpScareImage;
    private Collider triggerCollider;

    private void Awake()
    {
        triggerCollider = GetComponent<Collider>();

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;

            // Jumpscare sesi 2D çalsın, oyuncunun konumuna göre kısılmasın.
            audioSource.spatialBlend = 0f;
        }
    }

    private void Start()
    {
        if (jumpScareImageObject != null)
        {
            jumpScareImage = jumpScareImageObject.GetComponent<Image>();

            if (jumpScareImage != null)
            {
                jumpScareImage.enabled = false;
            }
            else
            {
                Debug.LogError($"{name}: JumpScare Image Object içinde Image component yok!");
            }

            jumpScareImageObject.SetActive(false);
        }
        else
        {
            Debug.LogError($"{name}: JumpScare Image Object atanmamış!");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Trigger'a giren: " + other.gameObject.name + " / Tag: " + other.tag);

        if (triggerOnce && hasTriggered)
            return;

        if (hasTriggered)
            return;

        if (!other.CompareTag("Player"))
            return;

        Debug.Log("Player algılandı, jumpscare başlıyor.");

        hasTriggered = true;

        if (triggerCollider != null)
            triggerCollider.enabled = false;

        StartCoroutine(PlayJumpScare());
    }

    private IEnumerator PlayJumpScare()
    {
        if (freezeDuringJumpScare && GameFreezeManager.Instance != null)
        {
            GameFreezeManager.Instance.FreezeGame();
            Debug.Log("Jumpscare sırasında oyun donduruldu.");
        }

        ShowJumpScareImage();
        PlayJumpScareSound();

        yield return new WaitForSecondsRealtime(showTime);

        HideJumpScareImage();

        if (freezeDuringJumpScare && GameFreezeManager.Instance != null)
        {
            GameFreezeManager.Instance.UnfreezeGame();
            Debug.Log("Jumpscare bitti, oyun tekrar açıldı.");
        }

        if (!triggerOnce)
        {
            hasTriggered = false;

            if (triggerCollider != null)
                triggerCollider.enabled = true;
        }
    }

    private void ShowJumpScareImage()
    {
        if (jumpScareImageObject != null)
            jumpScareImageObject.SetActive(true);

        if (jumpScareImage != null)
        {
            jumpScareImage.enabled = true;
            Debug.Log("Jumpscare image açıldı.");
        }
    }

    private void HideJumpScareImage()
    {
        if (jumpScareImage != null)
        {
            jumpScareImage.enabled = false;
            Debug.Log("Jumpscare image kapatıldı.");
        }

        if (jumpScareImageObject != null)
            jumpScareImageObject.SetActive(false);
    }

    private void PlayJumpScareSound()
    {
        if (audioSource == null)
        {
            Debug.LogWarning($"{name}: AudioSource atanmamış!");
            return;
        }

        if (jumpScareSounds == null || jumpScareSounds.Length == 0)
        {
            Debug.LogWarning($"{name}: Jumpscare ses klibi atanmamış!");
            return;
        }

        AudioClip selectedClip = jumpScareSounds[Random.Range(0, jumpScareSounds.Length)];

        if (selectedClip == null)
        {
            Debug.LogWarning($"{name}: Seçilen jumpscare sesi null!");
            return;
        }

        audioSource.PlayOneShot(selectedClip, soundVolume);
    }
}