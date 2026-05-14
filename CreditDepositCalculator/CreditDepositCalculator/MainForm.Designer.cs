using System.ComponentModel;
using System.Windows.Forms;
using System.Windows.Forms.Integration;

namespace CreditDepositCalculator
{
    partial class MainForm
    {
        private IContainer components = null;
        private ElementHost elementHost1;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.elementHost1 = new ElementHost();
            this.SuspendLayout();
            // 
            // elementHost1
            // 
            this.elementHost1.Dock = DockStyle.Fill;
            this.elementHost1.Location = new System.Drawing.Point(0, 0);
            this.elementHost1.Name = "elementHost1";
            this.elementHost1.Size = new System.Drawing.Size(980, 760);
            this.elementHost1.TabIndex = 0;
            this.elementHost1.Text = "elementHost1";
            this.elementHost1.Child = null;
            // 
            // MainForm
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(980, 760);
            this.Controls.Add(this.elementHost1);
            this.Name = "MainForm";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Калькулятор кредиту та депозиту";
            this.ResumeLayout(false);
        }
    }
}
