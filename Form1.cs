using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp
{
    public partial class Form1 : Form
    {
        // 1. Khai báo biến dùng chung và khởi tạo Form
        private int lastClickedRowIndexSV = -1;
        private TextBox txtTimSV = new TextBox();
        private Button btnMoiTab2 = new Button();
        private Button btnMoiTab3 = new Button();
        private readonly DatabaseHelper dbHelper = new DatabaseHelper();

        public Form1()
        {
            InitializeComponent();
        }

        // 2. Thiết lập cấu hình, nâng cấp giao diện và tải dữ liệu khi mở Form
        private void Form1_Load(object? sender, EventArgs e)
        {
            // Giá trị mặc định cho ComboBox và DateTimePicker
            GioiTinh.SelectedIndex = 0;
            cboTinhTrangTSV.SelectedIndex = 0;
            cboTinhTrangTTV.SelectedIndex = 0;

            dtbNgaySinh.Value = DateTime.Now.AddYears(-18);
            dtpNgayCapTSV.Value = DateTime.Now;
            dtpNgayCapTTV.Value = DateTime.Now;
            dtpHanSD_TTV.Value = DateTime.Now.AddYears(4);

            // Cấu hình chọn dòng cho 3 bảng DataGridView
            DataGridView[] grids = { dgvSinhVien, dgvTheSV, dgvTheTV };
            foreach (var dgv in grids)
            {
                dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgv.MultiSelect = false;
                dgv.ReadOnly = true;
                dgv.AllowUserToAddRows = false;
            }

            dgvSinhVien.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

            // Đặt lại trạng thái chọn dòng khi dữ liệu thay đổi hoặc sắp xếp cột
            dgvSinhVien.DataBindingComplete += (s, ev) =>
            {
                dgvSinhVien.ClearSelection();
                lastClickedRowIndexSV = -1;
            };
            dgvTheSV.DataBindingComplete += (s, ev) =>
            {
                dgvTheSV.ClearSelection();
                lastClickedRowIndexTSV = -1;
            };
            dgvTheTV.DataBindingComplete += (s, ev) =>
            {
                dgvTheTV.ClearSelection();
                lastClickedRowIndexTTV = -1;
            };

            // Khóa các ô mã tự sinh và gán sự kiện nút Làm mới cho Tab 2, Tab 3
            txtMaSV.ReadOnly = true;
            txtMaTheSV.ReadOnly = true;
            txtMaTheTV.ReadOnly = true;

            btnMoiTab2.Text = "Làm mới";
            btnMoiTab2.Click += btnLamMoiTSV_Click;

            btnMoiTab3.Text = "Làm mới";
            btnMoiTab3.Click += btnLamMoiTTV_Click;

            // Nâng cấp và căn chỉnh lại bố cục toàn bộ 3 tab
            NangCapGiaoDien();

            // Tải dữ liệu ban đầu từ SQL Server
            LoadData();
            LoadTheSVData();
            LoadTheTVData();
            LoadComboBoxMaSV();
        }

        // 3. Nâng cấp giao diện và căn chỉnh bố cục tự động cho cả 3 tab
        private void NangCapGiaoDien()
        {
            Color mauHeader = Color.FromArgb(30, 58, 138);
            Color mauNen = Color.FromArgb(241, 245, 249);
            Color mauChu = Color.FromArgb(30, 41, 59);
            Color mauVien = Color.FromArgb(203, 213, 225);
            Color mauReadOnly = Color.FromArgb(226, 232, 240);

            Color mauThem = Color.FromArgb(16, 185, 129);
            Color mauSua = Color.FromArgb(245, 158, 11);
            Color mauXoa = Color.FromArgb(239, 68, 68);
            Color mauLamMoi = Color.FromArgb(100, 116, 139);
            Color[] boMauNut = { mauThem, mauSua, mauXoa, mauLamMoi };

            BackColor = mauNen;

            // Gắn thanh Header màu xanh đậm lên trên cùng trước khi tính kích thước TabPage
            Panel pnHeader = TaoThanhHeader(mauHeader);
            Controls.Add(pnHeader);

            tabControl1.Dock = DockStyle.Fill;
            tabControl1.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            tabControl1.Padding = new Point(14, 6);
            tabControl1.BringToFront();

            ClientSize = new Size(1080, 650);
            MinimumSize = new Size(980, 580);
            CenterToScreen();
            PerformLayout();

            int tabW = tabControl1.DisplayRectangle.Width > 0 ? tabControl1.DisplayRectangle.Width : ClientSize.Width - 8;
            int tabH = tabControl1.DisplayRectangle.Height > 0 ? tabControl1.DisplayRectangle.Height : ClientSize.Height - pnHeader.Height - 36;
            int margin = 16;
            int cardW = tabW - margin * 2;

            // Đồng bộ kích thước nền cho cả 3 tab để neo Anchor không bị lệch khi chuyển tab
            TabPage[] tabs = { tabSinhVien, tabTheSV, tabTheTV };
            foreach (TabPage tab in tabs)
            {
                tab.SuspendLayout();
                tab.BackColor = mauNen;
                tab.Size = new Size(tabW, tabH);
            }

            // Bố trí Tab 1: Quản lý Sinh Viên
            Panel pnInputSV = TaoCardTrang(margin, 12, cardW, 132, mauVien);
            tabSinhVien.Controls.Add(pnInputSV);
            BoTriInputTab1(pnInputSV, cardW, mauChu, mauReadOnly);

            Panel pnToolSV = BoTriThanhCongCu(
                tabSinhVien, margin, pnInputSV.Bottom + 10, cardW, mauVien, mauChu,
                new[] { btnThem, btnSua, btnXoa, button1 },
                boMauNut,
                new[] { 106, 106, 106, 106 },
                txtTimSV, "Tên, Mã SV, Lớp, SĐT, Tình trạng...", txtTimSV_TextChanged);

            BoTriBang(tabSinhVien, dgvSinhVien, margin, pnToolSV.Bottom + 10, cardW, tabH, mauHeader, mauChu);

            // Bố trí Tab 2: Cấp Thẻ Sinh Viên
            Panel pnInputTSV = TaoCardTrang(margin, 12, cardW, 96, mauVien);
            tabTheSV.Controls.Add(pnInputTSV);
            BoTriInputTab2(pnInputTSV, cardW, mauChu, mauReadOnly);

            Panel pnToolTSV = BoTriThanhCongCu(
                tabTheSV, margin, pnInputTSV.Bottom + 10, cardW, mauVien, mauChu,
                new[] { btnThemTSV, btnSuaTSV, btnXoaTSV, btnMoiTab2 },
                boMauNut,
                new[] { 116, 124, 102, 102 },
                txtTimTSV, "Mã thẻ, Mã SV, Tình trạng...", txtTimTSV_TextChanged);

            BoTriBang(tabTheSV, dgvTheSV, margin, pnToolTSV.Bottom + 10, cardW, tabH, mauHeader, mauChu);

            // Bố trí Tab 3: Cấp Thẻ Thư Viện
            Panel pnInputTTV = TaoCardTrang(margin, 12, cardW, 96, mauVien);
            tabTheTV.Controls.Add(pnInputTTV);
            BoTriInputTab3(pnInputTTV, cardW, mauChu, mauReadOnly);

            Panel pnToolTTV = BoTriThanhCongCu(
                tabTheTV, margin, pnInputTTV.Bottom + 10, cardW, mauVien, mauChu,
                new[] { btnThemTTV, btnSuaTTV, btnXoaTTV, btnMoiTab3 },
                boMauNut,
                new[] { 116, 124, 102, 102 },
                txtTimTTV, "Mã thẻ, Mã SV, Tình trạng...", txtTimTTV_TextChanged);

            BoTriBang(tabTheTV, dgvTheTV, margin, pnToolTTV.Bottom + 10, cardW, tabH, mauHeader, mauChu);

            foreach (TabPage tab in tabs)
            {
                tab.ResumeLayout(true);
            }
        }

        // 4. Các hàm dựng khung trắng, bố trí ô nhập liệu, thanh công cụ và bảng dữ liệu
        private Panel TaoCardTrang(int x, int y, int width, int height, Color mauVien)
        {
            Panel pn = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            pn.Paint += (s, ev) =>
            {
                using (Pen pen = new Pen(mauVien, 1))
                {
                    ev.Graphics.DrawRectangle(pen, 0, 0, pn.Width - 1, pn.Height - 1);
                }

                using (Pen penCbo = new Pen(Color.FromArgb(148, 163, 184), 1))
                {
                    foreach (Control c in pn.Controls)
                    {
                        if (c is ComboBox)
                        {
                            ev.Graphics.DrawRectangle(penCbo, c.Left - 1, c.Top - 1, c.Width + 1, c.Height + 1);
                        }
                    }
                }
            };
            pn.Resize += (s, ev) => pn.Invalidate();

            return pn;
        }

        private void DatDongInput(Panel pn, Label lbl, Control input, int xLbl, int xInput, int y, int width, bool gianPhai = false)
        {
            pn.Controls.Add(lbl);
            pn.Controls.Add(input);

            lbl.AutoSize = true;
            lbl.Location = new Point(xLbl, y + 3);
            lbl.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            input.Location = new Point(xInput, y);
            input.Width = Math.Max(140, width);
            input.Anchor = gianPhai
                ? (AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right)
                : (AnchorStyles.Top | AnchorStyles.Left);
        }

        private void DinhDangControlsTrongCard(Panel pn, Color mauChu, Color mauReadOnly)
        {
            Font fontNhan = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Font fontNhap = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            foreach (Control ctrl in pn.Controls)
            {
                if (ctrl is Label lbl)
                {
                    lbl.Font = fontNhan;
                    lbl.ForeColor = mauChu;
                    lbl.BackColor = Color.Transparent;
                }
                else if (ctrl is TextBox txt)
                {
                    txt.Font = fontNhap;
                    txt.BorderStyle = BorderStyle.FixedSingle;
                    txt.BackColor = txt.ReadOnly ? mauReadOnly : Color.White;
                    txt.ForeColor = txt.ReadOnly ? Color.FromArgb(71, 85, 105) : mauChu;
                }
                else if (ctrl is ComboBox cbo)
                {
                    cbo.Font = fontNhap;
                    cbo.BackColor = Color.White;
                    cbo.ForeColor = mauChu;
                    cbo.FlatStyle = FlatStyle.Flat;
                }
                else if (ctrl is DateTimePicker dtp)
                {
                    dtp.Font = fontNhap;
                }
            }
        }

        private void BoTriInputTab1(Panel pn, int cardW, Color mauChu, Color mauReadOnly)
        {
            int wCol3 = cardW - 700 - 18;
            DatDongInput(pn, lblSV1, txtMaSV, 18, 102, 16, 195);
            DatDongInput(pn, lblSV2, txtTen, 18, 102, 54, 195);
            DatDongInput(pn, lblSV3, GioiTinh, 18, 102, 92, 195);

            DatDongInput(pn, lblSV4, dtbNgaySinh, 325, 415, 16, 195);
            DatDongInput(pn, lblSV5, txtLop, 325, 415, 54, 195);
            DatDongInput(pn, lblSV6, txtKhoa, 325, 415, 92, 195);

            DatDongInput(pn, lblSV7, txtSDT, 638, 700, 16, wCol3, true);
            DatDongInput(pn, lblSV8, txtEmail, 638, 700, 54, wCol3, true);

            DinhDangControlsTrongCard(pn, mauChu, mauReadOnly);
        }

        private void BoTriInputTab2(Panel pn, int cardW, Color mauChu, Color mauReadOnly)
        {
            int wCol3 = cardW - 728 - 18;
            DatDongInput(pn, lblTSV1, txtMaTheSV, 18, 118, 16, 215);
            DatDongInput(pn, lblTSV2, cboMaSV_TSV, 18, 118, 54, 215);

            DatDongInput(pn, lblTSV3, dtpNgayCapTSV, 358, 448, 16, 185);
            DatDongInput(pn, lblTSV4, cboTinhTrangTSV, 358, 448, 54, 185);

            DatDongInput(pn, lblTSV5, txtGhiChuTSV, 658, 728, 16, wCol3, true);
            txtGhiChuTSV.Height = 62;

            DinhDangControlsTrongCard(pn, mauChu, mauReadOnly);
        }

        private void BoTriInputTab3(Panel pn, int cardW, Color mauChu, Color mauReadOnly)
        {
            int wCol3 = cardW - 746 - 18;
            DatDongInput(pn, lblTTV1, txtMaTheTV, 18, 118, 16, 215);
            DatDongInput(pn, lblTTV2, cboMaSV_TTV, 18, 118, 54, 215);

            DatDongInput(pn, lblTTV3, dtpNgayCapTTV, 358, 464, 16, 170);
            DatDongInput(pn, lblTTV4, dtpHanSD_TTV, 358, 464, 54, 170);

            DatDongInput(pn, lblTTV5, cboTinhTrangTTV, 658, 746, 16, wCol3, true);

            DinhDangControlsTrongCard(pn, mauChu, mauReadOnly);
        }

        private Panel BoTriThanhCongCu(
            TabPage tab, int x, int y, int cardW, Color mauVien, Color mauChu,
            Button[] cacNut, Color[] cacMau, int[] cacRong,
            TextBox txtTim, string placeholder, EventHandler suKienTim)
        {
            Panel pnTool = TaoCardTrang(x, y, cardW, 54, mauVien);
            tab.Controls.Add(pnTool);

            int curX = 16;
            for (int i = 0; i < cacNut.Length; i++)
            {
                Button btn = cacNut[i];
                DinhDangNut(btn, cacMau[i]);
                btn.Size = new Size(cacRong[i], 34);
                btn.Location = new Point(curX, (pnTool.Height - btn.Height) / 2);
                btn.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                pnTool.Controls.Add(btn);
                curX += btn.Width + 10;
            }

            // Đặt font đậm trước khi đo chiều rộng để nhãn Tìm kiếm không bao giờ đè vào ô nhập
            Font fontTim = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Label lblTim = new Label
            {
                Text = "Tìm kiếm:",
                Font = fontTim,
                ForeColor = mauChu,
                BackColor = Color.Transparent,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            pnTool.Controls.Add(lblTim);

            int xLbl = curX + 16;
            int lblW = Math.Max(lblTim.PreferredWidth, TextRenderer.MeasureText(lblTim.Text, fontTim).Width);
            lblTim.Location = new Point(xLbl, (pnTool.Height - lblTim.PreferredHeight) / 2);

            txtTim.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            txtTim.BorderStyle = BorderStyle.FixedSingle;
            txtTim.BackColor = Color.White;
            txtTim.ForeColor = mauChu;
            txtTim.PlaceholderText = placeholder;
            txtTim.TextChanged += suKienTim;
            pnTool.Controls.Add(txtTim);

            int xTxt = xLbl + lblW + 10;
            txtTim.Location = new Point(xTxt, (pnTool.Height - txtTim.Height) / 2);
            txtTim.Width = Math.Max(180, pnTool.Width - xTxt - 16);
            txtTim.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            return pnTool;
        }

        private void BoTriBang(TabPage tab, DataGridView dgv, int x, int y, int cardW, int tabH, Color mauHeader, Color mauChu)
        {
            dgv.Location = new Point(x, y);
            dgv.Size = new Size(cardW, Math.Max(200, tabH - y - 14));
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            DinhDangBang(dgv, mauHeader, mauChu);
        }

        // 5. Dựng thanh Header thương hiệu, nút phẳng và bảng DataGridView
        private Panel TaoThanhHeader(Color mauHeader)
        {
            Panel pnHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 66,
                BackColor = mauHeader
            };

            int viTriChuX = 20;
            Image? anhLogo = TaiAnhLogo();

            if (anhLogo != null)
            {
                try
                {
                    using (Bitmap bmp = new Bitmap(anhLogo))
                    {
                        Icon = Icon.FromHandle(bmp.GetHicon());
                    }
                }
                catch
                {
                }

                Panel pnKhungLogo = new Panel
                {
                    Size = new Size(46, 46),
                    Location = new Point(18, 10),
                    BackColor = Color.White,
                    Padding = new Padding(3)
                };

                PictureBox picLogo = new PictureBox
                {
                    Image = anhLogo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Dock = DockStyle.Fill
                };

                pnKhungLogo.Controls.Add(picLogo);
                pnHeader.Controls.Add(pnKhungLogo);
                viTriChuX = pnKhungLogo.Right + 14;
            }

            Label lbTruong = new Label
            {
                Text = "TRƯỜNG ĐẠI HỌC ĐIỆN LỰC - PHÒNG ĐÀO TẠO & THƯ VIỆN",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(191, 219, 254),
                AutoSize = true,
                Location = new Point(viTriChuX, 11)
            };

            Label lbTieuDe = new Label
            {
                Text = "HỆ THỐNG QUẢN LÝ SINH VIÊN - CẤP THẺ SV & THẺ THƯ VIỆN",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(viTriChuX, 30)
            };

            pnHeader.Controls.Add(lbTruong);
            pnHeader.Controls.Add(lbTieuDe);
            return pnHeader;
        }

        private Image? TaiAnhLogo()
        {
            string[] duongDanThu =
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", "logo.png"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", "logo.jpg"),
                Path.Combine(Directory.GetCurrentDirectory(), "images", "logo.png"),
                Path.Combine(Directory.GetCurrentDirectory(), "images", "logo.jpg")
            };

            foreach (string path in duongDanThu)
            {
                if (File.Exists(path))
                {
                    try
                    {
                        using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                        using (Image imgGoc = Image.FromStream(fs))
                        {
                            return new Bitmap(imgGoc);
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return null;
        }

        private void DinhDangNut(Button btn, Color mauNen)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(mauNen, 0.08f);
            btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(mauNen, 0.16f);
            btn.BackColor = mauNen;
            btn.ForeColor = Color.White;
            btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
        }

        private void DinhDangBang(DataGridView dgv, Color mauHeader, Color mauChu)
        {
            dgv.RowHeadersVisible = false;
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgv.GridColor = Color.FromArgb(226, 232, 240);
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 36;
            dgv.RowTemplate.Height = 30;

            dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = mauHeader,
                ForeColor = Color.White,
                SelectionBackColor = mauHeader,
                SelectionForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Padding = new Padding(6, 0, 6, 0)
            };

            dgv.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = mauChu,
                SelectionBackColor = Color.FromArgb(219, 234, 254),
                SelectionForeColor = mauHeader,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Padding = new Padding(6, 0, 6, 0)
            };

            dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = mauChu,
                SelectionBackColor = Color.FromArgb(219, 234, 254),
                SelectionForeColor = mauHeader
            };
        }

        // 6. Các hàm hỗ trợ dùng chung (xử lý ký tự lọc và định dạng ngày)
        private string EscapeRowFilter(string input)
        {
            return input
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("*", "[*]")
                .Replace("'", "''");
        }

        private void DinhDangCotNgay(DataGridView dgv, params string[] tenCot)
        {
            foreach (string cot in tenCot)
            {
                if (dgv.Columns[cot] is DataGridViewColumn col)
                {
                    col.DefaultCellStyle.Format = "dd/MM/yyyy";
                }
            }
        }

        // 7. Tải dữ liệu tổng hợp Sinh viên cùng tình trạng 2 loại thẻ lên Tab 1
        private void LoadData()
        {
            try
            {
                using (SqlConnection conn = dbHelper.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        SELECT
                            sv.MaSV AS [Mã SV],
                            sv.HoTen AS [Họ Tên],
                            sv.NgaySinh AS [Ngày Sinh],
                            sv.GioiTinh AS [Giới Tính],
                            sv.Lop AS [Lớp],
                            sv.Khoa AS [Khoa],
                            sv.SoDienThoai AS [Số Điện Thoại],
                            sv.Email AS [Email],
                            tsv.MaTheSV AS [Mã Thẻ SV],
                            ISNULL(tsv.TinhTrang, N'Chưa có thẻ') AS [Thẻ SV],
                            tsv.NgayCap AS [Ngày Cấp Thẻ SV],
                            ttv.MaTheTV AS [Mã Thẻ TV],
                            ISNULL(ttv.TinhTrang, N'Chưa có thẻ') AS [Thẻ Thư Viện],
                            ttv.NgayCap AS [Ngày Cấp Thẻ TV],
                            ttv.HanSuDung AS [Ngày Hết Hạn]
                        FROM dbo.SinhVien sv
                        LEFT JOIN dbo.TheSinhVien tsv ON sv.MaSV = tsv.MaSV
                        LEFT JOIN dbo.TheThuVien ttv ON sv.MaSV = ttv.MaSV
                        ORDER BY sv.MaSV";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgvSinhVien.DataSource = dt;
                    }

                    DinhDangCotNgay(dgvSinhVien, "Ngày Sinh", "Ngày Cấp Thẻ SV", "Ngày Cấp Thẻ TV", "Ngày Hết Hạn");
                    ApDungLocSV();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi lấy dữ liệu: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 8. Sinh mã tự động tăng dần (dùng chung cho SV, TSV, TTV)
        private string TaoMa(SqlConnection conn, string tenBang, string tenCot, string tienTo)
        {
            string query = $@"
                SELECT ISNULL(MAX(
                    TRY_CONVERT(INT, SUBSTRING({tenCot}, LEN(@TienTo) + 1, 20))
                ), 0) + 1
                FROM {tenBang}
                WHERE {tenCot} LIKE @TienTo + '%'";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@TienTo", tienTo);
                int so = Convert.ToInt32(cmd.ExecuteScalar());
                return tienTo + so.ToString("D3");
            }
        }

        // 9. Kiểm tra tính hợp lệ dữ liệu sinh viên trước khi lưu
        private bool KiemTraEmailHopLe(string email)
        {
            try
            {
                MailAddress addr = new MailAddress(email);
                int atIndex = email.IndexOf('@');
                return addr.Address == email
                    && atIndex > 0
                    && email.IndexOf('.', atIndex) > atIndex + 1
                    && !email.EndsWith(".");
            }
            catch
            {
                return false;
            }
        }

        private bool KiemTraDuLieu()
        {
            if (string.IsNullOrWhiteSpace(txtTen.Text))
            {
                MessageBox.Show("Vui lòng nhập họ tên sinh viên!", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTen.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtLop.Text))
            {
                MessageBox.Show("Vui lòng nhập lớp!", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtLop.Focus();
                return false;
            }

            if (dtbNgaySinh.Value.Date >= DateTime.Now.Date)
            {
                MessageBox.Show("Ngày sinh không hợp lệ (phải nhỏ hơn ngày hiện tại)!", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dtbNgaySinh.Focus();
                return false;
            }

            string sdt = txtSDT.Text.Trim();
            if (!string.IsNullOrEmpty(sdt) && (sdt.Length != 10 || !sdt.All(char.IsDigit)))
            {
                MessageBox.Show("Số điện thoại phải gồm đúng 10 chữ số!", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSDT.Focus();
                return false;
            }

            string email = txtEmail.Text.Trim();
            if (!string.IsNullOrEmpty(email) && !KiemTraEmailHopLe(email))
            {
                MessageBox.Show("Định dạng email không hợp lệ!", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEmail.Focus();
                return false;
            }

            return true;
        }

        // 10. Xóa trắng ô nhập và xử lý chọn/bỏ chọn dòng trên bảng Sinh viên
        private void XoaTrangInputSV()
        {
            txtMaSV.Clear();
            txtTen.Clear();
            txtLop.Clear();
            txtKhoa.Clear();
            txtSDT.Clear();
            txtEmail.Clear();

            if (GioiTinh.Items.Count > 0) GioiTinh.SelectedIndex = 0;
            dtbNgaySinh.Value = DateTime.Now.AddYears(-18);

            dgvSinhVien.ClearSelection();
            lastClickedRowIndexSV = -1;
        }

        private void dgvSinhVien_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            if (e.RowIndex == lastClickedRowIndexSV)
            {
                XoaTrangInputSV();
                return;
            }

            DataGridViewRow row = dgvSinhVien.Rows[e.RowIndex];

            txtMaSV.Text = row.Cells["Mã SV"].Value?.ToString() ?? "";
            txtTen.Text = row.Cells["Họ Tên"].Value?.ToString() ?? "";
            txtLop.Text = row.Cells["Lớp"].Value?.ToString() ?? "";
            GioiTinh.Text = row.Cells["Giới Tính"].Value?.ToString() ?? "";
            txtKhoa.Text = row.Cells["Khoa"].Value?.ToString() ?? "";
            txtSDT.Text = row.Cells["Số Điện Thoại"].Value?.ToString() ?? "";
            txtEmail.Text = row.Cells["Email"].Value?.ToString() ?? "";

            if (DateTime.TryParse(row.Cells["Ngày Sinh"].Value?.ToString(), out DateTime ngaySinh))
                dtbNgaySinh.Value = ngaySinh;

            lastClickedRowIndexSV = e.RowIndex;
        }

        // 11. Chức năng Thêm sinh viên mới
        private void btnThem_Click(object? sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtMaSV.Text))
            {
                MessageBox.Show("Vui lòng nhấn Làm mới trước khi thêm sinh viên mới!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!KiemTraDuLieu()) return;

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string sdt = txtSDT.Text.Trim();

                    if (!string.IsNullOrEmpty(sdt))
                    {
                        string checkQuery = "SELECT COUNT(*) FROM dbo.SinhVien WHERE SoDienThoai = @CheckSDT";
                        using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@CheckSDT", sdt);
                            if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                            {
                                MessageBox.Show("Số điện thoại này đã tồn tại trong hệ thống! Vui lòng kiểm tra lại.", "Cảnh báo trùng lặp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                txtSDT.Focus();
                                return;
                            }
                        }
                    }

                    string maSV = TaoMa(conn, "dbo.SinhVien", "MaSV", "SV");

                    string sqlSV = @"
                        INSERT INTO dbo.SinhVien (MaSV, HoTen, NgaySinh, GioiTinh, Lop, Khoa, SoDienThoai, Email)
                        VALUES (@MaSV, @HoTen, @NgaySinh, @GioiTinh, @Lop, @Khoa, @SoDienThoai, @Email)";

                    using (SqlCommand cmd = new SqlCommand(sqlSV, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaSV", maSV);
                        cmd.Parameters.AddWithValue("@HoTen", txtTen.Text.Trim());
                        cmd.Parameters.AddWithValue("@NgaySinh", dtbNgaySinh.Value.Date);
                        cmd.Parameters.AddWithValue("@GioiTinh", GioiTinh.Text);
                        cmd.Parameters.AddWithValue("@Lop", txtLop.Text.Trim());
                        cmd.Parameters.AddWithValue("@Khoa", string.IsNullOrWhiteSpace(txtKhoa.Text) ? (object)DBNull.Value : txtKhoa.Text.Trim());
                        cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(sdt) ? (object)DBNull.Value : sdt);
                        cmd.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(txtEmail.Text) ? (object)DBNull.Value : txtEmail.Text.Trim());

                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("Thêm sinh viên thành công!\nMã SV: " + maSV, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    txtTimSV.Clear();
                    XoaTrangInputSV();
                    LoadData();
                    LoadComboBoxMaSV();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi thêm sinh viên: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 12. Chức năng Cập nhật thông tin sinh viên
        private void btnSua_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaSV.Text))
            {
                MessageBox.Show("Vui lòng chọn sinh viên cần sửa từ danh sách bên dưới!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!KiemTraDuLieu()) return;

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string sdt = txtSDT.Text.Trim();

                    if (!string.IsNullOrEmpty(sdt))
                    {
                        string checkQuery = "SELECT COUNT(*) FROM dbo.SinhVien WHERE SoDienThoai = @CheckSDT AND MaSV <> @MaSV";
                        using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@CheckSDT", sdt);
                            checkCmd.Parameters.AddWithValue("@MaSV", txtMaSV.Text.Trim());
                            if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                            {
                                MessageBox.Show("Số điện thoại này đã thuộc về một sinh viên khác!", "Cảnh báo trùng lặp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                txtSDT.Focus();
                                return;
                            }
                        }
                    }

                    string sqlSV = @"
                        UPDATE dbo.SinhVien
                        SET HoTen = @HoTen,
                            NgaySinh = @NgaySinh,
                            GioiTinh = @GioiTinh,
                            Lop = @Lop,
                            Khoa = @Khoa,
                            SoDienThoai = @SoDienThoai,
                            Email = @Email
                        WHERE MaSV = @MaSV";

                    using (SqlCommand cmd = new SqlCommand(sqlSV, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaSV", txtMaSV.Text.Trim());
                        cmd.Parameters.AddWithValue("@HoTen", txtTen.Text.Trim());
                        cmd.Parameters.AddWithValue("@NgaySinh", dtbNgaySinh.Value.Date);
                        cmd.Parameters.AddWithValue("@GioiTinh", GioiTinh.Text);
                        cmd.Parameters.AddWithValue("@Lop", txtLop.Text.Trim());
                        cmd.Parameters.AddWithValue("@Khoa", string.IsNullOrWhiteSpace(txtKhoa.Text) ? (object)DBNull.Value : txtKhoa.Text.Trim());
                        cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(sdt) ? (object)DBNull.Value : sdt);
                        cmd.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(txtEmail.Text) ? (object)DBNull.Value : txtEmail.Text.Trim());

                        if (cmd.ExecuteNonQuery() == 0)
                            throw new Exception("Không tìm thấy sinh viên!");
                    }

                    MessageBox.Show("Cập nhật thông tin sinh viên thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    XoaTrangInputSV();
                    LoadData();
                    LoadComboBoxMaSV();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi sửa: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 13. Chức năng Xóa sinh viên và toàn bộ thẻ liên quan (dùng Transaction)
        private void btnXoa_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaSV.Text))
            {
                MessageBox.Show("Vui lòng chọn sinh viên cần xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string maSV = txtMaSV.Text.Trim();
            DialogResult result = MessageBox.Show(
                "Bạn có chắc chắn muốn xóa sinh viên " + maSV + " và toàn bộ các thẻ liên quan không?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return;

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    using (SqlTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            using (SqlCommand cmdTSV = new SqlCommand("DELETE FROM dbo.TheSinhVien WHERE MaSV = @MaSV", conn, tran))
                            {
                                cmdTSV.Parameters.AddWithValue("@MaSV", maSV);
                                cmdTSV.ExecuteNonQuery();
                            }

                            using (SqlCommand cmdTTV = new SqlCommand("DELETE FROM dbo.TheThuVien WHERE MaSV = @MaSV", conn, tran))
                            {
                                cmdTTV.Parameters.AddWithValue("@MaSV", maSV);
                                cmdTTV.ExecuteNonQuery();
                            }

                            int kqSV;
                            using (SqlCommand cmdSV = new SqlCommand("DELETE FROM dbo.SinhVien WHERE MaSV = @MaSV", conn, tran))
                            {
                                cmdSV.Parameters.AddWithValue("@MaSV", maSV);
                                kqSV = cmdSV.ExecuteNonQuery();
                            }

                            if (kqSV > 0)
                            {
                                tran.Commit();
                                MessageBox.Show("Xóa sinh viên thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                XoaTrangInputSV();
                                LoadData();
                                LoadTheSVData();
                                LoadTheTVData();
                                LoadComboBoxMaSV();
                            }
                            else
                            {
                                tran.Rollback();
                                MessageBox.Show("Không tìm thấy sinh viên!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 14. Tải danh sách Sinh viên lên ComboBox chọn mã ở Tab 2 và Tab 3
        private void LoadComboBoxMaSV()
        {
            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "SELECT MaSV, (MaSV + N' - ' + HoTen) AS HienThi FROM dbo.SinhVien ORDER BY MaSV";
                    DataTable dt = new DataTable();

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        dt.Load(reader);
                    }

                    cboMaSV_TSV.DataSource = dt;
                    cboMaSV_TSV.DisplayMember = "HienThi";
                    cboMaSV_TSV.ValueMember = "MaSV";

                    DataTable dt2 = dt.Copy();
                    cboMaSV_TTV.DataSource = dt2;
                    cboMaSV_TTV.DisplayMember = "HienThi";
                    cboMaSV_TTV.ValueMember = "MaSV";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi tải danh sách mã sinh viên: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 15. Lọc tìm kiếm tức thời và làm mới Tab 1
        private void ApDungLocSV()
        {
            if (dgvSinhVien.DataSource is DataTable dt)
            {
                try
                {
                    string kw = EscapeRowFilter(txtTimSV.Text.Trim());
                    dt.DefaultView.RowFilter = string.IsNullOrEmpty(kw) ? "" :
                        $"[Mã SV] LIKE '%{kw}%' OR [Họ Tên] LIKE '%{kw}%' OR [Lớp] LIKE '%{kw}%' OR " +
                        $"ISNULL([Khoa], '') LIKE '%{kw}%' OR ISNULL([Số Điện Thoại], '') LIKE '%{kw}%' OR " +
                        $"ISNULL([Mã Thẻ SV], '') LIKE '%{kw}%' OR ISNULL([Thẻ SV], 'Chưa có thẻ') LIKE '%{kw}%' OR " +
                        $"ISNULL([Mã Thẻ TV], '') LIKE '%{kw}%' OR ISNULL([Thẻ Thư Viện], 'Chưa có thẻ') LIKE '%{kw}%'";
                }
                catch
                {
                    dt.DefaultView.RowFilter = "";
                }

                dgvSinhVien.ClearSelection();
                lastClickedRowIndexSV = -1;
            }
        }

        private void txtTimSV_TextChanged(object? sender, EventArgs e)
        {
            ApDungLocSV();
        }

        private void btnHienThi_Click(object? sender, EventArgs e)
        {
            btnLamMoi_Click(sender, e);
        }

        private void btnLamMoi_Click(object? sender, EventArgs e)
        {
            txtTimSV.Clear();
            XoaTrangInputSV();
            LoadData();
        }
    }
}