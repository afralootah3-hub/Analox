using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

public class PillManager : MonoBehaviour, IDataHandler
{
    public static PillManager instance { get; set; }

    [SerializeField] private AudioClip _breathSound; 
    [SerializeField] private Material _SanityEffect;
    private AudioSource _audioSource;
    ///////////////////////////////////////////

    [Header("This Script manages: pill tracker, quickTimeEvent activation, Sanity stuff")]
    [Space(20)]
    [Header("SETTINGS")]
    public int pillsLeft;
    public int maxPills = 5;
    public int currentSanity = 5;
    public int maxSanity = 5;
    // sanity increments visibility of the vignette , pill resets the vignette to 0

    private int _difficultyScale; //adds currrent sanity and current stealth to scale the QTE accordingly :)

    public int maxStealth = 5;
    public int currentStealth = 5;
    public TextMeshProUGUI pillAmount; //debug//
   // public CanvasGroup vignetteEffect; //debug temp effect//
    private float _sanityIncrement; // automatically calculated based on maxSanity
    public GameObject pillChoiceHolder;
    public GameObject uiToHide;
    public GameObject cameraButtonHolder;

    ///////////////////////////////////////////

    [Header("QUICK TIME EVENT SETTINGS")]
    // new qte 
    public Transform startPoint;
    public Transform endPoint;

    public RectTransform greenZone;
    public RectTransform yellowZone;
    public float qteSpeed = 200f;
    private float defaultQTEspeed;

    ///////////////////////////////////////////

    public Camera _mainCamera;
    public RectTransform pointerTransform;
    private DialogueRunner _dialogRunner;
    [SerializeField] private string _pillRejectDialog;
    [SerializeField] private string _failQTEDialog;
    [SerializeField] private string _yellowQTEDialog;
    [SerializeField] private string _ranOutOfPillsDialog;

    private bool ranOutTime = false;

    [SerializeField] private Slider _qteTimerSlider;
    [SerializeField] private int currentSlider;
    public float qteTimerDuration = 10f;
    public float qteTimerSpeed = 5f;

    [Header("SHAKE QTE UI")]
    public RectTransform _uiHolderTransfrom;

    [System.Serializable ]
    public struct DifficultySettings
    {
        public float HighAmp, HighFreq, HighUI, MedAmp, MedFreq, MedUi, MildAmp, MildFreq, MildUI, BaseAmp, BaseFreq, BaseUI;
    }

    public DifficultySettings QTESettings;

    #region private refs
    private PlayerController _pCC;
    private CinemachineBasicMultiChannelPerlin _cmNoise;
    private Coroutine _fadeCamRoutine;
    private float _qteDirection;
    private Vector2 _restPostQTEUI;
    private float _QTEshakeIntensity;
    private Coroutine _uiFadeRoutine; 

    private Vector3 _QteTargetPos;
    private bool _qteHitGreen;
    private bool _qteHitYellow;
    private bool _qteFailed;
    [HideInInspector] public bool _qteActive = false;
    private CinemachineBrain _brain;
    #endregion

    public CanvasGroup qteGroup;

    private void Start()
    {
       // currentSanity = maxSanity;
       // currentStealth = maxStealth;
        qteGroup.alpha = 0;
        _pCC = FindAnyObjectByType<PlayerController>();
        pillsLeft = maxPills;
        _SanityEffect.SetFloat("_Blend", 0);
        _SanityEffect.SetFloat("_displaceAlpha", 0f);
        _audioSource = GetComponent<AudioSource>();
        _audioSource.volume = 0;
        _QteTargetPos = endPoint.localPosition;
        _difficultyScale = 10; //max
        defaultQTEspeed = qteSpeed;
        pillChoiceHolder.SetActive(false);
        // move to onsceneload //
        _dialogRunner = FindFirstObjectByType<DialogueRunner>();
        pillAmount.text = pillsLeft.ToString();
       
        _mainCamera = Camera.main;
        _brain = _mainCamera.GetComponent<CinemachineBrain>();
        _restPostQTEUI = _uiHolderTransfrom.anchoredPosition;

    }

    public void ToggleUI(bool enable)
    {
        if (enable) uiToHide.SetActive(true); else uiToHide.SetActive(false);
    }

