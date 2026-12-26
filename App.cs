// WiFi Password Viewer: shows the WiFi networks this computer has saved, with their passwords.
// Reads only this computer. Saves nothing and sends nothing.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("WiFi Password Viewer")]
[assembly: AssemblyProduct("WiFi Password Viewer")]
[assembly: AssemblyCompany("D KEZARA")]
[assembly: AssemblyCopyright("Made by D KEZARA (Dhananjana Keshara). MIT licence, 2026.")]
[assembly: AssemblyVersion("1.0.0.0")]

class App : Form
{
    readonly TextBox search = new TextBox();
    readonly DataGridView grid = new DataGridView();
    readonly Button show, copy, reload, admin;
    readonly Label status = new Label(), caption = new Label();
    readonly PictureBox picture = new PictureBox();
    readonly bool demo;             // made-up networks, for screenshots
    List<Network> networks = new List<Network>();
    Network revealed;               // the one network whose password is visible

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var app = new App(Array.IndexOf(args, "--demo") >= 0);

        // --demo --snapshot file.png draws the window to a picture, for the documentation
        int i = Array.IndexOf(args, "--snapshot");
        if (i >= 0 && app.demo && i + 1 < args.Length)
        {
            app.Show(); app.ReadSaved(); app.Toggle(); Application.DoEvents();
            using (var bitmap = new Bitmap(app.Width, app.Height))
            {
                app.DrawToBitmap(bitmap, new Rectangle(0, 0, app.Width, app.Height));
                bitmap.Save(args[i + 1], ImageFormat.Png);
            }
            return;
        }
        app.Shown += delegate { app.ReadSaved(); };
        Application.Run(app);
    }

    App(bool demo)
    {
        this.demo = demo;
        Text = "WiFi Password Viewer - D Kezara";
        ClientSize = new Size(900, 500);
        MinimumSize = Size;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10);

        var left = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(new Label { Text = "Search", Location = new Point(16, 20), AutoSize = true });
        search.SetBounds(80, 17, 466, 26); search.Anchor = left;

        grid.SetBounds(16, 56, 530, 364); grid.Anchor = left | AnchorStyles.Bottom;
        grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.AllowUserToResizeRows = false;
        grid.RowHeadersVisible = false; grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.FixedSingle;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing; grid.ColumnHeadersHeight = 32;
        grid.ClipboardCopyMode = DataGridViewClipboardCopyMode.Disable;
        grid.RowTemplate.Height = 30;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(12, 26, 58);
        grid.Columns.Add("name", "Network");
        grid.Columns.Add("password", "Password");
        grid.Columns.Add("security", "Security");
        Controls.Add(search); Controls.Add(grid);

        show = AddButton("Show password", 16, 140);
        copy = AddButton("Copy password", 164, 140);
        reload = AddButton("Refresh", 312, 100);
        admin = AddButton("Run as administrator", 420, 170);
        admin.Visible = false;

        status.SetBounds(16, 474, 600, 20); status.ForeColor = Color.DimGray;
        status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        picture.SetBounds(566, 56, 318, 318); picture.SizeMode = PictureBoxSizeMode.CenterImage; picture.BorderStyle = BorderStyle.FixedSingle;
        caption.SetBounds(566, 382, 318, 44); caption.TextAlign = ContentAlignment.TopCenter; caption.UseMnemonic = false;
        picture.Anchor = caption.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        status.UseMnemonic = false;
        Controls.Add(status); Controls.Add(picture); Controls.Add(caption);

        var credit = new Label { Text = "Made by D KEZARA  \u00b7  dkezara.com", TextAlign = ContentAlignment.TopRight,
            Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(12, 26, 58), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        credit.SetBounds(624, 474, 260, 20);
        Controls.Add(credit);

        search.TextChanged += delegate { revealed = null; UpdateList(); };
        grid.SelectionChanged += delegate { if (revealed != Selected) revealed = null; UpdateSide(); };
        show.Click += delegate { Toggle(); };
        copy.Click += delegate { CopyPassword(); };
        reload.Click += delegate { ReadSaved(); };
        admin.Click += delegate { Elevate(); };
    }

    Button AddButton(string text, int x, int width)
    {
        var b = new Button { Text = text, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        b.SetBounds(x, 432, width, 34);
        Controls.Add(b);
        return b;
    }

    Network Selected { get { return grid.SelectedRows.Count > 0 ? (Network)grid.SelectedRows[0].Tag : null; } }

    void Toggle() { revealed = revealed == Selected ? null : Selected; UpdateSide(); }

    void ReadSaved()
    {
        revealed = null;
        try
        {
            networks = demo ? Samples() : Saved();
            int locked = networks.FindAll(n => n.Locked).Count;
            admin.Visible = locked > 0;
            status.Text = locked > 0
                ? networks.Count + " saved networks. " + locked + " are locked: press Run as administrator."
                : networks.Count + " saved networks. Nothing is saved or sent by this app.";
        }
        catch (Exception e)
        {
            networks = new List<Network>();
            admin.Visible = false;
            status.Text = e.Message;
        }
        UpdateList();
    }

    static List<Network> Saved()
    {
        // The same network can be saved on two adapters: keep one
        var byName = new SortedDictionary<string, Network>(StringComparer.CurrentCultureIgnoreCase);
        foreach (string xml in Wlan.Profiles())
        {
            var n = Network.FromXml(xml);
            if (!byName.ContainsKey(n.Name)) byName[n.Name] = n;
        }
        return new List<Network>(byName.Values);
    }

    static List<Network> Samples()
    {
        return new List<Network> {
            new Network { Name = "Home Fibre", Password = "sunny-mango-4821", Security = "WPA2" },
            new Network { Name = "Cafe Lanka", Password = "welcome2026", Security = "WPA2" },
            new Network { Name = "Campus", Security = Network.WorkLogin },
            new Network { Name = "Bus Stand Free" }
        };
    }

    void UpdateList()
    {
        grid.Rows.Clear();
        foreach (var n in networks)
        {
            if (n.Name.IndexOf(search.Text, StringComparison.OrdinalIgnoreCase) < 0) continue;
            int i = grid.Rows.Add(n.Name, "", n.Security);
            grid.Rows[i].Tag = n;
        }
        UpdateSide();
    }

    void UpdateSide()
    {
        var chosen = Selected;
        if (picture.Image != null) { picture.Image.Dispose(); picture.Image = null; }
        bool visible = chosen != null && revealed == chosen;
        show.Enabled = copy.Enabled = chosen != null && chosen.Password != "";
        show.Text = visible ? "Hide password" : "Show password";
        foreach (DataGridViewRow row in grid.Rows)
        {
            var n = row.Tag as Network;
            if (n == null) continue;        // a row still being added
            row.Cells["password"].Value = n.Locked ? "locked" : n.Password == "" ? "-"
                : revealed == n ? n.Password : new string('\u2022', 10);
        }

        // The code holds the password, so it appears only after "Show password" (open networks have none)
        string text = chosen == null ? null : chosen.QrText();
        if (text == null) caption.Text = "No QR code for this network.";
        else if (!visible && chosen.Security != "Open") caption.Text = "Press \"Show password\" to see the QR code for joining.";
        else
        {
            try { picture.Image = QrImage(text); caption.Text = "Point a phone camera here to join " + chosen.Name + "."; }
            catch (ArgumentException) { caption.Text = "This one is too long for a QR code."; }
        }
    }

    static Bitmap QrImage(string text)
    {
        bool[,] m = QrCode.Encode(text, -1);
        int n = m.GetLength(0), scale = 300 / (n + 8);      // 4 white squares on each side
        var image = new Bitmap((n + 8) * scale, (n + 8) * scale);
        using (var g = Graphics.FromImage(image))
        {
            g.Clear(Color.White);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if (m[y, x]) g.FillRectangle(Brushes.Black, (x + 4) * scale, (y + 4) * scale, scale, scale);
        }
        return image;
    }

    void CopyPassword()
    {
        var n = Selected;
        if (n == null || n.Password == "") return;
        // Ask Windows to keep this out of clipboard history and cloud sync
        var data = new DataObject();
        data.SetText(n.Password);
        data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
        try { Clipboard.SetDataObject(data, true); status.Text = "Password for " + n.Name + " copied."; }
        catch (System.Runtime.InteropServices.ExternalException) { status.Text = "The clipboard is busy. Try again."; }
    }

    void Elevate()
    {
        try
        {
            Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" });
            Close();
        }
        catch (Win32Exception) { status.Text = "Administrator access was not given."; }
    }
}
