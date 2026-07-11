using ChaosUtil.Debug;
using System;
using System.Threading;
using System.Threading.Tasks;
using SysCol = System.Collections.Generic;

namespace ChaosFramework.Core
{
    public class Dispatcher
    {
        public class DispatchedTask
        {
            public readonly Dispatcher dispatcher;
            public readonly Task task;

            public DispatchedTask(Dispatcher dispatcher, Task task)
            {
                this.dispatcher = dispatcher;
                this.task = task;
            }
        }

        [ThreadStatic]
        static Dispatcher threadDispatcher;

        public static Dispatcher dispatcher
            => threadDispatcher ?? (threadDispatcher = new Dispatcher());

        readonly SysCol.Queue<DispatchedTask> actionsToDispatch = new SysCol.Queue<DispatchedTask>();
        public readonly Thread createdFrom;

        protected Dispatcher()
        {
            createdFrom = Thread.CurrentThread;
        }

        public void ExecuteDispatchers(int timeoutInMS = int.MaxValue)
        {
            MeasurementLog.StartMeasure(
                nameof(ExecuteDispatchers),
                new MeasurementLog.CustomAttribute(nameof(timeoutInMS), timeoutInMS.ToString())
                );

            System.Diagnostics.Stopwatch tm = new System.Diagnostics.Stopwatch();
            int executed = 0;
            tm.Start();
            while (tm.ElapsedMilliseconds < timeoutInMS)
                if (ExecuteOne())
                    executed++;
                else
                    break;
            tm.Stop();

            MeasurementLog.EndMeasure(_ => new[] { new MeasurementLog.CustomAttribute(nameof(executed), executed.ToString()) });
        }

        bool ExecuteOne()
        {
            DispatchedTask t;
            lock (actionsToDispatch)
            {
                if (actionsToDispatch.Count == 0)
                    return false;

                t = actionsToDispatch.Dequeue();
            }

            t.task.RunSynchronously();
            if (t != null && t.task.Exception != null)
                throw t.task.Exception;

            return true;
        }

        public virtual void RunAndAwait(Action action)
            => WaitFor(Dispatch(action));

        public virtual DispatchedTask Dispatch(Action action)
        {
            DispatchedTask t = new DispatchedTask(this, new Task(action));
            lock (actionsToDispatch)
                actionsToDispatch.Enqueue(t);

            return t;
        }

        public static void WaitFor(DispatchedTask t)
        {
            if (t.dispatcher.createdFrom == Thread.CurrentThread)
                while (!t.task.IsCompleted)
                    t.dispatcher.ExecuteOne();
            else
                t.task.Wait();
        }
    }
}
