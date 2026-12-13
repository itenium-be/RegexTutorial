using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace DotNetRegexTutorial.NetFramework
{
    public class NetFrameworkRegexTests
    {
        [Fact]
        public void Collections_Are_Not_Generic()
        {
            Assert.False(typeof(IEnumerable<Match>).IsAssignableFrom(typeof(MatchCollection)));
            Assert.False(typeof(IEnumerable<Group>).IsAssignableFrom(typeof(GroupCollection)));
        }

        [Fact]
        public void Regex_OfType_For_Linq()
        {
            IEnumerable<Match> matches = Regex.Matches("1 22 333", @"\d+").OfType<Match>();
            Assert.Equal(new[] { "1", "22", "333" }, matches.Select(m => m.Value));

            IEnumerable<Group> groups = Regex.Match("1-22", @"(\d+)-(\d+)").Groups.OfType<Group>();
            Assert.Equal(new[] { "1-22", "1", "22" }, groups.Select(g => g.Value));
        }
    }
}
