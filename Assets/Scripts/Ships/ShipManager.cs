using System.Collections.Generic;
using UnityEngine;

public class ShipManager : MonoBehaviour
{
    private static readonly string[] FleetNames =
        { "Carrier", "Battleship", "Cruiser", "Submarine", "Destroyer" };
    private static readonly int[] FleetSizes = { 5, 4, 3, 3, 2 };

    public List<Ships> ships = new List<Ships>();

    public void InitializeShips()
    {
        if (ships.Count != 0)
            return;

        for (int i = 0; i < FleetNames.Length; i++)
        {
            GameObject shipObject = new GameObject(FleetNames[i]);
            shipObject.transform.SetParent(transform, false);
            Ships ship = shipObject.AddComponent<Ships>();
            ship.shipName = FleetNames[i];
            ship.shipSize = FleetSizes[i];
            ships.Add(ship);
        }
    }

    public Ships GetNextAvailableShip()
    {
        foreach (Ships ship in ships)
        {
            if (!ship.isPlaced)
                return ship;
        }

        return null;
    }
}
