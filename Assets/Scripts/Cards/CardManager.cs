using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class CardManager : MonoBehaviour
{
    public MathCard currentCard;
    public List<MathCard> availableCards = new List<MathCard>();
    public List<MathCard> discardedCards = new List<MathCard>();
    public ShipManager shipManager;
    public GameBoard gameBoard;
    
    // Creates a new math card that can be played
    public static void GenerateCard()
    {

    }

    // Gives the player the next card
    public static void DrawCard()
    {

    }

    // Requests a list of Available positons
    public static void GetAvailabePositions(Ships ship)
    {

    }

    // Selects a random positon from a list of positions
    public static void SelectRandomPosition(List<int> positions)
    {

    }
    
    // Creates a Card using the Ship and target positon
    public static void CreateCard(Ships ship, int position)
    {

    }

    // Dsicards the current card
    public static void DiscardCard()
    {

    }

    //Returns current Card in play
    public static void GetCurrentCard()
    {

    }

    // Resets the cards for a new game
    public static void ResetDeck()
    {

    }
}
