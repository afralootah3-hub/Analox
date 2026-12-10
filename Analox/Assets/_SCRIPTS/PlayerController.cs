using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using static GameController;
using RangeAttribute = UnityEngine.RangeAttribute;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System;
using Yarn.Unity;

[RequireComponent(typeof(NavMeshAgent))]
public class PlayerController : MonoBehaviour, IDataHandler
{
    // handles point and click, as well as CAMERA stuff (orthographic room viewing)

    public static PlayerController instance { get; private set; }

    [Header("ANIMATOR STUFF")]
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _spriteTransform;
    private Vector3 facingDir = Vector3.back;
    [SerializeField] private float _moveThreshold = 0.1f;

    public enum playerState { isIdle, isMoving, isDisabled }
    [Header("READ ONLY - DEBUG")]
    [SerializeField] public playerState currentState = playerState.isIdle; //default state

    private NavMeshAgent agent;
    private Animator playerAnimator;

    [Header("CAMERA SETTINGS")]
    public Camera _pActiveCam;
    public CinemachineCamera _cineMActiveCam; //for swapping priority
    public Transform _cameraHolder; //controls the rotation stuff (ONE PER SCENE)
    public bool fixedCamera; // if we want the camera to not be controlled (used to disable pplayer input to rotate camera)
    private bool _isRotating; // safety check to prevent spamming button 
    public float camRotSpeed = 5f;
    public InputActionAsset playerActions;
    private InputAction _clickAction;
    private InputAction _pointAction;
    private InputAction _rotateCamAction;
    [Header("Movement Settings")]
    [Range(0, 20)]
    public float moveSpeed = 10f;


    [Header("Object Interaction")]
    public Vector2 boxCastSize = new Vector2(0.1f, 0.1f);
    private InteractableObj _hoveredObj; // cache //
    public LayerMask interactLayer;

    [Tooltip("Whether or not to show a ui prompt when the player is nearby the object or whenever the mouse hovers")]
    public bool hoverWhenNearby = false; 
    private UiManager _ui;

    private LayerMask groundLayerMask;

    private LayerMask objectsLayerMask;

    private LayerMask loadDoorLayerMask;
    private LayerMask doorsLayerMask;
    private LayerMask drawerLayerMask;

    private InteractableObj _doorInRange;

    private LoadRoom _loadRoom;
    private List<InteractableObj> _nearby = new List<InteractableObj>();

  
    



    // reference interactable script / scriptable obj


    public void ReloadPlayerVariables()
    {


        //_pActiveCam = null;
        _pActiveCam = Camera.main;
        _cameraHolder = null;
        //currentState = playerState.isIdle;
        _cameraHolder = GameObject.FindGameObjectWithTag("camHolder").GetComponent<Transform>();
      


    }


    private void Awake()
    {
        groundLayerMask = LayerMask.GetMask("ground");
        objectsLayerMask = LayerMask.GetMask("iObject");
        doorsLayerMask = LayerMask.GetMask("door");
        drawerLayerMask = LayerMask.GetMask("drawer");
        loadDoorLayerMask = LayerMask.GetMask("loadDoor");
        
       


        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        //anim = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.speed = moveSpeed;
        
        if(playerActions == null)
        {
            Debug.LogError("MISSING INPUT ACTION ASSET FROM INSPECTOR");
        }

        // fetch needed actions
        _clickAction = playerActions.FindAction("Player/Click");
        _pointAction = playerActions.FindAction("Player/Point");
        _rotateCamAction = playerActions.FindAction("Player/RotateCam");


    }

    private void Start()
    {
        _ui = GameController.instance.GetComponent<UiManager>();
        
        // this will later be moved to ONSCENELOAD //
        //_cameraHolder = GameObject.FindWithTag("camHolder").transform;
    }


    

    private void Update()
    {
        if (_pActiveCam == null) ReloadPlayerVariables();
        Ray ray = _pActiveCam.ScreenPointToRay(_pointAction.ReadValue<Vector2>());

        _pActiveCam = Camera.main;
        if (_ui == null) _ui = GameController.instance.GetComponent<UiManager>();

        if(!_InputBlocked && Physics.Raycast(ray,
            out RaycastHit hit, Mathf.Infinity, interactLayer))
        {
            _ui.ShowPrompt(hit.transform);

        }
        else
        {
            _ui.HidePrompt();
        }
        AnimateSprite();
        //Debug.Log(currentState);

        if(_doorInRange != null)
        {
            _ui.OpenDoor(_doorInRange);
        }

        //Debug.Log(_InputBlocked + "" + _isRotating + fixedCamera + _cameraHolder);

    }
    #region ANIMATION HERE

