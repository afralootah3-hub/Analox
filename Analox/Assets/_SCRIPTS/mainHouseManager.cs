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
        if (GameController.instance.removedNPCCACHE_STR != null) removeNPCFromScene(GameController.instance.removedNPCCACHE_STR);
    }

    public void RemoveNPC()
    {
        if (removedNPC != null) removedNPC.SetActive(false);
       
        Debug.Log("REMOVING NPC " + removedNPC);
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

    public void removeNPCFromScene(string name)
    {
        if (name == vossSTR) removedNPC = Voss;
        if (name == dracoSTR) removedNPC = Draco;
        if (name == echoSTR) removedNPC = Echo;

        GameController.instance.removedNPCCACHE_STR = name;

       removedNPC.SetActive(false);
        Debug.Log("removing" + name + "from scene");
    }

    public void ReturnNPC()
    {
        removedNPC.SetActive(true);
    }

}
