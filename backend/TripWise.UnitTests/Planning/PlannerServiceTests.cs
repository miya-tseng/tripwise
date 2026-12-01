using System.Text.Json;
using NSubstitute;
using TripWise.Application.Currencies;
using TripWise.Application.Dtos;
using TripWise.Application.Places;
using TripWise.Application.Planning;
using TripWise.Application.Services;
using TripWise.Domain;

namespace TripWise.UnitTests.Planning;

public class PlannerServiceTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static readonly Place Kyoto = new(
        "kyoto-id", "Kyoto", "Japan", 35.01, 135.77, "https://maps.google.com/?cid=2");

    private static readonly DateOnly FirstDay = new(2026, 12, 01);

    private static readonly ExchangeRates Rates = new(
        new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        new Dictionary<string, decimal> { ["JPY"] = 4.8m });

    private static readonly Place SensoJi = new(
        "senso-ji-id", "Senso-ji", "Asakusa, Tokyo", 35.7148, 139.7967, "https://maps.google.com/?cid=1");

    private ITripRepository _repository = null!;
    private IPlaceSearch _placeSearch = null!;
    private IPlannerModel _model = null!;
    private IPlannerPageContext _pageContext = null!;
    private PlannerService _sut = null!;
    private Trip _trip = null!;
    private Activity _breakfast = null!;
    private List<PlannerPrompt> _prompts = null!;

    private static PlannerToolCall Call(string name, object arguments, string id = "call-1") =>
        new(id, name, JsonSerializer.SerializeToElement(arguments)
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value));

    private static PlannerToolCall AddSensoJi(string start = "10:00", string end = "11:30") =>
        Call(PlannerTools.AddActivity, new
        {
            place = "Senso-ji",
            date = "2026-12-01",
            start_time = start,
            end_time = end,
            category = "Sightseeing",
            cost = 0,
        });

    private void ModelReplies(params PlannerModelTurn[] turns)
    {
        var queue = new Queue<PlannerModelTurn>(turns);
        _model.NextAsync(Arg.Any<PlannerPrompt>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _prompts.Add(call.Arg<PlannerPrompt>());
                return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
            });
    }

    private static PlanRequestDto Ask(string message, List<PlanChangeDto>? changes = null) => new()
    {
        Message = message,
        Changes = changes ?? [],
    };

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<ITripRepository>();
        var exchangeRates = Substitute.For<IExchangeRateProvider>();
        exchangeRates.GetLatestAsync(Arg.Any<CancellationToken>()).Returns(Rates);
        _placeSearch = Substitute.For<IPlaceSearch>();
        _placeSearch.FindAsync("Senso-ji", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(SensoJi);
        _placeSearch.GetDetailsAsync(SensoJi.PlaceId, Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(SensoJi);
        _placeSearch.GetDetailsAsync(Kyoto.PlaceId, Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(Kyoto);
        _placeSearch.AutocompleteAsync("Kyoto", null, null, PlaceSearchKind.Destination, Arg.Any<CancellationToken>())
            .Returns([new PlaceSuggestion(Kyoto.PlaceId, "Kyoto", "Japan")]);
        _model = Substitute.For<IPlannerModel>();
        _pageContext = Substitute.For<IPlannerPageContext>();
        _pageContext.DescribeAsync(Arg.Any<PlannerPage>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(call => $"PAGE {call.Arg<PlannerPage>()}");
        _prompts = [];

        _sut = new PlannerService(
            _repository,
            exchangeRates,
            _model,
            new PlannerTools(_placeSearch),
            new PlaceResolver(_placeSearch),
            _pageContext,
            new PlannerBudget(new PlannerLimits { DailyModelCalls = 1000 }, TimeProvider.System),
            new FixedClock(new DateTimeOffset(2026, 11, 27, 9, 0, 0, TimeSpan.Zero)));

        _trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(1));
        _breakfast = _trip.AddActivity("Breakfast", FirstDay, new TimeSlot(new TimeOnly(8, 0), new TimeOnly(9, 0)));
        _repository.GetByIdAsync(_trip.Id, Arg.Any<CancellationToken>()).Returns(_trip);
    }

    [Test]
    public async Task PlanAsync_RunsTheToolsAndReturnsTheProposalWithTheReply()
    {
        ModelReplies(PlannerModelTurn.Call(AddSensoJi()), PlannerModelTurn.Reply("Added a temple visit."));

        var reply = await _sut.PlanAsync(_trip.Id, Ask("A temple in the morning"));

        Assert.That(reply.Message, Is.EqualTo("Added a temple visit."));
        var change = reply.Changes.Single();
        Assert.That(change.Name, Is.EqualTo("Senso-ji"));
        Assert.That(change.Place!.PlaceId, Is.EqualTo("senso-ji-id"));
        Assert.That(change.Category, Is.EqualTo(ActivityCategory.Sightseeing));
    }

    [Test]
    public async Task PlanAsync_NeverSavesTheTrip()
    {
        ModelReplies(
            PlannerModelTurn.Call(AddSensoJi(), Call(PlannerTools.RemoveActivity, new { @ref = _breakfast.Id.ToString() }, "call-2")),
            PlannerModelTurn.Reply("Done."));

        await _sut.PlanAsync(_trip.Id, Ask("Plan my morning"));

        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        Assert.That(_trip.Activities.Select(activity => activity.Name), Is.EqualTo(new[] { "Breakfast" }));
    }

    [Test]
    public async Task PlanAsync_SendsToolErrorsBackToTheModel()
    {
        ModelReplies(
            PlannerModelTurn.Call(AddSensoJi("08:30", "10:00")),
            PlannerModelTurn.Call(AddSensoJi("09:00", "10:30")),
            PlannerModelTurn.Reply("Moved it after breakfast."));

        var reply = await _sut.PlanAsync(_trip.Id, Ask("Temple at 8:30"));

        var firstResult = ((ToolResults)_prompts[1].Messages[^1]).Results.Single();
        Assert.That(firstResult.Succeeded, Is.False);
        Assert.That(firstResult.Message, Does.Contain("Breakfast"));
        Assert.That(reply.Changes.Single().StartTime, Is.EqualTo(new TimeOnly(9, 0)));
    }

    [Test]
    public async Task PlanAsync_GivesTheModelTheTripTheHistoryAndTheTools()
    {
        ModelReplies(PlannerModelTurn.Reply("Hi"));
        var request = Ask("And dinner?");
        request.History =
        [
            new PlannerMessageDto { Role = PlannerRole.User, Text = "Plan lunch" },
            new PlannerMessageDto { Role = PlannerRole.Assistant, Text = "Sure" },
        ];

        await _sut.PlanAsync(_trip.Id, request);

        var prompt = _prompts.Single();
        Assert.That(prompt.Instructions, Does.Contain("2026-12-01 to 2026-12-02"));
        Assert.That(prompt.Instructions, Does.Contain($"{_breakfast.Id} | 08:00-09:00 | Breakfast"));
        Assert.That(prompt.Messages, Is.EqualTo(new PlannerMessage[]
        {
            new UserMessage("Plan lunch"),
            new ModelMessage("Sure"),
            new UserMessage("And dinner?"),
        }));
        Assert.That(prompt.Tools.Select(tool => tool.Name), Is.EquivalentTo(new[] { "add_activity", "move_activity", "remove_activity" }));
        Assert.That(prompt.Instructions, Does.Contain("Today is 2026-11-27"));
        Assert.That(prompt.Instructions, Does.Contain("The traveller is writing in English"));
        Assert.That(prompt.Instructions, Does.Contain("Traditional Chinese"));
    }

    [Test]
    public async Task PlanAsync_KeepsEarlierProposals()
    {
        ModelReplies(PlannerModelTurn.Call(AddSensoJi()), PlannerModelTurn.Reply("Added."));
        var first = await _sut.PlanAsync(_trip.Id, Ask("Temple"));
        _prompts.Clear();
        ModelReplies(PlannerModelTurn.Reply("Anything else?"));

        var second = await _sut.PlanAsync(_trip.Id, Ask("Thanks", first.Changes));

        Assert.That(second.Changes.Single().Ref, Is.EqualTo("new-1"));
        Assert.That(_prompts.Single().Instructions, Does.Contain("new-1 | 10:00-11:30 | Senso-ji*"));
    }

    [Test]
    public async Task PlanAsync_StopsAfterTooManyModelCalls()
    {
        ModelReplies(PlannerModelTurn.Call(Call(PlannerTools.RemoveActivity, new { @ref = "new-1" })));

        var reply = await _sut.PlanAsync(_trip.Id, Ask("Loop"));

        await _model.Received(PlannerService.MaxModelCalls).NextAsync(Arg.Any<PlannerPrompt>(), Arg.Any<CancellationToken>());
        Assert.That(reply.Message, Does.Contain("draft"));
    }

    [TestCase("Plan day 1", "zh-TW", "English")]
    [TestCase("把淺草寺加到第 1 天", "en", "Traditional Chinese")]
    [TestCase("2027-03-01", "zh-TW", "Traditional Chinese")]
    [TestCase("2027-03-01", "en", "English")]
    [TestCase("2027-03-01", null, "English")]
    public async Task PlanAsync_UsesTheLanguageOfTheMessage(string message, string? locale, string language)
    {
        ModelReplies(PlannerModelTurn.Reply("OK"));
        var request = Ask(message);
        request.Locale = locale;

        await _sut.PlanAsync(_trip.Id, request);

        Assert.That(_prompts.Single().Instructions, Does.Contain($"The traveller is writing in {language}"));
    }

    [Test]
    public async Task PlanAsync_TellsTheModelWhichPageTheTravellerIsOn()
    {
        ModelReplies(PlannerModelTurn.Reply("It shows the spend per day."));
        var request = Ask("What does this chart mean?");
        request.Page = PlannerPage.Overview;

        var reply = await _sut.PlanAsync(_trip.Id, request);

        await _pageContext.Received(1).DescribeAsync(PlannerPage.Overview, _trip.Id, Arg.Any<CancellationToken>());
        Assert.That(_prompts.Single().Instructions, Does.EndWith("PAGE Overview"));
        Assert.That(_prompts.Single().Page, Is.EqualTo(PlannerPage.Overview));
        Assert.That(reply.Message, Is.EqualTo("It shows the spend per day."));
        Assert.That(reply.Changes, Is.Empty);
    }

    [Test]
    public async Task PlanAsync_DefaultsToTheItineraryPage()
    {
        ModelReplies(PlannerModelTurn.Reply("Hi"));

        await _sut.PlanAsync(_trip.Id, Ask("Hi"));

        await _pageContext.Received(1).DescribeAsync(PlannerPage.Itinerary, _trip.Id, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task PlanNewTripAsync_DescribesTheTripsPage()
    {
        ModelReplies(PlannerModelTurn.Reply("You have one trip."));
        var request = Ask("How many trips do I have?");
        request.Page = PlannerPage.Trips;

        await _sut.PlanNewTripAsync(request);

        await _pageContext.Received(1).DescribeAsync(PlannerPage.Trips, null, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task PlanAsync_StopsInTheTravellersLanguage()
    {
        ModelReplies(PlannerModelTurn.Call(Call(PlannerTools.RemoveActivity, new { @ref = "new-1" })));

        var reply = await _sut.PlanAsync(_trip.Id, Ask("一直重複"));

        Assert.That(reply.Message, Does.Contain("草稿"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void PlanAsync_RequiresAMessage(string message)
    {
        Assert.ThrowsAsync<DomainException>(() => _sut.PlanAsync(_trip.Id, Ask(message)));
    }

    [Test]
    public void PlanAsync_RejectsAVeryLongMessage()
    {
        Assert.ThrowsAsync<DomainException>(() =>
            _sut.PlanAsync(_trip.Id, Ask(new string('a', PlannerService.MaxMessageLength + 1))));
    }

    [Test]
    public void PlanAsync_UnknownTrip_Throws()
    {
        Assert.ThrowsAsync<TripNotFoundException>(() => _sut.PlanAsync(Guid.NewGuid(), Ask("Hi")));
    }

    [Test]
    public async Task ApplyAsync_AppliesEveryChangeAndSavesOnce()
    {
        ModelReplies(
            PlannerModelTurn.Call(
                AddSensoJi(),
                Call(PlannerTools.MoveActivity, new { @ref = _breakfast.Id.ToString(), date = "2026-12-02", start_time = "08:30" }, "call-2")),
            PlannerModelTurn.Reply("Done."));
        var proposal = await _sut.PlanAsync(_trip.Id, Ask("Plan"));

        await _sut.ApplyAsync(_trip.Id, new ApplyPlanDto { Changes = proposal.Changes });

        await _repository.Received(1).UpdateAsync(_trip, Arg.Any<CancellationToken>());
        var sensoJi = _trip.Activities.Single(activity => activity.Name == "Senso-ji");
        Assert.That(sensoJi.Place, Is.EqualTo(SensoJi));
        Assert.That(sensoJi.Details.Category, Is.EqualTo(ActivityCategory.Sightseeing));
        Assert.That(_breakfast.Date, Is.EqualTo(FirstDay.AddDays(1)));
        Assert.That(_breakfast.TimeSlot.Start, Is.EqualTo(new TimeOnly(8, 30)));
    }

    [Test]
    public async Task ApplyAsync_RemovesActivities()
    {
        await _sut.ApplyAsync(_trip.Id, new ApplyPlanDto
        {
            Changes = [new PlanChangeDto { Kind = PlanChangeKind.Remove, Ref = _breakfast.Id.ToString(), Name = "Breakfast" }],
        });

        Assert.That(_trip.Activities, Is.Empty);
    }

    [Test]
    public async Task ApplyAsync_WithAChangeThatBreaksTheRules_SavesNothing()
    {
        var overlapping = new PlanChangeDto
        {
            Kind = PlanChangeKind.Add,
            Ref = "new-1",
            Name = "Coffee",
            Date = FirstDay,
            StartTime = new TimeOnly(8, 30),
            EndTime = new TimeOnly(9, 30),
        };

        Assert.ThrowsAsync<ActivityOverlapException>(() =>
            _sut.ApplyAsync(_trip.Id, new ApplyPlanDto { Changes = [overlapping] }));
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Test]
    public void ApplyAsync_RequiresChanges()
    {
        Assert.ThrowsAsync<DomainException>(() => _sut.ApplyAsync(_trip.Id, new ApplyPlanDto()));
    }

    [Test]
    public void ApplyAsync_RejectsARefThatIsNotAnActivityId()
    {
        Assert.ThrowsAsync<DomainException>(() => _sut.ApplyAsync(_trip.Id, new ApplyPlanDto
        {
            Changes = [new PlanChangeDto { Kind = PlanChangeKind.Remove, Ref = "new-1" }],
        }));
    }

    private static PlannerToolCall CreateKyoto(string start = "2026-12-10", string end = "2026-12-12") =>
        Call(PlannerTools.CreateTrip, new { destination = "Kyoto", start_date = start, end_date = end });

    private static PlannerToolCall AddInKyoto(string date = "2026-12-10") =>
        Call(PlannerTools.AddActivity, new
        {
            title = "抹茶體驗",
            date,
            start_time = "10:00",
            end_time = "11:00",
            category = "Experience",
            cost = 3000,
            currency = "JPY",
        }, "call-2");

    [Test]
    public async Task PlanNewTripAsync_ProposesTheTripAndItsActivities()
    {
        ModelReplies(PlannerModelTurn.Call(CreateKyoto(), AddInKyoto()), PlannerModelTurn.Reply("幫你排好京都三天了。"));

        var reply = await _sut.PlanNewTripAsync(Ask("12 月去京都三天"));

        Assert.That(reply.Message, Is.EqualTo("幫你排好京都三天了。"));
        Assert.That(reply.Trip!.Name, Is.EqualTo("Kyoto"));
        Assert.That(reply.Trip.Destination!.PlaceId, Is.EqualTo("kyoto-id"));
        Assert.That(reply.Trip.StartDate, Is.EqualTo(new DateOnly(2026, 12, 10)));
        Assert.That(reply.Trip.EndDate, Is.EqualTo(new DateOnly(2026, 12, 12)));
        Assert.That(reply.Changes.Single().Name, Is.EqualTo("抹茶體驗"));
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Test]
    public async Task PlanNewTripAsync_DestinationNotOnTheMap_ProposesTheTripWithoutALocation()
    {
        _placeSearch.AutocompleteAsync("羅馬", null, null, PlaceSearchKind.Destination, Arg.Any<CancellationToken>())
            .Returns([]);
        ModelReplies(
            PlannerModelTurn.Call(Call(PlannerTools.CreateTrip, new { destination = "羅馬", start_date = "2027-04-10", end_date = "2027-04-14", name = "羅馬五日遊" })),
            PlannerModelTurn.Reply("排好了。"));

        var reply = await _sut.PlanNewTripAsync(Ask("4 月 10 日去羅馬玩 5 天"));

        var toolResult = _prompts[1].Messages.OfType<ToolResults>().Single().Results.Single();
        Assert.That(reply.Trip!.Name, Is.EqualTo("羅馬五日遊"));
        Assert.That(reply.Trip.Destination, Is.Null);
        Assert.That(reply.Trip.StartDate, Is.EqualTo(new DateOnly(2027, 4, 10)));
        Assert.That(toolResult.Succeeded, Is.True);
        Assert.That(toolResult.Message, Does.Contain("not found on the map"));
    }

    [Test]
    public async Task PlanAsync_PlaceNotOnTheMap_AddsTheActivityByName()
    {
        ModelReplies(
            PlannerModelTurn.Call(Call(PlannerTools.AddActivity, new
            {
                place = "Colosseum, Rome, Italy",
                date = "2026-12-01",
                start_time = "10:00",
                end_time = "12:00",
                category = "Sightseeing",
            })),
            PlannerModelTurn.Reply("Added."));

        var reply = await _sut.PlanAsync(_trip.Id, Ask("Add the Colosseum"));

        var change = reply.Changes.Single();
        var toolResult = _prompts[1].Messages.OfType<ToolResults>().Single().Results.Single();
        Assert.That(change.Name, Is.EqualTo("Colosseum"));
        Assert.That(change.Place, Is.Null);
        Assert.That(toolResult.Message, Does.Contain("without a map location"));
    }

    [Test]
    public async Task PlanNewTripAsync_WithoutATrip_OffersCreateTripAndSaysThereIsNoTrip()
    {
        ModelReplies(PlannerModelTurn.Reply("想去哪裡？"));

        await _sut.PlanNewTripAsync(Ask("想出去玩"));

        var prompt = _prompts.Single();
        Assert.That(prompt.Snapshot, Is.Null);
        Assert.That(prompt.Instructions, Does.Contain("There is no trip yet."));
        Assert.That(prompt.Tools.Select(tool => tool.Name), Does.Contain("create_trip"));
    }

    [Test]
    public async Task PlanNewTripAsync_AddingBeforeTheTripExists_IsAnError()
    {
        ModelReplies(PlannerModelTurn.Call(AddInKyoto()), PlannerModelTurn.Reply("先建立行程。"));

        await _sut.PlanNewTripAsync(Ask("加抹茶"));

        var result = ((ToolResults)_prompts[1].Messages[^1]).Results.Single();
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Message, Does.Contain("create_trip"));
    }

    [Test]
    public async Task PlanNewTripAsync_KeepsTheProposedTripInFollowUps()
    {
        ModelReplies(PlannerModelTurn.Call(CreateKyoto(), AddInKyoto()), PlannerModelTurn.Reply("好了。"));
        var first = await _sut.PlanNewTripAsync(Ask("京都"));
        _prompts.Clear();
        ModelReplies(PlannerModelTurn.Reply("還要什麼？"));

        var request = Ask("謝謝", first.Changes);
        request.Trip = first.Trip;
        var second = await _sut.PlanNewTripAsync(request);

        Assert.That(second.Trip!.Name, Is.EqualTo("Kyoto"));
        Assert.That(second.Changes, Has.Count.EqualTo(1));
        Assert.That(_prompts.Single().Instructions, Does.Contain("new-1 | 10:00-11:00 | 抹茶體驗*"));
    }

    [Test]
    public async Task PlanNewTripAsync_NewDatesThatDropAnActivity_AreRejected()
    {
        ModelReplies(
            PlannerModelTurn.Call(CreateKyoto(), AddInKyoto("2026-12-12")),
            PlannerModelTurn.Call(CreateKyoto("2026-12-10", "2026-12-11")),
            PlannerModelTurn.Reply("日期不能縮短。"));

        var reply = await _sut.PlanNewTripAsync(Ask("京都"));

        var result = ((ToolResults)_prompts[2].Messages[^1]).Results.Single();
        Assert.That(result.Succeeded, Is.False);
        Assert.That(reply.Trip!.EndDate, Is.EqualTo(new DateOnly(2026, 12, 12)));
    }

    [Test]
    public async Task PlanAsync_ForAnExistingTrip_CannotCreateATrip()
    {
        ModelReplies(PlannerModelTurn.Call(CreateKyoto()), PlannerModelTurn.Reply("不行。"));

        var reply = await _sut.PlanAsync(_trip.Id, Ask("改去京都"));

        Assert.That(_prompts[0].Tools.Select(tool => tool.Name), Does.Not.Contain("create_trip"));
        Assert.That(((ToolResults)_prompts[1].Messages[^1]).Results.Single().Succeeded, Is.False);
        Assert.That(reply.Trip, Is.Null);
    }

    [Test]
    public void PlanNewTripAsync_ChangesWithoutATrip_AreRejected()
    {
        Assert.ThrowsAsync<DomainException>(() => _sut.PlanNewTripAsync(Ask("Hi",
        [
            new PlanChangeDto { Kind = PlanChangeKind.Add, Ref = "new-1", Name = "Tea", Date = FirstDay, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(11, 0) },
        ])));
    }

    [Test]
    public async Task ApplyNewTripAsync_CreatesTheTripWithItsActivitiesInOneSave()
    {
        ModelReplies(PlannerModelTurn.Call(CreateKyoto(), AddInKyoto()), PlannerModelTurn.Reply("好了。"));
        var proposal = await _sut.PlanNewTripAsync(Ask("京都"));
        Trip? saved = null;
        await _repository.AddAsync(Arg.Do<Trip>(trip => saved = trip), Arg.Any<CancellationToken>());

        var created = await _sut.ApplyNewTripAsync(new ApplyNewTripPlanDto { Trip = proposal.Trip, Changes = proposal.Changes });

        await _repository.Received(1).AddAsync(Arg.Any<Trip>(), Arg.Any<CancellationToken>());
        Assert.That(created.Name, Is.EqualTo("Kyoto"));
        Assert.That(saved!.Destination, Is.EqualTo(Kyoto));
        var activity = saved.Activities.Single();
        Assert.That(activity.Name, Is.EqualTo("抹茶體驗"));
        Assert.That(activity.Cost, Is.EqualTo(new Money(3000, "JPY")));
        Assert.That(activity.Details.Category, Is.EqualTo(ActivityCategory.Experience));
    }

    [Test]
    public void ApplyNewTripAsync_WithInvalidDates_SavesNothing()
    {
        var plan = new ApplyNewTripPlanDto
        {
            Trip = new PlanTripDto { Name = "Kyoto", StartDate = new DateOnly(2026, 12, 10), EndDate = new DateOnly(2026, 12, 1) },
        };

        Assert.ThrowsAsync<DomainException>(() => _sut.ApplyNewTripAsync(plan));
        Assert.That(_repository.ReceivedCalls(), Is.Empty);
    }
}
