using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.ProBuilder.Shapes;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Yarn.Unity;
using System.IO;
using System.Collections;
using System.Security;

public enum dayState { prologue ,day1, day2, day3, gameEnd}
public class GameController : MonoBehaviour, IDataHandler
{
    public static GameController instance { get; set; }

    public string removedNPCCACHE_STR;
    
    //public GameObject playerRig;
    [Serializable]
    public struct enteredCheck
    {
        public bool enteredBedroom;
        public bool enteredOffice;
        public bool enteredDiningRoom;
    }

    [Serializable]
    public struct transitions
    {
        public string cutScene;
        public string nodePrefix;

    }

    private bool playedOpeningLine;

    public transitions transition;

    [SerializeField] private DialogueRunner dialogRunner;
    [SerializeField] private InMemoryVariableStorage storage;
    [SerializeField] private CanvasGroup _fadeTransitionGroup;
    [SerializeField] private float _fadeTransitionDuration;
    private bool _isTransitioningFade;

    public bool firstEntry;
    public bool isEnteringScene;

    public enteredCheck enterC;
    public npcData victimNPCDATA;
    public dayState currentDay;

    public AudioSource audioSource;

    [Header("Default spawn for MAINHOUSE upon first entry")]
    public Vector3 spawnPlayerPos; //where we load the player on sceneload
    public Vector3 lastPlayerSpawn; // for when entering main house, so we leave from the room we came into

    private bool _hasSavedPosition;
    [SerializeField] private PlayerController _playerCC;

    public GameObject cameraPrefab;

    [SerializeField] private LoadRoom _loadRoomCache;
    [SerializeField] private string PrologueCutscene;

    public bool roomsLocked;
    public void LockRooms() => roomsLocked = true;
    public void UnlockRooms() => roomsLocked = false;
    public bool lockPauseMenu;

    public string MainHouse, Prologue, Apartment, Bedroom, Office, DiningRoom, MainMenu, Credits;


    [Header("FOR SAVING DATA \n DRAG IN EVERY SINGLE CLUE ITEM THAT EXISTS \n OTHERWISE IT WONT GET SAVED")]
    public List<ItemData> allItems;

    private void Update()
    {
       
        //if (!TryGetPlayerCC()) return;
        if(_playerCC == null) _playerCC = PlayerController.instance;


        if (_loadRoomCache == null)
        {
            _loadRoomCache = FindFirstObjectByType<LoadRoom>();
        }

    }

   

    public void OnScannedNPC(string name)
    {

        if(name == "Voss")
        {
            storage.SetValue("$scannedVoss", true);

        }
        if(name == "Draco")
        {
            storage.SetValue("$scannedDraco", true);
        }
        if(name == "Echo")
        {
            storage.SetValue("$scannedEcho", true);
        }
        if(name == "Riddick")
        {
            storage.SetValue("$scannedRiddick", true);
        }
    }

    private bool TryGetPlayerCC()
    {
        if(_playerCC != null)
        {
            return true;
        }

        _playerCC = PlayerController.instance;
        if(_playerCC == null)
        {
            Debug.LogWarning("NO PLAYER CONTROLLER FOUND");
            return false;
        }

        return true;

    }

    public void Awake()
    {
        if (instance != null && instance != this)
        {

            Destroy(this.gameObject);
            return;
        }
        else
        {
            instance = this;

            //ad scene manager stuff here 

            DontDestroyOnLoad(this);

            audioSource.loop = true;
            if(!audioSource.isPlaying && audioSource.clip != null)
            {
                audioSource.Play();
            }

        }
    }

    public void InsantiateCameraSetup()
    {
        if (GameObject.FindGameObjectWithTag("camHolder") == null)
        {
            _playerCC._pActiveCam = null;
           Instantiate(cameraPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity);
            _playerCC.ReloadPlayerVariables();
        }
        else
        {
            Debug.Log("CAM PREFAB ALREADY EXISTS");
        }
    }

    public void MarkRoomEntered(LoadRoom.DoorType door)
    {
        switch (door)
        {
            case LoadRoom.DoorType.BedroomDoor: 
                enterC.enteredBedroom = true; 
                break;
            case LoadRoom.DoorType.OfficeDoor:
                enterC.enteredOffice = true;
                break;
            case LoadRoom.DoorType.DiningRoomDoor:
                enterC.enteredDiningRoom = true;
                break;
            default: return; // dont mark exit/entrance doors
        }
        roomsLocked = true; //locks till setday unlocks
    }

  
    private void OnEnable()
    {
        if(instance == this)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }

