using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace DayDrop
{
    [DataContract]
    public class CustomEvent
    {
        [DataMember] public string Title { get; set; }
        [DataMember] public int Month { get; set; }
        [DataMember] public int Day { get; set; }
        [DataMember] public bool Recurring { get; set; }
        [DataMember] public int Year { get; set; }
    }

    [DataContract]
    public class EventStore
    {
        [DataMember] public List<CustomEvent> Custom { get; set; }
        public EventStore() { Custom = new List<CustomEvent>(); }

        private static string StorePath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "daydrop_events.json"); } }

        public void Save()
        {
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(EventStore));
                using (MemoryStream ms = new MemoryStream())
                {
                    ser.WriteObject(ms, this);
                    File.WriteAllText(StorePath, Encoding.UTF8.GetString(ms.ToArray()), Encoding.UTF8);
                }
            }
            catch { }
        }

        public static EventStore Load()
        {
            try
            {
                if (!File.Exists(StorePath)) return new EventStore();
                byte[] b = File.ReadAllBytes(StorePath);
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(EventStore));
                using (MemoryStream ms = new MemoryStream(b))
                {
                    EventStore s = ser.ReadObject(ms) as EventStore;
                    return (s != null && s.Custom != null) ? s : new EventStore();
                }
            }
            catch { return new EventStore(); }
        }
    }

    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private readonly EventStore _store;
        private readonly FlowLayoutPanel _listPanel;
        private readonly Label _clockLabel;
        private readonly Timer _timer;

        private readonly Color _bg = Color.FromArgb(14, 17, 24);
        private readonly Color _card = Color.FromArgb(24, 29, 41);

        private readonly List<Tuple<string, int, int, Color>> _builtins = new List<Tuple<string, int, int, Color>>
        {
            Tuple.Create("Новый год", 1, 1, Color.FromArgb(56, 189, 248)),
            Tuple.Create("23 февраля", 2, 23, Color.FromArgb(99, 102, 241)),
            Tuple.Create("Весна (1 марта)", 3, 1, Color.FromArgb(52, 211, 153)),
            Tuple.Create("8 марта", 3, 8, Color.FromArgb(244, 114, 182)),
            Tuple.Create("1 мая", 5, 1, Color.FromArgb(163, 230, 53)),
            Tuple.Create("9 мая", 5, 9, Color.FromArgb(248, 113, 113)),
            Tuple.Create("Лето (1 июня)", 6, 1, Color.FromArgb(251, 191, 36)),
            Tuple.Create("Осень (1 сентября)", 9, 1, Color.FromArgb(251, 146, 60)),
            Tuple.Create("Зима (1 декабря)", 12, 1, Color.FromArgb(147, 197, 253))
        };

        public MainForm()
        {
            _store = EventStore.Load();
            Text = "DayDrop — Сколько дней до... • shelfapp.ru";
            Size = new Size(540, 680);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _bg;
            ForeColor = Color.FromArgb(236, 240, 248);
            Font = new Font("Segoe UI", 9.5f);

            HandleCreated += delegate
            {
                try
                {
                    int dark = 1, round = 2;
                    if (DwmSetWindowAttribute(Handle, 20, ref dark, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref dark, 4);
                    DwmSetWindowAttribute(Handle, 33, ref round, 4);
                }
                catch { }
            };

            Panel hdr = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(18, 12, 18, 8) };
            hdr.Controls.Add(new Label { Text = "DayDrop", Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = Color.White, Location = new Point(18, 12), AutoSize = true });
            _clockLabel = new Label { Text = "", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(148, 163, 184), Location = new Point(18, 44), AutoSize = true };
            hdr.Controls.Add(_clockLabel);

            Button addBtn = new Button
            {
                Text = "+ Своя дата", Size = new Size(118, 34), Location = new Point(394, 20),
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(59, 130, 246), ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            addBtn.FlatAppearance.BorderSize = 0;
            addBtn.Click += OnAddEvent;
            hdr.Controls.Add(addBtn);
            Controls.Add(hdr);

            _listPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true, Padding = new Padding(16, 4, 16, 16)
            };
            Controls.Add(_listPanel);
            _listPanel.BringToFront();

            TableLayoutPanel promoBar = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Dock = DockStyle.Bottom, Height = 26 };
            promoBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            promoBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            LinkLabel ad1 = new LinkLabel { Text = "floxystore.ru — сайты и игры", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(46, 30, 14), LinkColor = Color.FromArgb(255, 186, 82), VisitedLinkColor = Color.FromArgb(255, 186, 82), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 8f, FontStyle.Bold), Cursor = Cursors.Hand };
            ad1.Click += delegate { try { Process.Start("https://floxystore.ru/"); } catch { } };
            LinkLabel ad2 = new LinkLabel { Text = "FloxyShop — звёзды, Robux, ИИ", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(52, 28, 12), LinkColor = Color.FromArgb(255, 165, 58), VisitedLinkColor = Color.FromArgb(255, 165, 58), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 8f, FontStyle.Bold), Cursor = Cursors.Hand };
            ad2.Click += delegate { try { Process.Start("https://floxystore.ru/shop/"); } catch { } };
            promoBar.Controls.Add(ad1, 0, 0);
            promoBar.Controls.Add(ad2, 1, 0);
            Controls.Add(promoBar);

            RenderCards();

            _timer = new Timer { Interval = 1000 };
            _timer.Tick += delegate { RenderCards(); };
            _timer.Start();
        }

        private static DateTime NextOccurrence(int month, int day, bool recurring, int fixedYear)
        {
            DateTime now = DateTime.Now;
            if (!recurring && fixedYear > 0)
                return new DateTime(fixedYear, month, Math.Min(day, DateTime.DaysInMonth(fixedYear, month)));
            int y = now.Year;
            DateTime target = new DateTime(y, month, Math.Min(day, DateTime.DaysInMonth(y, month)));
            if (target <= now)
                target = new DateTime(y + 1, month, Math.Min(day, DateTime.DaysInMonth(y + 1, month)));
            return target;
        }

        private void OnAddEvent(object sender, EventArgs e)
        {
            Form dlg = new Form { Text = "Новое событие", Size = new Size(340, 210), StartPosition = FormStartPosition.CenterParent, BackColor = _bg, ForeColor = Color.White, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
            dlg.Controls.Add(new Label { Text = "Название:", Location = new Point(16, 16), AutoSize = true });
            TextBox tb = new TextBox { Location = new Point(16, 38), Width = 290 };
            dlg.Controls.Add(tb);

            dlg.Controls.Add(new Label { Text = "Дата:", Location = new Point(16, 72), AutoSize = true });
            DateTimePicker dtp = new DateTimePicker { Location = new Point(16, 94), Width = 170, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(30) };
            dlg.Controls.Add(dtp);

            CheckBox rec = new CheckBox { Text = "Каждый год", Location = new Point(196, 96), AutoSize = true, Checked = true };
            dlg.Controls.Add(rec);

            Button ok = new Button { Text = "Добавить", Location = new Point(206, 132), Size = new Size(100, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(59, 130, 246), ForeColor = Color.White, DialogResult = DialogResult.OK };
            ok.FlatAppearance.BorderSize = 0;
            dlg.Controls.Add(ok);
            dlg.AcceptButton = ok;

            if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(tb.Text))
            {
                _store.Custom.Add(new CustomEvent
                {
                    Title = tb.Text.Trim(), Month = dtp.Value.Month, Day = dtp.Value.Day,
                    Recurring = rec.Checked, Year = dtp.Value.Year
                });
                _store.Save();
                RenderCards();
            }
        }

        private void RenderCards()
        {
            DateTime now = DateTime.Now;
            _clockLabel.Text = now.ToString("dd MMMM yyyy, HH:mm:ss");

            var items = new List<Tuple<string, DateTime, Color, int>>();
            foreach (var b in _builtins)
                items.Add(Tuple.Create(b.Item1, NextOccurrence(b.Item2, b.Item3, true, 0), b.Item4, -1));
            for (int i = 0; i < _store.Custom.Count; i++)
            {
                var c = _store.Custom[i];
                items.Add(Tuple.Create(c.Title, NextOccurrence(c.Month, c.Day, c.Recurring, c.Year), Color.FromArgb(167, 139, 250), i));
            }
            items.Sort((a, b) => a.Item2.CompareTo(b.Item2));

            _listPanel.SuspendLayout();
            _listPanel.Controls.Clear();

            foreach (var it in items)
            {
                TimeSpan diff = it.Item2 - now;
                if (diff.TotalSeconds < 0) diff = TimeSpan.Zero;

                Panel card = new Panel { Size = new Size(482, 74), BackColor = _card, Margin = new Padding(0, 0, 0, 10) };
                Panel bar = new Panel { Size = new Size(5, 74), Location = new Point(0, 0), BackColor = it.Item3 };
                card.Controls.Add(bar);

                card.Controls.Add(new Label { Text = it.Item1, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), ForeColor = Color.White, Location = new Point(16, 12), AutoSize = true });
                card.Controls.Add(new Label { Text = it.Item2.ToString("dd.MM.yyyy"), Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(148, 163, 184), Location = new Point(16, 40), AutoSize = true });

                string mainTxt = string.Format("{0} дн.", (int)Math.Floor(diff.TotalDays));
                string subTxt = string.Format("{0:00}:{1:00}:{2:00}", diff.Hours, diff.Minutes, diff.Seconds);

                card.Controls.Add(new Label { Text = mainTxt, Font = new Font("Segoe UI", 15f, FontStyle.Bold), ForeColor = it.Item3, Location = new Point(320, 10), Size = new Size(146, 28), TextAlign = ContentAlignment.MiddleRight });
                card.Controls.Add(new Label { Text = subTxt, Font = new Font("Consolas", 9.5f), ForeColor = Color.FromArgb(180, 192, 212), Location = new Point(320, 40), Size = new Size(146, 22), TextAlign = ContentAlignment.MiddleRight });

                if (it.Item4 >= 0)
                {
                    int idx = it.Item4;
                    Button del = new Button { Text = "×", Size = new Size(24, 24), Location = new Point(280, 24), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 32, 40), ForeColor = Color.White };
                    del.FlatAppearance.BorderSize = 0;
                    del.Click += delegate { _store.Custom.RemoveAt(idx); _store.Save(); RenderCards(); };
                    card.Controls.Add(del);
                }

                _listPanel.Controls.Add(card);
            }

            _listPanel.ResumeLayout();
        }

        [STAThread]
        public static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
