using Hubee.Validation.Sdk.Core.Extensions;
using Hubee.Validation.Sdk.Tests.EntitiesTest;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Hubee.Validation.Sdk.Tests.Core
{
    public class ConcurrencyValidationTests
    {
        private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);

        // Under load the thread pool may have no free thread for a long time.
        // Validation must finish on the calling thread instead of waiting for one.
        [Fact]
        public async Task TestValidationFinishesWhenNoOtherThreadIsFree()
        {
            var scheduler = new NoFreeThreadScheduler();

            var validation = Task.Factory.StartNew(
                () => new EntityCnpjTest("11111111111111").ValidateSchema(),
                CancellationToken.None,
                TaskCreationOptions.None,
                scheduler);

            Assert.True(await FinishesWithin(validation, MaxWait), "validation waited for another thread");
            Assert.True((await validation).ValidationResult.IsInvalid());
        }

        // One validation must not wait for another one that is still running.
        [Fact]
        public async Task TestSlowValidationDoesNotBlockOtherValidations()
        {
            using var reading = new ManualResetEventSlim(false);
            using var release = new ManualResetEventSlim(false);
            var slowEntity = new EntitySlowTest("name", reading, release);

            var slowValidation = Task.Run(() => slowEntity.ValidateSchema());
            try
            {
                Assert.True(reading.Wait(MaxWait), "slow validation did not start");

                var otherValidation = Task.Run(() => new EntityCnpjTest("11111111111111").ValidateSchema());

                Assert.True(await FinishesWithin(otherValidation, MaxWait), "validation waited for another validation");
                Assert.True((await otherValidation).ValidationResult.IsInvalid());
            }
            finally
            {
                release.Set();
            }

            Assert.True(await FinishesWithin(slowValidation, MaxWait), "slow validation did not finish");
        }

        private static async Task<bool> FinishesWithin(Task task, TimeSpan timeout)
        {
            return await Task.WhenAny(task, Task.Delay(timeout)) == task;
        }

        // Runs the first task it receives on its own thread and never runs any other,
        // like a thread pool with every thread busy.
        private sealed class NoFreeThreadScheduler : TaskScheduler
        {
            private readonly List<Task> _waiting = new List<Task>();
            private int _firstTaskQueued;

            protected override void QueueTask(Task task)
            {
                if (Interlocked.Exchange(ref _firstTaskQueued, 1) == 0)
                {
                    new Thread(() => TryExecuteTask(task)) { IsBackground = true }.Start();
                    return;
                }

                lock (_waiting)
                {
                    _waiting.Add(task);
                }
            }

            protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;

            protected override IEnumerable<Task> GetScheduledTasks()
            {
                lock (_waiting)
                {
                    return _waiting.ToArray();
                }
            }
        }
    }
}
