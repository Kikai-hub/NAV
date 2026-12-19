using System;
using UnityEngine;

namespace NAV.Story
{
    /// <summary>
    /// Where NAV.Story reports problems: the Unity console by default. Edit Mode tests swap in a
    /// collector (<see cref="Capture"/>) - the broken graphs they feed on purpose then don't leave
    /// red lines in the console, and the tests check the messages themselves.
    /// </summary>
    public static class StoryLog
    {
        public static Action<string> Info = Debug.Log;
        public static Action<string> Warning = Debug.LogWarning;
        public static Action<string> Error = Debug.LogError;

        /// <summary>Sends every message to the sink until the returned handle is disposed.</summary>
        public static IDisposable Capture(Action<LogType, string> sink)
        {
            Action<string> info = Info, warning = Warning, error = Error;
            Info = m => sink(LogType.Log, m);
            Warning = m => sink(LogType.Warning, m);
            Error = m => sink(LogType.Error, m);
            return new Restore(() =>
            {
                Info = info;
                Warning = warning;
                Error = error;
            });
        }

        private sealed class Restore : IDisposable
        {
            private Action _undo;

            public Restore(Action undo) => _undo = undo;

            public void Dispose()
            {
                _undo?.Invoke();
                _undo = null;
            }
        }
    }
}
