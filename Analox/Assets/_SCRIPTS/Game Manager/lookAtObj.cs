using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Yarn.Unity;

public class lookAtObj : MonoBehaviour, IPointerClickHandler
{
    public CinemachineCamera focusCam;
    public DialogueRunner apartDialogRunner;
    private bool isInspecting;
    public string objectDescNode = "";

    private void Update()
    {
        if (isInspecting)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                //exit inspect
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if(eventData.button == PointerEventData.InputButton.Left)
        {
            Debug.Log("clicked on" + this.name);
            //isInspecting = true;
            focusCam.Priority = 2;
            PlayerController.instance.setPlayerState(PlayerController.playerState.isDisabled);
            OnInspectObject();
        }
    }

    private void OnInspectObject()
    {
        apartDialogRunner.StartDialogue(objectDescNode); 
    }

    private void OnEnable()
    {
        apartDialogRunner.onDialogueComplete.AddListener(OnEndInspection);
    }

    private void OnDisable()
    {
        apartDialogRunner.onDialogueComplete.RemoveListener(OnEndInspection);
    }

    public void OnEndInspection()
    {
        focusCam.Priority = -2;
        PlayerController.instance.setPlayerState(PlayerController.playerState.isIdle);
    }
    




}
