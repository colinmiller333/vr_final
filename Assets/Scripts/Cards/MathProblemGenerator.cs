using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class MathProblem
{
    public string Prompt { get; }
    public int Answer { get; }
    public IReadOnlyList<int> Choices { get; }

    public MathProblem(string prompt, int answer, IReadOnlyList<int> choices)
    {
        Prompt = prompt;
        Answer = answer;
        Choices = choices;
    }
}

public static class MathProblemGenerator
{
    public static MathProblem Generate(int grade)
    {
        if (grade < 0 || grade > 12)
            throw new ArgumentOutOfRangeException(nameof(grade));

        int a;
        int b;
        int answer;
        string prompt;
        bool alternate = Random.Range(0, 2) == 1;
        switch (grade)
        {
            case 0:
                a = Random.Range(1, 6);
                b = Random.Range(1, 6);
                prompt = a + " + " + b + " = ?";
                answer = a + b;
                break;
            case 1:
                a = Random.Range(4, 11);
                b = Random.Range(1, 10);
                prompt = alternate ? (a + b) + " - " + b + " = ?" : a + " + " + b + " = ?";
                answer = alternate ? a : a + b;
                break;
            case 2:
                a = Random.Range(10, 100);
                b = Random.Range(10, 100);
                prompt = alternate ? (a + b) + " - " + b + " = ?" : a + " + " + b + " = ?";
                answer = alternate ? a : a + b;
                break;
            case 3:
                a = Random.Range(2, 11);
                b = Random.Range(2, 11);
                prompt = alternate ? (a * b) + " / " + b + " = ?" : a + " x " + b + " = ?";
                answer = alternate ? a : a * b;
                break;
            case 4:
                a = Random.Range(11, 40);
                b = Random.Range(2, 10);
                prompt = alternate ? "Area of a " + a + " by " + b + " rectangle = ?" : a + " x " + b + " = ?";
                answer = a * b;
                break;
            case 5:
                b = Random.Range(2, 11);
                a = Random.Range(2, 9);
                prompt = alternate ? "What is 1/" + b + " of " + (a * b) + "?" :
                    "What is " + a + "/" + b + " of " + b + "?";
                answer = a;
                break;
            case 6:
                a = Random.Range(1, 10);
                b = Random.Range(2, 10);
                prompt = alternate ? "25% of " + (a * 4) + " = ?" :
                    "Ratio " + a + ":" + b + " = " + (a * 2) + ":?";
                answer = alternate ? a : b * 2;
                break;
            case 7:
                a = Random.Range(2, 13);
                b = Random.Range(1, 11);
                prompt = alternate ? "Solve: x + " + b + " = " + (a + b) : "Solve: " + b + "x = " + (a * b);
                answer = a;
                break;
            case 8:
                a = Random.Range(-8, 9);
                b = Random.Range(2, 7);
                int constant = Random.Range(1, 10);
                prompt = alternate ? "Solve: " + b + "x + " + constant + " = " + (b * a + constant) :
                    "A line rises " + (b * a) + " over " + b + ". Slope = ?";
                answer = a;
                break;
            case 9:
                a = Random.Range(-8, 9);
                b = Random.Range(2, 7);
                int intercept = Random.Range(1, 10);
                prompt = alternate ? "If f(x) = " + b + "x + " + intercept + ", f(" + a + ") = ?" :
                    "Solve: " + b + "x - " + intercept + " = " + (b * a - intercept);
                answer = alternate ? b * a + intercept : a;
                break;
            case 10:
                a = Random.Range(2, 10);
                b = Random.Range(2, 10);
                prompt = alternate ? "Triangle base " + (a * 2) + ", height " + b + ". Area = ?" :
                    "Rectangle " + a + " by " + b + ". Perimeter = ?";
                answer = alternate ? a * b : 2 * (a + b);
                break;
            case 11:
                a = Random.Range(2, 11);
                b = Random.Range(-5, 6);
                prompt = alternate ? "Positive solution: x^2 = " + (a * a) :
                    "If f(x) = x^2 + (" + b + "), f(" + a + ") = ?";
                answer = alternate ? a : a * a + b;
                break;
            default:
                a = Random.Range(1, 6);
                b = Random.Range(1, 6);
                int x = Random.Range(1, 6);
                prompt = alternate ? "If f(x) = " + a + "x^2 + " + b + "x, f'(" + x + ") = ?" :
                    "lim x->" + x + " of (" + a + "x + " + b + ") = ?";
                answer = alternate ? 2 * a * x + b : a * x + b;
                break;
        }

        List<int> choices = new List<int> { answer };
        for (int offset = 1; choices.Count < 4; offset++)
        {
            int candidate = answer + (Random.Range(0, 2) == 0 ? -offset : offset);
            if (grade <= 6 && candidate < 0)
                candidate = answer + offset;
            if (!choices.Contains(candidate))
                choices.Add(candidate);
        }
        for (int i = choices.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            int choice = choices[i];
            choices[i] = choices[other];
            choices[other] = choice;
        }
        return new MathProblem(prompt, answer, choices.AsReadOnly());
    }
}
