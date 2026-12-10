using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

public class MenusManager : MonoBehaviour, IDataHandler
{
    public static MenusManager instance { get; set; }


    // manages:
    // corkboard 
    // any menus 

    /* corkboard system]
     1. PlayerUI sends the inventory list here on OpenMenu/Added item/information
     2. this accesses the scan info, image, and anythign else 
    3. player hover over image -> reveal info
    4. player drags image around
    5. player can draw red lines conecting evidence (WHICH SHOULD PERSIST ACROSS SCENES) -> use logic from mail game / last year midterm (render on diff 
    */
    [Header("PAUSE MENU")]
    public GameObject pauseMenuHolder;
    public Button ReturnBTN;
    public Button SaveNQuitBTN;
    public Button EvidenceLogBTN;
    private bool _pauseISOpen;
    private bool _lockedPause;

    [Header("CAM BUTTONS STUFF")]
    public Button leftButton;
    public Button rightButton;

    private Coroutine notifRoutine;
    // corkboard var // 
    // restructured later to use tags and custom inspector for easy assinging in inspector//
    public GameObject corkBoardHolder;
    public GameObject itemsHolder;
    public RectTransform boardArea;
    public Transform boardItemsParent;
    public RectTransform dragLayer; 
    private List<string> _clueItems; //stores everything in inventory

    private TextMeshProUGUI notifTMP;
    private CanvasGroup notifCanvasGrp;
    private bool _corkMenuOpen;

    public bool _canDraw;
    public float notificationDuration = 30f;

    private PlayerController _playercc;
    public Camera drawingCam;
    public GameObject drawingHolder;
    public Toggle paintToggle;

    public RectTransform itemDescTransform;
    public TextMeshProUGUI itemDescTMP;

    [Header("Sidebar stuff")]
    [SerializeField] private RectTransform sideBarRECT;
    [SerializeField] private RectTransform _sBEndPos;
    [SerializeField] private float _sideBDuration = 0.3f;
    [SerializeField] private float _SideBspeed = 2f;

    private Vector2 _sBStartPos;
    private Vector2 _sbClosedPos;
    private Coroutine _slideRoutine;
    private bool _sideBarIsOpen;
    
    [SerializeField] private List<npcData> npcDatas;

    [SerializeField] private CharacterPortraits[] characterPortraits;
    [SerializeField] private Image _charPortraitIMG;
    [SerializeField] private Image _lennoxPortraitIMG;
    [SerializeField] private Image _reevesImg;
    [Header("THIS IS THE BG DURING DIALOG, CHANGE TO CUTSCENE AS NEEDED")]
    [SerializeField] private Image _dialogBGIMG;

    [Header("ALL CUTSCENE TEXTURES \n DO NOT REARRANGE THE INDEX IS USED TO \n SHOW THE RIGHT IMAGE DURING CUTSCENES")]
    public List<Sprite> cutsceneIndex;
    private Dictionary<string, CharacterPortraits> _lookupPortrait;

    private const string LennoxName = "Lennox";
    private Coroutine _reevesIconRoutine;
    [SerializeField] private Vector3 _rIconSize;
    [SerializeField] private float _rIconAnimateDuration = 5f;

    // these are STORING the data recieved form ui manager and should not be assigned in inspector
    [Header("LEAVE EMPTY!!!")]
    [HideInInspector] public List<ItemData> allClueItems;
    [HideInInspector] public List<npcData> allNpcData;
    [HideInInspector] public List<CorkboardItem> allCorkItems;

    // the npc that storms out is saved here and reenabled on the next day 
   

