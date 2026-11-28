namespace EmployeeApp.LeetCode;

/// <summary>
/// LeetCode 242 - Valid Anagram (Day 5)
/// PROBLEM: return true if t is a rearrangement of the letters of s (lowercase English letters in the original problem).
/// APPROACH: different lengths -> false. Otherwise count letters of s up and letters of t down in one 26-slot array;
///   anagram iff every count returns to zero. (A Dictionary&lt;char,int&gt; generalises this to Unicode.)
/// EDGE CASES: both empty -> true; different lengths; same letters different counts ("aab" vs "abb"); identical strings; single char.
/// COMPLEXITY: time O(n), space O(1) (fixed 26 slots). Sorting both strings is O(n log n).
/// LESSON: check the cheap disqualifier (length) first; a fixed-size count array beats a dictionary when the alphabet is known.
/// </summary>
public static class ValidAnagram
{
    public static bool IsAnagram(string s, string t)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(t);
        if (s.Length != t.Length) return false;

        var counts = new int[26];
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] is < 'a' or > 'z' || t[i] is < 'a' or > 'z')
                throw new ArgumentException("Only lowercase English letters a-z are supported.");
            counts[s[i] - 'a']++;
            counts[t[i] - 'a']--;
        }
        return counts.All(c => c == 0);
    }
}
