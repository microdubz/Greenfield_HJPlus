using System.Windows;
using System.Windows.Controls;
using HjPlus.UI.ViewModels;

namespace HjPlus.UI.Views
{
    public partial class InvoiceManagerView : UserControl
    {
        public InvoiceManagerView()
        {
            InitializeComponent();
        }

        private void UserControl_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

                // Átadjuk a ViewModelnek
                if (DataContext is InvoiceManagerViewModel vm)
                {
                    vm.FileDroppedCommand.Execute(files);
                }
            }
        }
    }
}