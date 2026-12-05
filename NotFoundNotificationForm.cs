using System.Drawing;
using System.Windows.Forms;

namespace TooltipFreezeOverlay
{
    public class NotFoundNotificationForm : Form
    {
        public NotFoundNotificationForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(350, 120);
            this.BackColor = Color.FromArgb(40, 40, 40);

            Label msgLabel = new Label
            {
                Text = "NIE WYKRYTO OKNA OPISU\n(Upewnij się, że kursor wskazuje przedmiot)",
                ForeColor = Color.Orange,
                Font = new Font("Arial", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };

            Button closeBtn = new Button
            {
                Text = "ZAMKNIJ [ X ]",
                Dock = DockStyle.Bottom,
                Height = 40,
                BackColor = Color.DarkRed,
                ForeColor = Color.White,
                Font = new Font("Arial", 10, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            closeBtn.Click += (s, e) => this.Close();

            this.Controls.Add(msgLabel);
            this.Controls.Add(closeBtn);
        }
    }
}