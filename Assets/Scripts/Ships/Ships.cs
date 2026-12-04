using NUnit.Framework;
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


    // Initializes a single ship's properties
    public static void InitializeShip()
    {
        
    }
    // Updates the board with the positons occupied by the ship
    public static void SetOccupiedPositions(List<int> positions)
    {

    }

    //Returns the positons the ship occupies
    public static void GetOccupiedPositions()
    {

    }

    // Updates if a ship has been placed
    public static void SetPlaced(bool placed)
    {

    }

    // Returns if a Ship has been placed
    public static void IsPlaced()
    {

    }

    // Returns the size of the ship
    public static void GetShipSize()
    {

    }

    // Resets the ship for a new game
    public static void ResetShip()
    {

    }
}
