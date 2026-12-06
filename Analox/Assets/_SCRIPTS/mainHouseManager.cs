using UnityEngine;
using Yarn.Unity;

public class mainHouseManager : MonoBehaviour, IDataHandler
{
    [SerializeField] public GameObject Voss, Draco, Echo, Riddick;
    public static GameObject removedNPC;

    public string vossSTR, dracoSTR, echoSTR, riddickSTR;
    public void LoadData(GameData data)
    {
        removedNPC = data.removedNPC;
    }

    private void Start()
    {
        if (removedNPC != null) removedNPC.SetActive(false);
    }

    [YarnCommand("RemoveNPC")]
    public void RemoveNPC(string name)
    {
        removeNPCFromScene(name);
    }

    public void SaveData(ref GameData data)
    {
        if(removedNPC != null)
        data.removedNPC = removedNPC;
    }

    private void removeNPCFromScene(string name)
    {
        if (name == vossSTR) removedNPC = Voss;
        if (name == dracoSTR) removedNPC = Draco;
        if (name == echoSTR) removedNPC = Echo;

        removedNPC.SetActive(false);
        Debug.Log("removing" + name + "from scene");
    }

    public void ReturnNPC()
    {
        removedNPC.SetActive(true);
    }

}
