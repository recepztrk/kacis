using UnityEngine;
using UnityEngine.Video;
using System.Collections;

public class JumpScareVideo : MonoBehaviour
{
    [Header("Video UI")]
    public GameObject videoUIObject;
    public VideoPlayer videoPlayer;

    [Header("Settings")]
    public bool triggerOnce = true;
    public bool freezeDuringJumpScare = true;
    public float fallbackDuration = 5f;
    public float prepareTimeout = 3f;

    private bool hasTriggered = false;
    private Collider triggerCollider;

    private void Start()
    {
        Debug.Log("JumpScareVideo script çalışıyor.");

        triggerCollider = GetComponent<Collider>();

        if (videoUIObject != null)
        {
            videoUIObject.SetActive(false);
            Debug.Log("Video UI başlangıçta kapatıldı: " + videoUIObject.name);
        }
        else
        {
            Debug.LogError("Video UI Object boş! Canvas altındaki RawImage objesini buraya sürükle.");
        }

        if (videoPlayer != null)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.Stop();
            Debug.Log("VideoPlayer bulundu: " + videoPlayer.name);
        }
        else
        {
            Debug.LogError("Video Player boş! VideoPlayer componentini buraya sürükle.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Trigger'a giren: " + other.gameObject.name + " / Tag: " + other.tag);

        if (triggerOnce && hasTriggered)
            return;

        if (other.CompareTag("Player"))
        {
            Debug.Log("Player algılandı, video jumpscare başlıyor.");

            hasTriggered = true;

            if (triggerCollider != null)
                triggerCollider.enabled = false;

            StartCoroutine(PlayJumpScareVideo());
        }
    }

    private IEnumerator PlayJumpScareVideo()
    {
        Debug.Log("Coroutine başladı.");

        if (freezeDuringJumpScare && GameFreezeManager.Instance != null)
        {
            GameFreezeManager.Instance.FreezeGame();
            Debug.Log("Oyun donduruldu.");
        }

        if (videoUIObject != null)
        {
            videoUIObject.SetActive(true);
            Debug.Log("Video UI açıldı.");
        }

        if (videoPlayer != null)
        {
            Debug.Log("Video oynatılmaya hazırlanıyor.");

            videoPlayer.Stop();
            videoPlayer.time = 0;
            videoPlayer.Prepare();

            float prepareTimer = 0f;

            while (!videoPlayer.isPrepared && prepareTimer < prepareTimeout)
            {
                prepareTimer += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!videoPlayer.isPrepared)
            {
                Debug.LogWarning("Video hazırlanamadı. Video Clip / Render Texture / Target Texture ayarlarını kontrol et.");
            }
            else
            {
                Debug.Log("Video hazır.");
            }

            videoPlayer.Play();
            Debug.Log("Video Play çağrıldı.");

            float timer = 0f;
            float duration = videoPlayer.length > 0 ? (float)videoPlayer.length : fallbackDuration;

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }

            videoPlayer.Stop();
            Debug.Log("Video bitti.");
        }
        else
        {
            Debug.LogError("VideoPlayer yok, video oynatılamadı.");
            yield return new WaitForSecondsRealtime(fallbackDuration);
        }

        if (videoUIObject != null)
        {
            videoUIObject.SetActive(false);
            Debug.Log("Video UI kapatıldı.");
        }

        if (freezeDuringJumpScare && GameFreezeManager.Instance != null)
        {
            GameFreezeManager.Instance.UnfreezeGame();
            Debug.Log("Oyun tekrar açıldı.");
        }

        if (triggerOnce)
        {
            if (triggerCollider != null)
                triggerCollider.enabled = false;
        }
        else
        {
            hasTriggered = false;

            if (triggerCollider != null)
                triggerCollider.enabled = true;
        }
    }
}