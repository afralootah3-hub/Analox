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

public enum dayState { day1, day2, day3, gameEnd}
public class GameController : MonoBehaviour, IDataHandler
{
    public static GameController instance { get; set; }
    
    //public GameObject playerRig;
    [Serializable]
    public struct enteredCheck
    {
        public bool enteredBedroom;
        public bool enteredOffice;
        public bool enteredDiningRoom;
    }
    [SerializeField] private DialogueRunner dialogRunner;
    [SerializeField] private InMemoryVariableStorage storage;

    public string IntroNode;
    public bool firstEntry;
    public bool isEnteringScene;

    public enteredCheck enterC;
    public npcData victimNPCDATA;
    public dayState currentDay;

    [Header("Default spawn for MAINHOUSE upon first entry")]
    public Vector3 spawnPlayerPos; //where we load the player on sceneload
    public Vector3 lastPlayerSpawn; // for when entering main house, so we leave from the room we came into

    private bool _hasSavedPosition;
    [SerializeField] private PlayerController _playerCC;

    public GameObject cameraPrefab;

    [SerializeField] private LoadRoom _loadRoomCache;
    [SerializeField] private string PrologueCutscene;



    public string MainHouse, Prologue, Apartment, Bedroom, Office, DiningRoom, MainMenu, Credits;


    [Header("FOR SAVING DATA \n DRAG IN EVERY SINGLE CLUE ITEM THAT EXISTS \n OTHERWISE IT WONT GET SAVED")]
    public List<ItemData> allItems;

    private void Update()
    {
        //if (!TryGetPlayerCC()) return;
        if(_playerCC == null) _playerCC = PlayerController.instance;

        //if (GameObject.FindGameObjectWithTag("camHolder") == null)
        //{
        //    Debug.Log("SPAWNED CAM");
        //    _playerCC._pActiveCam = null;
        //    Instantiate(cameraPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity);
        //    _playerCC.ReloadPlayerVariables();
        //}
        //else
        //{
        //    Debug.Log("CAM PREFAB ALREADY EXISTS");
        //}

        if (_loadRoomCache == null)
        {
            _loadRoomCache = FindFirstObjectByType<LoadRoom>();
        }

        //if (Keyboard.current.iKey.wasPressedThisFrame)
        //{
           


        //    Debug.Log("load room cache is " + _loadRoomCache
        //            + "\n loadroom spawn position is : " + _loadRoomCache.spawnPoint.position);
           

            
        //    _playerCC.transform.position = _loadRoomCache.spawnPoint.position;

        //    //_playerCC.transform.position = lastPlayerSpawn;
            
        //}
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

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        //if (TryGetPlayerCC()) _playerCC.GetComponent<NavMeshAgent>().enabled = true;


        if(scene.name == Prologue)
        {
            PillManager.instance.beginDialogLine(PrologueCutscene);
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
        }


        if (scene.name == MainMenu) return;
        if (scene.name == Credits) return;

        Scene currentScene = SceneManager.GetActiveScene();

        if (scene.name == Bedroom) enterC.enteredBedroom = true;
        if (scene.name == Office) enterC.enteredOffice = true;
        if (scene.name == DiningRoom) enterC.enteredDiningRoom = true;

        if (scene.name != MainHouse) firstEntry = true; //we've already seen intro dialog

        _loadRoomCache = FindFirstObjectByType<LoadRoom>();
        //InsantiateCameraSetup();


        PillManager.instance.SetSanity(0); //refreshes the visual effect
        Debug.Log("player cc is " + _playerCC);

        if (_playerCC == null) _playerCC = FindFirstObjectByType<PlayerController>();


        PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
        MenusManager.instance.CloseCork();

        if(scene.name == MainHouse)
        {
            if (!firstEntry) PillManager.instance.beginDialogLine(IntroNode);
            if (!firstEntry) MenusManager.instance.AddNpcClueFromData(victimNPCDATA);
           // PlayerController.instance.fixedCamera = true;
            Debug.Log(PlayerController.instance.fixedCamera);

            if (_hasSavedPosition)
            {
                MovePlayerTo(lastPlayerSpawn);
                return;
            }

            MovePlayerTo(spawnPlayerPos);
            return;

        }
        else
        {
            PlayerController.instance.fixedCamera = false;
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
            _playerCC.transform.position = hit.position;
            position = hit.position;
        }
        else
        {
            _playerCC.transform.position = position;
            Debug.LogWarning("NO NAVMESH NEAR SPAWN " + position);
        }

        _playerCC.transform.position = position;
        agent.enabled = true;

       
    }


    //we will toggle true/false in the event system to call whetehr we want to move or not

    public void setDay(dayState day)
    {
        currentDay = day;

        //this is used to set which day dialog the npc does :D



    }

    public void OnSceneLoad(string sceneToLoad)
    {
          if (sceneToLoad == "") Debug.LogWarning("DOOR IS MISSING STRING IN INSPECTOR \n CANNOT LOAD SCENE");
    
        // only save pos if leaving main house

        if(SceneManager.GetActiveScene().name == MainHouse)
        {
            lastPlayerSpawn = _playerCC.transform.position;
            _hasSavedPosition = true;
        }

      
        NavMeshAgent agent = _playerCC.GetComponent<NavMeshAgent>();
        //agent.ResetPath();
        agent.enabled = false;


        SceneManager.LoadScene(sceneToLoad);
    }

    public void SaveData(ref GameData data)
    {
        bool saved = dialogRunner.SaveStateToPersistentStorage(GetYarnFileName());

        if (saved == false) Debug.LogWarning("YS VARS FAILED TO SAVE");


        data.day = currentDay;

        data.scannedItems.Clear();

       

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
        string fullPath = Path.Combine(Application.persistentDataPath, GetYarnFileName());

        if (File.Exists(fullPath) == false)
        {
            storage.Clear();
            return;
        }

        bool loaded = dialogRunner.LoadStateFromPersistentStorage(GetYarnFileName());

        if (loaded == false) Debug.LogWarning("YS FAIL TO LOAD");


        currentDay = data.day;

       foreach(ItemData item in allItems)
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
    }

    public void enablePlayerinput(bool on)
    {
        Debug.Log("PLAYER INPUT SET TO: " + on);
        Debug.Log("PLAYER STATE IS:  " + PlayerController.instance.currentState);
        if (on)
        {
            PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
        }
        else
        {
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
        }
    }
 

 

}