    public void ToggleCamButtons(bool enable)
    {
        if (enable) cameraButtonHolder.SetActive(true); else cameraButtonHolder.SetActive(false);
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
            DontDestroyOnLoad(this);
        }
        
    }

    #region sanity

    /// <summary>
    /// AMT SHOULD ONLY BE EITHER 1 or -1. if bool is true then amt does not matter
    /// </summary>
    /// <param name="amt"></param>
    /// <param name="isReset"></param>
    public void SetSanity(int amt) //amt doesn't matter if we're resetting
    {
       
        currentSanity += amt;
        ApplySanityVisuals();


    }

    private void ApplySanityVisuals()
    {

        if (currentSanity >= maxSanity)
        {
            _SanityEffect.SetFloat("_Blend", 0);
            _SanityEffect.SetFloat("_displaceAlpha", 0f);
        }
        else if (currentSanity == 4)
        {
            _SanityEffect.SetFloat("_Blend", 0.05f);
            _SanityEffect.SetFloat("_displaceAlpha", 0.0083f);

        }
        else if (currentSanity == 3)
        {
            _SanityEffect.SetFloat("_Blend", 0.3f);
            _SanityEffect.SetFloat("_displaceAlpha", 0.02f);

        }
        else if (currentSanity <= 2)
        {
            _SanityEffect.SetFloat("_Blend", 0.6f);
            _SanityEffect.SetFloat("_displaceAlpha", 0.02f);

        }
    }

    [YarnFunction("CheckSanity")]
    public static int SanityIs(int sanity)
    {
        return PillManager.instance.currentSanity;
    }

    [YarnCommand("UpdateSanity")]
    public static void UpdateSanity(int sanity)
    {
        PillManager.instance.SetSanity(sanity);
    }



    #endregion
   
    /* old QTE VOIDS
    private void EndQTE(bool success)
    {
        _qteActive = false;
        _qteSuccess = success;
        qteGroup.alpha = 0;

        if (success)
        {
            Debug.Log("QTE SUCCESS :D");
            // do visual stuff here for hallucinations //
            pillsLeft--;
            //vignetteEffect.alpha = 0;
            SetSanity(1, true);
            pillAmount.text = pillsLeft.ToString();
        }
        else
        { 
            Debug.Log("QTE FAILED D:"); 
        }
    }
    void StartQTE()
    {
        targetZone.GetComponent<Image>().fillAmount = zoneSize / 360f;
        _qteActive = true;
        _needleAngle = 0;
        _qteSuccess = false;
        targetAngle = Random.Range(60f, 300f);
        targetZone.localRotation = Quaternion.Euler(0, 0, -targetAngle);
        qteGroup.alpha = 1; 

    }
    */ 

    private void Update()
    {
        //Debug.Log("CURRENT SANITY IS " + currentSanity);
        
        if (_qteActive)
        {
            StartQTE();
            
        }



    }


    //can add animations to this
    public void OpenQTEMenu()
    {
        if (_pCC == null) _pCC = PlayerController.instance;
        if (_pCC.currentState == PlayerController.playerState.isDisabled) return;
        
        _pCC.GetComponent<NavMeshAgent>().ResetPath();
        // when click menu 
        pillChoiceHolder.SetActive(true);
        _qteHitGreen = false;
        _qteFailed = false;
        _qteHitYellow = false;
        if(_pCC == null)
        {
             _pCC = FindFirstObjectByType<PlayerController>();

        }
        _pCC.setPlayerState(PlayerController.playerState.isDisabled);
    }

    //called by button and when qte starts
    public void CloseQTEMenu()
    {
        pillChoiceHolder.SetActive(false);
        if (_pCC == null) _pCC = PlayerController.instance;
        Debug.Log(this.name + "set player as idle");
        _pCC.setPlayerState(PlayerController.playerState.isIdle);
    }

    public void startQTETimer()
    {
        if(_qteTimerSlider.value > 0)
        {
            _qteTimerSlider.value -= (Time.deltaTime * qteTimerSpeed);
            Debug.Log(_qteTimerSlider.value);
        }
        else
        {
            _qteTimerSlider.value = 0;
            
        }

    }
    


    /// <summary>
    /// Called by a button to start the qte.
    /// </summary>
    public void EnableQTE()
    {
        if(currentSanity >= maxSanity)
        {
            beginDialogLine(_pillRejectDialog);
            return;
        }

        if(pillsLeft == 0)
        {
            Debug.Log("NO PILLS LEFT CANCELLING QTE");
            beginDialogLine(_ranOutOfPillsDialog);
            return;
        }


        float cAmp = 0;
        float cFreq = 0;
        CloseQTEMenu();
        _pCC.setPlayerState(PlayerController.playerState.isDisabled);
        _qteTimerSlider.value = qteTimerDuration;
        float uiShakeAmt = 0;

        if (!_qteActive)
        {
            _difficultyScale = (currentSanity + currentStealth);
            _qteActive = true;


            pointerTransform.localPosition = startPoint.localPosition;
            _QteTargetPos = endPoint.localPosition;

            switch (_difficultyScale)
            {
                case >= 0 and <= 1:
                    Debug.Log("Hardest QTE difficulty");
                    cAmp = QTESettings.HighAmp;
                    cFreq = QTESettings.HighFreq;
                    uiShakeAmt = QTESettings.HighUI;
                    qteSpeed += 300f;
                    break;
                case >= 2 and <= 4:
                    cAmp = QTESettings.MedAmp;
                    cFreq = QTESettings.MedFreq;
                    uiShakeAmt = QTESettings.MedUi;
                    Debug.Log("Medium QTE difficulty");
                    qteSpeed += 50f;
                    break;
                case >= 5 and <= 8:
                    cAmp = QTESettings.MildAmp;
                    cFreq = QTESettings.MildFreq;
                    uiShakeAmt = QTESettings.MildUI;
                    Debug.Log("Mild QTE difficulty");
                    qteSpeed = defaultQTEspeed;
                    break;
                case >= 9 and <= 10:
                    Debug.Log("No difficulty, default");
                    cAmp = QTESettings.BaseAmp;
                    cFreq = QTESettings.BaseFreq;
                    uiShakeAmt = QTESettings.BaseUI;
                    qteSpeed = defaultQTEspeed;
                    break;
                default:
                    Debug.LogWarning("Difficulty scale out of range!" + _difficultyScale
                        + "\n" + "falling back to default no difficulty");
                    qteSpeed = defaultQTEspeed;
                    break;
            }

            StartCameraShake(cAmp, cFreq);
            StartUIShake(uiShakeAmt);
            
        }
        
    }

    public void beginDialogLine(string dialogNode)
    {

        if (_pCC == null) _pCC = FindFirstObjectByType<PlayerController>(); 
        if (_dialogRunner == null) _dialogRunner = FindFirstObjectByType<DialogueRunner>();
        _dialogRunner.StartDialogue(dialogNode);
        PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
        pillChoiceHolder.SetActive(false);


    }





    private void StartQTE()
    {
        qteGroup.alpha = 1;
        startQTETimer();

        // ping pong across bar 

        if (Vector3.Distance(pointerTransform.localPosition, startPoint.localPosition) < 0.1f)
        {
            _QteTargetPos = endPoint.localPosition;
            _qteDirection = 1f;
        }
        else if (Vector3.Distance(pointerTransform.localPosition, endPoint.localPosition) < 0.1f)
        {
            _QteTargetPos = startPoint.localPosition;
            _qteDirection = -1f;
        }

        pointerTransform.localPosition = Vector3.MoveTowards(pointerTransform.localPosition,
            _QteTargetPos, qteSpeed * Time.deltaTime);

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            CheckQTESucess();
        }

        if(_qteTimerSlider.value <= 0)
        {
            ranOutTime = true;
            Debug.Log("Time ran out");
            CheckQTESucess();
            return;
        }

    }

    private void CheckQTESucess()
    {
        bool startedDialog = false;
        if(RectTransformUtility.RectangleContainsScreenPoint(greenZone, pointerTransform.position, null) && !ranOutTime)
        {
            Debug.Log("QTE SUCCESS");
            _qteHitGreen = true;
            SetSanity(2);
        }
        else if(RectTransformUtility.RectangleContainsScreenPoint(yellowZone, pointerTransform.position, null) && !ranOutTime)
        {
            Debug.Log("QTE HIT YELLOW");
            
            beginDialogLine(_yellowQTEDialog);
            _qteHitYellow = true;
            SetSanity(1);
            startedDialog = true;
        }
        else
        {
            Debug.Log("QTE FAIL"); //call function
            _qteFailed = true;
            beginDialogLine(_failQTEDialog);
            startedDialog = true;
        }

        _qteActive = false;
        ranOutTime = false;
        if(!startedDialog) _pCC.setPlayerState(PlayerController.playerState.isIdle);

        pillsLeft -= 1;
        Debug.Log(pillsLeft);
        qteGroup.alpha = 0;
        EndCameraShake();
        EndUIShake();
        pillAmount.text = pillsLeft.ToString();
        Debug.Log(currentSanity);
        _qteTimerSlider.value = qteTimerDuration;
    }

    public void StartCameraShake(float amplitude = 1f, float frequency = 1f)
    {

        // grab active cinemachine camera //
        ICinemachineCamera activeCam = _brain.ActiveVirtualCamera;
        
        
        if(_brain.ActiveVirtualCamera is CinemachineVirtualCameraBase activeVCam)
        {
            _cmNoise = activeVCam.GetComponentInChildren<CinemachineBasicMultiChannelPerlin>();

            if (_cmNoise == null)
            {
                Debug.LogWarning("MISSING CINEMACHINE COMPONENTS UNABLE TO GRAB ACTIVE CAMERA");
                return;
            }
        }


        //

        if(_fadeCamRoutine != null)
        {
            StopCoroutine(_fadeCamRoutine);
            _fadeCamRoutine = null;
        }

        _cmNoise.AmplitudeGain = amplitude;
        _cmNoise.FrequencyGain = frequency;


    }

    public void EndCameraShake(float fadeTime = 2f)
    {
        if (_fadeCamRoutine != null) StopCoroutine(_fadeCamRoutine);
        _fadeCamRoutine = StartCoroutine(FadeOutCam(fadeTime));
    }

    private IEnumerator FadeOutCam(float duration)
    {
        float startAmp = _cmNoise.AmplitudeGain;
        float t = 0f; 

        while (t < duration)
        {
            t += Time.deltaTime;
            _cmNoise.AmplitudeGain = Mathf.Lerp(startAmp, 0f, t / duration);
            yield return null;
        }

        _cmNoise.AmplitudeGain = 0f;
        _fadeCamRoutine = null;
    }

    // ui effects for QTE (shake)

    private void LateUpdate()
    {
        if(_QTEshakeIntensity > 0f)
        {
            _uiHolderTransfrom.anchoredPosition = _restPostQTEUI + Random.insideUnitCircle * _QTEshakeIntensity;
        }


    }

    public void StartUIShake(float amount = 10f)
    {
        if(_uiFadeRoutine != null)
        {
            StopCoroutine(_uiFadeRoutine);
            _uiFadeRoutine = null;
        }
        _uiHolderTransfrom.anchoredPosition = _restPostQTEUI;
        _QTEshakeIntensity = amount;


    }

    public void EndUIShake(float fadeTime = 1f)
    {
        if (_uiFadeRoutine != null) StopCoroutine(_uiFadeRoutine);
        _uiFadeRoutine = StartCoroutine(FadeUIShake(fadeTime));
    }

    private IEnumerator FadeUIShake(float duration)
    {
        float start = _QTEshakeIntensity;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            _QTEshakeIntensity = Mathf.Lerp(start, 0f, t / duration);
            yield return null;
        }

        _QTEshakeIntensity = 0f;
        _uiHolderTransfrom.anchoredPosition = _restPostQTEUI;
        _uiFadeRoutine = null;
    }


    public void UpdateStealth(int amt)
    {
        currentStealth = Mathf.Clamp(currentStealth + amt, 0, maxStealth);

        Debug.Log("current stealth is " + currentStealth);
    }

    public void LoadData(GameData data)
    {
        currentSanity = data.sanity;
        pillsLeft = data.pills;
        currentStealth = data.stealth;
        ApplySanityVisuals();
        if (pillAmount != null) pillAmount.text = pillsLeft.ToString();
    }

    public void SaveData(ref GameData data)
    {
        data.stealth = currentStealth;
        data.sanity = currentSanity;
        data.pills = pillsLeft;
    }
}
