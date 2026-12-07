using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class ComputerTargeting
{
    private const int Size = 10;
    private readonly bool[] fired = new bool[Size * Size];
    private readonly bool[] hits = new bool[Size * Size];
    private readonly bool[] sunk = new bool[Size * Size];
    private readonly List<int> remainingSizes;

    public ComputerTargeting(IEnumerable<int> shipSizes)
    {
        remainingSizes = new List<int>(shipSizes);
    }

    public void RecordShot(int position, GameBoard.ShotResult result, Ships sunkShip)
    {
        int index = position - 1;
        if (index < 0 || index >= fired.Length || fired[index] ||
            (result != GameBoard.ShotResult.Miss && result != GameBoard.ShotResult.Hit &&
             result != GameBoard.ShotResult.Sunk))
            throw new ArgumentException("Invalid computer shot result.");

        fired[index] = true;
        hits[index] = result != GameBoard.ShotResult.Miss;
        if (result != GameBoard.ShotResult.Sunk)
            return;

        if (sunkShip == null || !remainingSizes.Remove(sunkShip.shipSize))
            throw new InvalidOperationException("The sunk ship is not in the remaining fleet.");
        foreach (int shipPosition in sunkShip.occupiedPositions)
        {
            int shipIndex = shipPosition - 1;
            if (shipIndex < 0 || shipIndex >= fired.Length || !hits[shipIndex])
                throw new InvalidOperationException("The sunk ship has an unobserved hit.");
            sunk[shipIndex] = true;
        }
    }

    public bool TryChooseShot(out int position)
    {
        int[] scores = new int[fired.Length];
        bool targetingHits = false;
        for (int i = 0; i < hits.Length; i++)
            targetingHits |= hits[i] && !sunk[i];

        foreach (int shipSize in remainingSizes)
        {
            for (int row = 0; row < Size; row++)
            {
                for (int column = 0; column < Size; column++)
                {
                    ScorePlacement(row, column, 0, 1, shipSize, targetingHits, scores);
                    ScorePlacement(row, column, 1, 0, shipSize, targetingHits, scores);
                }
            }
        }

        int bestScore = 0;
        List<int> choices = new List<int>();
        for (int i = 0; i < scores.Length; i++)
        {
            if (targetingHits && !AdjacentToUnsunkHit(i))
                continue;
            if (scores[i] > bestScore)
            {
                bestScore = scores[i];
                choices.Clear();
            }
            if (scores[i] > 0 && scores[i] == bestScore)
                choices.Add(i + 1);
        }
        if (choices.Count == 0)
        {
            position = 0;
            return false;
        }
        position = choices[Random.Range(0, choices.Count)];
        return true;
    }

    private void ScorePlacement(int row, int column, int rowStep, int columnStep, int length,
        bool targetingHits, int[] scores)
    {
        int endRow = row + rowStep * (length - 1);
        int endColumn = column + columnStep * (length - 1);
        if (length <= 0 || endRow >= Size || endColumn >= Size)
            return;

        bool[] included = new bool[fired.Length];
        int hitCount = 0;
        for (int i = 0; i < length; i++)
        {
            int index = (row + rowStep * i) * Size + column + columnStep * i;
            if (sunk[index] || (fired[index] && !hits[index]) || AdjacentToSunk(index))
                return;
            included[index] = true;
            if (hits[index])
                hitCount++;
        }
        if (targetingHits && hitCount == 0)
            return;

        for (int i = 0; i < length; i++)
        {
            int index = (row + rowStep * i) * Size + column + columnStep * i;
            foreach (int adjacent in Neighbors(index))
            {
                if (hits[adjacent] && !sunk[adjacent] && !included[adjacent])
                    return;
            }
        }
        for (int i = 0; i < length; i++)
        {
            int index = (row + rowStep * i) * Size + column + columnStep * i;
            if (!fired[index])
                scores[index] += Math.Max(1, hitCount);
        }
    }

    private bool AdjacentToSunk(int index)
    {
        foreach (int adjacent in Neighbors(index))
            if (sunk[adjacent])
                return true;
        return false;
    }

    private bool AdjacentToUnsunkHit(int index)
    {
        foreach (int adjacent in Neighbors(index))
            if (hits[adjacent] && !sunk[adjacent])
                return true;
        return false;
    }

    private static IEnumerable<int> Neighbors(int index)
    {
        int row = index / Size;
        int column = index % Size;
        if (row > 0) yield return index - Size;
        if (row < Size - 1) yield return index + Size;
        if (column > 0) yield return index - 1;
        if (column < Size - 1) yield return index + 1;
    }
}
