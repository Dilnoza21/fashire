using System.Linq.Expressions;

namespace Fashire.Shared.Jobs;

/// <summary>
/// Background job abstraction so modules don't depend on Hangfire directly.
/// Host implements it with Hangfire (or inline execution when Hangfire is disabled, e.g. in tests).
/// </summary>
public interface IJobScheduler
{
    /// <summary>Enqueues the job after the current unit of work is committed by the caller.</summary>
    string Enqueue<TJob>(Expression<Func<TJob, Task>> job) where TJob : notnull;
}
