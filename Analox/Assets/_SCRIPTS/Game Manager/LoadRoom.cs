using System;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LoadRoom : MonoBehaviour
{
    public string loadTo;
    [Header("This is where the player SPAWNS when they \n enter this room.")]
    public Transform spawnPoint;

    [Header("MAINHOUSE DOORS ONLY")]
    public Transform returnSpawn;

   // public Transform roomSpawn; //if we dont need to track lastpos

    public GameObject doorChoiceHolder;

    [Header("The camera for this door's zone")]
    public CameraSwap cameraSwap;
  
    

    public Button leaveButton, stayButton;
    public bool entered;
    private PlayerController _playercc;

    private Collider col;
    private bool canInteractDoor;

    public bool _lockDoor;

    [Serializable]
    public enum DoorType
    {
        BedroomDoor, OfficeDoor, DiningRoomDoor, EntranceDoor, ExitroomDoor
    }

    public DoorType doorTo;

    private void Awake()
    {
        InitalizeDoor();
        //doorChoiceHolder.SetActive(false);
        col = GetComponent<SphereCollider>();
        
    }
    private void Start()
    {
        if (entered && _lockDoor) col.enabled = false;   
    }
    public void OpenDoorMenu()
    {
        if (entered) return; // display a ui maybe 
        if (_playercc == null) _playercc = PlayerController.instance;

        _playercc.setPlayerState(PlayerController.playerState.isDisabled);
        doorChoiceHolder.SetActive(true);
        leaveButton.onClick.AddListener(EnterDoor);
        stayButton.onClick.AddListener(CloseDoorMenu);
    }


    #region button functions
    public void Lockdoor()
    {
        this.enabled = false;
    }

    public void Update()
    {
        //if (Keyboard.current.tKey.wasPressedThisFrame)
        //{
        //    EnterDoor(); 
        //}
    }

    public void EnterDoor()
    {
        //dont fire ontriggerexit of the cameraswap
        entered = true;
        if(cameraSwap != null)
        cameraSwap.saveCamera = true;
        //called by button and invokes method in gamecontroller
        //  doorChoiceHolder.SetActive(false);

        PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);

        //if(returnSpawn != null)
        //{
        //    GameController.instance.lastPlayerSpawn = returnSpawn.position;
        //}

        if (_lockDoor) Lockdoor();
        GameController.instance.OnSceneLoad(loadTo);
    }

    public void CloseDoorMenu()
    {
        _playercc.setPlayerState(PlayerController.playerState.isIdle);
        doorChoiceHolder.SetActive(false);
        leaveButton.onClick.RemoveListener(EnterDoor);
        stayButton.onClick.RemoveListener(CloseDoorMenu);
    }

    #endregion


    public void InitalizeDoor() //called by gamecontroller onsceneLoad :D
    {
        //doorChoiceHolder = GameObject.FindGameObjectWithTag("DoorHolder");
        _playercc = FindFirstObjectByType<PlayerController>();

        switch (doorTo)
        {
            case DoorType.BedroomDoor:
                if (GameController.instance.enterC.enteredBedroom)
                {
                    entered = true;
                    Lockdoor();
                }
                break;
            case DoorType.OfficeDoor:
                if (GameController.instance.enterC.enteredOffice)
                {
                    entered = true;
                    Lockdoor();
                }
                break;
            case DoorType.DiningRoomDoor:
                if (GameController.instance.enterC.enteredDiningRoom)
                {
                    entered = true;
                    Lockdoor();
                }
                break;
        }

        //if(doorChoiceHolder == null) GameObject.FindGameObjectWithTag("DoorHolder");
        doorChoiceHolder.SetActive(false);
        Debug.Log("Loaded Door");



        if (doorChoiceHolder == null || _playercc == null) Debug.LogWarning("DOOR FAILED TO GRAB COMPONENT");
    }

    private void OnTriggerEnter(Collider other)
    {
        canInteractDoor = true;
    }

    private void OnTriggerExit(Collider other)
    {
        canInteractDoor = false;

    }

}
