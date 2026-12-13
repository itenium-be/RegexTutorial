using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace DotNetRegexTutorial
{
    public partial class RegexTests
    {
        // Not Covered:
        // - Regex.EnumerateMatches / ValueMatch (.NET 7): allocation free matching
        // - Regex.EnumerateSplits (.NET 9)
        // - Balancing groups: (?<open-close>…)
        // - Variable length lookbehind: (?<=\d+)
        // - Inline ExplicitCapture: (?n)

        #region Creation & Options

        [Fact]
        public void Regex_Creation_And_IsMatch()
        {
            var regex = new Regex(@"\d+", RegexOptions.None);
            Assert.Equal(RegexOptions.None, regex.Options);

            bool isMatch = regex.IsMatch("9");
            Assert.True(isMatch);
        }

        [Fact]
        public void RegexOptions_IgnoreCase()
        {
            Assert.DoesNotMatch(new Regex("abc"), "ABC");
            Assert.Matches(new Regex("abc", RegexOptions.IgnoreCase), "ABC");
        }

        [Fact]
        public void RegexOptions_ExplicitCapture()
        {
            // Only named groups capture: no need for (?:…)
            Match match = Regex.Match("1-2", @"(\d)-(?<two>\d)", RegexOptions.ExplicitCapture);

            Assert.Equal(2, match.Groups.Count);
            Assert.Equal("2", match.Groups["two"].Value);
        }

        [Fact]
        public void RegexOptions_Multiline()
        {
            // ^ and $ match at the start and end of every line
            Assert.Empty(Regex.Matches("a\nb", @"^\w$"));
            Assert.Equal(2, Regex.Count("a\nb", @"^\w$", RegexOptions.Multiline));
        }

        [Fact]
        public void RegexOptions_SingleLine()
        {
            // . also matches \n
            Assert.DoesNotMatch(new Regex("a.b"), "a\nb");
            Assert.Matches(new Regex("a.b", RegexOptions.Singleline), "a\nb");
        }

        [Fact]
        public void RegexOptions_NonBacktracking()
        {
            // Linear time: the pattern that times out in Regex_Timeout does not
            var regex = new Regex("^(a+)+$", RegexOptions.NonBacktracking, TimeSpan.FromMilliseconds(10));
            Assert.DoesNotMatch(regex, new string('a', 30) + "!");
        }

        [Fact]
        public void RegexOptions_RightToLeft()
        {
            Assert.Equal("333", Regex.Match("1-22-333", @"\d+", RegexOptions.RightToLeft).Value);

            // Combined with a count: replace only the last match
            var regex = new Regex(@"\d", RegexOptions.RightToLeft);
            Assert.Equal("1-2-x", regex.Replace("1-2-3", "x", 1));
        }

        [Fact]
        public void Regex_IgnorePatternWhitespace()
        {
            var commentedRegex = new Regex("""
                \d    # Any digit
                [0-9] # With character class
                """, RegexOptions.IgnorePatternWhitespace);

            Assert.Matches(commentedRegex, "12");
            Assert.DoesNotMatch(commentedRegex, "1 2");

            var spacedRegex = new Regex("""
                \d [ ] \d   # Literal space: [ ] or an escaped space
                """, RegexOptions.IgnorePatternWhitespace);

            Assert.Matches(spacedRegex, "1 2");
        }

        [Fact]
        public void Regex_Escape()
        {
            const string userInput = "1+1=2?";

            string pattern = Regex.Escape(userInput);
            Assert.Equal(@"1\+1=2\?", pattern);
            Assert.Matches(new Regex(pattern), "Is 1+1=2?");

            Assert.Equal(userInput, Regex.Unescape(pattern));
        }

        #endregion

        #region Matching

        [Fact]
        public void Regex_Static_IsMatch()
        {
            bool isMatch = Regex.IsMatch("a1", @"\d+", RegexOptions.None);
            Assert.True(isMatch);

            bool noMatch = Regex.IsMatch("ab", @"\d+");
            Assert.False(noMatch);
        }

        [Fact]
        public void Regex_Match()
        {
            var regex = new Regex(@"(\d+)");
            Match match = regex.Match("1 22 333");
            if (match.Success)
            {
                Assert.Equal("1", match.Value);
                Assert.Equal(match.Value.Length, match.Length);
                Assert.Equal(0, match.Index);
                Assert.Equal("1", match.Result("$1"));


                var nextMatch = match.NextMatch();
                Assert.Equal("22", nextMatch.Value);
            }


            // Static methods cache the regexes
            var staticMatch = Regex.Match("input", @"\d+");
            Assert.False(staticMatch.Success);
        }

        #endregion

        #region Groups

        [Fact]
        public void Regex_Match_Groups()
        {
            Match match = Regex.Match("1-22-333", @"(\d+)-(\d+)-(\d+)(-\d+)?");

            GroupCollection groups = match.Groups;
            Assert.Equal(5, groups.Count);
            
            Assert.Equal("1-22-333", groups[0].Value);

            Group one = match.Groups.OfType<Group>().Skip(1).First();
            Assert.Equal("1", one.Value);

            Group fours = match.Groups.OfType<Group>().Last();
            Assert.False(fours.Success);
        }

        [Fact]
        public void Regex_OfType_For_Linq()
        {
            IEnumerable<Match> matches = Regex.Matches("1 22 333", @"\d+");
            Assert.Equal(["1", "22", "333"], matches.Select(m => m.Value));

            IEnumerable<Group> groups = Regex.Match("1-22", @"(\d+)-(\d+)").Groups;
            Assert.IsType<IEnumerable<KeyValuePair<string, Group>>>(groups, exactMatch: false);
            Assert.Equal(["1-22", "1", "22"], groups.Select(g => g.Value));
        }

        [Fact]
        public void Regex_Matches_NamedGroups()
        {
            MatchCollection matches = Regex.Matches("1-22, 1-2", @"(?<one>\d+)-(?<two>\d+)");

            Assert.Equal(2, matches.Count);

            Match first = matches[0];
            Assert.Equal("1-22", first.Value);

            Match second = matches[^1]; // .Last()
            Assert.Equal("1-2", second.Value);

            Group one = first.Groups["one"];
            Assert.Equal("one", one.Name);
            Assert.Equal("1", one.Value);

            IEnumerable<string> ones = matches.Select(m => m.Groups["one"].Value);
            Assert.Equal(["1", "1"], ones);
        }

        [Fact]
        public void Group_Captures()
        {
            Match match = Regex.Match("abc", @"(\w)+");
            Group letter = match.Groups[1];

            Assert.Equal(2, match.Groups.Count);
            Assert.Equal("abc", match.Groups[0].Value);

            // A repeated group only keeps its last value
            Assert.Equal("c", letter.Value);
            Assert.Equal(["a", "b", "c"], letter.Captures.Select(c => c.Value));
        }

        #endregion

        #region Split

        [Fact]
        public void Regex_Split()
        {
            Assert.Equal(["1", "22", "333"], Regex.Split("1, 22,333", @",\s*"));

            // Captured groups end up in the result
            Assert.Equal(["1", "2"], Regex.Split("1-2", "-"));
            Assert.Equal(["1", "-", "2"], Regex.Split("1-2", "(-)"));
        }

        #endregion

        #region Replace

        [Fact]
        public void Regex_Replace()
        {
            var regex = new Regex(@"(\d)-(\d+)");
            var result = regex.Replace("1-22", "$1+$2");
            Assert.Equal("1+22", result);

            result = Regex.Replace("1", @"(?<amount>\d+)", "$$ ${amount}");
            Assert.Equal("$ 1", result);
        }

        [Fact]
        public void Regex_Replace_Count()
        {
            var regex = new Regex(@"\d");
            Assert.Equal("x-x-3", regex.Replace("1-2-3", "x", 2));
        }

        [Theory]
        [InlineData("[$&]", "ab[12]cd")]     // entire match
        [InlineData(" $` ", "ab ab cd")]     // before the match
        [InlineData(" $' ", "ab cd cd")]     // after the match
        [InlineData(" $+ ", "ab 2 cd")]      // last captured group
        [InlineData(" $_ ", "ab ab12cd cd")] // entire input
        [InlineData(" $3 ", "ab $3 cd")]     // unknown group stays literal
        public void Regex_Replace_Substitutions(string replacement, string expected)
        {
            string result = Regex.Replace("ab12cd", @"(\d)(\d)", replacement);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Regex_Replace_With_Function()
        {
            const string input = "Hello World!";
            const string pattern = "Hello";

            var result = Regex.Replace(input, pattern, (Match m) => $"<b>{m.Value}</b>");
            Assert.Equal("<b>Hello</b> World!", result);
        }

        #endregion

        #region Timeout

        [Fact]
        public void Regex_Timeout()
        {
            var timeout = TimeSpan.FromMilliseconds(10);
            var rgx = new Regex("^(a+)+$", RegexOptions.None, timeout);

            var ex = Assert.Throws<RegexMatchTimeoutException>(() => rgx.Match(new string('a', 30) + "!"));

            Assert.Equal(timeout, ex.MatchTimeout);
            Assert.Equal("^(a+)+$", ex.Pattern);
        }

        #endregion

        #region GeneratedRegex

        // RegexOptions.Compiled: Increased startup time for decreased execution time

        [GeneratedRegex(@"(\d+)-(\d+)")]
        private static partial Regex DashedNumbers { get; }

        [Fact]
        public void Regex_GeneratedAtCompileTime()
        {
            Match match = DashedNumbers.Match("1-22");
            Assert.Equal("22", match.Groups[2].Value);
        }

        #endregion
    }
}
