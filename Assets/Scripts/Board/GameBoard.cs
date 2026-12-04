using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class GameBoard : MonoBehaviour
{
    public int gridSize = 10;
    public BoardPosition[,] boardPositions = new BoardPosition[10,10];
    public List<Ships> placedShips = new List<Ships>();
    public Transform boardOrigin;
    public float spacing = 0.1f;


    // Initializes the Game Board
    public static void InitalizeBoard()
    {

    }

    // Returns the BoardPosition associated with a number
    public static void GetPosition()
    {

    }

    // Finds all valid spaces a ship can be placed
    public static void GetVaildConditions(Ships ship)
    {

    }

    // Checks whether the ship can be validly placed in that location
    public static void ValidatePlacement()
    {

    }

    // Checks if the Position on the board is occupied
    public static void CheckPositionOccupied(int position)
    {

    }

    // Places the ship on the board
    public static void PlaceShip(Ships ship, List<int> positions)
    {

    }

    // Removes the ship from the board
    public static void RemoveShip(Ships ship)
    {

    }

    // Resets the board
    public static void ClearBoard()
    {

    }

    // Returns the neigboring spaces around the current space
    public static void GetAdjacentpositions()
    {

    }
}
