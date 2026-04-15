using UnityEngine;

public class carMove : MonoBehaviour
{
    [HideInInspector] public float angleDeg = -15f;
    [HideInInspector] public float pathLength = 25f;
    [HideInInspector] public int speed = 3;
    private int defaultSpeed;

    private float distance = 0f;
    private Vector3 dir;


    [HideInInspector] public Vector3 originalStartPos; // POZÝTÝF YÖN ÝÇÝN ASIL BAÞLANGIÇ
    private Vector3 currentStartPos;                   // ÞU ANKÝ BAÞLANGIÇ (tersse final)

    private Collider2D carCollider;
    private carMoveAttchForCollýder scriptX;

    [HideInInspector] public int linetype;
    [HideInInspector] public int lineIndex;




    void OnEnable()
    {
        // 1. Hýz yönüne göre baþlangýç pozisyonu ayarla
        float rad = angleDeg * Mathf.Deg2Rad;
        dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f).normalized;

        defaultSpeed = speed;

        if (speed < 0)
        {
            // Ters yönde: final pozisyondan baþla
            currentStartPos = originalStartPos + dir * pathLength;
        }
        else
        {
            // Düz yönde: baþýndan baþla
            currentStartPos = originalStartPos;
        }

        transform.localPosition = currentStartPos;
        distance = 0f; // her zaman sýfýrdan baþla
    }

    void Start()
    {
        // Collider ayarlarý
        carCollider = transform.Find(linetype + "x" + linetype).GetComponent<Collider2D>();
        transform.Find("0x0").GetComponent<Collider2D>().isTrigger = true;
        transform.Find("1x1").GetComponent<Collider2D>().isTrigger = true;
        scriptX = carCollider.GetComponent<carMoveAttchForCollýder>();

        // originalStartPos dýþarýdan set ediliyor (carPoolManagerX.SetupCar'da)
        // Burada dokunma!
    }

    void Update()
    {
        if (GlobalData.paused) return; 
        // Trafik ýþýðý çarpma kontrolü
        if (scriptX.isTouching)
        {
            speed = 0;
        }
        else if (speed == 0)
        {
            speed = defaultSpeed;
        }

        // Hareket
        distance += speed * Time.deltaTime; // negatif speed = ters yöne

        // Yolu bitirdi mi?
        float traveled = Mathf.Abs(distance);
        if (traveled >= pathLength)
        {
            // Return to pool, orijinal baþlangýç pozisyonunu ver
            carPoolManagerX.Instance.ReturnCarToPool(this.gameObject, lineIndex, originalStartPos);
            return;
        }
        // Pozisyonu güncelle
        transform.localPosition = currentStartPos + dir * distance;
    }
}