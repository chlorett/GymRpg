using System.Windows;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views;

public partial class RecoveryWindow : Window
{
    public RecoveryWindow(RecoveryViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
