using System.Windows;
using HjPlus.UI.ViewModels;

namespace HjPlus.UI.Views  // <--- ITT A VÁLTOZÁS
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}