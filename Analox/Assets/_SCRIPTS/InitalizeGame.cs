using UnityEngine;
using UnityEngine.SceneManagement;

public class InitalizeGame : MonoBehaviour
{
    [SerializeField] private string menuSceneName;

    private void Start()
    {
        PlayerController.instance.gameObject.SetActive(false);
        GameController.instance.gameObject.SetActive(false);
        SceneManager.LoadScene(menuSceneName);
    }
}
