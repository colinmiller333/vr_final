using UnityEngine;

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

    private void Start()
    {
        if (startOnPlay)
        {
            StartGame();
        }
    }
    // Intializes the Game
    public void StartGame()
    {
        if(gameBoard == null)
        {
            Debug.LogError("Game Baord is missing");
            return;
        }

        if (!gameBoard.isInitialized)
        {
            gameBoard.InitalizeBoard();
        }

        if (!gameBoard.isInitialized)
        {
            Debug.LogError("Game Board Could Not Be Created.");
            return;
        }

        gameBoard.ClearBoard();

        currentPlayer = 1;
        currentShip = null;
        requiredPosition = 0;
        isGameOver = false;

        gameState = GameState.DrawingCard;
        Debug.Log("Game Started");
    }

    // Ends the current game
    public void EndGame()
    {
        isGameOver = true;

        gameState = GameState.GameOver;

        Debug.Log("Game is Over.");
    }

    // Begins the next players turn
    void StartTurn()
    {

    }

    //recieves Ship and required position from Card manager
    public void BeginPlacement(Ships ship, int targetPositon)
    {
        if (isGameOver)
        {
            return;
        }

        if(gameState != GameState.DrawingCard && gameState != GameState.SolvingProblem)
        {
            Debug.LogWarning("Cannot begin placement of ships at this time");
            return;
        }
        
        if(gameBoard.GetPosition(targetPositon) == null)
        {
            Debug.LogWarning("invalid target position.");
            return;
        }

        currentShip = ship;

        requiredPosition = targetPositon;

        gameState = GameState.PlacingShip;

        Debug.Log("Player must place " + ship.shipName + " with a peg on space " + targetPositon);
    }

    //Ends the current players turn and progresses
    public void EndTurn()
    {
        currentShip = null;
        requiredPosition = 0;
        gameState = GameState.DrawingCard;
        Debug.Log("Turn Done.");
    }

    // Requests a new card from the Card Manager
    void DrawCard()
    {

    }

    // Recieves the players attempt to place a ship
    public bool SubmitPlacement(int startPosition, bool isHorizontal)
    {
        if (isGameOver)
        {
            return false;
        }

        if(gameState != GameState.PlacingShip)
        {
            return false;
        }

        if(currentShip == null)
        {
            Debug.LogWarning("No ship is currently being placed");
            return false;
        }

        bool placementSuccessful = gameBoard.PlaceShip(currentShip, requiredPosition, startPosition, isHorizontal);

        if (!placementSuccessful)
        {
            Debug.Log("Try placing Ship again.");
            return false;
        }

        Debug.Log("Ship placement successful.");

        EndTurn();

        return true;
    }

    // Checks to see if the player has won
    void CheckWinCondition()
    {

    }

    // Switches players
    void SwitchPlayer()
    {

    }

    //Resets the game to the initial state
    public void RestartGame()
    {
        StartGame();
    }
}