    private List<ItemData> itemDatas => GameController.instance.allItems;
    private void Awake()
    {
        _sBStartPos = sideBarRECT.anchoredPosition;
        _sbClosedPos = _sBEndPos.anchoredPosition;
        //sideBarRECT.anchoredPosition = _sbClosedPos;
        _rIconSize = _reevesImg.gameObject.transform.localScale;
        _charPortraitIMG.enabled = false;
        _lennoxPortraitIMG.enabled = false;
        _reevesImg.rectTransform.localScale = Vector3.zero;
        _reevesImg.enabled = false;
        _dialogBGIMG.enabled = false;

        _pauseISOpen = false;

        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        else
        {
            instance = this;
            _lookupPortrait = new Dictionary<string, CharacterPortraits>();
            foreach (var c in characterPortraits) _lookupPortrait[c.characterName] = c;
            
            DontDestroyOnLoad(this);
        }



    }
    public bool IsCorkOpen => _corkMenuOpen;
    #region yarn stuff 
    private void SetReeves(bool on)
    {
        _reevesImg.enabled = true;
        if (_reevesIconRoutine != null) StopCoroutine(_reevesIconRoutine);
        Vector3 targetScale = on ? _rIconSize : Vector3.zero;
        _reevesIconRoutine = StartCoroutine(AnimateReeves(targetScale, on));
    }

    private IEnumerator AnimateReeves(Vector3 size, bool show)
    {
        Vector3 startScale = _reevesImg.rectTransform.localScale;
        float elapsed = 0f;

        while(elapsed < _rIconAnimateDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / _rIconAnimateDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            _reevesImg.rectTransform.localScale = Vector3.Lerp(startScale, size, t);
            yield return null;
        }

        _reevesImg.rectTransform.localScale = size;
        _reevesIconRoutine = null;
        if (show) _reevesImg.enabled = true;
        else _reevesImg.enabled = false;


    }


    private void SetPortrait(Image slot, string character, string expression)
    {
        if (slot == null) Debug.LogWarning("PORTRAIT IMG SLOT MISSING");

        if(!_lookupPortrait.TryGetValue(character, out CharacterPortraits portraits))
        {
            Debug.LogWarning("NO CHARACTER PORTRAITS FOR : " + character);
            return;
        }

        Sprite sprite = portraits.GetSprite(expression);
        if (sprite == null) Debug.LogWarning(character + "has no sprites!!! ERROR");

        slot.sprite = sprite;
        slot.enabled = true;

    }
    // <<ShowSprite Name Happy>>
    [YarnCommand("ShowSprite")]
    public static void ShowSprite(string character, string expression ="")
    {
        if (instance == null) return;
        instance.SetPortrait(instance._charPortraitIMG, character, expression);
        
    }

    [YarnCommand("ShowReeves")]
    public static void ShowReeves()
    {
        instance.SetReeves(true);
    }

    [YarnCommand("HideReeves")]
    public static void HideReeves()
    {
        instance.SetReeves(false);
    }

  
    

    [YarnCommand("ShowCutsceneIndex")]
    public static void showCutscene(int index)
    {
        instance._dialogBGIMG.enabled = true;
        instance._dialogBGIMG.sprite = instance.cutsceneIndex[index];
    }

    public void HideCutsceneIMG()
    {
        _dialogBGIMG.enabled = false;
    }

    [YarnCommand("ShowLennox")]
    public static void ShowLennox(string expression = "")
    {
        if (instance == null) return;
        instance.SetPortrait(instance._lennoxPortraitIMG, LennoxName, expression);
        
    }

    [YarnCommand("HideSprite")]
    public static void HideSprite()
    {
        if(instance != null && instance._charPortraitIMG != null)
        {
            instance._charPortraitIMG.enabled = false;
        }
    }
    [YarnCommand("HideLennox")]
    public static void HideLennox()
    {
        if (instance != null && instance._lennoxPortraitIMG != null)
        {
            instance._lennoxPortraitIMG.enabled = false;
        }
    }

    #endregion
    /// <summary>
    /// disable the raycasts of all corkboard items when drawing
    /// </summary>
    public void ToggleAllItemRaycasts(bool isOn)
    {
        if(allCorkItems.Count == 0)
        {
            Debug.Log("CONTAINS NOTHING IN CORKITEMS");
        }

        foreach(CorkboardItem cItem in allCorkItems)
        {
            if(cItem != null && cItem.TryGetComponent(out RawImage rawImg))
            {
                if (!isOn) rawImg.raycastTarget = false; else rawImg.raycastTarget = true;
            }
        }
    }

