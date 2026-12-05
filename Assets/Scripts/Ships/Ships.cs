using System.Collections.Generic;
using UnityEngine;

public class Ships : MonoBehaviour
{
    public string shipName;
    public int shipSize;
    public List<int> occupiedPositions = new List<int>();
    public bool isPlaced;
    public bool isSunk;
    public Transform[] shipPegs;
    public Renderer shipRenderer;
}
