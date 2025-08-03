using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jobber.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public class ApplicantCleanupService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly TimeSpan _interval = TimeSpan.FromHours(1); 

    public ApplicantCleanupService(IServiceProvider services)
    {
        _services = services;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using (var scope = _services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var threshold = DateTime.Now.AddDays(-30);

                var outdatedApps = db.JobApplications
                    .Where(app => app.SubmittedAt < threshold)
                    .ToList();

                if (outdatedApps.Any())
                {
                    db.JobApplications.RemoveRange(outdatedApps);
                    await db.SaveChangesAsync();
                }
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}