using System;
using System.Data;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp
{
    public partial class Form1
    {
        // 1. Khai báo biến dùng riêng cho Tab 3 (Thẻ thư viện)
        private int lastClickedRowIndexTTV = -1;
        private TextBox txtTimTTV = new TextBox();

        // 2. Chức năng Cấp thẻ thư viện mới
        private void btnThemTTV_Click(object? sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtMaTheTV.Text))
            {
                MessageBox.Show("Vui lòng nhấn Làm mới trước khi cấp thẻ thư viện mới!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (cboMaSV_TTV.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn mã sinh viên!", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dtpHanSD_TTV.Value.Date < dtpNgayCapTTV.Value.Date)
            {
                MessageBox.Show("Hạn sử dụng thẻ thư viện phải sau hoặc bằng ngày cấp!", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string maSV = cboMaSV_TTV.SelectedValue.ToString()!.Trim();

                    string checkCard = "SELECT COUNT(*) FROM dbo.TheThuVien WHERE MaSV = @MaSV";
                    using (SqlCommand checkCmd = new SqlCommand(checkCard, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@MaSV", maSV);
                        if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Sinh viên " + maSV + " đã được cấp thẻ thư viện rồi!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    string maTheTV = TaoMa(conn, "dbo.TheThuVien", "MaTheTV", "TTV");

                    string query = @"
                        INSERT INTO dbo.TheThuVien (MaTheTV, MaSV, NgayCap, HanSuDung, TinhTrang)
                        VALUES (@MaTheTV, @MaSV, @NgayCap, @HanSuDung, @TinhTrang)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaTheTV", maTheTV);
                        cmd.Parameters.AddWithValue("@MaSV", maSV);
                        cmd.Parameters.AddWithValue("@NgayCap", dtpNgayCapTTV.Value.Date);
                        cmd.Parameters.AddWithValue("@HanSuDung", dtpHanSD_TTV.Value.Date);
                        cmd.Parameters.AddWithValue("@TinhTrang", cboTinhTrangTTV.Text);

                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("Cấp thẻ thư viện thành công!\nMã thẻ: " + maTheTV, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtTimTTV.Clear();
                    XoaTrangInputTTV();
                    LoadTheTVData();
                    LoadData();
                }
                catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                {
                    MessageBox.Show("Sinh viên này đã có thẻ thư viện hoặc mã thẻ bị trùng!", "Cảnh báo trùng lặp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi cấp thẻ thư viện: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 3. Chức năng Cập nhật thông tin thẻ thư viện
        private void btnSuaTTV_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaTheTV.Text))
            {
                MessageBox.Show("Vui lòng chọn thẻ thư viện cần cập nhật!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (dtpHanSD_TTV.Value.Date < dtpNgayCapTTV.Value.Date)
            {
                MessageBox.Show("Hạn sử dụng thẻ thư viện phải sau hoặc bằng ngày cấp!", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = @"
                        UPDATE dbo.TheThuVien
                        SET NgayCap = @NgayCap,
                            HanSuDung = @HanSuDung,
                            TinhTrang = @TinhTrang
                        WHERE MaTheTV = @MaTheTV";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaTheTV", txtMaTheTV.Text.Trim());
                        cmd.Parameters.AddWithValue("@NgayCap", dtpNgayCapTTV.Value.Date);
                        cmd.Parameters.AddWithValue("@HanSuDung", dtpHanSD_TTV.Value.Date);
                        cmd.Parameters.AddWithValue("@TinhTrang", cboTinhTrangTTV.Text);

                        if (cmd.ExecuteNonQuery() > 0)
                        {
                            MessageBox.Show("Cập nhật thẻ thư viện thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            XoaTrangInputTTV();
                            LoadTheTVData();
                            LoadData();
                        }
                        else
                        {
                            MessageBox.Show("Không tìm thấy mã thẻ thư viện cần sửa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi sửa thẻ thư viện: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 4. Chức năng Xóa thẻ thư viện
        private void btnXoaTTV_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaTheTV.Text))
            {
                MessageBox.Show("Vui lòng chọn thẻ thư viện cần xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult result = MessageBox.Show(
                "Bạn có chắc chắn muốn xóa thẻ thư viện " + txtMaTheTV.Text + " không?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return;

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "DELETE FROM dbo.TheThuVien WHERE MaTheTV = @MaTheTV";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaTheTV", txtMaTheTV.Text.Trim());

                        if (cmd.ExecuteNonQuery() > 0)
                        {
                            MessageBox.Show("Xóa thẻ thư viện thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            XoaTrangInputTTV();
                            LoadTheTVData();
                            LoadData();
                        }
                        else
                        {
                            MessageBox.Show("Không tìm thấy thẻ thư viện!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa thẻ thư viện: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 5. Xóa trắng ô nhập và xử lý chọn/bỏ chọn dòng trên bảng Thẻ thư viện
        private void XoaTrangInputTTV()
        {
            txtMaTheTV.Clear();
            cboMaSV_TTV.Enabled = true;

            if (cboTinhTrangTTV.Items.Count > 0) cboTinhTrangTTV.SelectedIndex = 0;

            dtpNgayCapTTV.Value = DateTime.Now;
            dtpHanSD_TTV.Value = DateTime.Now.AddYears(4);

            dgvTheTV.ClearSelection();
            lastClickedRowIndexTTV = -1;
        }

        private void dgvTheTV_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            if (e.RowIndex == lastClickedRowIndexTTV)
            {
                XoaTrangInputTTV();
                return;
            }

            DataGridViewRow row = dgvTheTV.Rows[e.RowIndex];

            txtMaTheTV.Text = row.Cells["Mã Thẻ TV"].Value?.ToString();
            cboMaSV_TTV.SelectedValue = row.Cells["Mã SV"].Value?.ToString() ?? "";
            cboMaSV_TTV.Enabled = false;
            cboTinhTrangTTV.Text = row.Cells["Tình Trạng"].Value?.ToString();

            if (DateTime.TryParse(row.Cells["Ngày Cấp"].Value?.ToString(), out DateTime ngayCap))
                dtpNgayCapTTV.Value = ngayCap;

            if (DateTime.TryParse(row.Cells["Hạn Sử Dụng"].Value?.ToString(), out DateTime hanSD))
                dtpHanSD_TTV.Value = hanSD;

            lastClickedRowIndexTTV = e.RowIndex;
        }

        // 6. Tải danh sách Thẻ thư viện từ SQL Server
        private void LoadTheTVData()
        {
            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT MaTheTV AS [Mã Thẻ TV],
                               MaSV AS [Mã SV],
                               NgayCap AS [Ngày Cấp],
                               HanSuDung AS [Hạn Sử Dụng],
                               TinhTrang AS [Tình Trạng]
                        FROM dbo.TheThuVien
                        ORDER BY MaTheTV";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgvTheTV.DataSource = dt;
                    }

                    DinhDangCotNgay(dgvTheTV, "Ngày Cấp", "Hạn Sử Dụng");
                    ApDungLocTTV();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi tải dữ liệu thẻ thư viện: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 7. Lọc tìm kiếm tức thời và làm mới Tab 3
        private void ApDungLocTTV()
        {
            if (dgvTheTV.DataSource is DataTable dt)
            {
                try
                {
                    string kw = EscapeRowFilter(txtTimTTV.Text.Trim());
                    dt.DefaultView.RowFilter = string.IsNullOrEmpty(kw) ? "" :
                        $"[Mã Thẻ TV] LIKE '%{kw}%' OR [Mã SV] LIKE '%{kw}%' OR [Tình Trạng] LIKE '%{kw}%'";
                }
                catch
                {
                    dt.DefaultView.RowFilter = "";
                }

                dgvTheTV.ClearSelection();
                lastClickedRowIndexTTV = -1;
            }
        }

        private void btnLamMoiTTV_Click(object? sender, EventArgs e)
        {
            txtTimTTV.Clear();
            XoaTrangInputTTV();
            LoadTheTVData();
        }

        private void txtTimTTV_TextChanged(object? sender, EventArgs e)
        {
            ApDungLocTTV();
        }
    }
}