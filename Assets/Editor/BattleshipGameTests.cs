#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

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
        Assert.IsTrue(game.SelectGrade(0));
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
        foreach (int start in new[] { 1, 21, 41, 61, 81 })
            Assert.IsTrue(game.SubmitPlacement(start, true));
        Assert.AreEqual(GameState.SolvingProblem, game.gameState);
    }

    private void AnswerCorrectly()
    {
        MathProblem problem = game.CurrentProblem;
        int answer = -1;
        for (int i = 0; i < problem.Choices.Count; i++)
            if (problem.Choices[i] == problem.Answer)
                answer = i;
        Assert.GreaterOrEqual(answer, 0);
        Assert.IsTrue(game.SubmitAnswer(answer));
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
    public void ShipsCannotTouchSidesButMayTouchDiagonally()
    {
        Assert.IsTrue(game.SubmitPlacement(1, true));
        Assert.IsFalse(game.SubmitPlacement(6, true));
        Assert.IsFalse(game.SubmitPlacement(11, true));
        Assert.IsFalse(game.gameBoard.GetValidTargetPostions(game.currentShip).Contains(11));
        Assert.IsTrue(game.SubmitPlacement(16, true));
    }

    [Test]
    public void ComputerFleetNeverTouchesSides()
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            game.RestartGame();
            Assert.IsTrue(game.SelectGrade(0));
            Assert.AreEqual(5, game.OpponentBoard.PlacedShipCount);
            for (int position = 1; position <= 100; position++)
            {
                BoardPosition cell = game.OpponentBoard.GetPosition(position);
                if (!cell.isOccupied)
                    continue;
                foreach (int adjacent in game.OpponentBoard.GetAdjacentpositions(position))
                {
                    BoardPosition neighbor = game.OpponentBoard.GetPosition(adjacent);
                    Assert.IsTrue(!neighbor.isOccupied || neighbor.occupyingShip == cell.occupyingShip);
                }
            }
        }
    }

    [Test]
    public void ComputerTargetsHitsAndContinuesTheirDirection()
    {
        ComputerTargeting computer = new ComputerTargeting(new[] { 5, 4, 3, 3, 2 });
        computer.RecordShot(55, GameBoard.ShotResult.Hit, null);
        for (int i = 0; i < 50; i++)
        {
            Assert.IsTrue(computer.TryChooseShot(out int shot));
            Assert.Contains(shot, new[] { 45, 54, 56, 65 });
        }
        computer.RecordShot(56, GameBoard.ShotResult.Hit, null);
        for (int i = 0; i < 50; i++)
        {
            Assert.IsTrue(computer.TryChooseShot(out int shot));
            Assert.Contains(shot, new[] { 54, 57 });
        }
    }

    [Test]
    public void ComputerFinishesAdjacentBeforeSkippingAhead()
    {
        ComputerTargeting computer = new ComputerTargeting(new[] { 5 });
        computer.RecordShot(55, GameBoard.ShotResult.Hit, null);
        foreach (int miss in new[] { 45, 54, 65 })
            computer.RecordShot(miss, GameBoard.ShotResult.Miss, null);
        for (int i = 0; i < 20; i++)
        {
            Assert.IsTrue(computer.TryChooseShot(out int shot));
            Assert.AreEqual(56, shot);
        }
    }

    [Test]
    public void ComputerAvoidsImpossibleCellsAndSidesOfSunkShips()
    {
        ComputerTargeting computer = new ComputerTargeting(new[] { 3, 2 });
        computer.RecordShot(2, GameBoard.ShotResult.Miss, null);
        computer.RecordShot(11, GameBoard.ShotResult.Miss, null);
        Ships sunk = new GameObject("Sunk test ship").AddComponent<Ships>();
        try
        {
            sunk.shipSize = 2;
            sunk.occupiedPositions.AddRange(new[] { 55, 56 });
            computer.RecordShot(55, GameBoard.ShotResult.Hit, null);
            computer.RecordShot(56, GameBoard.ShotResult.Sunk, sunk);
            for (int i = 0; i < 100; i++)
            {
                Assert.IsTrue(computer.TryChooseShot(out int shot));
                Assert.AreEqual(-1, Array.IndexOf(
                    new[] { 1, 2, 11, 45, 46, 54, 55, 56, 57, 65, 66 }, shot));
            }
        }
        finally
        {
            Object.DestroyImmediate(sunk.gameObject);
        }
    }

    [Test]
    public void ComputerDoesNotSelectAnIsolatedUnfiredCell()
    {
        ComputerTargeting computer = new ComputerTargeting(new[] { 2 });
        for (int position = 2; position <= 100; position++)
            computer.RecordShot(position, GameBoard.ShotResult.Miss, null);
        Assert.IsFalse(computer.TryChooseShot(out _));
    }

    [Test]
    public void ComputerCanFinishGamesAcrossDifferentFleets()
    {
        for (int seed = 0; seed < 12; seed++)
        {
            Random.InitState(seed);
            game.RestartGame();
            Assert.IsTrue(game.SelectGrade(0));
            PlacePlayerFleet();
            int turns = 0;
            while (!game.isGameOver && turns < 100)
            {
                MathProblem problem = game.CurrentProblem;
                int wrong = problem.Choices[0] == problem.Answer ? 1 : 0;
                Assert.IsTrue(game.SubmitAnswer(wrong));
                turns++;
            }
            StringAssert.Contains("Computer wins", game.Status, "Seed " + seed);
        }
    }

    [Test]
    public void ShotsDoNotRepeatAndRestartClearsBothBoards()
    {
        PlacePlayerFleet();
        Assert.AreEqual(5, game.OpponentBoard.PlacedShipCount);
        AnswerCorrectly();
        Assert.IsTrue(game.FireAt(1));
        AnswerCorrectly();
        Assert.IsFalse(game.FireAt(1));
        Assert.AreEqual(GameState.Attacking, game.gameState);

        int computerShots = 0;
        for (int position = 1; position <= 100; position++)
        {
            if (game.gameBoard.GetPosition(position).hasBeenAttacked)
                computerShots++;
        }
        Assert.AreEqual(1, computerShots);

        game.RestartGame();
        Assert.AreEqual(GameState.SelectingDifficulty, game.gameState);
        Assert.IsNull(game.CurrentProblem);
        Assert.IsTrue(game.SelectGrade(0));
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

        for (int i = 0; i < occupied.Count - 1; i++)
            game.OpponentBoard.Attack(occupied[i], out _);
        AnswerCorrectly();
        Assert.IsTrue(game.FireAt(occupied[occupied.Count - 1]));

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
            AnswerCorrectly();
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

    [Test]
    public void IncorrectAnswerLosesTurnAndCorrectAnswerAllowsOneShot()
    {
        PlacePlayerFleet();
        Assert.IsFalse(game.FireAt(1));
        Assert.IsFalse(game.SubmitAnswer(-1));
        MathProblem problem = game.CurrentProblem;
        int wrong = 0;
        while (problem.Choices[wrong] == problem.Answer)
            wrong++;
        Assert.IsTrue(game.SubmitAnswer(wrong));
        Assert.AreEqual(GameState.SolvingProblem, game.gameState);
        Assert.AreNotSame(problem, game.CurrentProblem);
        int computerShots = 0;
        for (int position = 1; position <= 100; position++)
        {
            if (game.gameBoard.GetPosition(position).hasBeenAttacked)
                computerShots++;
            Assert.IsFalse(game.OpponentBoard.GetPosition(position).hasBeenAttacked);
        }
        Assert.AreEqual(1, computerShots);
        AnswerCorrectly();
        Assert.IsFalse(game.SubmitAnswer(0));
        Assert.IsTrue(game.FireAt(1));
        Assert.AreEqual(GameState.SolvingProblem, game.gameState);
        Assert.IsFalse(game.FireAt(2));
    }

    [Test]
    public void GradeSelectionIsRequiredAndCanChangeOnRestart()
    {
        game.RestartGame();
        Assert.AreEqual(GameState.SelectingDifficulty, game.gameState);
        Assert.IsFalse(game.SelectGrade(-1));
        Assert.IsFalse(game.SelectGrade(13));
        Assert.IsFalse(game.SubmitPlacement(1, true));
        Assert.IsTrue(game.SelectGrade(12));
        Assert.AreEqual(12, game.SelectedGrade);
        Assert.IsFalse(game.SelectGrade(0));
        PlacePlayerFleet();
        StringAssert.Contains("x", game.CurrentProblem.Prompt);
    }

    [Test]
    public void ComputerCanWinFromIncorrectAnswersWithoutPlayerShots()
    {
        PlacePlayerFleet();
        int turns = 0;
        while (!game.isGameOver && turns < 100)
        {
            MathProblem problem = game.CurrentProblem;
            int wrong = problem.Choices[0] == problem.Answer ? 1 : 0;
            Assert.IsTrue(game.SubmitAnswer(wrong));
            turns++;
        }
        Assert.IsTrue(game.isGameOver);
        Assert.AreEqual(GameState.GameOver, game.gameState);
        StringAssert.Contains("Computer wins", game.Status);
        int computerShots = 0;
        for (int position = 1; position <= 100; position++)
        {
            if (game.gameBoard.GetPosition(position).hasBeenAttacked)
                computerShots++;
            Assert.IsFalse(game.OpponentBoard.GetPosition(position).hasBeenAttacked);
        }
        Assert.AreEqual(turns, computerShots);
    }

    [Test]
    public void GeneratedProblemsHaveCorrectUniqueChoicesForEveryGrade()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MathProblemGenerator.Generate(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MathProblemGenerator.Generate(13));
        for (int grade = 0; grade <= 12; grade++)
        {
            for (int sample = 0; sample < 100; sample++)
            {
                MathProblem problem = MathProblemGenerator.Generate(grade);
                MatchCollection matches = Regex.Matches(problem.Prompt, @"-?\d+");
                List<int> numbers = new List<int>();
                foreach (Match match in matches)
                    numbers.Add(int.Parse(match.Value));

                int expected;
                switch (grade)
                {
                    case 0: expected = numbers[0] + numbers[1]; break;
                    case 1:
                    case 2:
                        expected = problem.Prompt.Contains(" - ")
                            ? numbers[0] - numbers[1] : numbers[0] + numbers[1];
                        break;
                    case 3:
                        expected = problem.Prompt.Contains(" / ")
                            ? numbers[0] / numbers[1] : numbers[0] * numbers[1];
                        break;
                    case 4: expected = numbers[0] * numbers[1]; break;
                    case 5: expected = numbers[0] * numbers[2] / numbers[1]; break;
                    case 6:
                        expected = problem.Prompt.Contains("%")
                            ? numbers[1] / 4 : numbers[2] * numbers[1] / numbers[0];
                        break;
                    case 7:
                        expected = problem.Prompt.Contains(" + ")
                            ? numbers[1] - numbers[0] : numbers[1] / numbers[0];
                        break;
                    case 8:
                        expected = problem.Prompt.StartsWith("Solve")
                            ? (numbers[2] - numbers[1]) / numbers[0] : numbers[0] / numbers[1];
                        break;
                    case 9:
                        expected = problem.Prompt.StartsWith("If")
                            ? numbers[0] * numbers[2] + numbers[1] : (numbers[2] + numbers[1]) / numbers[0];
                        break;
                    case 10:
                        expected = problem.Prompt.StartsWith("Triangle")
                            ? numbers[0] * numbers[1] / 2 : 2 * (numbers[0] + numbers[1]);
                        break;
                    case 11:
                        expected = problem.Prompt.StartsWith("Positive")
                            ? (int)Math.Sqrt(numbers[1]) : numbers[2] * numbers[2] + numbers[1];
                        break;
                    default:
                        expected = problem.Prompt.StartsWith("If")
                            ? 2 * numbers[0] * numbers[3] + numbers[2] : numbers[0] * numbers[1] + numbers[2];
                        break;
                }
                Assert.AreEqual(expected, problem.Answer, problem.Prompt);
                Assert.AreEqual(4, problem.Choices.Count);
                Assert.AreEqual(4, new HashSet<int>(problem.Choices).Count);
                Assert.Contains(problem.Answer, new List<int>(problem.Choices));
            }
        }
    }
}
#endif
