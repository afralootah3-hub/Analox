using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Credits : MonoBehaviour
{
    public string initalizeScene;

    public void Start()
    {
        GameObject p = FindFirstObjectByType<PlayerController>().gameObject;
        GameObject g = FindFirstObjectByType<GameController>().gameObject;

        Destroy(p);
        Destroy(g);
    }

    public void OnReturn()
    {
        SceneManager.LoadScene(initalizeScene);
    }
}
