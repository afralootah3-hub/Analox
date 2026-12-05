using System;
using System.ComponentModel.Design;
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
    public TextMeshProUGUI doorHeaderTMP;

    [Header("The camera for this door's zone")]
    public CameraSwap cameraSwap;

    public static LoadRoom _activeDoor;
    public TextMeshProUGUI subheaderTMPPro;
    public string subheaderSTR = "INVESTIGATE THIS ROOM FOR THE DAY?";

    public Button leaveButton, stayButton;
    public bool entered;
    private PlayerController _playercc;
    [Header("This is shown when trying to enter a room from mainhouse")]
    [SerializeField] private string _roomName;
    private Collider col;
    private bool canInteractDoor;

    [Header("ONLY FOR DOORS LEADING TO ROOMS \n DO NOT TICK FOR HOUSE ENTRANCE DOOR")]
    public bool _lockDoor;

    [Header("ENTRANCE DOOR MESSAGE IF PLAYER HASN'T \n ENTERED A ROOM")]
    [SerializeField] private string _blockedExitNode;

    [Serializable]
    public enum DoorType
    {
        BedroomDoor, OfficeDoor, DiningRoomDoor, EntranceDoor, ExitroomDoor
    }

    public DoorType doorTo;

    private void Awake()
    {
        
        
    }
    private void Start()
    {
        InitalizeDoor();
        //doorChoiceHolder.SetActive(false);
        col = GetComponent<SphereCollider>();
        if (entered && _lockDoor) col.enabled = false;   
    }

    private bool IsRoomDoor =>
        doorTo == DoorType.DiningRoomDoor ||
        doorTo == DoorType.BedroomDoor ||
        doorTo == DoorType.OfficeDoor;

    private bool HasBeenEntered()
    {
        var e = GameController.instance.enterC;
        switch (doorTo)
        {
            case DoorType.BedroomDoor: return e.enteredBedroom;
            case DoorType.OfficeDoor: return e.enteredOffice;
            case DoorType.DiningRoomDoor: return e.enteredDiningRoom;
            default: return false;
        }
    }

    public void OpenDoorMenu()
    {
        if (entered) return; // display a ui maybe 

        // if its an entrance door play a dialog line if player
        // hasn't enetered any of the rooms but is trying to leave 

        if(doorTo == DoorType.EntranceDoor && !GameController.instance.roomsLocked)
        {
            Debug.Log("Unable to leave, no room entered today");
            if(_blockedExitNode != null)
            {
                PillManager.instance.beginDialogLine(_blockedExitNode);
                return;
            }
        }



        if (GameController.instance.roomsLocked && IsRoomDoor && _lockDoor)
        {
            Debug.Log("rooms are locked.");
            //add a ui message that the door is locked? 
            //possinbly show notification
            return;
        }

        if (_playercc == null) _playercc = PlayerController.instance;

        _activeDoor = this;
        _playercc.setPlayerState(PlayerController.playerState.isDisabled);
        doorChoiceHolder.SetActive(true);


        leaveButton.onClick.RemoveAllListeners();
        stayButton.onClick.RemoveAllListeners();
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
        
    }

    public void EnterDoor()
    {
        if (_activeDoor != this) return;
        _activeDoor = null;


        leaveButton.onClick.RemoveAllListeners();
        stayButton.onClick.RemoveAllListeners();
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
        if (_activeDoor == this) _activeDoor = null;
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

        /*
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
        */

        if (HasBeenEntered())
        {
            entered = true;
            Lockdoor();
        }
        
        
        doorChoiceHolder.SetActive(false);
        Debug.Log("Loaded Door");



        if (doorChoiceHolder == null || _playercc == null) Debug.LogWarning("DOOR FAILED TO GRAB COMPONENT");
    
        
        }

    private void OnTriggerEnter(Collider other)
    {
        canInteractDoor = true;
        if (_roomName == null || doorHeaderTMP == null) return;
        doorHeaderTMP.text = _roomName;
        subheaderTMPPro.text = subheaderSTR;
    }

    private void OnTriggerExit(Collider other)
    {
        canInteractDoor = false;
        if (_roomName == null || doorHeaderTMP == null) return;
        doorHeaderTMP.text = "";
        subheaderTMPPro.text = "";
    }

}
