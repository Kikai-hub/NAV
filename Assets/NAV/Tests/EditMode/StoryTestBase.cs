using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NAV.Story.Tests
{
    /// <summary>
    /// Catches what NAV.Story reports during a test (StoryLog.Capture) instead of the console:
    /// tests that feed broken data on purpose declare the message with <see cref="Expect"/>, and it
    /// is checked when the test ends; an unexpected warning or error fails the test.
    /// </summary>
    public abstract class StoryTestBase
    {
        private readonly List<(LogType Type, string Message)> _logged = new();
        private readonly List<(LogType Type, string Fragment)> _expected = new();
        private IDisposable _capture;

        [SetUp]
        public void CaptureStoryLog()
        {
            _logged.Clear();
            _expected.Clear();
            _capture = StoryLog.Capture((type, message) => _logged.Add((type, message)));
        }

        [TearDown]
        public void CheckStoryLog()
        {
            _capture?.Dispose();
            _capture = null;
            foreach (var expected in _expected)
            {
                int index = _logged.FindIndex(l => l.Type == expected.Type && l.Message.Contains(expected.Fragment));
                Assert.IsTrue(index >= 0, $"Expected a {expected.Type} containing \"{expected.Fragment}\". Logged:\n{string.Join("\n", _logged)}");
                _logged.RemoveAt(index);
            }

            var unexpected = _logged.FindAll(l => l.Type != LogType.Log);
            Assert.IsEmpty(unexpected, "Unexpected story messages:\n" + string.Join("\n", unexpected));
        }

        protected void Expect(LogType type, string fragment) => _expected.Add((type, fragment));
    }
}
