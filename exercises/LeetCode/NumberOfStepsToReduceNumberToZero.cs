namespace EmployeeApp.LeetCode;

/// <summary>
/// LeetCode 1342 - Number of Steps to Reduce a Number to Zero (Day 2)
/// PROBLEM: each step, if num is even divide by 2, otherwise subtract 1. Count steps until 0.
/// APPROACH: simulate. Even -> shift right (halve); odd -> subtract one. Loop until zero.
/// EDGE CASES: 0 -> 0 steps; 1 -> 1; powers of two; int.MaxValue; negative input is outside the contract (rejected).
/// COMPLEXITY: time O(log n) - at most 2 steps per bit; space O(1).
/// LESSON: the step count equals (bit length - 1) + (number of set bits); the simulation is clearer and just as fast.
/// </summary>
public static class NumberOfStepsToReduceNumberToZero
{
    public static int NumberOfSteps(int num)
    {
        if (num < 0) throw new ArgumentOutOfRangeException(nameof(num), "num must be non-negative.");
        var steps = 0;
        while (num > 0)
        {
            num = (num & 1) == 0 ? num >> 1 : num - 1;
            steps++;
        }
        return steps;
    }
}