    private void Start()
    {
        if (_playercc == null) _playercc = FindFirstObjectByType<PlayerController>();

        leftButton.onClick.AddListener(() => _playercc.CamButtonLeft());
        rightButton.onClick.AddListener(() => _playercc.CamButtonRight());


        SaveNQuitBTN.onClick.AddListener(() => instance.saveNQuit());
        EvidenceLogBTN.onClick.AddListener(() => instance.OpenCork());
        ReturnBTN.onClick.AddListener(() => instance.ClosePauseMenu());

        corkBoardHolder.SetActive(false);
        _corkMenuOpen = false;
        
       
        notifTMP = GameObject.FindGameObjectWithTag("notif").GetComponent<TextMeshProUGUI>();
        notifCanvasGrp = GameObject.FindGameObjectWithTag("notifGrp").GetComponent<CanvasGroup>();

        if(notifCanvasGrp != null)
        notifCanvasGrp.alpha = 0;

        if (drawingCam == null) drawingCam = GameObject.FindGameObjectWithTag("drawCam").GetComponent<Camera>();

        drawingCam.enabled = false;
        _canDraw = false;
        _playercc = FindFirstObjectByType<PlayerController>();
       // drawingHolder.SetActive(false);
    }

    public void saveNQuit()
    {
        ClosePauseMenu();
        DataManager.instance.SaveAndQuitToMain();
    }

    // placeholder, using id as display name (will change to smth else -> id is messy and holds _scan)
    public string GetDisplayName(string itemID)
    {
        return itemID;
    }

    private void Update()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (!_corkMenuOpen && PlayerController.instance._InputBlocked)
            {
                //if menu isn't open but we're trying to open don't
                Debug.LogWarning("ATTEMPTING TO OPEN WHILE PLAYER IS DISABLED");
                return;
                
            }

            ToggleMenu();
            //ToggleDrawing();

            

