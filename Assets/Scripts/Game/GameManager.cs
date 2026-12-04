using UnityEngine;

public class GameManager : MonoBehaviour
{
    public GameState gameState;
    public int currentPlayer;
    public int totalPlayers = 2;
    public GameBoard gameBoard;
    public ShipManager shipManager;
    public CardManager cardManager;
    public MathCard currentCard;
    public bool isGameOver;

    // Intializes the Game
    void StartGame()
    {
        
    }

    // Ends the current game
    void EndGame()
    {

    }

    // Begins the next players turn
    void StartTurn()
    {

    }


    //Ends the current players turn and progresses
    void EndTurn()
    {

    }

    // Requests a new card from the Card Manager
    void DrawCard()
    {

    }

    // Recieves the players attempt to place a ship
    void SubmitPlacement()
    {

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
    void RestartGame()
    {

    }
}
