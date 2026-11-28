namespace EmployeeApp.LeetCode;

/// <summary>
/// LeetCode 121 - Best Time to Buy and Sell Stock (Day 4)
/// PROBLEM: prices[i] is the price on day i. Buy once, then sell on a LATER day. Return the max profit (0 if none).
/// APPROACH: one pass tracking the lowest price seen so far; at each day the best profit selling today is
///   price - lowestSoFar. Keep the maximum.
/// EDGE CASES: empty / single day -> 0; strictly decreasing -> 0; strictly increasing; equal prices; min at the end.
/// COMPLEXITY: time O(n), space O(1). Brute force over all (buy, sell) pairs is O(n^2).
/// LESSON: a running minimum replaces the inner loop - remember only what the future needs from the past.
/// </summary>
public static class BestTimeToBuyAndSellStock
{
    public static int MaxProfit(int[] prices)
    {
        ArgumentNullException.ThrowIfNull(prices);
        var lowest = int.MaxValue;
        var best = 0;
        foreach (var price in prices)
        {
            lowest = Math.Min(lowest, price);
            best = Math.Max(best, price - lowest);
        }
        return best;
    }
}
