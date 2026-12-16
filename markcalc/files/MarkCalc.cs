using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace MarkCalc
{
    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private TextBox _avgBox;
        private NumericUpDown _countNum;
        private NumericUpDown _targetNum;
        private FlowLayoutPanel _combosPanel;
        private Label _summaryLbl;

        private readonly Color _bg = Color.FromArgb(14, 18, 28);
        private readonly Color _glass = Color.FromArgb(26, 33, 48);
        private readonly Color _accent = Color.FromArgb(90, 200, 250);

        public MainForm()
        {
            Text = "MarkCalc — Калькулятор оценок • shelfapp.ru";
            Size = new Size(500, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _bg;
            ForeColor = Color.FromArgb(242, 245, 250);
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

            BuildUi();
            Recalculate();
        }

        private Button MakeChip(string text, int w, int h, bool primary)
        {
            Button b = new Button
            {
                Text = text, Size = new Size(w, h), FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Color.FromArgb(52, 120, 246) : Color.FromArgb(38, 47, 66),
                ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 86, 114);
            return b;
        }

        private void BuildUi()
        {
            Panel root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };
            Controls.Add(root);

            root.Controls.Add(new Label
            {
                Text = "MarkCalc", Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Color.White, Location = new Point(20, 14), AutoSize = true
            });
            root.Controls.Add(new Label
            {
                Text = "Введите средний балл — покажу комбинации оценок до цели",
                Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(156, 168, 192),
                Location = new Point(20, 48), AutoSize = true
            });

            Panel inputCard = new Panel { Location = new Point(20, 78), Size = new Size(444, 152), BackColor = _glass };
            root.Controls.Add(inputCard);

            inputCard.Controls.Add(new Label { Text = "Текущий средний балл:", Location = new Point(16, 16), AutoSize = true, ForeColor = Color.FromArgb(190, 202, 224) });
            _avgBox = new TextBox
            {
                Text = "4.15", Location = new Point(16, 40), Width = 120,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold), BackColor = Color.FromArgb(18, 23, 35), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle
            };
            _avgBox.TextChanged += delegate { Recalculate(); };
            inputCard.Controls.Add(_avgBox);

            inputCard.Controls.Add(new Label { Text = "Сколько оценок:", Location = new Point(156, 16), AutoSize = true, ForeColor = Color.FromArgb(190, 202, 224) });
            _countNum = new NumericUpDown
            {
                Location = new Point(156, 40), Width = 100, Minimum = 1, Maximum = 200, Value = 10,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold), BackColor = Color.FromArgb(18, 23, 35), ForeColor = Color.White
            };
            _countNum.ValueChanged += delegate { Recalculate(); };
            inputCard.Controls.Add(_countNum);

            inputCard.Controls.Add(new Label { Text = "Нужный балл:", Location = new Point(276, 16), AutoSize = true, ForeColor = Color.FromArgb(190, 202, 224) });
            _targetNum = new NumericUpDown
            {
                Location = new Point(276, 40), Width = 110, DecimalPlaces = 2, Increment = 0.05M,
                Minimum = 2.50M, Maximum = 4.95M, Value = 4.50M,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold), BackColor = Color.FromArgb(18, 23, 35), ForeColor = Color.White
            };
            _targetNum.ValueChanged += delegate { Recalculate(); };
            inputCard.Controls.Add(_targetNum);

            // Quick target buttons
            decimal[] presets = { 3.50M, 3.60M, 4.50M, 4.60M, 4.70M };
            for (int i = 0; i < presets.Length; i++)
            {
                decimal val = presets[i];
                Button pb = MakeChip(val.ToString("0.00", CultureInfo.InvariantCulture), 76, 30, val == 4.50M);
                pb.Location = new Point(16 + i * 84, 102);
                pb.Click += delegate { _targetNum.Value = val; };
                inputCard.Controls.Add(pb);
            }

            _summaryLbl = new Label
            {
                Location = new Point(20, 244), Size = new Size(444, 28),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = _accent
            };
            root.Controls.Add(_summaryLbl);

            _combosPanel = new FlowLayoutPanel
            {
                Location = new Point(20, 276), Size = new Size(444, 285),
                FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
            };
            root.Controls.Add(_combosPanel);

            LinkLabel ad1 = new LinkLabel { Text = "floxystore.ru — сайты и игры", Location = new Point(20, 570), Size = new Size(218, 24), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(46, 30, 14), LinkColor = Color.FromArgb(255, 186, 82), VisitedLinkColor = Color.FromArgb(255, 186, 82), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 8f, FontStyle.Bold), Cursor = Cursors.Hand };
            ad1.Click += delegate { try { Process.Start("https://floxystore.ru/"); } catch { } };
            LinkLabel ad2 = new LinkLabel { Text = "FloxyShop — звёзды, Robux, ИИ", Location = new Point(246, 570), Size = new Size(218, 24), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(52, 28, 12), LinkColor = Color.FromArgb(255, 165, 58), VisitedLinkColor = Color.FromArgb(255, 165, 58), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 8f, FontStyle.Bold), Cursor = Cursors.Hand };
            ad2.Click += delegate { try { Process.Start("https://floxystore.ru/shop/"); } catch { } };
            root.Controls.Add(ad1);
            root.Controls.Add(ad2);
        }

        private void AddComboCard(string title, string detail, string resultText, Color accent)
        {
            Panel p = new Panel { Size = new Size(422, 62), BackColor = _glass, Margin = new Padding(0, 0, 0, 8) };
            p.Controls.Add(new Panel { Size = new Size(4, 62), Location = new Point(0, 0), BackColor = accent });
            p.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = Color.White, Location = new Point(14, 9), AutoSize = true });
            p.Controls.Add(new Label { Text = detail, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(165, 178, 200), Location = new Point(14, 34), AutoSize = true });
            p.Controls.Add(new Label { Text = resultText, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = accent, Location = new Point(318, 19), Size = new Size(92, 24), TextAlign = ContentAlignment.MiddleRight });
            _combosPanel.Controls.Add(p);
        }

        private void Recalculate()
        {
            _combosPanel.Controls.Clear();
            string raw = (_avgBox.Text ?? "").Trim().Replace(',', '.');
            double avg;
            if (!double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out avg) || avg < 1.0 || avg > 5.0)
            {
                _summaryLbl.Text = "Введите корректный средний балл от 1.00 до 5.00";
                return;
            }

            int n = (int)_countNum.Value;
            double target = (double)_targetNum.Value;
            double sum = avg * n;

            if (avg >= target - 1e-6)
            {
                _summaryLbl.Text = string.Format("Цель {0:0.00} уже достигнута! (сейчас {1:0.00})", target, avg);
                AddComboCard("Ничего исправлять не нужно", "Ваш текущий балл уже не ниже цели", avg.ToString("0.00"), Color.FromArgb(52, 211, 153));
                return;
            }

            _summaryLbl.Text = string.Format("Варианты, как поднять с {0:0.00} до {1:0.00}:", avg, target);

            // 1. Only 5s (x1)
            int n5 = (int)Math.Ceiling((target * n - sum) / (5.0 - target));
            if (n5 < 1) n5 = 1;
            double res5 = (sum + n5 * 5.0) / (n + n5);
            AddComboCard(string.Format("Только пятёрками: +{0} шт. «5»", n5), "Обычные оценки с весом ×1", "→ " + res5.ToString("0.00"), Color.FromArgb(52, 211, 153));

            // 2. Weighted 5s (x2)
            int n5x2 = (int)Math.Ceiling((target * n - sum) / (2.0 * (5.0 - target)));
            if (n5x2 < 1) n5x2 = 1;
            double res5x2 = (sum + n5x2 * 10.0) / (n + n5x2 * 2);
            AddComboCard(string.Format("Контрольные на «5» (×2): +{0} шт.", n5x2), "Если оценки с двойным весом", "→ " + res5x2.ToString("0.00"), Color.FromArgb(90, 200, 250));

            // 3. Mix of 5s and 4s
            if (target < 4.9)
            {
                int found = 0;
                for (int c4 = 1; c4 <= 3 && found < 2; c4++)
                {
                    int need5 = (int)Math.Ceiling((target * (n + c4) - (sum + c4 * 4.0)) / (5.0 - target));
                    if (need5 >= 1 && need5 <= 30)
                    {
                        double rMix = (sum + need5 * 5.0 + c4 * 4.0) / (n + need5 + c4);
                        AddComboCard(
                            string.Format("Смешанный вариант: {0}×«5» + {1}×«4»", need5, c4),
                            string.Format("Всего +{0} оценок с весом ×1", need5 + c4),
                            "→ " + rMix.ToString("0.00"),
                            Color.FromArgb(167, 139, 250)
                        );
                        found++;
                    }
                }
            }

            // 4. Only 4s if target < 4.0
            if (target < 3.98)
            {
                int n4 = (int)Math.Ceiling((target * n - sum) / (4.0 - target));
                if (n4 >= 1 && n4 <= 40)
                {
                    double res4 = (sum + n4 * 4.0) / (n + n4);
                    AddComboCard(string.Format("Только четвёрками: +{0} шт. «4»", n4), "Без единой пятёрки (вес ×1)", "→ " + res4.ToString("0.00"), Color.FromArgb(251, 191, 36));
                }
            }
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