    private void AnimateSprite()
    {
        if (agent == null || !agent.enabled) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 camForward = cam.transform.forward;
        camForward.y = 0f;
        camForward.Normalize();

        Vector3 camRight = cam.transform.right;
        camRight.y = 0f;
        camRight.Normalize();

        //only update while moving so idle keeps last direction 
        Vector3 velo = agent.velocity;
        velo.y = 0f;

        bool moving = velo.magnitude > _moveThreshold;

        if (moving) facingDir = velo.normalized;

        //
        float x = Vector3.Dot(facingDir, camRight);
        float y = Vector3.Dot(facingDir, camForward);

        _animator.SetFloat("MoveX", x);
        _animator.SetFloat("MoveY", y);
        _animator.SetBool("IsMoving", moving);

    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        _spriteTransform.rotation = cam.transform.rotation;

       // _spriteTransform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
    }


    #endregion


    void OnEnable()
    {
        if (instance != this) return;

        playerActions.Enable();
        _clickAction.performed += OnClickPerformed;
        SceneManager.sceneLoaded += OnSceneLoaded;
        //currentState = playerState.isIdle;
        if (MenusManager.instance == null) return;

       
        
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        playerActions.Enable();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = true;
        Debug.Log("LOADED SCENE " + scene.name);
        //setPlayerInput(false);
        _clickAction = playerActions.FindAction("Player/Click");
        _pointAction = playerActions.FindAction("Player/Point");
        _rotateCamAction = playerActions.FindAction("Player/RotateCam");
        //setPlayerState(playerState.isIdle);
    }

    private void OnDisable()
    {
        if (instance != this) return;
        playerActions.Disable();
        _clickAction = playerActions.FindAction("Player/Click");
        _pointAction = playerActions.FindAction("Player/Point");
        _rotateCamAction = playerActions.FindAction("Player/RotateCam");
        _clickAction.performed -= OnClickPerformed;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        MenusManager.instance.leftButton.onClick.RemoveListener(CamButtonLeft);
        MenusManager.instance.rightButton.onClick.RemoveListener(CamButtonRight);

    }

    #region PLAYER STATES
    public void setPlayerState(playerState newstate)
    {

        if (newstate == currentState) return; //same state so return

        currentState = newstate;


        // PLAYER ANIMATION NOT HANDLED HERE, HANDLED BY VELOCITY CHECK //

        switch (currentState)
        {
            case playerState.isIdle:
                Debug.Log("Player is in Idle state");
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                break;
            case playerState.isDisabled:
                Debug.Log("Disabling player movement");
                //currentState = playerState.isIdle;
                
                // disable player movement

                break;
        }




    }

    public void setPlayerInput(bool disabled)
    {
        if (disabled)
        {
            setPlayerState(playerState.isDisabled);
            Debug.Log("set player input to bool: " + disabled);
        }
        else if (!disabled)
        {
            Debug.Log(this.name + "set player as idle");
            setPlayerState(playerState.isIdle);
            Debug.Log("set player input to bool: " + disabled);
        }
    }



    // a bool for blocking input (shortens if statements and helps with readabilty)
    // THIS IS AUTOMATICALLY SET BY STATE MACHINE AND DOES NOT GET EDITED BY OTHER SCRIPTS
    public bool _InputBlocked => currentState == playerState.isDisabled || (PillManager.instance != null && PillManager.instance._qteActive);
    #endregion

    // handles movement AND checks if we click on an object and are WITHIN RANGE

