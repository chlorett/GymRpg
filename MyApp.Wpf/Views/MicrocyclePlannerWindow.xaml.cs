using System.Windows;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views;

public partial class MicrocyclePlannerWindow : Window
{
    public MicrocyclePlannerWindow(MicrocycleViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}