            if (_playercc == null) _playercc = FindFirstObjectByType<PlayerController>();
        }


        if (Keyboard.current.escapeKey.wasPressedThisFrame && !_lockedPause)
        {
            
            if(!_pauseISOpen && PlayerController.instance.currentState == PlayerController.playerState.isDisabled)
            {
                Debug.Log("UNABLE TO OPEN PAUSE MENU PLAYER IS CURRENTLY IN INTERACTION");
                return;
            }
            CloseCork();
            TogglePauseMenu();

        }

        if(notifCanvasGrp == null || notifTMP == null)
        {
            notifTMP = GameObject.FindGameObjectWithTag("notif").GetComponent<TextMeshProUGUI>();
            //notifCanvasGrp.alpha = 0;
            notifCanvasGrp = GameObject.FindGameObjectWithTag("notifGrp").GetComponent<CanvasGroup>();
            if (notifCanvasGrp || notifTMP == null)
            {
                return;
            }
            return;
        }

    }

    public void LockPause(bool locked)
    {
        if (locked) _lockedPause = true;
        else _lockedPause = false;
    }

    public void TogglePauseMenu()
    {
        if (GameController.instance.lockPauseMenu && !_pauseISOpen) return;


        if (_pauseISOpen)
        {
            PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
            Debug.Log(_pauseISOpen + "closing pause");
            ClosePauseMenu();
        }
        else
        {
            Debug.Log(_pauseISOpen + "opening pause");
            OpenPauseMenu();
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
        }


    }

    public void OpenPauseMenu()
    {
        pauseMenuHolder.SetActive(true);
        //CloseCork();
    }

    public void ClosePauseMenu()
    {
        PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
        pauseMenuHolder.SetActive(false);
        //CloseCork();
    }

    public void ToggleMenu()
    {
        if (_corkMenuOpen)
        {
            Debug.Log(this.name + "set player as idle");
            PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
            CloseCork();
        }
        else
        {
            OpenCork();
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
            
        }
    }
    public void ToggleDrawing()
    {
        if (_canDraw)
        {
            drawingHolder.SetActive(false);
            _canDraw = false;
            Debug.Log(_canDraw);
            //PillManager.instance._mainCamera = drawingCam;
        }
        else
        {
            drawingHolder.SetActive(true);
            _canDraw = true;
            //PillManager.instance._mainCamera = Camera.main;
        }
    }

    // called by the toggle ui obj
    public void ToggleSideBar()
    {

        _sideBarIsOpen = !_sideBarIsOpen;
        Vector2 destination = _sbClosedPos;

        if (_sideBarIsOpen)
        {
            destination = _sBStartPos;
        }

        if (_slideRoutine != null) StopCoroutine(_slideRoutine);

        _slideRoutine = StartCoroutine(MoveSideBar(destination));
        

    }

    private IEnumerator MoveSideBar(Vector2 destination)
    {
        Vector2 startPos = sideBarRECT.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < _sideBDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _sideBDuration);
            float easeT = Mathf.SmoothStep(0f, 1f, t);
            //interpolate 
            sideBarRECT.anchoredPosition = Vector2.Lerp(startPos, destination, easeT);
            yield return null;
        }

        //snap
        sideBarRECT.anchoredPosition = destination;
        _slideRoutine = null;

    }


    // spawn an item on the side bar for every item added since the last time this menu was opened

    public void OpenCork()
    {
        pauseMenuHolder.SetActive(false);
        corkBoardHolder.SetActive(true);
        if (drawingCam == null) drawingCam = GameObject.FindGameObjectWithTag("drawCam").GetComponent<Camera>();
        drawingCam.enabled = true;
        _corkMenuOpen = true;
        _playercc.setPlayerState(PlayerController.playerState.isDisabled);
        PillManager.instance.uiToHide.SetActive(false);
         

        

    }

    public void CloseCork()
    {
        //pauseMenuHolder.SetActive(false);
        //pauseMenuHolder.SetActive(false);
        PillManager.instance.uiToHide.SetActive(true);
        Debug.Log(this.name + "set player as idle");
        if (_playercc == null) _playercc = FindFirstObjectByType<PlayerController>();
        _playercc.setPlayerState(PlayerController.playerState.isIdle);
        _corkMenuOpen = false;
        drawingCam.enabled = false;
        corkBoardHolder.SetActive(false);
        paintToggle.isOn = true;
    }

    public GameObject AddObjectClue(ItemData iData)
    {
        if (allClueItems.Contains(iData)) return null; // no duplicates
        allClueItems.Add(iData);

        GameObject newClue = new GameObject("Clue" + iData.ItemName.ToString(), typeof(RectTransform)); //creates the holder
        newClue.AddComponent<CorkboardItem>();
        
        CorkboardItem cbItem = newClue.GetComponent<CorkboardItem>();

        
        newClue.transform.SetParent(itemsHolder.transform, false); // set as child for now 
        cbItem.InitalizeObjectClue(iData); // this adds any missing things and sets up image and text stuff according to the iData
        // ^ this handles the drag and drop stuff now 

        //allCorkItems.Add(cbItem);

        return newClue;
    }

    [YarnCommand("AddNPC")]
    public static void AddNpcClue(GameObject npcObj)
    {
        npcData nData = npcObj.GetComponent<NpcInteract>().dialogdata.storyData;


        MenusManager.instance.AddNpcClueFromData(nData);


    }

    public GameObject AddNpcClueFromData(npcData ndata)
    {
        if (allNpcData.Contains(ndata)) return null; // no duplicates 
        allNpcData.Add(ndata);

        GameObject newClue = new GameObject("NPCClue" + ndata.npcName.ToString(), typeof(RectTransform)); //creates the holder
        newClue.AddComponent<CorkboardItem>();
        CorkboardItem cbItem = newClue.GetComponent<CorkboardItem>();
        newClue.transform.SetParent(MenusManager.instance.itemsHolder.transform, false); // set as child for now

        cbItem.InitalizeNpcClue(ndata); // this adds any missing things and sets up image and text stuff according to the iData
        // ^ this handles the drag and drop stuff now 
        return newClue;
    }

    [YarnCommand("Notify")]
    public static void ShowNotification(string notification)
    {
        if(MenusManager.instance.notifTMP == null || MenusManager.instance.notifCanvasGrp == null)
        {
            MenusManager.instance.notifTMP = GameObject.FindGameObjectWithTag("notif").GetComponent<TextMeshProUGUI>();
            MenusManager.instance.notifCanvasGrp = GameObject.FindGameObjectWithTag("notifGrp").GetComponent<CanvasGroup>();
        }

        MenusManager.instance.notifTMP.text = notification;

        MenusManager.instance.StartNotifRoutine();


    }

   


    public void StartNotifRoutine()
    {
        if(notifRoutine != null)
        {
            StopCoroutine(notifRoutine);
        }

        notifRoutine = StartCoroutine(ShowNotification());

    }

    

    public void notifPopUp(string notif)
    {
        if(notifTMP == null || notifCanvasGrp == null)
        {
            notifTMP = GameObject.FindGameObjectWithTag("notif").GetComponent<TextMeshProUGUI>();
            notifCanvasGrp = GameObject.FindGameObjectWithTag("notifGrp").GetComponent<CanvasGroup>();
        }
        
            
        notifTMP.text = notif;
        StartNotifRoutine();
    }


    public IEnumerator ShowNotification()
    {
        notifCanvasGrp.alpha = 1;
        float elapsed = 0f;
        float duration = 5;
        yield return new WaitForSeconds(notificationDuration);
        while(elapsed < duration)
        {
            elapsed += Time.deltaTime;
            notifCanvasGrp.alpha = Mathf.Lerp(1, 0, elapsed);
            yield return null;
        }

        notifCanvasGrp.alpha = 0;
        notifRoutine = null;


    }

    public void LoadData(GameData data)
    {
        Debug.Log("menus manager loading data, inventory has: " + data.inventory.Count +
            ", layouts are: " + data.clueLayouts.Count + "itemdatas are: " + itemDatas.Count);

        //remove everything on board, we rebuild it anyways
        foreach (Transform child in itemsHolder.transform) Destroy(child.gameObject);
        allClueItems.Clear();
        allNpcData.Clear();
        allCorkItems.Clear();

        

        foreach(string id in data.inventory)
        {
            if (id.EndsWith("_scan")) continue; //base id only skip scan prefix

            //find itemdata for invenotry entry
            ItemData idata = null;
            foreach(ItemData d in itemDatas)
            {
                if(d.ItemName == id)
                {
                    idata = d;
                    break;
                }
            }

            if(idata == null)
            {
                Debug.LogWarning("No itemdata in itemsdata for " + id);
                continue;
            }

            idata.wasScanned = data.inventory.Contains(id + "_scan");

            GameObject clue = AddObjectClue(idata);
            if (clue != null) ApplySavedCluePos(clue, data);
            

        }

        // npc data saving 
        //restore scanned save first 

        foreach(npcData n in npcDatas)
        {
            n.hasScannedNPC = data.scannedNpcs != null &&
                data.scannedNpcs.Contains(n.npcName.ToString());
        }

        if (data.clueLayouts == null) return;

        foreach(ClueLayout layout in data.clueLayouts)
        {
            if (!layout.id.StartsWith("NPCClue")) continue;

            npcData ndata = null;
            foreach (npcData n in npcDatas)
            {
                if ("NPCClue" + n.npcName == layout.id)
                {
                    ndata = n;
                    break;
                }
            }

                if(ndata == null)
                {
                    Debug.LogWarning("NO NPC DATA IN NPCDATAS FOR " + layout.id);
                    continue;
                }

                GameObject clue = AddNpcClueFromData(ndata);
                if (clue != null) clue.GetComponent<RectTransform>().anchoredPosition = layout.pos;
            
        }

        
    }

    public void SaveData(ref GameData data)
    {
       
        data.clueLayouts.Clear();

        foreach(Transform child in itemsHolder.transform)
        {
            RectTransform rt = child.GetComponent<RectTransform>();
            data.clueLayouts.Add(new ClueLayout 
            { id = child.name, pos = rt.anchoredPosition });
        }

        data.scannedNpcs.Clear();
        foreach(npcData n in npcDatas)
        {
            if (n.hasScannedNPC) data.scannedNpcs.Add(n.npcName.ToString());
        }
    }

    private void ApplySavedCluePos(GameObject clue, GameData data)
    {
        if (data.clueLayouts == null) return;

        foreach(ClueLayout layout in data.clueLayouts)
        {

            if (layout.id == clue.name)
            {
                clue.GetComponent<RectTransform>().anchoredPosition = layout.pos;
                return;
            }
        }
    }
}
