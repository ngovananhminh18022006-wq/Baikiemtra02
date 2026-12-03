using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace InventoryManagerApp
{
    // =========================================================================
    // 1. MODEL: ĐỐI TƯỢNG SẢN PHẨM KHO
    // =========================================================================
    public class Product : INotifyPropertyChanged
    {
        private string _productId;
        private string _productName;
        private string _category;
        private decimal _price;
        private int _quantity;
        private string _imagePath;

        public string ProductId
        {
            get => _productId;
            set { _productId = value; OnPropertyChanged(nameof(ProductId)); }
        }

        public string ProductName
        {
            get => _productName;
            set { _productName = value; OnPropertyChanged(nameof(ProductName)); }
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

        public string ImagePath
        {
            get => _imagePath;
            set { _imagePath = value; OnPropertyChanged(nameof(ImagePath)); OnPropertyChanged(nameof(ImageFileName)); }
        }

        // Thuộc tính phụ chỉ lấy tên file ảnh để hiển thị gọn trên DataGridView
        public string ImageFileName => string.IsNullOrEmpty(ImagePath) ? "Chưa có ảnh" : Path.GetFileName(ImagePath);

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // =========================================================================
    // 2. FORM CHÍNH: QUẢN LÝ KHO & XUẤT BÁO CÁO
    // =========================================================================
    public partial class frmInventoryManager : Form
    {
        // Thanh điều khiển (MenuStrip, ToolStrip, StatusStrip)
        private MenuStrip menuStrip1;
        private ToolStrip toolStrip1;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel lblTotalQuantity;
        private ToolStripStatusLabel lblTotalValue;
        private ToolStripStatusLabel lblCurrentTime;
        private Timer timerClock;

        // Khu vực nhập liệu & Hình ảnh
        private GroupBox grpInput;
        private TextBox txtProductId;
        private TextBox txtProductName;
        private ComboBox cboCategory;
        private TextBox txtPrice;
        private NumericUpDown numQuantity;
        private PictureBox picProductImage;
        private Button btnChooseImage;
        private string _currentImagePath = "";

        // Nút chức năng CRUD
        private Button btnAdd;
        private Button btnUpdate;
        private Button btnDelete;
        private Button btnClear;

        // Lưới hiển thị & Validation
        private DataGridView dgvProducts;
        private ErrorProvider errorProvider1;

        // Data Binding
        private BindingList<Product> _productList;
        private BindingSource _bindingSource;
        private int _autoIdCounter = 1;

        public frmInventoryManager()
        {
            InitializeCustomUI();
            SetupDataGridView();
            SetupDataBinding();
            LoadSampleData();
            ClearInputs();
            UpdateStatusStrip();
        }

        // ---------------------------------------------------------------------
        // KHỞI TẠO GIAO DIỆN HOÀN CHỈNH BẰNG CODE
        // ---------------------------------------------------------------------
        private void InitializeCustomUI()
        {
            this.Text = "Phần Mềm Quản Lý Kho & Xuất Báo Cáo Tổng Hợp";
            this.Size = new Size(960, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            this.FormClosing += FrmInventoryManager_FormClosing;

            errorProvider1 = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            // 1. MENUSTRIP
            menuStrip1 = new MenuStrip();
            var mnuSystem = new ToolStripMenuItem("System");
            var mnuOpenFile = new ToolStripMenuItem("Open File (Import CSV)", null, (s, e) => ImportCsv());
            var mnuSaveReport = new ToolStripMenuItem("Save Report (Export CSV)", null, (s, e) => ExportCsv());
            var mnuExit = new ToolStripMenuItem("Exit", null, (s, e) => this.Close());
            mnuSystem.DropDownItems.AddRange(new ToolStripItem[] { mnuOpenFile, mnuSaveReport, new ToolStripSeparator(), mnuExit });

            var mnuTools = new ToolStripMenuItem("Tools");
            var mnuImportCsv = new ToolStripMenuItem("Import CSV", null, (s, e) => ImportCsv());
            var mnuExportCsv = new ToolStripMenuItem("Export CSV", null, (s, e) => ExportCsv());
            mnuTools.DropDownItems.AddRange(new ToolStripItem[] { mnuImportCsv, mnuExportCsv });

            menuStrip1.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuTools });
            this.MainMenuStrip = menuStrip1;
            this.Controls.Add(menuStrip1);

            // 2. TOOLSTRIP (Sử dụng biểu tượng hệ thống chuẩn SystemIcons)
            toolStrip1 = new ToolStrip { ImageScalingSize = new Size(20, 20) };
            var btnToolOpen = new ToolStripButton("Mở File CSV", SystemIcons.Application.ToBitmap(), (s, e) => ImportCsv()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText };
            var btnToolSave = new ToolStripButton("Xuất Báo Cáo CSV", SystemIcons.Information.ToBitmap(), (s, e) => ExportCsv()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText };
            var btnToolClear = new ToolStripButton("Làm mới Form", SystemIcons.Question.ToBitmap(), (s, e) => ClearInputs()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText };
            var btnToolExit = new ToolStripButton("Thoát", SystemIcons.Error.ToBitmap(), (s, e) => this.Close()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText };

            toolStrip1.Items.AddRange(new ToolStripItem[] { btnToolOpen, btnToolSave, new ToolStripSeparator(), btnToolClear, new ToolStripSeparator(), btnToolExit });
            this.Controls.Add(toolStrip1);

            // 3. STATUSSTRIP & TIMER THỜI GIAN THỰC
            statusStrip1 = new StatusStrip();
            lblTotalQuantity = new ToolStripStatusLabel("Tổng số lượng tồn: 0") { BorderSides = ToolStripStatusLabelBorderSides.Right, Padding = new Padding(0, 0, 15, 0) };
            lblTotalValue = new ToolStripStatusLabel("Tổng giá trị kho: 0 đ") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            lblCurrentTime = new ToolStripStatusLabel(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));

            statusStrip1.Items.AddRange(new ToolStripItem[] { lblTotalQuantity, lblTotalValue, lblCurrentTime });
            this.Controls.Add(statusStrip1);

            timerClock = new Timer { Interval = 1000 };
            timerClock.Tick += (s, e) => lblCurrentTime.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            timerClock.Start();

            // 4. GROUP INPUT & PICTUREBOX
            grpInput = new GroupBox
            {
                Text = "Thông tin chi tiết sản phẩm kho",
                Location = new Point(20, 65),
                Size = new Size(900, 210)
            };
            this.Controls.Add(grpInput);

            // Cột 1: Mã, Tên, Loại
            grpInput.Controls.Add(new Label { Text = "Mã sản phẩm:", Location = new Point(20, 35), AutoSize = true });
            txtProductId = new TextBox { Location = new Point(130, 32), Width = 200, ReadOnly = true, BackColor = Color.WhiteSmoke };
            grpInput.Controls.Add(txtProductId);

            grpInput.Controls.Add(new Label { Text = "Tên sản phẩm:", Location = new Point(20, 80), AutoSize = true });
            txtProductName = new TextBox { Location = new Point(130, 77), Width = 220 };
            grpInput.Controls.Add(txtProductName);

            grpInput.Controls.Add(new Label { Text = "Danh mục:", Location = new Point(20, 125), AutoSize = true });
            cboCategory = new ComboBox { Location = new Point(130, 122), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCategory.Items.AddRange(new string[] { "Điện tử", "Gia dụng", "Văn phòng phẩm", "Thời trang", "Thực phẩm" });
            grpInput.Controls.Add(cboCategory);

            // Cột 2: Đơn giá, Số lượng
            grpInput.Controls.Add(new Label { Text = "Đơn giá (VNĐ):", Location = new Point(385, 35), AutoSize = true });
            txtPrice = new TextBox { Location = new Point(495, 32), Width = 180 };
            grpInput.Controls.Add(txtPrice);

            grpInput.Controls.Add(new Label { Text = "Số lượng tồn:", Location = new Point(385, 80), AutoSize = true });
            numQuantity = new NumericUpDown { Location = new Point(495, 77), Width = 180, Minimum = 0, Maximum = 1000000 };
            grpInput.Controls.Add(numQuantity);

            // Cột 3: PictureBox & Nút Chọn ảnh
            picProductImage = new PictureBox
            {
                Location = new Point(720, 25),
                Size = new Size(140, 130),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.WhiteSmoke
            };
            grpInput.Controls.Add(picProductImage);

            btnChooseImage = new Button
            {
                Text = "Chọn ảnh...",
                Location = new Point(720, 162),
                Size = new Size(140, 32),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnChooseImage.Click += BtnChooseImage_Click;
            grpInput.Controls.Add(btnChooseImage);

            // 5. KHU VỰC NÚT CHỨC NĂNG
            btnAdd = new Button { Text = "Thêm mới", Location = new Point(20, 290), Size = new Size(115, 36), BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnUpdate = new Button { Text = "Cập nhật", Location = new Point(145, 290), Size = new Size(115, 36), BackColor = Color.FromArgb(0, 123, 255), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnDelete = new Button { Text = "Xóa", Location = new Point(270, 290), Size = new Size(115, 36), BackColor = Color.FromArgb(220, 53, 69), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnClear = new Button { Text = "Làm mới / Hủy", Location = new Point(395, 290), Size = new Size(130, 36), BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };

            btnAdd.Click += BtnAdd_Click;
            btnUpdate.Click += BtnUpdate_Click;
            btnDelete.Click += BtnDelete_Click;
            btnClear.Click += (s, e) => ClearInputs();

            this.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            // 6. DATAGRIDVIEW
            dgvProducts = new DataGridView
            {
                Location = new Point(20, 340),
                Size = new Size(900, 265),
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.Fixed3D
            };
            this.Controls.Add(dgvProducts);
        }

        // ---------------------------------------------------------------------
        // CẤU HÌNH DATAGRIDVIEW & DATA BINDING
        // ---------------------------------------------------------------------
        private void SetupDataGridView()
        {
            dgvProducts.AutoGenerateColumns = false;
            dgvProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvProducts.MultiSelect = false;
            dgvProducts.ReadOnly = true;
            dgvProducts.AllowUserToAddRows = false;
            dgvProducts.RowHeadersVisible = false;
            dgvProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvProducts.Columns.Clear();

            var colId = new DataGridViewTextBoxColumn { DataPropertyName = "ProductId", HeaderText = "Mã SP", FillWeight = 12 };
            var colName = new DataGridViewTextBoxColumn { DataPropertyName = "ProductName", HeaderText = "Tên Sản Phẩm", FillWeight = 28 };
            var colCat = new DataGridViewTextBoxColumn { DataPropertyName = "Category", HeaderText = "Danh Mục", FillWeight = 16 };

            var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = "Price", HeaderText = "Đơn Giá", FillWeight = 16 };
            colPrice.DefaultCellStyle.Format = "#,##0 'đ'";
            colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            var colQty = new DataGridViewTextBoxColumn { DataPropertyName = "Quantity", HeaderText = "Tồn Kho", FillWeight = 10 };
            colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            // Chỉ hiển thị tên file ảnh để đảm bảo hiệu năng
            var colImg = new DataGridViewTextBoxColumn { DataPropertyName = "ImageFileName", HeaderText = "File Ảnh", FillWeight = 18 };

            dgvProducts.Columns.AddRange(new DataGridViewColumn[] { colId, colName, colCat, colPrice, colQty, colImg });
        }

        private void SetupDataBinding()
        {
            _productList = new BindingList<Product>();
            _bindingSource = new BindingSource { DataSource = _productList };
            dgvProducts.DataSource = _bindingSource;

            // Tự động cập nhật StatusStrip mỗi khi danh sách thay đổi
            _productList.ListChanged += (s, e) => UpdateStatusStrip();

            // Đổ dữ liệu lên Form khi chọn dòng
            dgvProducts.SelectionChanged += DgvProducts_SelectionChanged;
        }

        private void DgvProducts_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvProducts.CurrentRow != null && dgvProducts.CurrentRow.DataBoundItem is Product item)
            {
                errorProvider1.Clear();
                txtProductId.Text = item.ProductId;
                txtProductName.Text = item.ProductName;
                cboCategory.SelectedItem = item.Category;
                txtPrice.Text = item.Price.ToString("0");
                numQuantity.Value = item.Quantity;
                _currentImagePath = item.ImagePath;

                LoadImageToPictureBox(_currentImagePath);
            }
        }

        // ---------------------------------------------------------------------
        // YÊU CẦU 1: XỬ LÝ HÌNH ẢNH (OPENFILEDIALOG)
        // ---------------------------------------------------------------------
        private void BtnChooseImage_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn hình ảnh sản phẩm";
                ofd.Filter = "Image Files (.jpg; *.png; *.bmp)|.jpg;*.png;*.bmp";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _currentImagePath = ofd.FileName;
                    LoadImageToPictureBox(_currentImagePath);
                }
            }
        }

        private void LoadImageToPictureBox(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    // Đọc ảnh qua MemoryStream để tránh khóa file trên ổ cứng
                    byte[] imageBytes = File.ReadAllBytes(path);
                    using (MemoryStream ms = new MemoryStream(imageBytes))
                    {
                        picProductImage.Image = Image.FromStream(ms);
                    }
                }
                catch
                {
                    picProductImage.Image = null;
                }
            }
            else
            {
                picProductImage.Image = null;
            }
        }

        // ---------------------------------------------------------------------
        // YÊU CẦU 2: XUẤT / NHẬP DỮ LIỆU CSV (SAVEFILEDIALOG & OPENFILEDIALOG)
        // ---------------------------------------------------------------------
        private void ExportCsv()
        {
            if (_productList.Count == 0)
            {
                MessageBox.Show("Danh sách kho đang trống, không có dữ liệu để xuất!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Xuất báo cáo kho ra file CSV";
                sfd.Filter = "CSV Files (.csv)|.csv";
                sfd.FileName = $"BaoCaoKho_{DateTime.Now:yyyyMMdd_HHmm}.csv";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder();
                        // Dòng tiêu đề cột
                        sb.AppendLine("ProductId,ProductName,Category,Price,Quantity,ImagePath");

                        foreach (var p in _productList)
                        {
                            // Xử lý dấu phẩy nếu có trong tên sản phẩm
                            string safeName = p.ProductName.Contains(",") ? $"\"{p.ProductName}\"" : p.ProductName;
                            string safePath = p.ImagePath ?? "";
                            sb.AppendLine($"{p.ProductId},{safeName},{p.Category},{p.Price},{p.Quantity},{safePath}");
                        }

                        // Dùng UTF8 với BOM để mở bằng Excel không bị lỗi font tiếng Việt
                        File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                        MessageBox.Show("Xuất báo cáo CSV thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi khi xuất file: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ImportCsv()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file dữ liệu CSV để nhập kho";
                ofd.Filter = "CSV Files (.csv)|.csv";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string[] lines = File.ReadAllLines(ofd.FileName, Encoding.UTF8);
                        if (lines.Length <= 1)
                        {
                            MessageBox.Show("File CSV không có dữ liệu!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        _productList.Clear();
                        int maxId = 0;

                        // Bỏ qua dòng 0 (Header)
                        for (int i = 1; i < lines.Length; i++)
                        {
                            if (string.IsNullOrWhiteSpace(lines[i])) continue;

                            string[] parts = lines[i].Split(',');
                            if (parts.Length >= 5)
                            {
                                string id = parts[0].Trim();
                                string name = parts[1].Trim().Trim('"');
                                string cat = parts[2].Trim();
                                decimal.TryParse(parts[3].Trim(), out decimal price);
                                int.TryParse(parts[4].Trim(), out int qty);
                                string imgPath = parts.Length >= 6 ? parts[5].Trim() : "";

                                _productList.Add(new Product
                                {
                                    ProductId = id,
                                    ProductName = name,
                                    Category = cat,
                                    Price = price,
                                    Quantity = qty,
                                    ImagePath = imgPath
                                });

                                // Cập nhật bộ đếm mã tự động tránh trùng lặp
                                if (id.StartsWith("SP") && int.TryParse(id.Substring(2), out int numId))
                                {
                                    if (numId > maxId) maxId = numId;
                                }
                            }
                        }

                        _autoIdCounter = maxId + 1;
                        UpdateStatusStrip();
                        MessageBox.Show($"Đã nhập thành công {_productList.Count} sản phẩm từ file CSV!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi khi đọc file CSV: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // ---------------------------------------------------------------------
        // YÊU CẦU 3: STATUS STRIP & XÁC NHẬN THOÁT FORM
        // ---------------------------------------------------------------------
        private void UpdateStatusStrip()
        {
            int totalQty = _productList.Sum(p => p.Quantity);
            decimal totalVal = _productList.Sum(p => p.Price * p.Quantity);

            lblTotalQuantity.Text = $"Tổng số lượng tồn: {totalQty:N0} sản phẩm";
            lblTotalValue.Text = $"Tổng giá trị kho: {totalVal:#,##0} VNĐ";
        }

        private void FrmInventoryManager_FormClosing(object sender, FormClosingEventArgs e)
        {
            DialogResult res = MessageBox.Show(
                "Bạn có chắc chắn muốn thoát phần mềm quản lý kho không?",
                "Xác nhận thoát",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (res == DialogResult.No)
            {
                e.Cancel = true; // Hủy lệnh đóng Form
            }
        }

        // ---------------------------------------------------------------------
        // CÁC NGHIỆP VỤ CRUD & VALIDATION
        // ---------------------------------------------------------------------
        private bool ValidateInput(out decimal validPrice)
        {
            bool isValid = true;
            validPrice = 0;
            errorProvider1.Clear();

            if (string.IsNullOrWhiteSpace(txtProductName.Text))
            {
                errorProvider1.SetError(txtProductName, "Tên sản phẩm không được để trống!");
                isValid = false;
            }

            if (cboCategory.SelectedIndex == -1 || cboCategory.SelectedItem == null)
            {
                errorProvider1.SetError(cboCategory, "Vui lòng chọn danh mục!");
                isValid = false;
            }

            if (!decimal.TryParse(txtPrice.Text.Trim(), out validPrice) || validPrice < 0)
            {
                errorProvider1.SetError(txtPrice, "Đơn giá phải là số >= 0!");
                isValid = false;
            }

            return isValid;
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput(out decimal price)) return;

            var newProduct = new Product
            {
                ProductId = $"SP{_autoIdCounter++:D3}",
                ProductName = txtProductName.Text.Trim(),
                Category = cboCategory.SelectedItem.ToString(),
                Price = price,
                Quantity = (int)numQuantity.Value,
                ImagePath = _currentImagePath
            };

            _productList.Add(newProduct);
            dgvProducts.ClearSelection();
            dgvProducts.Rows[dgvProducts.Rows.Count - 1].Selected = true;
            MessageBox.Show("Thêm sản phẩm vào kho thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (dgvProducts.CurrentRow == null || !(dgvProducts.CurrentRow.DataBoundItem is Product current))
            {
                MessageBox.Show("Vui lòng chọn sản phẩm cần cập nhật!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!ValidateInput(out decimal price)) return;

            current.ProductName = txtProductName.Text.Trim();
            current.Category = cboCategory.SelectedItem.ToString();
            current.Price = price;
            current.Quantity = (int)numQuantity.Value;
            current.ImagePath = _currentImagePath;

            _bindingSource.ResetCurrentItem();
            UpdateStatusStrip();
            MessageBox.Show("Cập nhật thông tin sản phẩm thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvProducts.CurrentRow == null || !(dgvProducts.CurrentRow.DataBoundItem is Product current))
            {
                MessageBox.Show("Vui lòng chọn sản phẩm cần xóa!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Xóa sản phẩm '{current.ProductName}' khỏi kho?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _productList.Remove(current);
                if (_productList.Count == 0) ClearInputs();
            }
        }

        private void ClearInputs()
        {
            errorProvider1.Clear();
            dgvProducts.ClearSelection();
            txtProductId.Text = "(Tự động tạo)";
            txtProductName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;
            _currentImagePath = "";
            picProductImage.Image = null;
            txtProductName.Focus();
        }

        private void LoadSampleData()
        {
            _productList.Add(new Product { ProductId = $"SP{_autoIdCounter++:D3}", ProductName = "Màn hình Dell UltraSharp 27", Category = "Điện tử", Price = 11500000, Quantity = 10, ImagePath = "" });
            _productList.Add(new Product { ProductId = $"SP{_autoIdCounter++:D3}", ProductName = "Nồi chiên không dầu Philips", Category = "Gia dụng", Price = 3200000, Quantity = 25, ImagePath = "" });
        }
    }
}