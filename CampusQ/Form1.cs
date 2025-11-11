using Microsoft.Win32;
using System.Runtime.CompilerServices;
using System.Security.AccessControl;
using System.Xml.Linq;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Linq;
using System.Windows.Forms;
using CampusQ.MVP.Views;
using CampusQ.MVP.Presenters;
using System.Drawing;
using System;

namespace CampusQ
{
    public partial class Form1 : Form, IMainView
    {
        private Staff staff;
        private readonly MainPresenter _presenter;

        public Form1()
        {
            InitializeComponent();
            _presenter = new MainPresenter(this);
        }
        private void CreateDepartmentPanel(string backgroundImage, string[] purposes)
        {
            Panel panel = new Panel()
            {
                Size = new Size(1920,1080),
                Location = new Point(0,0),
                BackgroundImageLayout = ImageLayout.Stretch,
            };

            if (backgroundImage == "cash")
            {
                panel.BackgroundImage = Properties.Resources._24;
                panel.Tag = "Cashier"; 
            }
            else if (backgroundImage == "reg")
            {
                panel.BackgroundImage = Properties.Resources._13;
                panel.Tag = "Registrar"; 
            }

            // Larger font for better readability
            var controlFont = new Font("Segoe UI",19F, FontStyle.Regular, GraphicsUnit.Point);

            // last name, firstname, middlename TextBoxs
            TextBox lastname = new() { Location = new(925,240), Size = new(500,90), BackColor = Color.White, BorderStyle = BorderStyle.None, Font = controlFont, Name = "txtLastName", PlaceholderText = "Last Name" };
            TextBox firstname = new() { Location = new(925,360), Size = new(500,90), BackColor = Color.White, BorderStyle = BorderStyle.None, Font = controlFont, Name = "txtFirstName", PlaceholderText = "First Name" };
            TextBox middlename = new() { Location = new(925,480), Size = new(500,90), BackColor = Color.White, BorderStyle = BorderStyle.None, Font = controlFont, Name = "txtMiddleName", PlaceholderText = "Middle Name" };
            NumericUpDown numYear = new() { Location = new(925,590), Size = new(500,90), Name = "numYear", Minimum =1, Maximum =4, Value =1, BackColor = Color.White, BorderStyle = BorderStyle.None, Font = controlFont };
            ComboBox cmb_Purpose = new() { Location = new(925,720), Size = new(500,90), FlatStyle = FlatStyle.Flat, BackColor = Color.White, Name = "cmbPurpose", Font = controlFont };
            cmb_Purpose.Items.AddRange(purposes);

            Button submit = new() { Size = new(240,70), Location = new(1275,850), FlatStyle = FlatStyle.Popup, BackColor = Color.Transparent, Name = "btnSubmit", Font = controlFont };
            submit.Click += btn_submit_Click;

            panel.Controls.AddRange(new Control[] { lastname, firstname, middlename, numYear, cmb_Purpose, submit });

            foreach (Control c in this.Controls.OfType<Panel>()) c.Visible = false;
            this.Controls.Add(panel);


        }

        private void btn_cashier_Click(object sender, EventArgs e)
        {
            CreateDepartmentPanel("cash", new[] { "Tuition Fee", "Miscellaneous Fee", "Other Payments" });
        }

        private void btn_registrar_Click_1(object sender, EventArgs e)
        {
            CreateDepartmentPanel("reg", new[] { "Enrollment", "Credentials", "Other Inquiries" });
        }

        private void btn_submit_Click(object sender, EventArgs e)
        {
            Panel activePanel = this.Controls.OfType<Panel>().FirstOrDefault(p => p.Visible);
            if (activePanel == null)
            {
                MessageBox.Show("No active panel found.");
                return;
            }

            // Find the named textboxes (created in CreateDepartmentPanel)
            var lastBox = activePanel.Controls.OfType<TextBox>().FirstOrDefault(t => t.Name == "txtLastName");
            var firstBox = activePanel.Controls.OfType<TextBox>().FirstOrDefault(t => t.Name == "txtFirstName");
            var middleBox = activePanel.Controls.OfType<TextBox>().FirstOrDefault(t => t.Name == "txtMiddleName");

            NumericUpDown yearBox = activePanel.Controls.OfType<NumericUpDown>().ElementAtOrDefault(0);
            ComboBox purposeBox = activePanel.Controls.OfType<ComboBox>().FirstOrDefault();

            if (lastBox == null || firstBox == null)
            {
                MessageBox.Show("Name fields are not available.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(lastBox.Text))
            {
                MessageBox.Show("Please enter your last name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                lastBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(firstBox.Text))
            {
                MessageBox.Show("Please enter your first name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                firstBox.Focus();
                return;
            }

            int year =0;
            if (yearBox != null)
            {
                // NumericUpDown enforces the numeric range; just read the value
                year = (int)yearBox.Value;
            }
            else
            {
                MessageBox.Show("Please enter your year level.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (purposeBox != null && (purposeBox.SelectedIndex <0 || string.IsNullOrWhiteSpace(purposeBox.Text)))
            {
                MessageBox.Show("Please select a purpose.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                purposeBox.Focus();
                return;
            }

            var namePartPattern = new Regex(@"^[A-Za-z][A-Za-z'\- ]{0,98}$", RegexOptions.Compiled);
            var purposePattern = new Regex(@"^[A-Za-z &\-]{2,60}$", RegexOptions.Compiled);

            string lastText = lastBox?.Text?.Trim() ?? "";
            string firstText = firstBox?.Text?.Trim() ?? "";
            string middleText = middleBox?.Text?.Trim() ?? "";
            string purposeText = purposeBox?.Text?.Trim() ?? "";

            if (!namePartPattern.IsMatch(firstText) || !namePartPattern.IsMatch(lastText))
            {
                MessageBox.Show("Invalid name. Use letters, apostrophes and hyphens only (no numbers).", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                firstBox?.Focus();
                return;
            }

            bool purposeMatchesItem = purposeBox != null && purposeBox.Items.Cast<object>().Any(i => string.Equals(i?.ToString(), purposeText, StringComparison.OrdinalIgnoreCase));
            if (!purposeMatchesItem || !purposePattern.IsMatch(purposeText))
            {
                MessageBox.Show("Please select a valid purpose from the list.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                purposeBox?.Focus();
                return;
            }

            // Compose name in "Last, First Middle" format (middle omitted if empty)
            var nameParts = string.IsNullOrWhiteSpace(middleText)
                ? $"{lastText}, {firstText}"
                : $"{lastText}, {firstText} {middleText}";

            string service = "Other";
            if (activePanel.Tag is string tag && !string.IsNullOrWhiteSpace(tag))
            {
                service = tag;
            }
            else if (activePanel.BackgroundImage != null)
            {
                var img = activePanel.BackgroundImage;
                if (Equals(img, Properties.Resources._24))
                    service = "Cashier";
                else if (Equals(img, Properties.Resources._13))
                    service = "Registrar";
            }

            AddToQueue(nameParts, year, purposeText, service);
            MessageBox.Show("ThankYou for Using CampusQ");
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }


        public void ShowMessage(string text, string caption, MessageBoxIcon icon)
        {
            MessageBox.Show(text, caption, MessageBoxButtons.OK, icon);
        }

        public void AddToQueue(string name, int yearLevel, string purpose, string service)
        {
            if (staff == null || staff.IsDisposed)
            {
                staff = new Staff();
            }
            staff.AddToQueue(name, yearLevel, purpose, service);

        }
    }
}
