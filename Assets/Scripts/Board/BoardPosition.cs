using UnityEditor;
using UnityEngine;

public class BoardPosition : MonoBehaviour
{
    public int positionNumber;
    public int row;
    public int column;
    public bool isOccupied;
    public Ships occupyingShip;
    public bool isHighlighted;
    public Renderer positionRenderer;

    // Assigns the Squares of the board to it's number on the grid
    public static void InitializePosition(int number)
    {

    }

    // Marks the position as occupied by a ship
    public static void SetOccupied()
    {

    }

    // Marks the position as unoccupied
    public static void ClearOccupied()
    {

    }

    // Returns if a space is occupied by a ship
    public static void IsOccupied()
    {

    }

    // Returns the number of the space on the grid
    public static void GetPositionNumber()
    {

    }

    // Highlights the square for VR
    public static void HighlightPosition()
    {

    }

    // Removes the Highlight
    public static void RemoveHighlight()
    {

    }
}
