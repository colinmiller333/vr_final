using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class GameManager : MonoBehaviour
{
    public GameState gameState;
    public int currentPlayer = 1;
    public int totalPlayers = 2;
    public GameBoard gameBoard;
    public Ships currentShip;
    public int requiredPosition;
    public bool startOnPlay = true;
    public bool isGameOver;

    public GameBoard OpponentBoard { get; private set; }
    public string Status { get; private set; }
    public event Action Changed;

    private ShipManager playerFleet;
    private ShipManager opponentFleet;
    private readonly List<int> computerShots = new List<int>();

    private void Start()
    {
        if (startOnPlay)
            StartGame();
    }

    public void StartGame()
    {
        if (gameBoard == null || gameBoard.gridSize != 10)
        {
            Debug.LogError("Battleship requires a 10 by 10 player board.", this);
            return;
        }

        if (!gameBoard.isInitialized)
            gameBoard.InitalizeBoard();
        if (!gameBoard.isInitialized)
        {
            Debug.LogError("Battleship could not initialize the player board.", this);
            return;
        }

        if (!InitializeGameObjects())
            return;

        gameBoard.ClearBoard();
        OpponentBoard.ClearBoard();
        computerShots.Clear();
        for (int position = 1; position <= 100; position++)
            computerShots.Add(position);

        currentPlayer = 1;
        requiredPosition = 0;
        isGameOver = false;
        gameState = GameState.WaitingToStart;

        if (!PlaceComputerFleet(0))
        {
            Debug.LogError("Battleship could not place the computer fleet.", this);
            Status = "Could not place the computer fleet.";
            Changed?.Invoke();
            return;
        }

        currentShip = playerFleet.GetNextAvailableShip();
        gameState = GameState.PlacingShip;
        Status = PlacementInstructions();
        Changed?.Invoke();
    }

    private bool InitializeGameObjects()
    {
        if (OpponentBoard == null)
        {
            GameObject boardObject = new GameObject("Computer Board");
            boardObject.SetActive(false);
            boardObject.transform.SetParent(transform, false);
            OpponentBoard = boardObject.AddComponent<GameBoard>();
            OpponentBoard.gridSize = gameBoard.gridSize;
            OpponentBoard.positionPrefab = gameBoard.positionPrefab;
            OpponentBoard.spacing = gameBoard.spacing;
            boardObject.SetActive(true);
            if (!OpponentBoard.isInitialized)
                OpponentBoard.InitalizeBoard();
        }

        if (!OpponentBoard.isInitialized)
        {
            Debug.LogError("Battleship could not initialize the computer board.", this);
            return false;
        }

        if (playerFleet == null)
        {
            GameObject fleetObject = new GameObject("Player Fleet");
            fleetObject.transform.SetParent(transform, false);
            playerFleet = fleetObject.AddComponent<ShipManager>();
            playerFleet.InitializeShips();
        }

        if (opponentFleet == null)
        {
            GameObject fleetObject = new GameObject("Computer Fleet");
            fleetObject.transform.SetParent(transform, false);
            opponentFleet = fleetObject.AddComponent<ShipManager>();
            opponentFleet.InitializeShips();
        }

        return true;
    }

    private struct Placement
    {
        public int position;
        public bool horizontal;
    }

    private bool PlaceComputerFleet(int shipIndex)
    {
        if (shipIndex == opponentFleet.ships.Count)
            return true;

        Ships ship = opponentFleet.ships[shipIndex];
        List<Placement> choices = new List<Placement>();
        for (int position = 1; position <= 100; position++)
        {
            for (int direction = 0; direction < 2; direction++)
            {
                bool horizontal = direction == 0;
                if (OpponentBoard.ValidatePlacement(ship, position, position, horizontal, out _))
                    choices.Add(new Placement { position = position, horizontal = horizontal });
            }
        }

        for (int i = choices.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            Placement choice = choices[i];
            choices[i] = choices[other];
            choices[other] = choice;
        }

        foreach (Placement choice in choices)
        {
            if (!OpponentBoard.PlaceShip(ship, choice.position, choice.position, choice.horizontal))
                continue;
            if (PlaceComputerFleet(shipIndex + 1))
                return true;
            OpponentBoard.RemoveShip(ship);
        }

        return false;
    }

    public bool SubmitPlacement(int startPosition, bool isHorizontal)
    {
        if (gameState != GameState.PlacingShip || currentShip == null)
            return false;

        int target = requiredPosition == 0 ? startPosition : requiredPosition;
        if (!gameBoard.PlaceShip(currentShip, target, startPosition, isHorizontal))
        {
            Status = "That ship does not fit there. Try another cell or rotate.";
            Changed?.Invoke();
            return false;
        }

        currentShip = playerFleet.GetNextAvailableShip();
        requiredPosition = 0;
        if (currentShip == null)
        {
            gameState = GameState.Attacking;
            Status = "Fleet ready. Fire at a cell on the enemy board.";
        }
        else
        {
            Status = PlacementInstructions();
        }
        Changed?.Invoke();
        return true;
    }

    public bool FireAt(int position)
    {
        if (gameState != GameState.Attacking || currentPlayer != 1)
            return false;

        GameBoard.ShotResult result = OpponentBoard.Attack(position, out Ships sunkShip);
        if (result == GameBoard.ShotResult.Invalid || result == GameBoard.ShotResult.AlreadyAttacked)
        {
            Status = result == GameBoard.ShotResult.AlreadyAttacked
                ? "You already fired there. Choose another cell."
                : "Choose a valid enemy cell.";
            Changed?.Invoke();
            return false;
        }

        string playerMessage = "You fired at " + FormatPosition(position) + ": " + DescribeShot(result, sunkShip);
        if (OpponentBoard.AllShipsSunk())
        {
            isGameOver = true;
            gameState = GameState.GameOver;
            Status = playerMessage + "\nYou win! Select RESTART to play again.";
            Changed?.Invoke();
            return true;
        }

        currentPlayer = 2;
        int index = Random.Range(0, computerShots.Count);
        int computerPosition = computerShots[index];
        computerShots.RemoveAt(index);
        GameBoard.ShotResult computerResult = gameBoard.Attack(computerPosition, out Ships playerSunk);
        if (computerResult == GameBoard.ShotResult.Invalid || computerResult == GameBoard.ShotResult.AlreadyAttacked)
        {
            Debug.LogError("Computer selected an invalid or repeated shot.", this);
            Status = "Computer turn failed. Restart the game.";
            isGameOver = true;
            gameState = GameState.GameOver;
            Changed?.Invoke();
            return false;
        }

        string computerMessage = "Computer fired at " + FormatPosition(computerPosition) + ": " +
                                 DescribeShot(computerResult, playerSunk);
        if (gameBoard.AllShipsSunk())
        {
            isGameOver = true;
            gameState = GameState.GameOver;
            Status = playerMessage + "\n" + computerMessage + "\nComputer wins. Select RESTART.";
        }
        else
        {
            currentPlayer = 1;
            Status = playerMessage + "\n" + computerMessage + "\nYour turn: fire at the enemy board.";
        }
        Changed?.Invoke();
        return true;
    }

    private string PlacementInstructions()
    {
        return "Place " + currentShip.shipName + " (" + currentShip.shipSize +
               ") on YOUR board.\nPress A or X to rotate; trigger selects a starting cell.";
    }

    private static string DescribeShot(GameBoard.ShotResult result, Ships sunkShip)
    {
        if (result == GameBoard.ShotResult.Miss)
            return "miss.";
        if (result == GameBoard.ShotResult.Sunk)
            return "sunk " + sunkShip.shipName + "!";
        return "hit!";
    }

    private static string FormatPosition(int position)
    {
        return ((char)('A' + (position - 1) / 10)).ToString() + ((position - 1) % 10 + 1);
    }

    public void RestartGame()
    {
        StartGame();
    }
}
