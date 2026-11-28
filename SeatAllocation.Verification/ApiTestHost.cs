using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SeatAllocation.Tests;

internal sealed class ApiTestHost : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Offering:CourseCode", "MATH-201");
        builder.UseSetting("Offering:Capacity", "1");
        builder.UseSetting("Offering:MaxWaitlistSize", "25");
        builder.UseSetting("Offering:Prerequisites:0", "MATH-101");
        builder.UseSetting("Concurrency:MaxConflictRetries", "3");
        builder.UseSetting("Concurrency:ConflictBackoffBaseMs", "0");
        builder.UseSetting("Concurrency:ConflictBackoffCapMs", "0");
        builder.UseSetting("Api:RequestTimeoutSeconds", "10");
        builder.UseSetting("Learners:0:Id", "L-A");
        builder.UseSetting("Learners:0:Completed:0", "MATH-101");
        builder.UseSetting("Learners:1:Id", "L-B");
        builder.UseSetting("Learners:1:Completed:0", "MATH-101");
        builder.UseSetting("Learners:2:Id", "L-C");
        builder.UseSetting("Learners:2:Completed:0", "MATH-101");
        builder.UseSetting("Learners:3:Id", "L-N");
        for (var index = 0; index < 20; index++)
        {
            var seedIndex = index + 4;
            builder.UseSetting($"Learners:{seedIndex}:Id", $"L-{index:D2}");
            builder.UseSetting($"Learners:{seedIndex}:Completed:0", "MATH-101");
        }
    }
}
