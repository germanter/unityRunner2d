using UnityEngine;
using System.Collections;

public class headScript : MonoBehaviour
{
    public bool isRailed = false;
    public static event System.Action onRail;
    public Animator anim;

    // Restart anýnda çalýþacak "Toparlama" iþlemi
    private void fatalRestart()
    {

        isRailed = false;

        // Objeleri tekrar aktif etme mantýðý
        Transform parentTransform = transform.parent;
        if (parentTransform != null)
        {
            // Ýsimle objeleri bul
            Transform mainChar = parentTransform.Find("mainCharacter11764524467");
            Transform capsule = parentTransform.Find("Capsule");

            // --- Ýnce Ýþçilik: Önce var mý bak, sonra kapalý mý diye yokla ---
            if (mainChar != null)
            {
                if (!mainChar.gameObject.activeSelf) // Eðer kapalýysa (disable ise)
                {
                    mainChar.gameObject.SetActive(true); // Geri getir
                    mainChar.localScale = new Vector3(0.74544f, 0.74544f, 0.74544f);
                    Debug.Log("Restart: mainCharacter tekrar aktif edildi.");
                }
            }

            if (capsule != null)
            {
                if (!capsule.gameObject.activeSelf) // Eðer kapalýysa
                {
                    capsule.gameObject.SetActive(true); // Geri getir
                    Debug.Log("Restart: Capsule tekrar aktif edildi.");
                }
            }
        }
    }

    void OnEnable()
    {
        restartGate.OnRestartGatePassed += fatalRestart;
    }

    void OnDisable()
    {
        restartGate.OnRestartGatePassed -= fatalRestart;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isRailed) return;

        if (other.CompareTag("railGun"))
        {
            Debug.Log("player hit by alien rail");

            Transform parentTransform = transform.parent;
            if (parentTransform != null)
            {
                Transform capsule = parentTransform.Find("Capsule");

                if (capsule != null) capsule.gameObject.SetActive(false);
            }


            if (anim != null) anim.SetBool("isRailed", true);

            StartCoroutine(RailProcessRoutine());
        }
    }

    private IEnumerator RailProcessRoutine()
    {
        // 0.4 saniye duraklatma
        yield return new WaitForSeconds(0.2f);

        Transform parentTransform = transform.parent;
        if (parentTransform != null)
        {
            Transform mainChar = parentTransform.Find("mainCharacter11764524467");
            Transform capsule = parentTransform.Find("Capsule");

            // Brutal kapatma
            if (mainChar != null) mainChar.gameObject.SetActive(false);
            if (capsule != null) capsule.gameObject.SetActive(false);
        }

        isRailed = true;
        onRail?.Invoke();

        if (anim != null) anim.SetBool("isRailed", false);


        // Animasyonu sýfýrla
    }
}