using UnityEngine;

public partial class railGunScript : MonoBehaviour
{
    public float angleDeg = -135f; // ok yönü
    public float speed = 5f;
    public float maxDistance = 20f;

    private Vector3 startPosition;
    private Vector3 direction;

    public float xScaleIntensity = 0.6f;
    public float xScaleSpeed = 30f;

    public float yScaleIntensity = 0.1f;
    public float yScaleSpeed = 6f;

    // State
    public bool isEnabled = true;    // pause kontrolü (UI'dan geliyor)
    private int coolDown = 9;
    private bool cooldownTriggered = false;
    private float idleTimer = 0f;
    private bool isFiring = false;
    private bool isAlive = true;

    private Vector2 delta = new Vector2(5.828749f, 6.776989f);
    private Vector3 playerPos = Vector3.zero;
    private Vector3 basePos = new Vector3(-19,0,0);
    private SpriteRenderer sr;

    public static event System.Action onFire;
    private bool invoked = false;


    private void onRestart()
    {
        // Restart olunca her þey resetlenir — ancak eðer restart esnasýnda
        // mermiyi iptal etmek istersen burada isFiring = false atarsýn.
        invoked = false;
        cooldownTriggered = false;
        idleTimer = 0f;
        isFiring = false;
        isAlive = true;
        transform.position = basePos;
    }

    private void handleHit()
    {
        isAlive = false;

    }

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.enabled = false; // baþlangýçta görünmez
    }

    private void setupRail()
    {
        playerPos = playerLogic.GetPlayerPosition();
        if(playerPos == Vector3.zero)
        {
            Debug.LogWarning("SITUATION ALERT: playerPos is ZERO");
            return;
        }
        transform.position = new Vector3(playerPos.x + delta.x, playerPos.y + delta.y, playerPos.z);
        startPosition = transform.position;
    }

    private void OnEnable()
    {
        uiManagerX.callbackLogic += stateControl;
        restartGate.OnRestartGatePassed += onRestart;
        gameOverGate.GameOverGatePassed += handleHit;
    }

    private void OnDisable()
    {
        uiManagerX.callbackLogic -= stateControl;
        restartGate.OnRestartGatePassed -= onRestart;
        gameOverGate.GameOverGatePassed -= handleHit; // düzelttim (+= hatasý giderildi)
    }

    private void stateControl(bool state)
    {
        // UI veya game state pause/unpause gönderiyor
        isEnabled = state;
    }

    void Start()
    {
        float angleRad = angleDeg * Mathf.Deg2Rad;
        direction = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0).normalized;
    }

    private void interCooler()
    {
        // only run when not firing
        if (isFiring) return;

        // PLAYER DURUYORSA -> idle timer artar
        if (!playerLogic.moving)
        {
            idleTimer += Time.deltaTime;

            if (idleTimer >= coolDown && !cooldownTriggered)
            {
                cooldownTriggered = true;
                idleTimer = 0f;
            }
        }
        else
        {
            // PLAYER HAREKET ETTÝ -> HER ÞEYÝ SIFIRLA
            idleTimer = 0f;
            cooldownTriggered = false;
        }
    }

    private void handleFiringMovement()
    {
        // Pause davranýþý: paused ise hareket durmalý, ama isFiring true kalmalý.
        if (!isEnabled)
        {
            // paused - hiçbir ilerleme yapma
            return;
        }

        // Gerçek hareket: firing süresince hiçbir dýþ koþul (isAlive vb.)
        // hareketi durdurmamalý.
        transform.position += direction * speed * Time.deltaTime;

        float currentDistance = Vector3.Distance(startPosition, transform.position);

        if (currentDistance >= maxDistance)
        {
            // Hedefe ulaþtý — pozisyon resetle ve firing'i kapat
            transform.position = startPosition;
            isFiring = false;
            // idleTimer sýfýrlanýr ki yeni cooldown beklesin
            idleTimer = 0f;
            cooldownTriggered = false;
        }

        // Görsel pulsatasyon (scale)
        float xPulse = Mathf.Sin(Time.time * xScaleSpeed) * xScaleIntensity;
        float yPulse = Mathf.Sin(Time.time * yScaleSpeed) * yScaleIntensity;

        // z = 1f býrakýldý
        transform.localScale = new Vector3(xPulse, yPulse, 1f);

        float idleX = Mathf.Sin(Time.time * xScaleSpeed) * xScaleIntensity * 0.2f;
        float idleY = Mathf.Sin(Time.time * yScaleSpeed) * yScaleIntensity * 0.2f;
        transform.localScale = new Vector3(idleX, idleY, 1f);
    }

    private void mainBlock()
    {
        // Eðer zaten atýþ baþladýysa -> sadece firing movement'ý uygula (pause hariç).
        if (isFiring)
        {
            if (!invoked) 
            {
                onFire?.Invoke();
                sr.enabled = true; // atýþ baþladýðýnda görünür yap
                setupRail(); // pozisyonu ayarla
            } 
            handleFiringMovement();
            invoked = true; 
            return;
        }

        invoked = false; 
        sr.enabled = false; // atýþ bitince görünmez yap

        // Ateþ baþlamadan önce normal kontroller uygulanýr:
        // - Eðer ölü ise hiçbir þey yapma
        if (!isAlive) return;

        // Pause: pause iken atýþ baþlamaz, tüm logic durur.
        if (!isEnabled) return;

        // Cooldown / idle yönetimi
        interCooler();

        if (!isFiring && cooldownTriggered)
        {
            isFiring = true;
            cooldownTriggered = false;
            // startPosition güncellemesi (ateþin baþladýðý noktayý kaydet)
            startPosition = transform.position;
            // (isteðe baðlý) burada bir ses/anim tetikleyebilirsin
        }


    }

    void Update()
    {
        mainBlock();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        float angleRad = angleDeg * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0);
        Gizmos.DrawLine(transform.position, transform.position + dir * maxDistance);
    }
}
