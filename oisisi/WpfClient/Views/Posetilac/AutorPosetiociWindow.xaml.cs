using System.Windows;
using WpfClient.DTO;
using PosetilacModel = Core.Models.Posetilac;

namespace WpfClient.Views.Posetilac;

public partial class AutorPosetiociWindow : Window
{
    public AutorPosetiociWindow(AutorDTO autor, IEnumerable<PosetilacModel> posetioci)
    {
        InitializeComponent();
        AutorText.Text = $"Autor: {autor.Ime} {autor.Prezime}";
        Results.SetVisitors(posetioci);
    }
}
