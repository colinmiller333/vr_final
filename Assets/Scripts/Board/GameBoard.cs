using System.Collections.Generic;
using UnityEngine;

public class GameBoard : MonoBehaviour
{
    public int gridSize = 10;
    public BoardPosition positionPrefab;
    private BoardPosition[,] boardPositions;
    private List<Ships> placedShips = new List<Ships>();
    public Transform boardOrigin;
    public float spacing = 0.1f;
    public bool isInitialized { get; private set; }
    public int PlacedShipCount => placedShips.Count;

    private void Awake()
    {
        InitalizeBoard();
    }

    // Initializes the Game Board
    public void InitalizeBoard()
    {
        if (isInitialized)
        {
            return;
        }

        if(positionPrefab == null)
        {
            Debug.LogError("GameBoard Error: Prefab has not been assigned.");
            return;
        }

        if (gridSize <= 0)
        {
            Debug.LogError("GameBoard: Grid Size is Invalid.");
            return;
        }

        if (boardOrigin == null)
        {
            boardOrigin = transform;
        }

        boardPositions = new BoardPosition[gridSize, gridSize];

        int number = 1;

        for (int row = 0; row<gridSize; row++)
        {
            for (int column = 0; column < gridSize; column++)
            {
                Vector3 localPosition = new Vector3(column * spacing, 0, row * spacing);

                Vector3 worldPosition = boardOrigin.TransformPoint(localPosition);

                BoardPosition newPosition = Instantiate(positionPrefab, worldPosition, boardOrigin.rotation, boardOrigin);

                newPosition.InitializePosition(number, row, column);

                boardPositions[row, column] = newPosition;

                number++;
            }
        }

        isInitialized = true;
        Debug.Log("Game board has been created and initialize with to the size of " + (gridSize * gridSize));
    }

    // Returns the BoardPosition associated with a number
    public BoardPosition GetPosition(int positionNumber)
    {
        if (!isInitialized)
        {
            return null;
        }

        if (positionNumber<1 || positionNumber > gridSize * gridSize)
        {
            Debug.LogError("Invalid Position number");
            return null;
        }

        int row = (positionNumber - 1) / gridSize;
        int column = (positionNumber - 1) % gridSize;

        return boardPositions[row, column];
    }

    // Finds all valid spaces a ship can be placed
    public List<int> GetValidTargetPostions(Ships ship)
    {
        List<int> validPositions = new List<int>();

        if(!isInitialized || ship == null || ship.isPlaced)
        {
            return validPositions;
        }

        HashSet<int> uniquePositions = new HashSet<int>();

        for (int start = 1; start <= gridSize * gridSize; start++)
        {
            CheckPossiblePlacement(ship, start, true, uniquePositions);

            CheckPossiblePlacement(ship, start, false, uniquePositions);
        }

            validPositions.AddRange(uniquePositions);

        return validPositions;
    }

    //Checks whether a ship can be placed from a specific starting location and adds it to possible target list
    private void CheckPossiblePlacement(Ships ship, int startposition, bool isHorizontal, HashSet<int> validPositions)
    {
        List<int> postions;

        if(!TryBuildPlacement(ship.shipSize, startposition, isHorizontal, out postions))
        {
            return;
        }

        foreach( int positionNumber in postions)
        {
            if (CheckPositionOccupied(positionNumber))
            {
                return;
            }
        }

        foreach(int positionNumber in postions)
        {
            validPositions.Add(positionNumber);
        }
    }

    // Creates a list of grid positions for a ship to be placed in. Prevents ships from being wrapped in rows and columns. Prevents being placed out of the board.
    private bool TryBuildPlacement(int shipSize, int startPosition, bool isHorizontal, out List<int> positions)
    {
        positions = new List<int>();

        if (shipSize <= 0)
        {
            return false;
        }

        if (startPosition < 1 || startPosition > gridSize * gridSize)
        {
            return false;
        }

        int startRow = (startPosition - 1) / gridSize;
        int startColumn = (startPosition - 1) % gridSize;

        for (int i = 0; i < shipSize; i++)
        {
            int row = startRow;
            int column = startColumn;

            if (isHorizontal)
            {
                column += i;
            }
            else
            {
                row += i;
            }

            if (row >= gridSize || column >= gridSize)
            {
                return false;
            }

            int positionNumber = (row * gridSize) + column + 1;

            positions.Add(positionNumber);

        }

        return true;
    }

