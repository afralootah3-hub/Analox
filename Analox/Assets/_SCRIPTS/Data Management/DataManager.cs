using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;


public class DataManager : MonoBehaviour
{
    public static DataManager instance { get; private set; }
    private List<IDataHandler> dataObjs = new List<IDataHandler>();
    private GameData gameData;
    private FileDataManager fileManager;
    private bool loadPending = false;
    [SerializeField] private string menuSceneName;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject gameControllerPrefab;

    [SerializeField]
    private string fileName;

    public string FileName
    {
        get { return fileName; }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Application.wantsToQuit += OnWantsToQuit;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Application.wantsToQuit -= OnWantsToQuit;
    }

    //private bool spawnSingletons()
    //{
    //    bool spawned = false;

    //    if(PlayerController.instance == null)
    //    {
    //        Instantiate(playerPrefab);
    //        spawned = true;
    //    }

    //    if(GameController.instance == null)
    //    {
    //        Instantiate(gameControllerPrefab);
    //        spawned = true;
    //    }

    //    if (spawned) Debug.LogWarning("spawned missing singletons");
    //    return spawned;
    //}

    //private void destroySingleTons()
    //{
    //    if (PlayerController.instance != null) Destroy(PlayerController.instance.gameObject);
    //    if (GameController.instance != null) Destroy(GameController.instance.gameObject);
    //}

    // hook up to button 
    public void SaveAndQuitToMain()
    {
        SaveGame();
        //destroySingleTons();
        SceneManager.LoadScene(menuSceneName);
    }

    private bool OnWantsToQuit()
    {
        if(instance != this)
        {
            return true;
        }

        SaveGame();
        return true;

    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if(instance != this)
        {
            return;
        }
        if (scene.name == menuSceneName) return; //dont refresh/spawn in mainmenu

        bool wasHidden = !GameController.instance.gameObject.activeSelf;
        SetSingleTonsActive(true);
        if (wasHidden) GameController.instance.SetupScene(scene);

        /*
        if (spawnSingletons())
        {
            GameController.instance.SetupScene(scene);
        }
        */
        StartCoroutine(Refresh());

    }

    private IEnumerator Refresh()
    {
        yield return null; // duplicate singletons finish destorying themselves
        getAllDataObj();

        if (loadPending)
        {
            loadPending = false;
            foreach (IDataHandler dataHandler in dataObjs)
            {
                dataHandler.LoadData(gameData);
            }
        }

    }

    public void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            instance = this;
            DontDestroyOnLoad(this.gameObject);
            this.fileManager = new FileDataManager(Application.persistentDataPath, fileName);
        }


    }

    public void Start()
    {
        if(instance != this)
        {
            return;
        }

        if(SceneManager.GetActiveScene().name == menuSceneName)
        {
            return;
        }

        // for editor testing through a game scene //
        //spawnSingletons();
        getAllDataObj();
        LoadGame();
    }

    private void SetSingleTonsActive(bool active)
    {
        if (GameController.instance != null) GameController.instance.gameObject.SetActive(active);
        if (PlayerController.instance != null) PlayerController.instance.gameObject.SetActive(active);

    }

    public void getAllDataObj()
    {
        dataObjs.Clear();

        MonoBehaviour[] allScripts = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allScripts.Length; i++)
        {
            if (allScripts[i] is IDataHandler)
            {
                dataObjs.Add(allScripts[i] as IDataHandler);
            }
        }
    }

    public void StartNewGame()
    {

        string savePath = Path.Combine(Application.persistentDataPath, fileName);
        if (File.Exists(savePath)) File.Delete(savePath);

        NewGame();
        loadPending = true;

        SceneManager.LoadScene(gameData.sceneName);
    }


    public void NewGame()
    {
        //we're using the GameData class constructor to make sure there is some data stored in this variable
        //before we start overwriting data to it
        this.gameData = new GameData();

        string yarnFilePath = Path.Combine(Application.persistentDataPath, "yarn_" + FileName);

        if (File.Exists(yarnFilePath))
        {
            File.Delete(yarnFilePath);
        }
    }

    public void LoadGame()
    {
        // TODO: Use the file writing system to deserialize the stored game data on my computer and load into this class
        this.gameData = fileManager.LoadFile();

        if (this.gameData == null)
        {
            Debug.Log("No Game Data Was Found. Loaded default data from NewGame().");
            NewGame();
        }

        Debug.Log("Loaded Player Position: " + gameData.playerPos.ToString());



        // TODO: Take the gameData variable in this class and "push" it to all of my interface instances
        foreach (IDataHandler dataHandler in dataObjs)
        {
            dataHandler.LoadData(gameData);
        }

    }


    public void SaveGame()
    {

        Debug.Log("SaveGame called in scene: " + SceneManager.GetActiveScene().name);

        // never save from menu
        if (SceneManager.GetActiveScene().name == menuSceneName)
        {
            Debug.Log("SaveGame skipped: in menu scene");
            return;
        }

        if (gameData == null)
        {
            Debug.Log("SaveGame skipped: gameData is null");
            return;
        }

        getAllDataObj(); 

        gameData.sceneName = SceneManager.GetActiveScene().name;

        foreach (IDataHandler dataHandler in dataObjs)
        {
            try
            {
                dataHandler.SaveData(ref gameData);
            }
            catch (System.Exception e)
            {
                Debug.LogError("SaveData failed on a handler: " + e);
            }
        }

        fileManager.SaveFile(gameData);
        Debug.Log("Save file path: " + Path.Combine(Application.persistentDataPath, fileName));

        /*
        //never save from menu 
        if (SceneManager.GetActiveScene().name == menuSceneName) return;
        if (gameData == null) return; //protect against saving before anything loaded

        //grab active scene
        gameData.sceneName = SceneManager.GetActiveScene().name;


        // FINISHED: Get all GameData from interface instances and store in the local gameData variable
        foreach (IDataHandler dataHandler in dataObjs)
        {
            dataHandler.SaveData(ref gameData);
        }

        Debug.Log("Saved Player Position: " + gameData.playerPos.ToString());
        */


        // FINISHED: Use the file writing system to serialize the gameData varialbe into a file on my computer
        //fileManager.SaveFile(gameData);
    }

    public void PlayGame()
    {
        this.gameData = fileManager.LoadFile();

        if(this.gameData == null)
        {
            NewGame();
        }
        loadPending = true;
        SceneManager.LoadScene(gameData.sceneName);
    }

    //public void OnApplicationQuit()
    //{
    //    SaveGame();
    //}
}

