using GeneStories.Application.Models;

namespace GeneStories.Application.Tests;

public class OperationResultTests
{
    [Fact]
    public void Ok_IsSuccessful()
    {
        var result = OperationResult.Ok();

        Assert.True(result.Success);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Fail_CarriesTheErrorMessage()
    {
        var result = OperationResult.Fail("The archive could not be opened.");

        Assert.False(result.Success);
        Assert.Equal("The archive could not be opened.", result.Error);
    }
}
