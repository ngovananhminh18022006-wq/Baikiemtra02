using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace DeviceManagerApp
{
    // =========================================================================
    // 1. MODEL: ĐỐI TƯỢNG THIẾT BỊ ĐIỆN TỬ
    // =========================================================================
    public class Device : INotifyPropertyChanged
    {
        private string _deviceId;
        private string _deviceName;
        private string _category;
        private decimal _price;
        private int _quantity;

        public string DeviceId
        {
            get => _deviceId;
            set { _deviceId = value; OnPropertyChanged(nameof(DeviceId)); }
        }

        public string DeviceName
        {
            get => _deviceName;
            set { _deviceName = value; OnPropertyChanged(nameof(DeviceName)); }
        }

        public string Category
        {
            get => _category;
            set { _category = value; OnPropertyChanged(nameof(Category)); }
        }

        public decimal Price
        {
            get => _price;
            set { _price = value; OnPropertyChanged(nameof(Price)); }
        }

        public int Quantity
        {
            get => _quantity;
            set { _quantity = value; OnPropertyChanged(nameof(Quantity)); }
        }

        // Sự kiện giúp BindingList tự động cập nhật giao diện khi thuộc tính thay đổi
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // =========================================================================
    // 2. FORM CHÍNH: QUẢN LÝ DANH MỤC THIẾT BỊ
    // =========================================================================
    public partial class frmDeviceManager : Form
    {
        // Khai báo các Controls theo đúng yêu cầu đề bài
        private GroupBox grpInput;
        private TextBox txtDeviceId;
        private TextBox txtDeviceName;
        private ComboBox cboCategory;
        private TextBox txtPrice;
        private NumericUpDown numQuantity;

        private Button btnAdd;
        private Button btnUpdate;
        private Button btnDelete;
        private Button btnClear;

        private DataGridView dgvDevices;
        private ErrorProvider errorProvider1;

        // Khai báo nguồn dữ liệu cho Data Binding 2 chiều
        private BindingList<Device> _deviceList;
        private BindingSource _bindingSource;
        private int _autoIdCounter = 1; // Biến đếm tạo mã tự động

        public frmDeviceManager()
        {
            // Khởi tạo giao diện bằng code (thay thế cho việc kéo thả thủ công)
            InitializeCustomUI();

            // Khởi tạo dữ liệu và cấu hình DataGridView
            SetupDataGridView();
            SetupDataBinding();
            LoadSampleData();
            ClearInputs();
        }

        // ---------------------------------------------------------------------
        // KHỞI TẠO GIAO DIỆN (UI CONTROLS)
        // ---------------------------------------------------------------------
        private void InitializeCustomUI()
        {
            this.Text = "Quản Lý Danh Mục Thiết Bị Điện Tử";
            this.Size = new Size(850, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 10F, FontStyle.Regular);

            errorProvider1 = new ErrorProvider();
            errorProvider1.BlinkStyle = ErrorBlinkStyle.NeverBlink;

            // 1. Group Input
            grpInput = new GroupBox()
            {
                Text = "Thông tin thiết bị",
                Location = new Point(20, 15),
                Size = new Size(790, 175)
            };
            this.Controls.Add(grpInput);

            // Mã thiết bị
            grpInput.Controls.Add(new Label() { Text = "Mã thiết bị:", Location = new Point(20, 35), AutoSize = true });
            txtDeviceId = new TextBox() { Location = new Point(130, 32), Width = 200, ReadOnly = true, BackColor = Color.WhiteSmoke };
            grpInput.Controls.Add(txtDeviceId);

            // Tên thiết bị
            grpInput.Controls.Add(new Label() { Text = "Tên thiết bị:", Location = new Point(20, 80), AutoSize = true });
            txtDeviceName = new TextBox() { Location = new Point(130, 77), Width = 230 };
            grpInput.Controls.Add(txtDeviceName);

            // Loại thiết bị
            grpInput.Controls.Add(new Label() { Text = "Loại thiết bị:", Location = new Point(20, 125), AutoSize = true });
            cboCategory = new ComboBox()
            {
                Location = new Point(130, 122),
                Width = 230,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cboCategory.Items.AddRange(new string[] { "Điện thoại", "Laptop", "Máy tính bảng", "Phụ kiện", "Âm thanh" });
            grpInput.Controls.Add(cboCategory);

            // Đơn giá
            grpInput.Controls.Add(new Label() { Text = "Đơn giá (VNĐ):", Location = new Point(420, 35), AutoSize = true });
            txtPrice = new TextBox() { Location = new Point(540, 32), Width = 210 };
            grpInput.Controls.Add(txtPrice);

            // Số lượng tồn
            grpInput.Controls.Add(new Label() { Text = "Số lượng tồn:", Location = new Point(420, 80), AutoSize = true });
            numQuantity = new NumericUpDown()
            {
                Location = new Point(540, 77),
                Width = 210,
                Minimum = 0,
                Maximum = 100000
            };
            grpInput.Controls.Add(numQuantity);

            // 2. Khu vực nút chức năng
            btnAdd = new Button() { Text = "Thêm mới", Location = new Point(20, 205), Size = new Size(110, 38), BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnUpdate = new Button() { Text = "Cập nhật", Location = new Point(145, 205), Size = new Size(110, 38), BackColor = Color.FromArgb(0, 123, 255), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnDelete = new Button() { Text = "Xóa", Location = new Point(270, 205), Size = new Size(110, 38), BackColor = Color.FromArgb(220, 53, 69), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnClear = new Button() { Text = "Làm mới / Hủy", Location = new Point(395, 205), Size = new Size(130, 38), BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };

            this.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            // Gán sự kiện Click cho các nút
            btnAdd.Click += BtnAdd_Click;
            btnUpdate.Click += BtnUpdate_Click;
            btnDelete.Click += BtnDelete_Click;
            btnClear.Click += BtnClear_Click;

            // 3. DataGridView hiển thị
            dgvDevices = new DataGridView()
            {
                Location = new Point(20, 260),
                Size = new Size(790, 260),
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.Fixed3D
            };
            this.Controls.Add(dgvDevices);
        }

        // ---------------------------------------------------------------------
        // YÊU CẦU 1: CẤU HÌNH DATAGRIDVIEW THỦ CÔNG BẰNG CODE
        // ---------------------------------------------------------------------
        private void SetupDataGridView()
        {
            dgvDevices.AutoGenerateColumns = false; // Bắt buộc không tự sinh cột
            dgvDevices.SelectionMode = DataGridViewSelectionMode.FullRowSelect; // Chọn nguyên dòng
            dgvDevices.MultiSelect = false; // Chỉ chọn 1 dòng tại 1 thời điểm
            dgvDevices.ReadOnly = true; // Không cho sửa trực tiếp trên lưới
            dgvDevices.AllowUserToAddRows = false; // Ẩn dòng trống cuối cùng
            dgvDevices.RowHeadersVisible = false; // Ẩn cột header thừa bên trái
            dgvDevices.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; // Phân bổ tỷ lệ cột

            // Xóa cột cũ nếu có và thêm cột mới thủ công
            dgvDevices.Columns.Clear();

            DataGridViewTextBoxColumn colId = new DataGridViewTextBoxColumn()
            {
                DataPropertyName = "DeviceId",
                HeaderText = "Mã Thiết Bị",
                FillWeight = 15
            };

            DataGridViewTextBoxColumn colName = new DataGridViewTextBoxColumn()
            {
                DataPropertyName = "DeviceName",
                HeaderText = "Tên Thiết Bị",
                FillWeight = 35
            };

            DataGridViewTextBoxColumn colCategory = new DataGridViewTextBoxColumn()
            {
                DataPropertyName = "Category",
                HeaderText = "Loại Thiết Bị",
                FillWeight = 20
            };

            DataGridViewTextBoxColumn colPrice = new DataGridViewTextBoxColumn()
            {
                DataPropertyName = "Price",
                HeaderText = "Đơn Giá",
                FillWeight = 18
            };
            // Định dạng tiền tệ (VD: 15,000,000 đ) và căn phải
            colPrice.DefaultCellStyle.Format = "#,##0 'đ'";
            colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            DataGridViewTextBoxColumn colQuantity = new DataGridViewTextBoxColumn()
            {
                DataPropertyName = "Quantity",
                HeaderText = "Tồn Kho",
                FillWeight = 12
            };
            colQuantity.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgvDevices.Columns.AddRange(new DataGridViewColumn[] { colId, colName, colCategory, colPrice, colQuantity });
        }

        // ---------------------------------------------------------------------
        // YÊU CẦU 1 & 3: ĐỒNG BỘ DATA BINDING 2 CHIỀU
        // ---------------------------------------------------------------------
        private void SetupDataBinding()
        {
            _deviceList = new BindingList<Device>();
            _bindingSource = new BindingSource();
            _bindingSource.DataSource = _deviceList;

            // Gắn BindingSource vào DataGridView
            dgvDevices.DataSource = _bindingSource;

            // Sự kiện khi chọn dòng trên Grid -> Đổ ngược dữ liệu lên Form
            dgvDevices.SelectionChanged += DgvDevices_SelectionChanged;
        }

        private void DgvDevices_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvDevices.CurrentRow != null && dgvDevices.CurrentRow.DataBoundItem is Device selectedDevice)
            {
                errorProvider1.Clear(); // Xóa cảnh báo lỗi cũ nếu có
                txtDeviceId.Text = selectedDevice.DeviceId;
                txtDeviceName.Text = selectedDevice.DeviceName;
                cboCategory.SelectedItem = selectedDevice.Category;
                txtPrice.Text = selectedDevice.Price.ToString("0"); // Hiển thị số nguyên cho dễ sửa
                numQuantity.Value = selectedDevice.Quantity;
            }
        }

        // Tạo dữ liệu mẫu ban đầu để dễ kiểm thử
        private void LoadSampleData()
        {
            _deviceList.Add(new Device { DeviceId = GenerateNextId(), DeviceName = "iPhone 15 Pro Max", Category = "Điện thoại", Price = 29500000, Quantity = 15 });
            _deviceList.Add(new Device { DeviceId = GenerateNextId(), DeviceName = "MacBook Air M2", Category = "Laptop", Price = 24990000, Quantity = 8 });
            _deviceList.Add(new Device { DeviceId = GenerateNextId(), DeviceName = "Tai nghe AirPods Pro 2", Category = "Âm thanh", Price = 5490000, Quantity = 30 });
        }

        private string GenerateNextId()
        {
            string id = $"TB{_autoIdCounter:D3}"; // Định dạng TB001, TB002...
            _autoIdCounter++;
            return id;
        }

        // ---------------------------------------------------------------------
        // YÊU CẦU 2: KIỂM SOÁT DỮ LIỆU ĐẦU VÀO (VALIDATION)
        // ---------------------------------------------------------------------
        private bool ValidateInput(out decimal validPrice)
        {
            bool isValid = true;
            validPrice = 0;
            errorProvider1.Clear();

            // 1. Kiểm tra Tên thiết bị
            if (string.IsNullOrWhiteSpace(txtDeviceName.Text))
            {
                errorProvider1.SetError(txtDeviceName, "Tên thiết bị không được để trống!");
                isValid = false;
            }

            // 2. Kiểm tra Loại thiết bị
            if (cboCategory.SelectedIndex == -1 || cboCategory.SelectedItem == null)
            {
                errorProvider1.SetError(cboCategory, "Vui lòng chọn loại thiết bị!");
                isValid = false;
            }

            // 3. Kiểm tra Đơn giá
            if (!decimal.TryParse(txtPrice.Text.Trim(), out validPrice) || validPrice < 0)
            {
                errorProvider1.SetError(txtPrice, "Đơn giá phải là số hợp lệ và lớn hơn hoặc bằng 0!");
                isValid = false;
            }

            return isValid;
        }

        // ---------------------------------------------------------------------
        // XỬ LÝ CÁC NÚT CHỨC NĂNG (THÊM, SỬA, XÓA, LÀM MỚI)
        // ---------------------------------------------------------------------
        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput(out decimal price)) return;

            Device newDevice = new Device
            {
                DeviceId = GenerateNextId(),
                DeviceName = txtDeviceName.Text.Trim(),
                Category = cboCategory.SelectedItem.ToString(),
                Price = price,
                Quantity = (int)numQuantity.Value
            };

            // Thêm vào BindingList -> Tự động hiển thị ngay lên DataGridView
            _deviceList.Add(newDevice);

            // Chọn dòng vừa thêm và thông báo
            dgvDevices.ClearSelection();
            dgvDevices.Rows[dgvDevices.Rows.Count - 1].Selected = true;
            MessageBox.Show("Thêm thiết bị mới thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (dgvDevices.CurrentRow == null || !(dgvDevices.CurrentRow.DataBoundItem is Device currentDevice))
            {
                MessageBox.Show("Vui lòng chọn một thiết bị trên danh sách để cập nhật!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!ValidateInput(out decimal price)) return;

            // Cập nhật trực tiếp vào đối tượng đang binding -> Grid tự động cập nhật nhờ INotifyPropertyChanged
            currentDevice.DeviceName = txtDeviceName.Text.Trim();
            currentDevice.Category = cboCategory.SelectedItem.ToString();
            currentDevice.Price = price;
            currentDevice.Quantity = (int)numQuantity.Value;

            // Ép BindingSource làm mới lại giao diện dòng hiện tại
            _bindingSource.ResetCurrentItem();

            MessageBox.Show("Cập nhật thông tin thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvDevices.CurrentRow == null || !(dgvDevices.CurrentRow.DataBoundItem is Device currentDevice))
            {
                MessageBox.Show("Vui lòng chọn một thiết bị để xóa!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa thiết bị '{currentDevice.DeviceName}' không?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                _deviceList.Remove(currentDevice);
                if (_deviceList.Count == 0) ClearInputs();
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            ClearInputs();
        }

        private void ClearInputs()
        {
            errorProvider1.Clear();
            dgvDevices.ClearSelection();
            txtDeviceId.Text = "(Tự động tạo)";
            txtDeviceName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;
            txtDeviceName.Focus();
        }
    }
}