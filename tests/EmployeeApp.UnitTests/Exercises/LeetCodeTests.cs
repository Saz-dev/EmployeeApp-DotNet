using EmployeeApp.LeetCode;

namespace EmployeeApp.UnitTests.Exercises;

public class LeetCodeTests
{
    // 1929
    [Fact] public void Concatenation_Example() => Assert.Equal(new[] { 1, 2, 1, 1, 2, 1 }, ConcatenationOfArray.GetConcatenation(new[] { 1, 2, 1 }));
    [Fact] public void Concatenation_Empty_ReturnsEmpty() => Assert.Empty(ConcatenationOfArray.GetConcatenation(Array.Empty<int>()));
    [Fact] public void Concatenation_DoesNotMutateInput() { var input = new[] { 7 }; ConcatenationOfArray.GetConcatenation(input); Assert.Equal(new[] { 7 }, input); }

    // 1342
    [Theory] [InlineData(14, 6)] [InlineData(8, 4)] [InlineData(123, 12)] [InlineData(0, 0)] [InlineData(1, 1)] [InlineData(int.MaxValue, 61)]
    public void Steps_KnownValues(int num, int expected) => Assert.Equal(expected, NumberOfStepsToReduceNumberToZero.NumberOfSteps(num));
    [Fact] public void Steps_Negative_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => NumberOfStepsToReduceNumberToZero.NumberOfSteps(-1));

    // 217
    [Fact] public void Duplicate_Found() => Assert.True(ContainsDuplicate.HasDuplicate(new[] { 1, 2, 3, 1 }));
    [Fact] public void Duplicate_AllDistinct() => Assert.False(ContainsDuplicate.HasDuplicate(new[] { 1, 2, 3, 4 }));
    [Fact] public void Duplicate_EmptyAndSingle_AreFalse() { Assert.False(ContainsDuplicate.HasDuplicate(Array.Empty<int>())); Assert.False(ContainsDuplicate.HasDuplicate(new[] { 5 })); }
    [Fact] public void Duplicate_NegativeNumbers() => Assert.True(ContainsDuplicate.HasDuplicate(new[] { -1, -1 }));

    // 121
    [Fact] public void Stock_Example() => Assert.Equal(5, BestTimeToBuyAndSellStock.MaxProfit(new[] { 7, 1, 5, 3, 6, 4 }));
    [Fact] public void Stock_Decreasing_ReturnsZero() => Assert.Equal(0, BestTimeToBuyAndSellStock.MaxProfit(new[] { 7, 6, 4, 3, 1 }));
    [Fact] public void Stock_EmptyAndSingleDay_ReturnZero() { Assert.Equal(0, BestTimeToBuyAndSellStock.MaxProfit(Array.Empty<int>())); Assert.Equal(0, BestTimeToBuyAndSellStock.MaxProfit(new[] { 3 })); }
    [Fact] public void Stock_LowestPriceAfterHighest_DoesNotSellBeforeBuying() => Assert.Equal(1, BestTimeToBuyAndSellStock.MaxProfit(new[] { 9, 1, 2 }));

    // 242
    [Fact] public void Anagram_True() => Assert.True(ValidAnagram.IsAnagram("anagram", "nagaram"));
    [Fact] public void Anagram_False() => Assert.False(ValidAnagram.IsAnagram("rat", "car"));
    [Fact] public void Anagram_SameLetters_DifferentCounts() => Assert.False(ValidAnagram.IsAnagram("aab", "abb"));
    [Fact] public void Anagram_BothEmpty_IsTrue() => Assert.True(ValidAnagram.IsAnagram("", ""));
    [Fact] public void Anagram_DifferentLengths_IsFalse() => Assert.False(ValidAnagram.IsAnagram("ab", "abc"));
    [Fact] public void Anagram_UnsupportedCharacters_Throw() => Assert.Throws<ArgumentException>(() => ValidAnagram.IsAnagram("A", "a"));
}
