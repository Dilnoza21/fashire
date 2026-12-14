using System.Linq.Expressions;
using Fashire.Shared.Jobs;
using Hangfire;

namespace Fashire.Host.Api.Infrastructure;

/// <summary>Hangfire-backed scheduler: jobs are persisted in PostgreSQL and retried automatically on failure.</summary>
public sealed class HangfireJobScheduler(IBackgroundJobClient client) : IJobScheduler
{
    public string Enqueue<TJob>(Expression<Func<TJob, Task>> job) where TJob : notnull => client.Enqueue(job);
}

/// <summary>Fallback when Hangfire is disabled: runs the job right away on a background task in its own DI scope.</summary>
public sealed class InlineJobScheduler(IServiceScopeFactory scopes, ILogger<InlineJobScheduler> logger) : IJobScheduler
{
    public string Enqueue<TJob>(Expression<Func<TJob, Task>> job) where TJob : notnull
    {
        var run = job.Compile();
        _ = Task.Run(async () =>
        {
            await using var scope = scopes.CreateAsyncScope();
            try { await run(scope.ServiceProvider.GetRequiredService<TJob>()); }
            catch (Exception ex) { logger.LogError(ex, "Inline job {Job} failed", typeof(TJob).Name); }
        });
        return Guid.NewGuid().ToString("N");
    }
}