    #region INPUT AND RAYCAST
    public void OnClickPerformed(InputAction.CallbackContext context)
    {


        //  the actual logic where stuff happens when u click on it is handled in UI MANAGER  //
        // PlayerCC fires raycast and UI manager runs the logic //
        //Debug.Log("CLICK PERFORMED");
        if (_InputBlocked || currentState == playerState.isDisabled) return;

        if (_pActiveCam == null) _pActiveCam = Camera.main;

        if (_InputBlocked) return;
       // Debug.Log("CLICKED");

        //read current screen position of mouse
        Vector2 mouseSPos = _pointAction.ReadValue<Vector2>();

        //ray cast onto floor
        Ray ray = _pActiveCam.ScreenPointToRay(mouseSPos);
        //int groundLayerMask = LayerMask.GetMask("ground");
        //int objectsLayerMask = LayerMask.GetMask("iObject");

        Debug.DrawRay(ray.origin, ray.direction * 100f, Color.red, 2f);

        // checks object FIRST before ground 

        //      CHECK 1     CHECK FOR INTERACTABLE OBJECTS      //

        /* using a list 
            the player's collider can overlap several interactables (drawer that contains an interactable obj)
            so the list of _nearby holds any number of objects unlike ontriggerEnter/Exit 
            -> ontrigger checks if player trigger overlaps object collider
                -> if it does add it to the list , when it no longer does remove it from the list
            -> raycast checks what the mouse points at 
         */

        if (_nearby.Count > 0 && Physics.Raycast(ray, out RaycastHit objHit, Mathf.Infinity, objectsLayerMask))
        {
            InteractableObj clicked = objHit.collider.GetComponentInParent<InteractableObj>();

            //only inspect if inside trigger

            // contains() is a range check, to ensure player can only interact with when nearby //
            if (clicked != null && _nearby.Contains(clicked))
            {
               // agent.ResetPath(); //stop walking

                if (clicked.GetComponentInChildren<NpcInteract>() != null) return;

                _ui.EnterInspect(clicked.gameObject);
                return; //so we dont keep walking
            }
        }

        
        if (Physics.Raycast(ray, out RaycastHit loadHit, Mathf.Infinity, loadDoorLayerMask, QueryTriggerInteraction.Collide))
        {

            LoadRoom room = loadHit.collider.GetComponentInParent<LoadRoom>();
            Debug.Log("HIT" + room);

           

            if(room != null)
            {   if (room != _loadRoom)
                {
                    Debug.Log("OUT OF RANGE");
                }
                else
                {
                    

                    room.OpenDoorMenu();
                    room = null;
                    //agent.ResetPath();
                    return;
                }
            }
        }
        else
        {
            Debug.Log("HIT NOTHING");
        }
        
        if(Physics.Raycast(ray, out RaycastHit npcHit, Mathf.Infinity,
            objectsLayerMask, QueryTriggerInteraction.Collide)
            && npcHit.collider.CompareTag("iObj") 
            && npcHit.collider.GetComponentInParent<NpcInteract>() != null)
        {
            Vector3 npcPos = npcHit.collider.transform.position;

            //if unwalkable snap to nearest point
            if(NavMesh.SamplePosition(npcPos, out NavMeshHit navhit, 10f, NavMesh.AllAreas))
            {
                agent.SetDestination(navhit.position);
                _ui.ShowCursorPrompt(navhit.position);
            }
            return; //dont fall through to ground raycast

        }


        /* turning off clicking on doors, now changing it to a button press

        //      CHECK 2     CHECK FOR DOORS/DRAWERS         //
        if (_nearby.Count > 0 && Physics.Raycast(ray, out RaycastHit doorHit, Mathf.Infinity, doorsLayerMask))
        {
            InteractableObj clicked = doorHit.collider.GetComponentInParent<InteractableObj>();
            ItemData doorDataCache = clicked.itemdata;
            //only inspect if inside trigger

            if (clicked != null && _nearby.Contains(clicked))
            {
                agent.ResetPath(); //stop walking
                //call door function from ui manager

                _ui.OpenDoor(doorDataCache); //send item data to ui manager


                return; //so we dont keep walking
            }
        }
        */

        //      CHECK 3    DRAWERS         //
        if (_nearby.Count > 0 && Physics.Raycast(ray, out RaycastHit drawerHit, Mathf.Infinity, drawerLayerMask))
        {
            InteractableObj clicked = drawerHit.collider.GetComponentInParent<InteractableObj>();
            ItemData drawerCache = clicked.itemdata;
            //only inspect if inside trigger

            Debug.Log("HIT DRAWER");
            

            if (clicked != null && _nearby.Contains(clicked))
            {
                //agent.ResetPath(); //stop walking
                //call door function from ui manager

                _ui.OpenDrawer(drawerCache); //send item data to ui manager


                return; //so we dont keep walking
            }
        }


        // GROUND CHECK // LAST PRIORITY FOR RAYCAST

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (_ui == null) _ui = FindFirstObjectByType<UiManager>();

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundLayerMask))
        {
            //Debug.Log(hit);

            if (!agent.enabled) agent.enabled = true;
            if (!agent.isOnNavMesh)
            {
                if(NavMesh.SamplePosition(transform.position, out NavMeshHit navhit, 1f, NavMesh.AllAreas))
                {
                    agent.Warp(navhit.position);
                }
                else
                {
                    return;
                }
            }


            agent.SetDestination(hit.point);
            _ui.ShowCursorPrompt(hit.point);
        }



        
    }

    public void OnRotatePerformed(InputAction.CallbackContext context)
    {
        if (_cameraHolder == null) ReloadPlayerVariables();
        

        if (_InputBlocked || _isRotating || fixedCamera || _cameraHolder == null) {
            Debug.Log(_InputBlocked + "" + _isRotating + fixedCamera + _cameraHolder);
            
            return; }

        //

        Debug.Log("HIT ROTATE KEY");
        float Axis = _rotateCamAction.ReadValue<float>();
        bool isRight;
        
        if(Axis > 0)
        {
            isRight = true;
        }
        else
        {
            isRight = false;
        }
        StartCoroutine(RotateCamera(isRight));

    }

    #region CAMERA BUTTON 
    public void CamButtonRight()
    {
        if (_cameraHolder == null) ReloadPlayerVariables();

        agent.ResetPath();
        if (_InputBlocked || _isRotating || fixedCamera || _cameraHolder == null)
        {
            Debug.Log(_InputBlocked + "" + _isRotating + fixedCamera + _cameraHolder);

            return;
        }

        StartCoroutine(RotateCamera(true));
    }
    public void CamButtonLeft()
    {
        agent.ResetPath();

        if (_cameraHolder == null) ReloadPlayerVariables();


        if (_InputBlocked || _isRotating || fixedCamera || _cameraHolder == null)
        {
            Debug.Log(_InputBlocked + "" + _isRotating + fixedCamera + _cameraHolder);

            return;
        }

        StartCoroutine(RotateCamera(false));
    }
    #endregion



    public IEnumerator RotateCamera(bool right)
    {
       // agent.ResetPath();
        if (_InputBlocked || _isRotating || fixedCamera || _cameraHolder == null)
        {
            Debug.Log(_InputBlocked + "" + _isRotating + fixedCamera + _cameraHolder);

            yield break;
        }
        Quaternion currentRot = _cameraHolder.transform.rotation; //store current rot

        float direction = right ? -1 : 1;

        Quaternion newRot = currentRot * Quaternion.Euler(0, (90 * direction), 0);
        _isRotating = true;
        float duration = camRotSpeed;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            _cameraHolder.transform.rotation = Quaternion.Slerp(currentRot, newRot, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        _cameraHolder.rotation = newRot;
        _isRotating = false;

    }

    #endregion

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(other.name);

        if(other.tag == "iObj")
        {
            Debug.Log("entered TRIGGER of" + other.name);

            // add obj to list of nearby objects ( this is probably overcomplicated but for now it stays)

            InteractableObj obj = other.GetComponentInParent<InteractableObj>();

            if (obj != null && !_nearby.Contains(obj)) _nearby.Add(obj);


        }

        if (other.CompareTag("doorCheck"))
        {
            _doorInRange = other.GetComponent<InteractableObj>();
        }

        if (other.tag == "loadZone")
        {
            _loadRoom = other.GetComponent<LoadRoom>();
            Debug.Log(_loadRoom);
            Debug.Log("ENTERED TRIGGER OF LOADZONe");
        }
      


    }

    private void OnTriggerExit(Collider other)
    {
        if (other.tag == "iObj")
        {
            InteractableObj obj = other.GetComponentInParent<InteractableObj>();
            if (obj != null) _nearby.Remove(obj);
        }

        if (other.CompareTag("doorCheck"))
        {
            _doorInRange = null;
        }

        if (other.tag == "loadZone")
        {
            _loadRoom = null;
            Debug.Log("EXITED LOADZONE");
        }
    }

    public void LoadData(GameData data)
    {
        if (data.playerPos == Vector3.zero) return; //fresh game spawn point

        if (agent == null) agent = GetComponent<NavMeshAgent>();

        if(NavMesh.SamplePosition(data.playerPos, out NavMeshHit hit, 50f, NavMesh.AllAreas))
        {
            if (agent.enabled) agent.Warp(hit.position);
            else transform.position = hit.position;
        }
        else
        {
            transform.position = data.playerPos;
        }


    

        
    }

    public void SaveData(ref GameData data)
    {
        data.playerPos = transform.position;
    }

    private void OnDestroy()
    {
        bool wasInstance = instance == this;
        Debug.Log($"{name} destroyed in {SceneManager.GetActiveScene().name} | wasInstance: {wasInstance}", this);
        if (wasInstance) instance = null;
    }


}
