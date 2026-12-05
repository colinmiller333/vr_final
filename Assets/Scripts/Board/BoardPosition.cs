using UnityEngine;

public class BoardPosition : MonoBehaviour
{
    public int positionNumber;
    public int row;
    public int column;
    public bool isOccupied;
    public bool hasBeenAttacked;
    public Ships occupyingShip;
    public bool isHighlighted;
    public Renderer positionRenderer;

    public Color normalColor = Color.blue;
    public Color highlightColor = Color.yellow;
    public Color occupiedColor = Color.red;

    // Assigns the Squares of the board to it's number on the grid
    public void InitializePosition(int number, int rowNumber, int columnNumber)
    {
        positionNumber = number;
        row = rowNumber;
        column = columnNumber;

        isOccupied = false;
        hasBeenAttacked = false;
        occupyingShip = null;

        isHighlighted = false;

        if (positionRenderer == null)
        {
            positionRenderer = GetComponent<Renderer>();
        }

        UpdateAppearance();
    }

    // Marks the position as occupied by a ship
    public void SetOccupied(Ships ship)
    {
        if (ship == null)
        {
            Debug.LogWarning("Cannot Place Ship Here.");
            return;
        }

        isOccupied = true;
        occupyingShip = ship;

        UpdateAppearance();

    }

    // Marks the position as unoccupied
    public void ClearOccupied()
    {
        isOccupied = false;
        occupyingShip = null;

        UpdateAppearance();
    }

    // Returns if a space is occupied by a ship
    public bool IsOccupied()
    {
        return isOccupied;
    }

    // Returns the number of the space on the grid
    public int GetPositionNumber()
    {
        return positionNumber;
    }

    // Highlights the square for VR
    public void HighlightPosition()
    {
        isHighlighted = true;
        UpdateAppearance();
    }

    // Removes the Highlight
    public void RemoveHighlight()
    {
        isHighlighted = false;
        UpdateAppearance();
    }

    private void UpdateAppearance()
    {
        if (positionRenderer == null)
        {
            return;
        }

        if (isHighlighted)
        {
            positionRenderer.material.color = highlightColor;
        }
        else if (isOccupied)
        {
            positionRenderer.material.color = occupiedColor;
        }
        else
        {
            positionRenderer.material.color = normalColor;
        }
    }
}
