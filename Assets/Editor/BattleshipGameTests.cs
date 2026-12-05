#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class BattleshipGameTests
{
    private GameObject root;
    private GameObject positionTemplate;
    private GameManager game;
    private Random.State previousRandomState;

    [SetUp]
    public void SetUp()
    {
        previousRandomState = Random.state;
        Random.InitState(12345);
        positionTemplate = new GameObject("Test Position");
        BoardPosition template = positionTemplate.AddComponent<BoardPosition>();
        root = new GameObject("Test Battleship");
        root.SetActive(false);
        GameBoard board = root.AddComponent<GameBoard>();
        board.positionPrefab = template;
        board.InitalizeBoard();
        game = root.AddComponent<GameManager>();
        game.gameBoard = board;
        game.startOnPlay = false;
        game.StartGame();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(positionTemplate);
        Random.state = previousRandomState;
    }

    private void PlacePlayerFleet()
    {
        foreach (int start in new[] { 1, 11, 21, 31, 41 })
            Assert.IsTrue(game.SubmitPlacement(start, true));
        Assert.AreEqual(GameState.Attacking, game.gameState);
    }

    [Test]
    public void PlacementRejectsOverlapAndBoardEdge()
    {
        Assert.AreEqual(GameState.PlacingShip, game.gameState);
        Assert.IsFalse(game.SubmitPlacement(9, true));
        Assert.IsFalse(game.SubmitPlacement(91, false));
        Assert.AreEqual(0, game.gameBoard.PlacedShipCount);
        Assert.IsTrue(game.SubmitPlacement(1, true));
        Assert.IsFalse(game.SubmitPlacement(1, true));
        Assert.AreEqual(1, game.gameBoard.PlacedShipCount);
        Assert.AreEqual("Battleship", game.currentShip.shipName);
    }

    [Test]
    public void ShotsDoNotRepeatAndRestartClearsBothBoards()
    {
        PlacePlayerFleet();
        Assert.AreEqual(5, game.OpponentBoard.PlacedShipCount);
        Assert.IsTrue(game.FireAt(1));
        Assert.IsFalse(game.FireAt(1));

        int computerShots = 0;
        for (int position = 1; position <= 100; position++)
        {
            if (game.gameBoard.GetPosition(position).hasBeenAttacked)
                computerShots++;
        }
        Assert.AreEqual(1, computerShots);

        game.RestartGame();
        Assert.AreEqual(GameState.PlacingShip, game.gameState);
        Assert.AreEqual(0, game.gameBoard.PlacedShipCount);
        Assert.AreEqual(5, game.OpponentBoard.PlacedShipCount);
        for (int position = 1; position <= 100; position++)
        {
            Assert.IsFalse(game.gameBoard.GetPosition(position).hasBeenAttacked);
            Assert.IsFalse(game.OpponentBoard.GetPosition(position).hasBeenAttacked);
        }
    }

    [Test]
    public void ShipIsSunkOnlyAfterEveryCellIsHit()
    {
        Assert.IsTrue(game.SubmitPlacement(1, true));
        Assert.AreEqual(GameBoard.ShotResult.Miss, game.gameBoard.Attack(100, out _));
        Assert.AreEqual(GameBoard.ShotResult.Hit, game.gameBoard.Attack(1, out _));
        Assert.AreEqual(GameBoard.ShotResult.AlreadyAttacked, game.gameBoard.Attack(1, out _));
        Assert.AreEqual(GameBoard.ShotResult.Hit, game.gameBoard.Attack(2, out _));
        Assert.AreEqual(GameBoard.ShotResult.Hit, game.gameBoard.Attack(3, out _));
        Assert.AreEqual(GameBoard.ShotResult.Hit, game.gameBoard.Attack(4, out _));
        Assert.IsFalse(game.gameBoard.AllShipsSunk());
        Assert.AreEqual(GameBoard.ShotResult.Sunk, game.gameBoard.Attack(5, out Ships sunk));
        Assert.AreEqual("Carrier", sunk.shipName);
        Assert.IsTrue(game.gameBoard.AllShipsSunk());
    }

    [Test]
    public void SinkingEveryEnemyShipWinsTheGame()
    {
        PlacePlayerFleet();
        List<int> occupied = new List<int>();
        for (int position = 1; position <= 100; position++)
        {
            if (game.OpponentBoard.GetPosition(position).isOccupied)
                occupied.Add(position);
        }
        Assert.AreEqual(17, occupied.Count);

        foreach (int position in occupied)
            Assert.IsTrue(game.FireAt(position));

        Assert.AreEqual(GameState.GameOver, game.gameState);
        Assert.IsTrue(game.isGameOver);
        StringAssert.Contains("You win", game.Status);
        Assert.IsFalse(game.FireAt(1));
    }

    [Test]
    public void ComputerCanWinAndDoesNotFireTwiceAtTheSameCell()
    {
        PlacePlayerFleet();
        List<int> misses = new List<int>();
        List<int> hits = new List<int>();
        for (int position = 1; position <= 100; position++)
        {
            if (game.OpponentBoard.GetPosition(position).isOccupied)
                hits.Add(position);
            else
                misses.Add(position);
        }
        misses.AddRange(hits);

        int turns = 0;
        foreach (int position in misses)
        {
            if (game.isGameOver)
                break;
            Assert.IsTrue(game.FireAt(position));
            turns++;
        }
        Assert.IsTrue(game.isGameOver);
        StringAssert.Contains("Computer wins", game.Status);
        int computerShots = 0;
        for (int position = 1; position <= 100; position++)
        {
            if (game.gameBoard.GetPosition(position).hasBeenAttacked)
                computerShots++;
        }
        Assert.AreEqual(turns, computerShots);
    }
}
#endif
