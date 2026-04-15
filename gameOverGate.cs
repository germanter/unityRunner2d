using UnityEngine;

public class gameOverGate : MonoBehaviour
{
    public static event System.Action GameOverGatePassed;
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    private void OnEnable()
    {
        playerColliderX.onCrash += callBack;
        headScript.onRail += callBack;
    }

    private void OnDisable()
    {
        playerColliderX.onCrash -= callBack;
        headScript.onRail -= callBack;
    }

    private void callBack()
    {
        Debug.Log("gameOverGate detected got callback");
        GameOverGatePassed?.Invoke();
    }

}
