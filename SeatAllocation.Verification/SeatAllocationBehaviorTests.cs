using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CourseWaitlist.Domain.Offerings;
using CourseWaitlist.Domain.ValueObjects;

namespace SeatAllocation.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ApiTestCollection
{
    public const string Name = "API integration tests";
}

[Collection(ApiTestCollection.Name)]
public sealed class SeatAllocationBehaviorTests
{
    [Fact]
    public void Domain_enrolls_once_and_rejects_missing_prerequisites()
    {
        var offering = CreateOffering(capacity: 1, waitlistLimit: 2);
        var eligible = new HashSet<CourseCode> { CourseCode.Create("MATH-101") };

        var enrolled = offering.Enroll(LearnerId.Create("L-A"), eligible);
        var duplicate = offering.Enroll(LearnerId.Create("L-A"), eligible);
        var ineligible = offering.Enroll(LearnerId.Create("L-N"), new HashSet<CourseCode>());

        Assert.Equal(EnrollOutcomeKind.Enrolled, enrolled.Kind);
        Assert.Equal(EnrollOutcomeKind.AlreadyEnrolled, duplicate.Kind);
        Assert.Equal(EnrollOutcomeKind.NotEligible, ineligible.Kind);
        Assert.Single(offering.State.Enrolled);
        Assert.Empty(offering.State.Waitlist);
        Assert.Equal(1, offering.State.Version);
    }

    [Fact]
    public void Domain_drop_promotes_first_eligible_waiter_and_retains_skipped_waiter()
    {
        var offering = CreateOffering(capacity: 1, waitlistLimit: 3);
        var eligible = new HashSet<CourseCode> { CourseCode.Create("MATH-101") };
        offering.Enroll(LearnerId.Create("L-A"), eligible);
        offering.Enroll(LearnerId.Create("L-B"), eligible);
        offering.Enroll(LearnerId.Create("L-C"), eligible);

        var result = offering.Drop(
            LearnerId.Create("L-A"),
            learnerId => learnerId != LearnerId.Create("L-B"));

        Assert.Equal(DropOutcomeKind.Dropped, result.Kind);
        Assert.Equal(LearnerId.Create("L-C"), result.Promoted);
        Assert.Equal([LearnerId.Create("L-B")], offering.State.Waitlist);
        Assert.Contains(LearnerId.Create("L-C"), offering.State.Enrolled);
    }

    [Fact]
    public async Task Http_lifecycle_handles_enroll_duplicates_fifo_promotion_and_repeat_drop()
    {
        using var factory = new ApiTestHost();
        using var client = factory.CreateClient();

        var first = await Enroll(client, "L-A");
        var second = await Enroll(client, "L-B");
        var third = await Enroll(client, "L-C");
        var duplicate = await Enroll(client, "L-B");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal("enrolled", await ReadCode(first));
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
        Assert.Equal(1, await ReadInt(second, "waitlistPosition"));
        Assert.Equal(HttpStatusCode.Accepted, third.StatusCode);
        Assert.Equal(2, await ReadInt(third, "waitlistPosition"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("already_waitlisted", await ReadCode(duplicate));

        using var drop = await client.DeleteAsync("/api/v1/enrollments/L-A");
        Assert.Equal(HttpStatusCode.OK, drop.StatusCode);
        Assert.Equal("L-B", await ReadString(drop, "promotedLearnerId"));

        using var repeatDrop = await client.DeleteAsync("/api/v1/enrollments/L-A");
        Assert.Equal(HttpStatusCode.NotFound, repeatDrop.StatusCode);
        Assert.Equal("not_registered", await ReadCode(repeatDrop));

        using var snapshotResponse = await client.GetAsync("/api/v1/enrollments");
        using var snapshot = await JsonDocument.ParseAsync(await snapshotResponse.Content.ReadAsStreamAsync());
        var root = snapshot.RootElement;
        Assert.Equal(["L-B"], root.GetProperty("enrolled").EnumerateArray().Select(value => value.GetString()));
        Assert.Equal(["L-C"], root.GetProperty("waitlist").EnumerateArray().Select(value => value.GetString()));
    }

    [Fact]
    public async Task Http_rejects_ineligible_and_invalid_requests_without_changing_state()
    {
        using var factory = new ApiTestHost();
        using var client = factory.CreateClient();

        using var ineligible = await Enroll(client, "L-N");
        Assert.Equal((HttpStatusCode)422, ineligible.StatusCode);
        Assert.Equal("not_eligible", await ReadCode(ineligible));

        using var invalid = await Enroll(client, "bad id");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var missingDrop = await client.DeleteAsync("/api/v1/enrollments/L-UNKNOWN");
        Assert.Equal(HttpStatusCode.NotFound, missingDrop.StatusCode);
        Assert.Equal("not_registered", await ReadCode(missingDrop));

        using var snapshotResponse = await client.GetAsync("/api/v1/enrollments");
        using var snapshot = await JsonDocument.ParseAsync(await snapshotResponse.Content.ReadAsStreamAsync());
        Assert.Empty(snapshot.RootElement.GetProperty("enrolled").EnumerateArray());
        Assert.Empty(snapshot.RootElement.GetProperty("waitlist").EnumerateArray());
        Assert.Equal(0, snapshot.RootElement.GetProperty("version").GetInt64());
    }

    [Fact]
    public async Task Concurrent_enroll_requests_preserve_capacity_and_unique_registration()
    {
        using var factory = new ApiTestHost();
        using var client = factory.CreateClient();
        var requests = Enumerable.Range(0, 20)
            .Select(index => Enroll(client, $"L-{index:D2}"));

        var responses = await Task.WhenAll(requests);
        try
        {
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
            Assert.All(responses, response => Assert.True(
                response.StatusCode == HttpStatusCode.Created
                || response.StatusCode == HttpStatusCode.Accepted,
                $"Unexpected status: {(int)response.StatusCode}"));

            using var snapshotResponse = await client.GetAsync("/api/v1/enrollments");
            using var snapshot = await JsonDocument.ParseAsync(await snapshotResponse.Content.ReadAsStreamAsync());
            var root = snapshot.RootElement;
            Assert.Single(root.GetProperty("enrolled").EnumerateArray());
            Assert.Equal(19, root.GetProperty("waitlist").GetArrayLength());
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    private static CourseOffering CreateOffering(int capacity, int waitlistLimit)
    {
        var course = CourseCode.Create("MATH-201");
        Assert.True(
            Prerequisites.TryCreate(course, ["MATH-101"], out var prerequisites, out var error),
            error);
        var rules = new OfferingRules(
            course,
            Capacity.Create(capacity),
            WaitlistLimit.Create(waitlistLimit),
            prerequisites);
        return CourseOffering.Rehydrate(rules, CourseOffering.EmptyState());
    }

    private static Task<HttpResponseMessage> Enroll(HttpClient client, string learnerId) =>
        client.PostAsJsonAsync("/api/v1/enrollments", new { learnerId });

    private static async Task<string?> ReadCode(HttpResponseMessage response) =>
        await ReadString(response, "code");

    private static async Task<string?> ReadString(HttpResponseMessage response, string property)
    {
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return document.RootElement.GetProperty(property).GetString();
    }

    private static async Task<int> ReadInt(HttpResponseMessage response, string property)
    {
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return document.RootElement.GetProperty(property).GetInt32();
    }
}
