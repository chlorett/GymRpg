using System.Windows;
using MyApp.Wpf.ViewModels;

namespace MyApp.Wpf.Views;

public partial class HeadToHeadComparisonWindow : Window
{
    public HeadToHeadComparisonWindow(HeadToHeadComparisonViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
