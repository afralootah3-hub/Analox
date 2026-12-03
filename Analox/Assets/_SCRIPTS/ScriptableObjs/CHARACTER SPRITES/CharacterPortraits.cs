using System;
using UnityEngine;

[CreateAssetMenu(fileName = "CharacterPortrait")]
public class CharacterPortraits : ScriptableObject
{
    [Serializable]
    public struct Expression
    {
        public string name;
        public Sprite sprite;
    }

    public string characterName;
    public Expression[] expressions;

    public Sprite GetSprite(string expression)
    {
        foreach(Expression exp in expressions)
        {
            // if entry's name matches the one yarn asks for
            if (exp.name == expression) return exp.sprite;
        }

        //nothing matched fall back to default 
        if(expressions.Length > 0)
        {
            return expressions[0].sprite;
        }
        else
        {
            return null;
        }
    }

}
