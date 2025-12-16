using System.Collections.Generic;
using System.Windows;
using HjPlus.Infrastructure.Services; // A ReportDetailItem miatt

namespace HjPlus.UI.Views
{
    public partial class ReportDetailWindow : Window
    {
        public ReportDetailWindow(string title, List<ReportDetailItem> details)
        {
            InitializeComponent();
            TitleText.Text = title; // Cím beállítása
            DataContext = details;  // Adatok átadása
        }
    }
}