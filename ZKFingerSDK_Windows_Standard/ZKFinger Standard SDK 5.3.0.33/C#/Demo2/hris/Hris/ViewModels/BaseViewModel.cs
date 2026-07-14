using CommunityToolkit.Mvvm.ComponentModel;

namespace Hris.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    protected void SetStatus(string message)
    {
        StatusMessage = message;
        HasError = false;
    }

    protected void SetError(string message)
    {
        ErrorMessage = message;
        HasError = true;
    }

    protected async Task RunBusyAsync(Func<Task> action)
    {
        if (IsBusy) return;
        try
        {
            IsBusy = true;
            HasError = false;
            await action();
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] {ex}\n");
            SetError(ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}