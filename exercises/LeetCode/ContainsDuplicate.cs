namespace EmployeeApp.LeetCode;

/// <summary>
/// LeetCode 217 - Contains Duplicate (Day 3)
/// PROBLEM: return true if any value appears at least twice.
/// APPROACH: walk the array adding to a HashSet; HashSet.Add returns false when the value was already present,
///   so we can stop at the first duplicate (early exit).
/// EDGE CASES: empty; single element; duplicate at the very end; negative numbers; all identical.
/// COMPLEXITY: time O(n) average; space O(n). Sorting first gives O(n log n) time, O(1) extra space - a trade-off.
/// LESSON: pick the data structure for the question being asked - set membership is O(1), list search is O(n).
/// </summary>
public static class ContainsDuplicate
{
    public static bool HasDuplicate(int[] nums)
    {
        ArgumentNullException.ThrowIfNull(nums);
        var seen = new HashSet<int>(nums.Length);
        foreach (var n in nums)
            if (!seen.Add(n)) return true;
        return false;
    }
}
