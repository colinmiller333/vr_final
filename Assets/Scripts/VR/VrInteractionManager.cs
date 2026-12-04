using UnityEngine;
using UnityEngine.Audio;

public class VrInteractionManager : MonoBehaviour
{
    public ShipManager selectedShip;
    public MathCard selectedCard;
    public BoardPosition selectedPosition;
    public GameManager gameManager;
    public bool isHoldingShip;
    public bool isHoldingCard;
    public GameObject placementPreview;

    // Detects when the player picks up a card
    public static void OnCardGrabbed()
    {

    }


    // Detects when the player releases the card
    public static void OnCardReleased()
    {

    }

    // Detects when the player picks up a ship
    public static void OnShipGrabbed()
    {

    }


    // Detects when the player releases the ship
    public static void OnShipReleased()
    {

    }

    // Detects when a ship is placed on the board
    public static void OnShipPlaced()
    {

    }

    // Detects where on the board and the positon the ship is placed on
    public static void GetSelectedPosition()
    {

    }

    // Snaps the ship to the final gird position
    public static void SnapShipToBoard()
    {

    }
}
