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
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            //activeCam.enabled = true;
            //swapCam.enabled = false;
            //playercc._pActiveCam = activeCam;
            swapCM_Cam.Priority = -1;
            if (mainHouseCam) return;

            playercc._cameraHolder = mainCamHolder.transform;
            _ui.holdpoint = mainholdpoint;

            if (fixedCam) PlayerController.instance.fixedCamera = false;
            
        }
    }

}
