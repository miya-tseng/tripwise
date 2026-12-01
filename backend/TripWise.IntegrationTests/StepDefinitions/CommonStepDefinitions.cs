using System.Net;
using System.Text.Json;
using Reqnroll;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public class CommonStepDefinitions(ApiResponse response)
{
    [Then("the response status is {int}")]
    public void ThenTheResponseStatusIs(int statusCode)
    {
        Assert.That(response.Message.StatusCode, Is.EqualTo((HttpStatusCode)statusCode));
    }

    [Then("the error detail is {string}")]
    public async Task ThenTheErrorDetailIs(string detail)
    {
        var body = await response.Message.Content.ReadAsStringAsync();

        Assert.That(body, Does.Contain(detail));
    }

    [Then("the error code is {string}")]
    public async Task ThenTheErrorCodeIs(string code)
    {
        var problem = await ReadProblemAsync();

        Assert.That(problem.GetProperty("code").GetString(), Is.EqualTo(code));
    }

    [Then("the error argument {string} is {string}")]
    public async Task ThenTheErrorArgumentIs(string name, string value)
    {
        var problem = await ReadProblemAsync();
        var argument = problem.GetProperty("arguments").GetProperty(name);

        Assert.That(argument.ToString(), Is.EqualTo(value));
    }

    private async Task<JsonElement> ReadProblemAsync()
    {
        var body = await response.Message.Content.ReadAsStringAsync();

        return JsonDocument.Parse(body).RootElement;
    }
}
