using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class playerLogic : MonoBehaviour
{
    public static playerLogic Instance;

    [NonSerialized]
    public Vector2 deltaX = new Vector2(0.3f, 0.68f); // delta for ileri geri

    [NonSerialized]
    public Vector2 deltaY = new Vector2(1.267f, -0.335f); // delta for sag sol sag+ sol-

    private Vector2 delta; // anlik delta

    public TMP_Text stepCounter;

    private int backStep = 0;
    private int forwardStep = 0;
    private float speed = 5f;
    public float arcHeight = 0.3f;
    private Vector2 target;
    public static bool moving = false;
    private int flag = 1;    
    


    // Yeni Input System Action
    private InputAction moveAction;
    private int indexKill = 1;
    public Animator anim;

    //restart pack
    private Vector2 basePos;

    //crash pack
    private bool playerAlive = true;    

    //pause pack
    public bool isEnabled = true;  

    //player map
    private bool permission = false;    
    public int pRow = 5;
    public int pCol = 0;
    private int targetDir = 0; // 1 ileri , -1 geri, 2 sag , -2 sol


    private bool encounterObstacle(int row, int col)
    {
        if(Map.Instance.GetTile(row, col) == 4)
            return true;
        return false;   
    }


    private void fatalRestart()
    {
        //isEnabled = true;   
        playerAlive = true;
        permission = false; 
        pRow = 5;
        pCol = 0;
        targetDir=0;
        transform.position = basePos;
        target = basePos + deltaX;
        moving = false;
        backStep = 0;
        forwardStep = 0;
        stepCounter.text = 0.ToString();
        indexKill = 1;
    }

    private void OnEnable()
    {
        restartGate.OnRestartGatePassed += fatalRestart;
        gameOverGate.GameOverGatePassed += handleCrash;
        uiManagerX.callbackLogic += stateControl;
    }

    private void OnDisable()
    {
        restartGate.OnRestartGatePassed -= fatalRestart;
        gameOverGate.GameOverGatePassed -= handleCrash;
        uiManagerX.callbackLogic += stateControl;
    }

    public static Vector3 GetPlayerPosition()
    {
        if (Instance == null) return Vector3.zero;
        return Instance.transform.position;
    }



    void Awake()
    {
        Instance = this;
        moveAction = new InputAction(type: InputActionType.Button);
        moveAction.AddBinding("<Keyboard>/w");
        moveAction.AddBinding("<Keyboard>/s");
        moveAction.AddBinding("<Keyboard>/a");
        moveAction.AddBinding("<Keyboard>/d");
        moveAction.Enable();
    }

    void Start()
    {
        basePos = transform.position;
        target = basePos + deltaX;
        stepCounter.text = 0.ToString();
    }

    private void stateControl(bool state)
    {
        isEnabled = state;
    }

    private void handleCrash()
    {
        playerAlive = false;
    }   

    private void forward()
    {
        Debug.Log("W pressed");
        targetDir = 1;
        permission = directionPermission();

        if (permission) 
        {
            if (backStep > 0)
            {
                backStep -= 1;
            }
            else
            {
                forwardStep += 1;
                if (forwardStep >= 8)
                {
                    generateWayX.Instance.DeleteLine(indexKill);
                    indexKill++;
                }
                generateWayX.Instance.addNewLine();
            }
            stepCounter.text = (forwardStep).ToString();
        }
    }

    private void backward()
    {
        targetDir = -1;
        permission = directionPermission();
        if (permission) 
        {
            if (backStep >= 4)
            {
                permission = false;
                return;
            }
            Debug.Log("S pressed");
            flag = -1;
            backStep += 1;
        }
    }

    private void left()
    {
        targetDir = -2;
        permission = directionPermission();
        if (permission)
        {
            Debug.Log("A pressed");
            delta = deltaY;
            flag = -1;
        }
    }

    private void right()
    {
        targetDir = 2;
        permission = directionPermission();

        if (permission) 
        {
            Debug.Log("D pressed");
            delta = deltaY;
        }
    }

    private bool directionPermission()
    {
        bool res = false;

        switch (targetDir)
        {
            case 1:
                res = encounterObstacle(pRow + 1, pCol);
                break;
            case -1:
                res = encounterObstacle(pRow - 1, pCol);
                break;
            case 2:
                res = encounterObstacle(pRow, pCol + 1);
                break;
            case -2:
                res = encounterObstacle(pRow, pCol - 1);
                break;
            default:
                // istenmeyen bir yön geldiðinde burasý çalýþýr, opsiyonel
                break;
        }
        if (res)
        {
            Debug.Log("Encountered obstacle at (" + pRow + ", " + pCol + ") when moving direction " + targetDir);
            
        }
        return !res;
    }

    private void mainBlock()
    {
        if (moveAction.WasPressedThisFrame() && !moving)
        {
            delta = deltaX;
            flag = 1;

            if (Keyboard.current.wKey.wasPressedThisFrame)
            {
                forward();
            }
            else if (Keyboard.current.sKey.wasPressedThisFrame)
            {
                backward();
            }
            else if (Keyboard.current.aKey.wasPressedThisFrame)
            {
                left();
            }
            else if (Keyboard.current.dKey.wasPressedThisFrame)
            {
                right();
            }

            if(!permission){
                return;
            }

            target = (Vector2)transform.position + delta * flag;

            pRow += (targetDir == 1) ? 1 : (targetDir == -1) ? -1 : 0;
            pCol += (targetDir == 2) ? 1 : (targetDir == -2) ? -1 : 0;

            StartCoroutine(MoveWithArc(target));
        }
    }

    void Update()
    {
        if(playerAlive && isEnabled) mainBlock();
    }

    private System.Collections.IEnumerator MoveWithArc(Vector2 targetPoint)
    {
        audioManagerX.Instance.sfxPlayer(audioManagerX.Instance.stepSFX);
        anim.SetBool("isWalking", true);
        moving = true;
        Vector2 start = transform.position;
        float t = 0f;

        //anim.SetInteger("walkSP", 5);
        while (t < 1f)
        {
            t += Time.deltaTime * speed;
            Vector2 linearPos = Vector2.Lerp(start, targetPoint, t);
            float height = Mathf.Sin(t * Mathf.PI) * arcHeight;
            transform.position = new Vector3(
                linearPos.x,
                linearPos.y + height,
                0
            );
            yield return null;
        }

        anim.SetBool("isWalking", false);
        transform.position = targetPoint;
        moving = false;
    }
}
