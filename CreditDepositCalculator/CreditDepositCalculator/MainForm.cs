using System.Windows.Forms;

namespace CreditDepositCalculator
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
            // Removed usage of removed `MainControl` UserControl.
            // If you want to host WPF content inside this WinForms form,
            // set `elementHost1.Child` to an existing WPF `UserControl` instance.
        }
    }
}
