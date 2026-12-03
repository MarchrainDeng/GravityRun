using TMPro;
using UnityEngine;

// ÔÚ½ÇÉ«ÒÆ¶¯ºÍÂäµØ¼EâÍEÉºó¸EÂ¼ÆÊ±¡£
// ¥­¥ã¥é¥¯¥¿©`¤ÎÒÆE¤È½ÓµØÅĞ¶¨¤Îáá¤Ë¥¿¥¤¥Ş©`¤ò¸EÂ¤¹¤E£
[DefaultExecutionOrder(200)]
public class AirborneTimer : MonoBehaviour
{
    [Header("½ÇÉ«")]
    [SerializeField] private PlayerMovement playerMovement;

    [Header("¼ÆÊ±ÎÄ×Ö")]
    [SerializeField] private TMP_Text timerText;

    // ÀÛ¼ÆÖÍ¿ÕÊ±¼ä£¬µ¥Î»ÎªÃE£
    // ¿ÕÖĞ¤Ë¤¤¤¿ÀÛÓ‹•rég¡£EÎ»¤ÏÃE£
    private float elapsedTime;

    // ¹©ºóĞø»ú¹Ø¶ÁÈ¡ÀÛ¼ÆÊ±¼ä¡£
    // áá¤Î¥®¥ß¥Ã¥¯¤«¤éÀÛÓ‹•rég¤ò²ÎÕÕ¤Ç¤­¤E£
    public float ElapsedTime => elapsedTime;

    private bool isStopped;

    public void StopTimer()
    {
        isStopped = true;
    }

    private void Awake()
    {
        elapsedTime = 0f;
        UpdateTimerText();
    }

    private void FixedUpdate()
    {
        if (isStopped)
        {
            return;
        }

        if (playerMovement == null)
        {
            return;
        }

        // Ö»ÓĞÖÍ¿ÕÊ±²ÅÀÛ¼ÆÊ±¼ä£¬ÂäµØÊ±±£Áôµ±Ç°ÊıÖµ¡£
        // ¿ÕÖĞ¤Ë¤¤¤Eg¤À¤±¼ÓËã¤·¡¢½ÓµØÖĞ¤Ï¬FÔÚ¤Î‚¤ò¾S³Ö¤¹¤E£
        if (!playerMovement.IsGrounded)
        {
            elapsedTime += Time.fixedDeltaTime;
        }
    }

    private void LateUpdate()
    {
        UpdateTimerText();
    }

    private void UpdateTimerText()
    {
        if (timerText == null)
        {
            return;
        }

        // ½«ÀÛ¼ÆÊ±¼ä×ª»»Îª°Ù·ÖÖ®Ò»ÃE£
        // ÀÛÓ‹•rég¤E00·Ö¤Î1ÃEË‰ä“Q¤¹¤E£
        int totalCentiseconds = Mathf.FloorToInt(elapsedTime * 100f);

        int seconds = totalCentiseconds / 100;
        int centiseconds = totalCentiseconds % 100;

        // ÏÔÊ¾¸ñÊ½£ºÃE°Ù·ÖÖ®Ò»ÃE£
        // ±úæ¾ĞÎÊ½£ºÃE100·Ö¤Î1ÃE£
        timerText.text = $"{seconds:00}:{centiseconds:00}";
    }

    // ½«¼ÆÊ±»Ö¸´Îª00:00£¬¹©ºóĞøÖØÖÃ¹¦ÄÜµ÷ÓÃ¡£
    // áá¤Î¥E»¥Ã¥È™CÄÜ¤«¤éºô¤Ó³ö¤·¡¢00:00¤Ë‘ø¤¹¡£
    public void ResetTimer()
    {
        elapsedTime = 0f;
        UpdateTimerText();
    }
}