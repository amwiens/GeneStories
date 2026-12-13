using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GeneStories.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
}

public interface IArchivePage
{
    Task LoadAsync();
}
