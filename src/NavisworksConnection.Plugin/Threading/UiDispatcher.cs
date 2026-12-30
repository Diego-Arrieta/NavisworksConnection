#nullable enable
using System;
using System.Windows.Threading;

namespace NavisworksConnection.Plugin.Threading
{
    /// <summary>
    /// Marshals operations onto the Navisworks UI thread. The Navisworks .NET API is
    /// single-threaded: every operation must run on the thread that owns the application.
    /// </summary>
    internal static class UiDispatcher
    {
        private static Dispatcher? _dispatcher;

        /// <summary>Captures the current (UI) dispatcher. Must be called from the UI thread.</summary>
        public static void EnsureInitialized()
        {
            if (_dispatcher == null)
            {
                _dispatcher = Dispatcher.CurrentDispatcher;
            }
        }

        /// <summary>Runs <paramref name="func"/> on the UI thread and returns its result.</summary>
        public static T Invoke<T>(Func<T> func)
        {
            Dispatcher dispatcher = _dispatcher
                ?? throw new InvalidOperationException("The NavisworksConnection UI dispatcher has not been initialized.");
            if (dispatcher.CheckAccess())
            {
                return func();
            }

            return dispatcher.Invoke(func);
        }
    }
}
