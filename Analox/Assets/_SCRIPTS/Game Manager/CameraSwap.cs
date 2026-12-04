using Unity.Cinemachine;
using UnityEngine;

public class CameraSwap : MonoBehaviour
{
    private PlayerController playercc;
    public GameObject camHolder;
    public GameObject mainCamHolder;
    public UiManager _ui;

    public Transform mainholdpoint;
    public Transform swapHoldpoint;

  
    //

    public CinemachineCamera mainCM_Cam;
    public CinemachineCamera swapCM_Cam;

    public bool mainHouseCam;
    public bool fixedCam;
    public bool followCam;

    // if camera is saved don't fire ontrigger exit
    public bool saveCamera;

    private void Start()
    {
        if (saveCamera) 
        { 

            swapCM_Cam.Priority = 5; 
            saveCamera = false; 
        }
    }

    

    private void OnTriggerEnter(Collider other)
    {
        
      
        if (playercc == null) playercc = FindFirstObjectByType<PlayerController>();
        
        if (!mainHouseCam) //if investigation room camsawp
        {
            if (mainholdpoint == null) mainholdpoint = GameObject.FindGameObjectWithTag("mainHoldPoint").GetComponent<Transform>();
            if (_ui == null) _ui = FindFirstObjectByType<UiManager>();
            if (other.CompareTag("Player"))
            {



                //activeCam.enabled = false;
                //swapCam.enabled = true;
                //playercc._pActiveCam = swapCam;
                playercc._cameraHolder = camHolder.transform;

                swapCM_Cam.Priority = 2;
                _ui.holdpoint = swapHoldpoint;

            }
        }

        if (fixedCam)
        {
            PlayerController.instance.fixedCamera = true;
        }

        if (mainHouseCam)
        {
            if (other.CompareTag("Player"))
            {
                swapCM_Cam.Priority = 2;
                if (followCam)
                {
                    swapCM_Cam.Follow = other.transform;
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        //if we're exiting scene don't fire this.

        if (saveCamera)
        {
            swapCM_Cam.Priority = 5;
            return;
            
        }
        if (other.CompareTag("Player"))
        {
            //activeCam.enabled = true;
            //swapCam.enabled = false;
            //playercc._pActiveCam = activeCam;
            swapCM_Cam.Priority = -1;
            if (mainHouseCam) return;
            swapCM_Cam.Follow = null;
            playercc._cameraHolder = mainCamHolder.transform;
            _ui.holdpoint = mainholdpoint;

            if (fixedCam) PlayerController.instance.fixedCamera = false;
            
        }
    }

}
