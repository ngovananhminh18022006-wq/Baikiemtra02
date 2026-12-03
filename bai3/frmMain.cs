using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SupermarketMdiApp
{
    // =========================================================================
    // 1. MODELS: ĐỐI TƯỢNG DỮ LIỆU
    // =========================================================================
    public class ProductItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
    }

    public class RevenueReportItem
    {
        public string Date { get; set; }
        public string Branch { get; set; }
        public int TotalOrders { get; set; }
        public decimal Revenue { get; set; }
    }

    public class LiveOrderLog
    {
        public string Time { get; set; }
        public string OrderCode { get; set; }
        public string Content { get; set; }
        public decimal Amount { get; set; }
    }

    // =========================================================================
    // 2. FORM CHA MDI (frmMain)
    // =========================================================================
    public partial class frmMain : Form
    {
        private MenuStrip menuStripMain;
        private StatusStrip statusStripMain;
        private ToolStripStatusLabel lblUser;
        private ToolStripStatusLabel lblSystemStatus;
        private ToolStripProgressBar progressBarMain;

        public frmMain()
        {
            InitializeMdiUI();
        }

        private void InitializeMdiUI()
        {
            this.Text = "HỆ THỐNG QUẢN LÝ SIÊU THỊ - KIẾN TRÚC MDI & ĐA LUỒNG";
            this.Size = new Size(1150, 750);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            // Bắt buộc thiết lập Form Cha MDI
            this.IsMdiContainer = true;

            // --- 1. MENUSTRIP ---
            menuStripMain = new MenuStrip();

            // Menu Hệ thống
            var mnuSystem = new ToolStripMenuItem("Hệ thống");
            var mnuLogout = new ToolStripMenuItem("Đăng xuất", null, (s, e) =>
            {
                MessageBox.Show("Đã đăng xuất phiên làm việc hiện tại!", "Hệ thống", MessageBoxButtons.OK, MessageBoxIcon.Information);
                lblUser.Text = "Người dùng: Khách (Chưa đăng nhập)";
            });
            var mnuExit = new ToolStripMenuItem("Thoát", null, (s, e) => Application.Exit());
            mnuSystem.DropDownItems.AddRange(new ToolStripItem[] { mnuLogout, new ToolStripSeparator(), mnuExit });

            // Menu Danh mục
            var mnuCatalog = new ToolStripMenuItem("Danh mục");
            var mnuProducts = new ToolStripMenuItem("Quản lý Sản phẩm", null, (s, e) => OpenChildForm<frmProductCatalog>());
            var mnuImportExport = new ToolStripMenuItem("Quản lý Nhập xuất", null, (s, e) =>
            {
                MessageBox.Show("Phân hệ Quản lý Nhập xuất đang sử dụng chung giao diện Danh mục Sản phẩm!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenChildForm<frmProductCatalog>();
            });
            mnuCatalog.DropDownItems.AddRange(new ToolStripItem[] { mnuProducts, mnuImportExport });

            // Menu Báo cáo
            var mnuReport = new ToolStripMenuItem("Báo cáo");
            var mnuRevenueReport = new ToolStripMenuItem("Thống kê Doanh thu && Đồng bộ", null, (s, e) => OpenChildForm<frmAsyncReport>());
            mnuReport.DropDownItems.Add(mnuRevenueReport);

            // Menu Cửa sổ (Sắp xếp các Form con MDI)
            var mnuWindow = new ToolStripMenuItem("Cửa sổ");
            var mnuCascade = new ToolStripMenuItem("Xếp chồng (Cascade)", null, (s, e) => this.LayoutMdi(MdiLayout.Cascade));
            var mnuTileH = new ToolStripMenuItem("Xếp ngang (Tile Horizontal)", null, (s, e) => this.LayoutMdi(MdiLayout.TileHorizontal));
            var mnuTileV = new ToolStripMenuItem("Xếp dọc (Tile Vertical)", null, (s, e) => this.LayoutMdi(MdiLayout.TileVertical));
            mnuWindow.DropDownItems.AddRange(new ToolStripItem[] { mnuCascade, mnuTileH, mnuTileV });

            // Gán MdiWindowListItem để tự động liệt kê các form con đang mở
            menuStripMain.MdiWindowListItem = mnuWindow;
            menuStripMain.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuCatalog, mnuReport, mnuWindow });
            this.MainMenuStrip = menuStripMain;
            this.Controls.Add(menuStripMain);

            // --- 2. STATUSSTRIP & PROGRESSBAR DÙNG CHUNG ---
            statusStripMain = new StatusStrip();
            lblUser = new ToolStripStatusLabel("Người dùng: Admin_SieuThi (Quản trị viên)")
            {
                BorderSides = ToolStripStatusLabelBorderSides.Right,
                Padding = new Padding(0, 0, 15, 0)
            };

            lblSystemStatus = new ToolStripStatusLabel("Hệ thống sẵn sàng")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };

            progressBarMain = new ToolStripProgressBar
            {
                Size = new Size(200, 18),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Visible = false // Ẩn mặc định, chỉ bật khi có tác vụ nặng
            };

            statusStripMain.Items.AddRange(new ToolStripItem[] { lblUser, lblSystemStatus, progressBarMain });
            this.Controls.Add(statusStripMain);
        }

        // Scenario A: Kiến trúc Điều hướng MDI (Singleton Child Form Pattern)
        private void OpenChildForm<T>() where T : Form, new()
        {
            // Kiểm tra xem Form con đã mở chưa
            foreach (Form child in this.MdiChildren)
            {
                if (child is T)
                {
                    // Nếu đã mở thì đưa lên trên cùng và kích hoạt
                    if (child.WindowState == FormWindowState.Minimized)
                        child.WindowState = FormWindowState.Normal;
                    child.Activate();
                    return;
                }
            }

            // Nếu chưa mở thì tạo instance mới, gán MdiParent và hiển thị
            T newForm = new T
            {
                MdiParent = this
            };
            newForm.Show();
        }

        // Phương thức public để Form con điều khiển ProgressBar trên Form Cha an toàn
        public void SetLoadingState(bool isLoading, string statusMessage)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => SetLoadingState(isLoading, statusMessage)));
                return;
            }

            progressBarMain.Visible = isLoading;
            lblSystemStatus.Text = statusMessage;
        }
    }

    // =========================================================================
    // 3. FORM CON 1: QUẢN LÝ DANH MỤC SẢN PHẨM (frmProductCatalog)
    // =========================================================================
    public class frmProductCatalog : Form
    {
        private DataGridView dgvCatalog;
        private BindingList<ProductItem> _products;
        private TextBox txtName, txtPrice;
        private ComboBox cboCat;
        private NumericUpDown numStock;

        public frmProductCatalog()
        {
            this.Text = "Danh Mục Sản Phẩm Siêu Thị";
            this.Size = new Size(760, 480);
            this.StartPosition = FormStartPosition.Manual;
            this.Location = new Point(20, 20);

            InitializeUI();
            LoadData();
        }

        private void InitializeUI()
        {
            var grp = new GroupBox { Text = "Thêm nhanh sản phẩm", Location = new Point(15, 10), Size = new Size(710, 95) };
            this.Controls.Add(grp);

            grp.Controls.Add(new Label { Text = "Tên SP:", Location = new Point(15, 30), AutoSize = true });
            txtName = new TextBox { Location = new Point(70, 27), Width = 160 };
            grp.Controls.Add(txtName);

            grp.Controls.Add(new Label { Text = "Nhóm:", Location = new Point(245, 30), AutoSize = true });
            cboCat = new ComboBox { Location = new Point(295, 27), Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCat.Items.AddRange(new[] { "Thực phẩm", "Đồ uống", "Hóa mỹ phẩm", "Gia dụng" });
            cboCat.SelectedIndex = 0;
            grp.Controls.Add(cboCat);

            grp.Controls.Add(new Label { Text = "Giá:", Location = new Point(430, 30), AutoSize = true });
            txtPrice = new TextBox { Location = new Point(465, 27), Width = 90, Text = "50000" };
            grp.Controls.Add(txtPrice);

            grp.Controls.Add(new Label { Text = "Tồn:", Location = new Point(565, 30), AutoSize = true });
            numStock = new NumericUpDown { Location = new Point(600, 27), Width = 80, Maximum = 10000, Value = 50 };
            grp.Controls.Add(numStock);

            var btnAdd = new Button { Text = "Thêm vào danh mục", Location = new Point(530, 58), Width = 150, Height = 28, BackColor = Color.SeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnAdd.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text) || !decimal.TryParse(txtPrice.Text, out decimal p)) return;
                _products.Add(new ProductItem
                {
                    Id = $"SP{_products.Count + 1:D3}",
                    Name = txtName.Text.Trim(),
                    Category = cboCat.Text,
                    Price = p,
                    Stock = (int)numStock.Value
                });
                txtName.Clear();
            };
            grp.Controls.Add(btnAdd);

            dgvCatalog = new DataGridView
            {
                Location = new Point(15, 115),
                Size = new Size(710, 310),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly = true,
                AllowUserToAddRows = false,
                BackgroundColor = Color.White
            };
            this.Controls.Add(dgvCatalog);
        }

        private void LoadData()
        {
            _products = new BindingList<ProductItem>
            {
                new ProductItem { Id = "SP001", Name = "Gạo ST25 Túi 5kg", Category = "Thực phẩm", Price = 185000, Stock = 120 },
                new ProductItem { Id = "SP002", Name = "Sữa tươi Vinamilk 1L", Category = "Đồ uống", Price = 34000, Stock = 300 },
                new ProductItem { Id = "SP003", Name = "Nước giặt OMO Matic 3.6kg", Category = "Hóa mỹ phẩm", Price = 215000, Stock = 85 }
            };
            dgvCatalog.DataSource = _products;
        }
    }

    // =========================================================================
    // 4. FORM CON 2: BÁO CÁO BẤT ĐỒNG BỘ & ĐỒNG BỘ ĐA LUỒNG (frmAsyncReport)
    // =========================================================================
    public class frmAsyncReport : Form
    {
        // Controls Scenario B (Async/Await)
        private Button btnLoadReport;
        private Label lblAsyncStatus;
        private DataGridView dgvRevenue;

        // Controls Scenario C (Background Thread + Invoke)
        private Button btnToggleSync;
        private Label lblExchangeRate;
        private Label lblLiveOrderCount;
        private DataGridView dgvLiveOrders;
        private BindingList<LiveOrderLog> _liveOrderLogs;

        private CancellationTokenSource _ctsBackground;
        private bool _isSyncRunning = false;
        private int _orderCounter = 1000;

        public frmAsyncReport()
        {
            this.Text = "Báo Cáo Thống Kê Bất Đồng Bộ & Đồng Bộ Thời Gian Thực";
            this.Size = new Size(920, 560);
            this.StartPosition = FormStartPosition.Manual;
            this.Location = new Point(60, 50);
            this.FormClosing += FrmAsyncReport_FormClosing;

            InitializeUI();
            StartBackgroundSync(); // Tự động chạy luồng đồng bộ ngầm khi mở Form
        }

        private void InitializeUI()
        {
            // --- KHU VỰC TRÁI: SCENARIO B (ASYNC / AWAIT) ---
            var grpAsync = new GroupBox { Text = "1. Tác vụ nặng Bất đồng bộ (Async / Await)", Location = new Point(15, 15), Size = new Size(440, 490) };
            this.Controls.Add(grpAsync);

            btnLoadReport = new Button
            {
                Text = "Tải Báo Cáo Doanh Thu (4 giây)",
                Location = new Point(15, 30),
                Size = new Size(230, 38),
                BackColor = Color.FromArgb(0, 123, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnLoadReport.Click += BtnLoadReport_Click;
            grpAsync.Controls.Add(btnLoadReport);

            lblAsyncStatus = new Label
            {
                Text = "Trạng thái: Chưa tải dữ liệu",
                Location = new Point(15, 78),
                Size = new Size(410, 25),
                ForeColor = Color.DimGray
            };
            grpAsync.Controls.Add(lblAsyncStatus);

            dgvRevenue = new DataGridView
            {
                Location = new Point(15, 110),
                Size = new Size(410, 365),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                BackgroundColor = Color.White
            };
            grpAsync.Controls.Add(dgvRevenue);

            // --- KHU VỰC PHẢI: SCENARIO C (BACKGROUND THREAD & SAFE INVOKE) ---
            var grpRealtime = new GroupBox { Text = "2. Đồng bộ Thời gian thực (Thread-Safe Invoke)", Location = new Point(470, 15), Size = new Size(415, 490) };
            this.Controls.Add(grpRealtime);

            btnToggleSync = new Button
            {
                Text = "Tạm dừng đồng bộ ngầm",
                Location = new Point(15, 30),
                Size = new Size(180, 35),
                BackColor = Color.DarkOrange,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnToggleSync.Click += (s, e) =>
            {
                if (_isSyncRunning) StopBackgroundSync();
                else StartBackgroundSync();
            };
            grpRealtime.Controls.Add(btnToggleSync);

            lblExchangeRate = new Label
            {
                Text = "Tỷ giá USD/VND: 25,450 đ",
                Location = new Point(15, 75),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.DarkGreen
            };
            grpRealtime.Controls.Add(lblExchangeRate);

            lblLiveOrderCount = new Label
            {
                Text = "Đơn hàng đồng bộ: 0 đơn",
                Location = new Point(220, 75),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.DarkBlue
            };
            grpRealtime.Controls.Add(lblLiveOrderCount);

            _liveOrderLogs = new BindingList<LiveOrderLog>();
            dgvLiveOrders = new DataGridView
            {
                Location = new Point(15, 110),
                Size = new Size(385, 365),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                BackgroundColor = Color.White,
                DataSource = _liveOrderLogs
            };
            grpRealtime.Controls.Add(dgvLiveOrders);
        }

        // =====================================================================
        // SCENARIO B: TẢI DỮ LIỆU BẤT ĐỒNG BỘ (ASYNC / AWAIT)
        // =====================================================================
        private async void BtnLoadReport_Click(object sender, EventArgs e)
        {
            // Khóa nút bấm tránh click đúp nhiều lần
            btnLoadReport.Enabled = false;
            lblAsyncStatus.Text = "Đang truy xuất & tổng hợp dữ liệu lớn (UI vẫn mượt)...";
            lblAsyncStatus.ForeColor = Color.DarkOrange;

            // Bật ProgressBar trên StatusStrip của Form Cha MDI
            frmMain mainForm = this.MdiParent as frmMain;
            mainForm?.SetLoadingState(true, "Đang tải Báo cáo Doanh thu từ máy chủ...");

            try
            {
                // Đẩy tác vụ nặng xuống Thread phụ bằng Task.Run và chờ kết quả với await
                List<RevenueReportItem> reportData = await Task.Run(async () =>
                {
                    // Giả lập độ trễ truy vấn CSDL lớn mất 4 giây
                    await Task.Delay(4000);

                    // Giả lập kết quả trả về từ CSDL
                    return new List<RevenueReportItem>
                    {
                        new RevenueReportItem { Date = "01/12/2026", Branch = "Chi nhánh Hà Nội", TotalOrders = 420, Revenue = 125400000 },
                        new RevenueReportItem { Date = "01/12/2026", Branch = "Chi nhánh TP.HCM", TotalOrders = 580, Revenue = 189200000 },
                        new RevenueReportItem { Date = "02/12/2026", Branch = "Chi nhánh Hà Nội", TotalOrders = 465, Revenue = 142800000 },
                        new RevenueReportItem { Date = "02/12/2026", Branch = "Chi nhánh Đà Nẵng", TotalOrders = 210, Revenue = 64500000 },
                        new RevenueReportItem { Date = "03/12/2026", Branch = "Chi nhánh TP.HCM", TotalOrders = 615, Revenue = 210500000 }
                    };
                });

                // Khi await xong, ngữ cảnh tự động quay về UI Thread -> Cập nhật Grid an toàn
                dgvRevenue.DataSource = reportData;
                if (dgvRevenue.Columns["Revenue"] != null)
                {
                    dgvRevenue.Columns["Revenue"].DefaultCellStyle.Format = "#,##0 'đ'";
                }

                lblAsyncStatus.Text = $"Hoàn tất lúc {DateTime.Now:HH:mm:ss} - Đã tải {reportData.Count} bản ghi!";
                lblAsyncStatus.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải báo cáo: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Tắt ProgressBar trên Form Cha và mở lại nút bấm
                mainForm?.SetLoadingState(false, "Hệ thống sẵn sàng");
                btnLoadReport.Enabled = true;
            }
        }

        // =====================================================================
        // SCENARIO C: CẬP NHẬT UI AN TOÀN TỪ BACKGROUND THREAD (this.Invoke)
        // =====================================================================
        private void StartBackgroundSync()
        {
            if (_isSyncRunning) return;
            _isSyncRunning = true;
            _ctsBackground = new CancellationTokenSource();
            btnToggleSync.Text = "Tạm dừng đồng bộ ngầm";
            btnToggleSync.BackColor = Color.DarkOrange;

            CancellationToken token = _ctsBackground.Token;

            // Khởi chạy một Background Task chạy lặp định kỳ mỗi 2 giây
            Task.Run(async () =>
            {
                Random rnd = new Random();
                string[] sampleItems = { "Giỏ hàng #A1", "Combo Gia Đình", "Đơn Online GrabMart", "Hóa đơn Quầy 02", "Đơn ShopeeFood" };

                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(2000, token); // Chờ 2 giây ở Thread phụ

                        // Tạo dữ liệu giả lập mới tại Thread phụ
                        int newRate = 25400 + rnd.Next(-50, 100);
                        _orderCounter++;
                        var newLog = new LiveOrderLog
                        {
                            Time = DateTime.Now.ToString("HH:mm:ss"),
                            OrderCode = $"ORD-{_orderCounter}",
                            Content = sampleItems[rnd.Next(sampleItems.Length)],
                            Amount = rnd.Next(5, 50) * 10000
                        };

                        // QUY TẮC THREAD SAFETY: Kiểm tra InvokeRequired và dùng this.Invoke()
                        if (!this.IsDisposed && this.IsHandleCreated)
                        {
                            if (this.InvokeRequired)
                            {
                                this.Invoke(new Action(() => UpdateRealtimeUI(newRate, newLog)));
                            }
                            else
                            {
                                UpdateRealtimeUI(newRate, newLog);
                            }
                        }
                    }
                    catch (TaskCanceledException)
                    {
                        break; // Thoát vòng lặp êm đẹp khi hủy token
                    }
                }
            }, token);
        }

        // Hàm này luôn được thực thi trên UI Thread thông qua this.Invoke()
        private void UpdateRealtimeUI(int exchangeRate, LiveOrderLog log)
        {
            lblExchangeRate.Text = $"Tỷ giá USD/VND: {exchangeRate:#,##0} đ";
            _liveOrderLogs.Insert(0, log); // Chèn đơn mới nhất lên đầu bảng
            lblLiveOrderCount.Text = $"Đơn hàng đồng bộ: {_liveOrderLogs.Count} đơn";

            // Cập nhật thông báo nhẹ lên Form Cha nếu muốn
            if (this.MdiParent is frmMain mainForm && !mainForm.IsDisposed)
            {
                // Chỉ cập nhật khi không có tác vụ nặng đang chạy
            }
        }

        private void StopBackgroundSync()
        {
            _isSyncRunning = false;
            _ctsBackground?.Cancel();
            btnToggleSync.Text = "Tiếp tục đồng bộ ngầm";
            btnToggleSync.BackColor = Color.SeaGreen;
        }

        private void FrmAsyncReport_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Hủy luồng chạy ngầm khi đóng Form con để tránh lỗi ObjectDisposedException
            StopBackgroundSync();
        }
    }
}