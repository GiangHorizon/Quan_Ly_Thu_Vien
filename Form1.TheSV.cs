using System;
using System.Data;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp
{
    public partial class Form1
    {
        // 1. Khai báo biến dùng riêng cho Tab 2 (Thẻ sinh viên)
        private int lastClickedRowIndexTSV = -1;
        private TextBox txtTimTSV = new TextBox();

        // 2. Chức năng Cấp thẻ sinh viên mới
        private void btnThemTSV_Click(object? sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtMaTheSV.Text))
            {
                MessageBox.Show("Vui lòng nhấn Làm mới trước khi cấp thẻ sinh viên mới!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (cboMaSV_TSV.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn mã sinh viên cần cấp thẻ!", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string maSV = cboMaSV_TSV.SelectedValue.ToString()!.Trim();

                    string checkCard = "SELECT COUNT(*) FROM dbo.TheSinhVien WHERE MaSV = @MaSV";
                    using (SqlCommand checkCmd = new SqlCommand(checkCard, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@MaSV", maSV);
                        if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Sinh viên " + maSV + " đã được cấp thẻ sinh viên rồi!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    string maTheSV = TaoMa(conn, "dbo.TheSinhVien", "MaTheSV", "TSV");

                    string query = @"
                        INSERT INTO dbo.TheSinhVien (MaTheSV, MaSV, NgayCap, TinhTrang, GhiChu)
                        VALUES (@MaTheSV, @MaSV, @NgayCap, @TinhTrang, @GhiChu)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaTheSV", maTheSV);
                        cmd.Parameters.AddWithValue("@MaSV", maSV);
                        cmd.Parameters.AddWithValue("@NgayCap", dtpNgayCapTSV.Value.Date);
                        cmd.Parameters.AddWithValue("@TinhTrang", cboTinhTrangTSV.Text);
                        cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(txtGhiChuTSV.Text) ? (object)DBNull.Value : txtGhiChuTSV.Text.Trim());

                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("Cấp thẻ sinh viên thành công!\nMã thẻ: " + maTheSV, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtTimTSV.Clear();
                    XoaTrangInputTSV();
                    LoadTheSVData();
                    LoadData();
                }
                catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                {
                    MessageBox.Show("Sinh viên này đã có thẻ sinh viên hoặc mã thẻ bị trùng!", "Cảnh báo trùng lặp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi cấp thẻ SV: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 3. Chức năng Cập nhật thông tin thẻ sinh viên
        private void btnSuaTSV_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaTheSV.Text))
            {
                MessageBox.Show("Vui lòng chọn thẻ sinh viên cần cập nhật từ danh sách!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = @"
                        UPDATE dbo.TheSinhVien
                        SET NgayCap = @NgayCap,
                            TinhTrang = @TinhTrang,
                            GhiChu = @GhiChu
                        WHERE MaTheSV = @MaTheSV";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaTheSV", txtMaTheSV.Text.Trim());
                        cmd.Parameters.AddWithValue("@NgayCap", dtpNgayCapTSV.Value.Date);
                        cmd.Parameters.AddWithValue("@TinhTrang", cboTinhTrangTSV.Text);
                        cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(txtGhiChuTSV.Text) ? (object)DBNull.Value : txtGhiChuTSV.Text.Trim());

                        if (cmd.ExecuteNonQuery() > 0)
                        {
                            MessageBox.Show("Cập nhật thẻ sinh viên thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            XoaTrangInputTSV();
                            LoadTheSVData();
                            LoadData();
                        }
                        else
                        {
                            MessageBox.Show("Không tìm thấy mã thẻ sinh viên cần sửa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi sửa thẻ SV: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 4. Chức năng Xóa thẻ sinh viên
        private void btnXoaTSV_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaTheSV.Text))
            {
                MessageBox.Show("Vui lòng chọn thẻ sinh viên cần xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult result = MessageBox.Show(
                "Bạn có chắc chắn muốn xóa thẻ sinh viên " + txtMaTheSV.Text + " không?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return;

            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "DELETE FROM dbo.TheSinhVien WHERE MaTheSV = @MaTheSV";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaTheSV", txtMaTheSV.Text.Trim());

                        if (cmd.ExecuteNonQuery() > 0)
                        {
                            MessageBox.Show("Xóa thẻ sinh viên thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            XoaTrangInputTSV();
                            LoadTheSVData();
                            LoadData();
                        }
                        else
                        {
                            MessageBox.Show("Không tìm thấy thẻ sinh viên!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa thẻ SV: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 5. Xóa trắng ô nhập và xử lý chọn/bỏ chọn dòng trên bảng Thẻ sinh viên
        private void XoaTrangInputTSV()
        {
            txtMaTheSV.Clear();
            txtGhiChuTSV.Clear();
            cboMaSV_TSV.Enabled = true;

            if (cboTinhTrangTSV.Items.Count > 0) cboTinhTrangTSV.SelectedIndex = 0;
            dtpNgayCapTSV.Value = DateTime.Now;

            dgvTheSV.ClearSelection();
            lastClickedRowIndexTSV = -1;
        }

        private void dgvTheSV_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            if (e.RowIndex == lastClickedRowIndexTSV)
            {
                XoaTrangInputTSV();
                return;
            }

            DataGridViewRow row = dgvTheSV.Rows[e.RowIndex];

            txtMaTheSV.Text = row.Cells["Mã Thẻ SV"].Value?.ToString();
            cboMaSV_TSV.SelectedValue = row.Cells["Mã SV"].Value?.ToString() ?? "";
            cboMaSV_TSV.Enabled = false;
            cboTinhTrangTSV.Text = row.Cells["Tình Trạng"].Value?.ToString();
            txtGhiChuTSV.Text = row.Cells["Ghi Chú"].Value?.ToString();

            if (DateTime.TryParse(row.Cells["Ngày Cấp"].Value?.ToString(), out DateTime ngayCap))
                dtpNgayCapTSV.Value = ngayCap;

            lastClickedRowIndexTSV = e.RowIndex;
        }

        // 6. Tải danh sách Thẻ sinh viên từ SQL Server
        private void LoadTheSVData()
        {
            using (SqlConnection conn = dbHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT MaTheSV AS [Mã Thẻ SV],
                               MaSV AS [Mã SV],
                               NgayCap AS [Ngày Cấp],
                               TinhTrang AS [Tình Trạng],
                               GhiChu AS [Ghi Chú]
                        FROM dbo.TheSinhVien
                        ORDER BY MaTheSV";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgvTheSV.DataSource = dt;
                    }

                    DinhDangCotNgay(dgvTheSV, "Ngày Cấp");
                    ApDungLocTSV();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi tải dữ liệu thẻ SV: " + ex.Message, "Thông báo lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 7. Lọc tìm kiếm tức thời và làm mới Tab 2
        private void ApDungLocTSV()
        {
            if (dgvTheSV.DataSource is DataTable dt)
            {
                try
                {
                    string kw = EscapeRowFilter(txtTimTSV.Text.Trim());
                    dt.DefaultView.RowFilter = string.IsNullOrEmpty(kw) ? "" :
                        $"[Mã Thẻ SV] LIKE '%{kw}%' OR [Mã SV] LIKE '%{kw}%' OR [Tình Trạng] LIKE '%{kw}%' OR ISNULL([Ghi Chú], '') LIKE '%{kw}%'";
                }
                catch
                {
                    dt.DefaultView.RowFilter = "";
                }

                dgvTheSV.ClearSelection();
                lastClickedRowIndexTSV = -1;
            }
        }

        private void btnLamMoiTSV_Click(object? sender, EventArgs e)
        {
            txtTimTSV.Clear();
            XoaTrangInputTSV();
            LoadTheSVData();
        }

        private void txtTimTSV_TextChanged(object? sender, EventArgs e)
        {
            ApDungLocTSV();
        }
    }
}