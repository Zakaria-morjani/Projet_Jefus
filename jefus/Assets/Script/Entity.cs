using System;
using UnityEngine;

public class Entity : MonoBehaviour
{
    public string entityName;
    public int health = 100;

    public virtual void StartTurn()
    {
        print(entityName + " commence son tour");
    }
}