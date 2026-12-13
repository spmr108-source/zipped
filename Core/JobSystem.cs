using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace zipped
{
    /// <summary>
    /// Система фоновых задач и безопасной синхронизации с главным потоком (OpenGL / Raylib).
    /// Позволяет выполнять тяжелые вычисления в фоне, а загрузку буферов/текстур передавать в основной поток.
    /// </summary>
    public static class JobSystem
    {
        private static readonly ConcurrentQueue<Action> _jobQueue = new ConcurrentQueue<Action>();
        private static readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private static readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private static Task _workerTask;

        /// <summary>Запускает фоновый рабочий поток для разбора очереди задач _jobQueue.</summary>
        public static void Start()
        {
            _workerTask = Task.Run(() =>
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    if (_jobQueue.TryDequeue(out var job)) { try { job(); } catch { } }
                    else Thread.Sleep(1);
                }
            });
        }

        /// <summary>Останавливает фоновый поток и дожидается его завершения при закрытии игры.</summary>
        public static void Stop() { _cts.Cancel(); _workerTask?.Wait(); }

        /// <summary>Ставит задачу в очередь на выполнение в фоновом потоке.</summary>
        public static void Enqueue(Action job) => _jobQueue.Enqueue(job);

        /// <summary>
        /// Выполняет тяжелую функцию work в фоновом потоке, а её результат передает в коллбэк onComplete,
        /// который гарантированно выполнится в основном потоке (безопасно для вызовов GPU/OpenGL).
        /// </summary>
        public static void RunAsync<T>(Func<T> work, Action<T> onComplete)
        {
            Enqueue(() =>
            {
                T result = work();
                _mainThreadQueue.Enqueue(() => onComplete(result));
            });
        }

        /// <summary>
        /// Выполняет все накопившиеся коллбэки в основном потоке. Вызывается в начале каждого кадра в Program.cs.
        /// </summary>
        public static void ProcessMainThread()
        {
            while (_mainThreadQueue.TryDequeue(out var action)) action();
        }
    }
}
