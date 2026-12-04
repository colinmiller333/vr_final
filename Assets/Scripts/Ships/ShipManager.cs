using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class ShipManager : MonoBehaviour
{
    public List<Ships> ships = new List<Ships>();
    public List<Ships> availableShips = new List<Ships>();
    public List<Ships> placedShips = new List<Ships>();
    public int remainingShips;

    // Initializes all Five ships
    public static void InitianlizeShips()
    {

    }

    // Returns the ships that have not been placed
    public static void GetAvailableShips()
    {

    }

    //Finds a specific ship
    public static void GetShipByName(string name)
    {

    }

    // Gets a random ship that has not been placed on the board
    public static void GetRandomAvailableShip()
    {

    }

    // Updates ship placement using GameBoard
    public static void PlaceShip()
    {

    }

    // Returns how many ships have not been placed
    public static void GetRemainingShips()
    {

    }

    // Resets all ships
    public static void ResetShips()
    {

    }
    
    // Checks if all ships have been placed
    public static void AreAllShipsPlaced()
    {

    }
}
