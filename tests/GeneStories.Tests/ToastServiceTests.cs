using GeneStories.Services;

namespace GeneStories.Tests;

public class ToastServiceTests
{
    [Fact]
    public void Success_PublishesASuccessToast()
    {
        var service = new ToastService();
        ToastMessage? received = null;
        service.Shown += message => received = message;

        service.Success("Website title found", "Family history");

        var toast = Assert.IsType<ToastMessage>(received);
        Assert.Equal("Website title found", toast.Message);
        Assert.Equal("Family history", toast.Detail);
        Assert.Equal(ToastKind.Success, toast.Kind);
    }

    [Fact]
    public void Error_PublishesAnErrorToast()
    {
        var service = new ToastService();
        ToastMessage? received = null;
        service.Shown += message => received = message;

        service.Error("Could not save", "The file is locked.");

        var toast = Assert.IsType<ToastMessage>(received);
        Assert.Equal("Could not save", toast.Message);
        Assert.Equal("The file is locked.", toast.Detail);
        Assert.Equal(ToastKind.Error, toast.Kind);
    }

    [Fact]
    public void Show_DoesNothingWithoutSubscribers()
    {
        var service = new ToastService();

        var exception = Record.Exception(() => service.Show("No listeners"));

        Assert.Null(exception);
    }
}
