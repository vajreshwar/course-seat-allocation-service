using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CourseWaitlist.E2E.Tests;

/// <summary>
/// End-to-end scenarios over a real network port against the running API.
/// The development settings seed learners L-1, L-2 (ineligible) and L-3. The test process overrides capacity to 2
/// and adds an eligible learner L-4, so the whole waitlist lifecycle fits in one short scenario.
/// </summary>
public sealed class ApiEndToEndTests
{
    private static readonly IReadOnlyDictionary<string, string> SmallCourse = new Dictionary<string, string>
    {
        ["Offering__Capacity"] = "2",
        ["Learners__3__Id"] = "L-4",
        ["Learners__3__Completed__0"] = "MATH-101",
    };

    /// <summary>
    /// Full lifecycle over real HTTP: enroll to capacity, waitlist, duplicates, ineligible and invalid requests,
    /// promotion on drop, repeated drop, and the snapshot.
    /// </summary>
    [Fact]
    public async Task Waitlist_lifecycle_over_real_network()
    {
        await using var api = await LiveApi.StartAsync("Development", SmallCourse);

        // Capacity is 2: the first two eligible learners get seats.
        var first = await Post(api, "L-1");
        Assert.Equal(HttpStatusCode.Created, first.Status);
        Assert.Equal("enrolled", first.Code);

        var second = await Post(api, "L-3");
        Assert.Equal(HttpStatusCode.Created, second.Status);
        Assert.Equal("enrolled", second.Code);

        // Full: the next eligible learner joins the waitlist at position 1.
        var waitlisted = await Post(api, "L-4");
        Assert.Equal(HttpStatusCode.Accepted, waitlisted.Status);
        Assert.Equal("waitlisted", waitlisted.Code);
        Assert.Equal(1, waitlisted.WaitlistPosition);

        // Repeats are rejected with a clear code and change nothing.
        var duplicateWaitlist = await Post(api, "L-4");
        Assert.Equal(HttpStatusCode.Conflict, duplicateWaitlist.Status);
        Assert.Equal("already_waitlisted", duplicateWaitlist.Code);

        var duplicateSeat = await Post(api, "L-1");
        Assert.Equal(HttpStatusCode.Conflict, duplicateSeat.Status);
        Assert.Equal("already_enrolled", duplicateSeat.Code);

        // L-2 has not completed MATH-101: rejected as ineligible, even though the course is full.
        var ineligible = await Post(api, "L-2");
        Assert.Equal(HttpStatusCode.UnprocessableContent, ineligible.Status);
        Assert.Equal("not_eligible", ineligible.Code);

        // An invalid identifier fails validation at the edge.
        var invalid = await Post(api, "bad id!");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.Status);
        Assert.Equal("validation_failed", invalid.Code);

        // Snapshot before the drop: enrolled sorted, waitlist in FIFO order.
        var before = await Snapshot(api);
        Assert.Equal(new[] { "L-1", "L-3" }, before.Enrolled);
        Assert.Equal(new[] { "L-4" }, before.Waitlist);

        // Dropping an enrolled learner frees the seat and promotes the earliest waiter.
        var drop = await Delete(api, "L-1");
        Assert.Equal(HttpStatusCode.OK, drop.Status);
        Assert.Equal("dropped", drop.Code);
        Assert.Equal("L-4", drop.PromotedLearnerId);

        // Dropping again: the registration is gone, so the second drop reports not_registered.
        var repeatDrop = await Delete(api, "L-1");
        Assert.Equal(HttpStatusCode.NotFound, repeatDrop.Status);
        Assert.Equal("not_registered", repeatDrop.Code);

        var after = await Snapshot(api);
        Assert.Equal(new[] { "L-3", "L-4" }, after.Enrolled);
        Assert.Empty(after.Waitlist);
        Assert.True(after.Version > before.Version);
    }

    /// <summary>Swagger UI is served in Development and not served in any other environment.</summary>
    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task Swagger_is_served_only_in_development(string environment, HttpStatusCode expected)
    {
        await using var api = await LiveApi.StartAsync(environment, new Dictionary<string, string>());

        using var response = await api.Http.GetAsync("/swagger/index.html");

        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task<Outcome> Post(LiveApi api, string learnerId)
    {
        using var response = await api.Http.PostAsJsonAsync("/api/v1/enrollments", new { learnerId });
        return await Outcome.From(response);
    }

    private static async Task<Outcome> Delete(LiveApi api, string learnerId)
    {
        using var response = await api.Http.DeleteAsync($"/api/v1/enrollments/{Uri.EscapeDataString(learnerId)}");
        return await Outcome.From(response);
    }

    private static async Task<SnapshotView> Snapshot(LiveApi api)
    {
        using var response = await api.Http.GetAsync("/api/v1/enrollments");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        return new SnapshotView(
            Version: root.GetProperty("version").GetInt64(),
            Enrolled: root.GetProperty("enrolled").EnumerateArray().Select(e => e.GetString()!).ToArray(),
            Waitlist: root.GetProperty("waitlist").EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    private sealed record SnapshotView(long Version, string[] Enrolled, string[] Waitlist);

    private sealed record Outcome(HttpStatusCode Status, string? Code, int? WaitlistPosition, string? PromotedLearnerId)
    {
        public static async Task<Outcome> From(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = document.RootElement;
            var code = root.TryGetProperty("code", out var c) ? c.GetString() : null;
            int? position = root.TryGetProperty("waitlistPosition", out var p) && p.ValueKind == JsonValueKind.Number
                ? p.GetInt32()
                : null;
            var promoted = root.TryGetProperty("promotedLearnerId", out var pr) ? pr.GetString() : null;
            return new Outcome(response.StatusCode, code, position, promoted);
        }
    }
}
