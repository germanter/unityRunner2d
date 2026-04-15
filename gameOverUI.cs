using UnityEngine;
using UnityEngine.UI;

public class gameOverUI : MonoBehaviour
{

    private GameObject panel;
    private bool isPanelOpen = false;
    public Image pause;
    //public playerLogic playerLogic;

    void Start()
    {
        UIElement.OnClick += HandleUIClick;
        Transform child = transform.Find("main");
        if (child != null)
        {
            panel = child.gameObject;
            panel.SetActive(false);
        }
        else
        {
            Debug.LogError("Fatal Error!!! ::: gameOverUI cancel button is not detected");
        }
    }

    void Update()
    {
        
    }

    private void OnEnable()
    {
        gameOverGate.GameOverGatePassed += callBack;
    }
    private void OnDisable()
    {
        gameOverGate.GameOverGatePassed -= callBack;
    }

    private void OnDestroy()
    {
        UIElement.OnClick -= HandleUIClick;
    }

    private void callBack()
    {
        openPanel();
    }

    private void HandleUIClick(string id)
    {
        if(id == "gameOverBtn")
        {
            closePanel();
        }
    }

    private void closePanel()
    {
        panel.SetActive(false);
        pause.enabled = true;
        //playerLogic.enabled = true;
        isPanelOpen = false;
    }
    
    private void openPanel()
    {
        panel.SetActive(true);
        pause.enabled = false;
        //playerLogic.enabled = true;
        isPanelOpen = true;
    }
}
