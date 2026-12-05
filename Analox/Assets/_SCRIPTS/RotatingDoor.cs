using System.Collections;
using UnityEngine;

public class RotatingDoor : MonoBehaviour
{
    [SerializeField] private Transform _closedRot;
    [SerializeField] private Transform _openRot;
    [SerializeField] private float _duration = 1f;

    private Coroutine _openDoorRoutine;

    private bool _doorIsOpen;
    private bool _isOpening;

    private void OnTriggerEnter(Collider other)
    {
        if(other.tag == "Player")
        {
            if (_openDoorRoutine != null) StopCoroutine(_openDoorRoutine);
            _doorIsOpen = true;
            _openDoorRoutine = StartCoroutine(SlideDoor(_openRot.rotation));
            
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.tag == "Player")
        {
            if (_openDoorRoutine != null) StopCoroutine(_openDoorRoutine);
            _doorIsOpen = false;
            _openDoorRoutine = StartCoroutine(SlideDoor(_closedRot.rotation));

        }
    }

    private IEnumerator SlideDoor(Quaternion destination)
    {

        Quaternion startrot = this.transform.rotation;
        float elapsed = 0;

        _isOpening = true;
        while (elapsed < _duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _duration);
            float easeT = Mathf.SmoothStep(0f, 1f, t);
            // interpolate

            this.transform.rotation = Quaternion.Slerp(startrot, destination, easeT);
            yield return null;
        }

        // snap 
        this.transform.rotation = destination;
        _openDoorRoutine = null;
        _isOpening = false;

    }




}
