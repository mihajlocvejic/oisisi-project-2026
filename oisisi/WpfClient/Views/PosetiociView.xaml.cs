using Core.Controllers;
using Core.Models;
using System.Windows.Controls;

namespace WpfClient.Views
{
    public partial class PosetiociView : UserControl
    {
        public PosetiociView()
        {
            InitializeComponent();
        }

        public void Refresh(PosetilacController controller)
        {
            PosetiociGrid.ItemsSource = controller.GetAll();
        }

        public Posetilac? SelectedPosetilac =>
            PosetiociGrid.SelectedItem as Posetilac;
    }
}