    private void OnDisable()
    {
        if(instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded; 
        }
    }

    private IEnumerator FadeAndLoad(string sceneToLoad)
    {
        _isTransitioningFade = true;
        // only save pos if leaving main house

        if (SceneManager.GetActiveScene().name == MainHouse)
        {
            lastPlayerSpawn = _playerCC.transform.position;
            _hasSavedPosition = true;
        }
        //fade to black
        for(float t = 0; t < _fadeTransitionDuration; t+= Time.unscaledDeltaTime)
        {
            _fadeTransitionGroup.alpha = t / _fadeTransitionDuration;
            yield return null;
        }

        _fadeTransitionGroup.alpha = 1;

        NavMeshAgent agent = _playerCC.GetComponent<NavMeshAgent>();
        agent.enabled = false;

        yield return SceneManager.LoadSceneAsync(sceneToLoad);
        yield return null;

        //fade back in 
        for (float t = 0; t < _fadeTransitionDuration; t += Time.unscaledDeltaTime)
        {
            _fadeTransitionGroup.alpha = 1f - t / _fadeTransitionDuration;
            yield return null;
        }

        _fadeTransitionGroup.alpha = 0;
        _isTransitioningFade = false;



    }

    [YarnCommand("EndDay")]
    public void EndDay()
    {
        //transition to next day 
        switch (currentDay)
        {
            case dayState.prologue:
                currentDay = dayState.day1;
                break;
            case dayState.day1:
                currentDay = dayState.day2;
                break;
            case dayState.day2:
                currentDay = dayState.day3;
                break;
            case dayState.day3:
                currentDay = dayState.gameEnd;
                break;
        }

        setDay(currentDay);
        
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => SetupScene(scene);


    public void SetupScene(Scene scene)
    {

      

        if (scene.name == Prologue)
        {
            PillManager.instance.ToggleUI(false);
            PillManager.instance.beginDialogLine(PrologueCutscene);
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
            return;
        }

        if(scene.name ==  transition.cutScene)
        {
            // depending on what day it is invoke method ?
            removedNPCCACHE_STR = null;
            lockPauseMenu = true;
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
            playedOpeningLine = false;
            PillManager.instance.beginDialogLine(transition.nodePrefix + currentDay.ToString());
            return;
        }
        else
        {
            lockPauseMenu = false;
        }

        



        if (scene.name == MainMenu) return;
        if (scene.name == Credits) return;

        /*      old logic for eenter check

        Scene currentScene = SceneManager.GetActiveScene();

        if (scene.name == Bedroom) enterC.enteredBedroom = true;
        if (scene.name == Office) enterC.enteredOffice = true;
        if (scene.name == DiningRoom) enterC.enteredDiningRoom = true;

        if (scene.name == Bedroom || scene.name == Office ||
            scene.name == DiningRoom) roomsLocked = true;
        */

        if (scene.name != MainHouse && firstEntry == false) firstEntry = true; //we've already seen intro dialog

        _loadRoomCache = FindFirstObjectByType<LoadRoom>();
        //InsantiateCameraSetup();


        PillManager.instance.SetSanity(0); //refreshes the visual effect
        //Debug.Log("player cc is " + _playerCC);

        if (_playerCC == null) _playerCC = FindFirstObjectByType<PlayerController>();


        //PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
        MenusManager.instance.CloseCork();

        if(scene.name == MainHouse)
        {
            mainHouseManager mainHouseM = FindFirstObjectByType<mainHouseManager>();
            MovePlayerTo(_hasSavedPosition ? lastPlayerSpawn : spawnPlayerPos);

            //if(currentDay == dayState.day2)
            //{
            //    mainHouseM.removeNPCFromScene(removedNPCCACHE_STR);
            //}


            if (currentDay == dayState.day3)
            {
                mainHouseM.ReturnNPC();
            }
            if (playedOpeningLine == false)
            {
                //play opening line depending on the day
                PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
                Debug.Log(currentDay.ToString());
                enablePlayerinput(false);
                PillManager.instance.beginDialogLine("open" + currentDay.ToString());
                playedOpeningLine = true;
            }
            
            if (!firstEntry) MenusManager.instance.AddNpcClueFromData(victimNPCDATA);
            PlayerController.instance.fixedCamera = true;
            PillManager.instance.ToggleCamButtons(false);
            

            MovePlayerTo(spawnPlayerPos);
            return;

            

        }
        else
        {
            PlayerController.instance.fixedCamera = false;
            PillManager.instance.ToggleCamButtons(true);
        }

        if(_loadRoomCache == null)
        {
            Debug.LogWarning("NO LOADROOM IN " + scene.name);
            return;
        }

        MovePlayerTo(_loadRoomCache.spawnPoint.position);

    }

    private void MovePlayerTo(Vector3 position)
    {
        if (!TryGetPlayerCC()) return;



        NavMeshAgent agent = _playerCC.GetComponent<NavMeshAgent>();
        agent.enabled = false;

        if(NavMesh.SamplePosition(position, out NavMeshHit hit, 50f, NavMesh.AllAreas))
        {
            //_playerCC.transform.position = hit.position;
            position = hit.position;
        }
        else
        {
            //_playerCC.transform.position = position;
            Debug.LogWarning("NO NAVMESH NEAR SPAWN " + position);
        }

        _playerCC.transform.position = position;
        agent.enabled = true;
        if (agent.isOnNavMesh) agent.ResetPath();
        else agent.Warp(position);

       
    }

    public void setDay(dayState day)
    {
        currentDay = day;
        if(day == dayState.gameEnd)
        {
            //credits will roll credits, end the game and clear the save data.
            OnSceneLoad(Credits);
            return;
        }
        UnlockRooms();
        OnSceneLoad(MainHouse);
        //this is used to set which day dialog the npc does :D

    }

    public void OnSceneLoad(string sceneToLoad)
    {
        Debug.Log("ATTEMPTING TO LOAD TO : " + sceneToLoad);
        if (string.IsNullOrEmpty(sceneToLoad))
        {
            Debug.LogWarning("DOOR IS MISSING STRING IN INSPECTOR \n CANNOT LOAD SCENE");
            return;
        }
        if (_isTransitioningFade)
        {
            Debug.LogWarning("Load to " + sceneToLoad + " ignored: fade already running");
            return;
        }
        Debug.Log("ATTEMPTING TO LOAD TO : " + sceneToLoad);
        if (sceneToLoad == "") Debug.LogWarning("DOOR IS MISSING STRING IN INSPECTOR \n CANNOT LOAD SCENE");
        if (string.IsNullOrEmpty(sceneToLoad) || _isTransitioningFade) return;

        StartCoroutine(FadeAndLoad(sceneToLoad));

        
    }

    public void SaveData(ref GameData data)
    {
        bool saved = dialogRunner.SaveStateToPersistentStorage(GetYarnFileName());

        if (saved == false) Debug.LogWarning("YS VARS FAILED TO SAVE");

        data.enterC = enterC;
        data.roomsLocked = roomsLocked;
        data.day = currentDay;

        data.scannedItems.Clear();
        data.playedOpeningLine = playedOpeningLine;
       

        foreach(ItemData item in allItems)
        {
            if (item == null) continue;

            if (item.wasScanned)
            {
                data.scannedItems.Add(item.ItemName);
            }
        }
    }

    private string GetYarnFileName()
    {
        return "yarn_" + DataManager.instance.FileName;
    }
    public void LoadData(GameData data)
    {
        currentDay = data.day;
        enterC = data.enterC;
        roomsLocked = data.roomsLocked;
        playedOpeningLine = data.playedOpeningLine;

        foreach (ItemData item in allItems)
        {
            if (data.scannedItems.Contains(item.ItemName))
            {
                item.wasScanned = true;
            }
            else
            {
                item.wasScanned = false;
            }
        }

        string fullPath = Path.Combine(Application.persistentDataPath, GetYarnFileName());

        if (File.Exists(fullPath) == false)
        {
            storage.Clear();
            return;
        }

        bool loaded = dialogRunner.LoadStateFromPersistentStorage(GetYarnFileName());

        if (loaded == false) Debug.LogWarning("YS FAIL TO LOAD");



    }

    public void enablePlayerinput(bool on)
    {
        Debug.Log("PLAYER INPUT SET TO: " + on);
        Debug.Log("PLAYER STATE IS:  " + PlayerController.instance.currentState);
        if (on)
        {
            Debug.Log(this.name + "set player as idle");
            PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
        }
        else
        {
            Debug.Log(this.name + "set player as disabled");
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
        }
    }
    private void OnDestroy()
    {
        bool wasInstance = instance == this;
        Debug.Log($"{name} destroyed in {SceneManager.GetActiveScene().name} | wasInstance: {wasInstance}", this);
        if (wasInstance) instance = null;
    }


}
