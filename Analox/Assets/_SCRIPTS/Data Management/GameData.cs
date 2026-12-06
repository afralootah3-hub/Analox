using UnityEngine;
using System.Collections;
using System.Collections.Generic;


[System.Serializable]
public class GameData
{
    public Vector3 playerPos;
    public dayState day;
    public int pills;
    public int sanity;
    public List<string> inventory;
    public List<StrokesData> strokes;
    public string sceneName;
    public List<string> scannedItems;
    public List<ClueLayout> clueLayouts;
    public List<string> scannedNpcs;
    public int stealth;
    public bool playedOpeningLine;
    public GameObject removedNPC;

    public GameController.enteredCheck enterC;
    public bool roomsLocked;

    //public List<YarnVars> yarnVars;

    //this is the constructor of this class
    //we will call this from our dataManager singleton, it has a Vector3(0,0,0) default value
    public GameData()
    {
        //this.yarnVars = new List<YarnVars>();
        this.playerPos = Vector3.zero;
        this.day = dayState.prologue;
        this.sanity = 5;
        this.pills = 5;
        this.inventory = new List<string>();
        this.strokes = new List<StrokesData>();
        this.sceneName = "Prologue"; // default scene 
        this.scannedItems = new List<string>();
        this.clueLayouts = new List<ClueLayout>();
        this.scannedNpcs = new List<string>();
        this.stealth = 5;
        this.enterC = new GameController.enteredCheck();
        this.roomsLocked = false;
        this.playedOpeningLine = false;
        this.removedNPC = null;
    }
}

[System.Serializable]
public class YarnVars
{
    public string name;
    public string type;
    public string value;
}


[System.Serializable]
public class StrokesData
{
    public List<Vector3> points = new List<Vector3>();
}

[System.Serializable]
public class ClueLayout
{
    public string id;
    public Vector2 pos;
}
