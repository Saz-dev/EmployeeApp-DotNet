namespace EmployeeApp.LeetCode;

/// <summary>
/// LeetCode 1929 - Concatenation of Array (Day 1)
/// PROBLEM: given nums of length n, return ans of length 2n where ans[i] == ans[i + n] == nums[i].
/// APPROACH: allocate the result once (size 2n) and copy each element into both halves in one pass.
/// EDGE CASES: empty array -> empty; single element; duplicates; input must not be mutated.
/// COMPLEXITY: time O(n), space O(n) for the output (O(1) extra).
/// LESSON: allocate the exact size up front instead of growing a List; Array.Copy/CopyTo is the idiomatic bulk copy.
/// </summary>
public static class ConcatenationOfArray
{
    public static int[] GetConcatenation(int[] nums)
    {
        ArgumentNullException.ThrowIfNull(nums);
        var ans = new int[nums.Length * 2];
        nums.CopyTo(ans, 0);
        nums.CopyTo(ans, nums.Length);
        return ans;
    }
}
