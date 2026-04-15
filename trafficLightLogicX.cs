using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
//IEnumerate hakkinda bilgi -> eslinde adim adim isleyir, bir datani yaratmaqcin isleyir datani addim addim yaradmaycin,
//amma unity de esasen zamanlayici kimi isleyir
public class trafficLightLogicX : MonoBehaviour
{
    public Collider2D trlCollider;
    public GameObject red;
    public GameObject green;

    private SpriteRenderer redSR;
    private SpriteRenderer greenSR;
    public Light2D redLight;
    public Light2D greenLight;

    private Coroutine lightLoopCoroutine;
    private bool lightState = true;

    private void disabler()
    {
        if (lightLoopCoroutine != null)
        {
            StopCoroutine(lightLoopCoroutine);
            lightLoopCoroutine = null;
        }
        generateWayX.Instance.returnLampToPool(this.gameObject);
    }

    private void OnEnable()
    {
        restartGate.OnRestartGatePassed += disabler;
    }

    private void OnDisable()
    {
        restartGate.OnRestartGatePassed -= disabler;
    }


    void Start()
    {
        redSR = red.GetComponent<SpriteRenderer>();
        greenSR = green.GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (lightLoopCoroutine == null)
        {
            lightLoopCoroutine = StartCoroutine(LightLoop());

        }
        if((transform.parent == null && lightState))
        {
            disabler();
        }
    }

    IEnumerator LightLoop()
    {
        while (true)
        {
            lightState = true;
            Debug.Log("GREEN " + lightState);
            trlCollider.enabled = false;
            redLight.enabled = false;
            greenLight.enabled = true;
            greenSR.color = new Color(0f / 255f, 255f / 255f, 15f / 255f);
            redSR.color = new Color(64f / 255f, 0f / 255f, 3f / 255f);
            yield return new WaitForSeconds(10f);

            lightState = false;
            Debug.Log("RED " + lightState);
            trlCollider.enabled = true;
            redLight.enabled = true;
            greenLight.enabled = false;
            greenSR.color = new Color(0f / 255f, 66f / 255f, 4f / 255f);
            redSR.color = new Color(255f / 255f, 0f / 255f, 12f / 255f);
            yield return new WaitForSeconds(5f);

        }
    }
}
