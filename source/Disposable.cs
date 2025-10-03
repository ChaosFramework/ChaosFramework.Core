//#define MonitorDisposables

using SysCol = System.Collections.Generic;

#if MonitorDisposables
using ChaosUtil.Debug;
#endif

namespace ChaosFramework.Core
{
    public class Disposable : System.IDisposable
    {
#if MonitorDisposables
        /// <summary> The directory to save disposable log files to. Ends with a backslash. </summary>
        public static readonly string LOG_DIRECTORY = $"{Constants.LOG_DIRECTORY}Disposable\\";

        public readonly System.DateTime creationTime;
        public readonly string creationStackTrace;

        public System.DateTime disposeTime { get; private set; }
        public string disposeStackTrace { get; private set; }

        public Disposable()
        {
            creationTime = System.DateTime.Now;
            creationStackTrace = System.Environment.StackTrace;
        }

        ~Disposable()
        {
            if (needsDispose && alive)
            {
                if (!System.IO.Directory.Exists((LOG_DIRECTORY)))
                    System.IO.Directory.CreateDirectory(LOG_DIRECTORY);

                System.Console.Beep();
                using (System.IO.StreamWriter wr = new System.IO.StreamWriter($"{LOG_DIRECTORY}{GetType().Name}.log", true))
                {
                    wr.WriteLine("Creation Time:");
                    wr.WriteLine("\t" + creationTime.ToString());
                    wr.WriteLine("\nCreation StackTrace:");
                    wr.WriteLine(creationStackTrace);
                    wr.WriteLine("\nFields:");
                    ExceptionReport.WriteFields(this, wr);
                    wr.WriteLine($"\n{new string('-', 123)}\n");
                }
            }
        }
#endif

        readonly object myDisposeLock = new object();

        protected virtual bool needsDispose => true;

        SysCol.HashSet<System.Action> onDispose;

        volatile bool _disposed = false, _disposing = false;

        public bool disposed => _disposed;
        public bool disposing => _disposing;
        public bool alive => !(disposing || disposed);

        [System.Diagnostics.Conditional("DEBUG")]
        public void AssertAlive()
        {
            if (!alive)
                throw new System.ObjectDisposedException($"Disposed {GetType().FullName} was used here.");
        }

        public void AddOnDispose(System.Action action)
        {
            AssertAlive();
            (onDispose ?? (onDispose = new SysCol.HashSet<System.Action>())).Add(action);
        }

        public void RemoveOnDispose(System.Action action)
        {
            if (alive)
                onDispose?.Remove(action);
        }

        public void Dispose()
        {
            lock (myDisposeLock)
                if (alive)
                {
                    _disposing = true;
#if MonitorDisposables
                    disposeTime = System.DateTime.Now;
                    disposeStackTrace = System.Environment.StackTrace;
#endif
                    DoDispose();
                    if (onDispose != null)
                    {
                        foreach (System.Action dispose in onDispose)
                            dispose?.Invoke();

                        onDispose.Clear();
                    }

                    _disposed = true;
                    _disposing = false;
                }
        }

        protected virtual void DoDispose() { }
    }
}
