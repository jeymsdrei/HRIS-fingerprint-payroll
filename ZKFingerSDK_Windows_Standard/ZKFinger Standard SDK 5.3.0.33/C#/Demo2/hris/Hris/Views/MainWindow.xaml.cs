using System.Windows;
using Hris.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Hris.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.ServiceProvider.GetRequiredService<MainViewModel>();
    }
}