    // Checks whether the ship can be validly placed in that location
    public bool ValidatePlacement(Ships ship, int targetPosition, int startPosition, bool isHorizontal, out List<int> positions)
    {
        positions = new List<int>();

        if (ship == null)
        {
            return false;
        }

        if (ship.isPlaced)
        {
            return false;
        }

        if (!isInitialized)
        {
            return false;
        }
        
        if(!TryBuildPlacement(ship.shipSize, startPosition, isHorizontal, out positions))
        {
            return false;
        }

        if (!positions.Contains(targetPosition))
        {
            return false;
        }

        foreach(int positionNumber in positions)
        {
            if (CheckPositionOccupied(positionNumber))
            {
                return false;
            }
        }

        return true;
    }

    // Checks if the Position on the board is occupied
    public bool CheckPositionOccupied(int positionNumber)
    {
        BoardPosition position = GetPosition(positionNumber);

        if (position == null)
        {
            return true;
        }
        return position.IsOccupied();
    }

    // Places the ship on the board
    public bool PlaceShip(Ships ship, int targetPosition, int startPosition, bool isHorizontal)
    {
        List<int> positions;

        if(!ValidatePlacement(ship, targetPosition, startPosition, isHorizontal, out positions))
        {
            Debug.Log("Invalid Ship Placement.");
            return false;
        }

        foreach (int positionNumber in positions)
        {
            BoardPosition position = GetPosition(positionNumber);

            position.SetOccupied(ship);
        }

        ship.occupiedPositions.Clear();
        ship.occupiedPositions.AddRange(positions);

        ship.isPlaced = true;

        placedShips.Add(ship);

        Debug.Log("Ship placed successfully");

        return true;
    }

    // Removes the ship from the board
    public void RemoveShip(Ships ship)
    {
        if (ship == null)
        {
            return;
        }

        foreach (int positionNumber in ship.occupiedPositions)
        {
            BoardPosition position = GetPosition(positionNumber);

            if(position != null && position.occupyingShip == ship)
            {
                position.ClearOccupied();

            }
        }

        ship.occupiedPositions.Clear();
        ship.isPlaced = false;

        placedShips.Remove(ship);
    }

    // Resets the board
    public void ClearBoard()
    {
        foreach (Ships ship in placedShips)
        {
            if (ship == null)
            {
                continue;
            }

            ship.occupiedPositions.Clear();
            ship.isPlaced = false;
            ship.isSunk = false;
        }

        placedShips.Clear();

        if (boardPositions == null)
        {
            return;
        }

        foreach(BoardPosition position in boardPositions)
        {
            if(position != null)
            {
                position.ClearOccupied();
                position.hasBeenAttacked = false;
                position.RemoveHighlight();
            }
        }
    }

    public enum ShotResult
    {
        Invalid,
        AlreadyAttacked,
        Miss,
        Hit,
        Sunk
    }

    public ShotResult Attack(int positionNumber, out Ships sunkShip)
    {
        sunkShip = null;
        BoardPosition position = GetPosition(positionNumber);
        if (position == null)
            return ShotResult.Invalid;
        if (position.hasBeenAttacked)
            return ShotResult.AlreadyAttacked;

        position.hasBeenAttacked = true;
        Ships ship = position.occupyingShip;
        if (ship == null)
            return ShotResult.Miss;

        foreach (int shipPosition in ship.occupiedPositions)
        {
            if (!GetPosition(shipPosition).hasBeenAttacked)
                return ShotResult.Hit;
        }

        ship.isSunk = true;
        sunkShip = ship;
        return ShotResult.Sunk;
    }

    public bool AllShipsSunk()
    {
        if (placedShips.Count == 0)
            return false;

        foreach (Ships ship in placedShips)
        {
            if (ship != null && !ship.isSunk)
                return false;
        }

        return true;
    }

    // Returns the neigboring spaces around the current space
    public List<int> GetAdjacentpositions(int positionNumber)
    {
        List<int> adjacentPositions = new List<int>();

        BoardPosition position = GetPosition(positionNumber);

        if(position == null)
        {
            return adjacentPositions;
        }

        int row = position.row;
        int column = position.column;

        if (row > 0)
        {
            adjacentPositions.Add(positionNumber - gridSize);
        }

        if (row < gridSize - 1)
        {
            adjacentPositions.Add(positionNumber + gridSize);
        }

        if (column > 0)
        {
            adjacentPositions.Add(positionNumber - 1);
        }

        if(column < gridSize - 1)
        {
            adjacentPositions.Add(positionNumber + 1);
        }

        return adjacentPositions;
    }
}
