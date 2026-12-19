using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Models;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class ProductManagementForm : Form
{
    private readonly AbpApiClient _apiClient;
    private readonly ProductManagementService _productService;
    private readonly PermissionService _permissionService;
    private readonly Panel _topBar;
    private readonly Label _brandLabel;
    private readonly Label _titleLabel;
    private readonly Label _userLabel;
    private readonly Label _branchLabel;
    private readonly Panel _toolbar;
    private readonly Label _searchLabel;
    private readonly TextBox _searchBox;
    private readonly ComboBox _categoryCombo;
    private readonly ComboBox _brandCombo;
    private readonly ComboBox _unitCombo;
    private readonly ModernButton _addButton;
    private readonly DataGridView _grid;
    private readonly Panel _pager;
    private readonly Button _prevButton;
    private readonly Button _nextButton;
    private readonly Label _pageLabel;
    private readonly ComboBox _pageSizeCombo;
    private readonly Label _statusLabel;
    private readonly ProgressBar _progressBar;
    private readonly System.Windows.Forms.Timer _searchTimer;
    private readonly List<CategoryLookupDto> _categories = new();
    private readonly List<BrandLookupDto> _brands = new();
    private readonly List<UnitLookupDto> _units = new();
    private readonly List<ProductDto> _products = new();
    private readonly Image _placeholderImage;
    private int _skipCount;
    private int _pageSize = 20;
    private int _totalCount;
    private int _loadId;
    private bool _busy;
    private bool _lookupsReady;
    private bool _suppressFilter;
    private bool _embedded;

    public ProductManagementForm()
    {
        _apiClient = new AbpApiClient();
        _productService = new ProductManagementService(_apiClient);
        _permissionService = new PermissionService(_apiClient);

        _topBar = new Panel();
        _brandLabel = new Label();
        _titleLabel = new Label();
        _userLabel = new Label();
        _branchLabel = new Label();
        _toolbar = new Panel();
        _searchLabel = new Label();
        _searchBox = new TextBox();
        _categoryCombo = CreateFilterCombo();
        _brandCombo = CreateFilterCombo();
        _unitCombo = CreateFilterCombo();
        _addButton = new ModernButton();
        _grid = new DataGridView();
        _pager = new Panel();
        _prevButton = new Button();
        _nextButton = new Button();
        _pageLabel = new Label();
        _pageSizeCombo = CreateFilterCombo();
        _statusLabel = new Label();
        _progressBar = new ProgressBar();
        _searchTimer = new System.Windows.Forms.Timer { Interval = 320 };
        _placeholderImage = CreatePlaceholderImage();

        InitializeForm();
        BuildLayout();
        WireEvents();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _searchTimer.Stop();
        _searchTimer.Dispose();
        ClearGridImages();
        _placeholderImage.Dispose();
        _apiClient.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutProducts();
    }

    private void InitializeForm()
    {
        Text = "SmartPos Products";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1280, 800);
        BackColor = Theme.Surface;
        Font = Theme.BodyFont;
        DoubleBuffered = true;
        WindowState = FormWindowState.Maximized;
    }

    public void PrepareForShell()
    {
        _embedded = true;
        TopLevel = false;
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Normal;
        MinimumSize = Size.Empty;
        MaximizeBox = false;
        MinimizeBox = false;
        ControlBox = false;
        ShowInTaskbar = false;
        Dock = DockStyle.Fill;
        _topBar.Visible = false;
        LayoutProducts();
    }

    private void BuildLayout()
    {
        _topBar.BackColor = Theme.White;
        ConfigureLabel(_brandLabel, "SmartPos", Theme.HeadingFont, Theme.TextPrimary);
        ConfigureLabel(_titleLabel, "Products", Theme.LabelFont, Theme.GreenButton);
        ConfigureLabel(_userLabel, SessionContext.DisplayName ?? SessionContext.UserName ?? "Signed in", Theme.BodyFont, Theme.TextMuted);
        ConfigureLabel(_branchLabel, SessionContext.BranchName ?? "No branch", Theme.LabelFont, Theme.GreenButton);
        _userLabel.TextAlign = ContentAlignment.MiddleRight;
        _branchLabel.TextAlign = ContentAlignment.MiddleRight;

        _toolbar.BackColor = Theme.Surface;
        ConfigureLabel(_searchLabel, "Search name or barcode", Theme.LabelFont, Theme.TextMuted);
        _searchBox.Font = Theme.BodyFont;
        _searchBox.PlaceholderText = "Search name or barcode";
        _searchBox.BorderStyle = BorderStyle.FixedSingle;

        _addButton.Text = "Add Product";
        _addButton.Visible = false;

        StyleGrid();

        _pager.BackColor = Theme.White;
        StyleGhostButton(_prevButton, "Previous");
        StyleGhostButton(_nextButton, "Next");
        ConfigureLabel(_pageLabel, "Page 1 of 1", Theme.BodyFont, Theme.TextPrimary);
        _pageLabel.TextAlign = ContentAlignment.MiddleCenter;
        _pageSizeCombo.Items.AddRange(new object[] { "10", "20", "50" });
        _pageSizeCombo.SelectedItem = "20";

        _statusLabel.AutoSize = false;
        _statusLabel.AutoEllipsis = false;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Font = Theme.BodyFont;
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.Visible = false;

        _progressBar.Style = ProgressBarStyle.Marquee;
        _progressBar.MarqueeAnimationSpeed = 30;
        _progressBar.Visible = false;

        _topBar.Controls.Add(_brandLabel);
        _topBar.Controls.Add(_titleLabel);
        _topBar.Controls.Add(_userLabel);
        _topBar.Controls.Add(_branchLabel);
        _toolbar.Controls.Add(_searchLabel);
        _toolbar.Controls.Add(_searchBox);
        _toolbar.Controls.Add(_categoryCombo);
        _toolbar.Controls.Add(_brandCombo);
        _toolbar.Controls.Add(_unitCombo);
        _toolbar.Controls.Add(_addButton);
        _pager.Controls.Add(_prevButton);
        _pager.Controls.Add(_nextButton);
        _pager.Controls.Add(_pageLabel);
        _pager.Controls.Add(_pageSizeCombo);
        Controls.Add(_grid);
        Controls.Add(_toolbar);
        Controls.Add(_pager);
        Controls.Add(_statusLabel);
        Controls.Add(_progressBar);
        Controls.Add(_topBar);
        LayoutProducts();
    }

    private void WireEvents()
    {
        Shown += async (_, _) =>
        {
            LayoutProducts();
            await LoadScreenAsync();
        };
        _searchBox.TextChanged += (_, _) =>
        {
            _searchTimer.Stop();
            _searchTimer.Start();
        };
        _searchTimer.Tick += async (_, _) =>
        {
            _searchTimer.Stop();
            _skipCount = 0;
            await LoadProductsAsync();
        };
        _categoryCombo.SelectedIndexChanged += async (_, _) => await FilterChangedAsync();
        _brandCombo.SelectedIndexChanged += async (_, _) => await FilterChangedAsync();
        _unitCombo.SelectedIndexChanged += async (_, _) => await FilterChangedAsync();
        _pageSizeCombo.SelectedIndexChanged += async (_, _) =>
        {
            if (_suppressFilter || _pageSizeCombo.SelectedItem == null)
            {
                return;
            }

            _pageSize = int.Parse(_pageSizeCombo.SelectedItem.ToString()!);
            _skipCount = 0;
            await LoadProductsAsync();
        };
        _prevButton.Click += async (_, _) =>
        {
            _skipCount = Math.Max(0, _skipCount - _pageSize);
            await LoadProductsAsync();
        };
        _nextButton.Click += async (_, _) =>
        {
            if (_skipCount + _pageSize < _totalCount)
            {
                _skipCount += _pageSize;
                await LoadProductsAsync();
            }
        };
        _addButton.Click += async (_, _) => await OpenEditorAsync(null);
        _grid.CellContentClick += async (_, e) => await HandleGridActionAsync(e);
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await OpenEditorAsync(GetProductAt(e.RowIndex));
            }
        };
    }

    private void LayoutProducts()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var topHeight = _embedded ? 0 : 78;
        _topBar.Visible = !_embedded;
        if (!_embedded)
        {
            _topBar.SetBounds(0, 0, ClientSize.Width, topHeight);
            var brandWidth = Math.Max(220, TextRenderer.MeasureText(_brandLabel.Text, _brandLabel.Font).Width + 24);
            _brandLabel.SetBounds(20, 8, brandWidth, 36);
            _titleLabel.SetBounds(20, 46, Math.Max(brandWidth, 120), 22);
            var sideWidth = Math.Min(340, Math.Max(220, ClientSize.Width - brandWidth - 60));
            _branchLabel.SetBounds(ClientSize.Width - sideWidth - 20, 12, sideWidth, 26);
            _userLabel.SetBounds(ClientSize.Width - sideWidth - 20, 40, sideWidth, 26);
        }

        var toolbarHeight = 128;
        _toolbar.SetBounds(0, topHeight, ClientSize.Width, toolbarHeight);
        var addWidth = 168;
        var searchWidth = Math.Max(260, ClientSize.Width - 56 - (_addButton.Visible ? addWidth + 16 : 0));
        _searchLabel.SetBounds(20, 8, Math.Max(240, searchWidth), 22);
        _searchBox.SetBounds(20, 34, searchWidth, 34);
        _addButton.SetBounds(ClientSize.Width - addWidth - 20, 28, addWidth, 44);

        var filterTop = 78;
        var filterGap = 10;
        var filterWidth = Math.Max(160, (ClientSize.Width - 40 - (filterGap * 2)) / 3);
        _categoryCombo.SetBounds(20, filterTop, filterWidth, 34);
        _brandCombo.SetBounds(20 + filterWidth + filterGap, filterTop, filterWidth, 34);
        _unitCombo.SetBounds(20 + ((filterWidth + filterGap) * 2), filterTop, filterWidth, 34);

        var pagerHeight = 64;
        _pager.SetBounds(0, ClientSize.Height - pagerHeight, ClientSize.Width, pagerHeight);
        _prevButton.SetBounds(20, 14, 110, 36);
        _nextButton.SetBounds(140, 14, 110, 36);
        _pageLabel.SetBounds(260, 16, Math.Max(240, ClientSize.Width - 380), 32);
        _pageLabel.TextAlign = ContentAlignment.MiddleLeft;
        _pageSizeCombo.SetBounds(ClientSize.Width - 120, 16, 90, 32);

        var statusHeight = _statusLabel.Visible ? Math.Max(36, MeasureLabel(_statusLabel, ClientSize.Width - 40)) : 0;
        _statusLabel.SetBounds(20, ClientSize.Height - pagerHeight - statusHeight - 4, ClientSize.Width - 40, Math.Max(statusHeight, 8));
        _progressBar.SetBounds(20, _toolbar.Bottom + 4, ClientSize.Width - 40, 6);

        var gridTop = _toolbar.Bottom + 14;
        var gridBottom = ClientSize.Height - pagerHeight - statusHeight - 8;
        _grid.SetBounds(20, gridTop, ClientSize.Width - 40, Math.Max(180, gridBottom - gridTop));
    }

    private async Task LoadScreenAsync()
    {
        SetBusy(true, "Loading products...");
        try
        {
            await _permissionService.LoadAsync();
            if (!PermissionService.IsGranted(PermissionService.PagesProducts))
            {
                ShowStatus("You do not have permission to view products.");
                return;
            }

            _addButton.Visible = PermissionService.IsGranted(PermissionService.PagesProductsCreate);
            LayoutProducts();
            await LoadLookupsAsync();
            await LoadProductsAsync();
            HideStatus();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message);
        }
        catch (Exception)
        {
            ShowStatus("Unable to load products.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadLookupsAsync()
    {
        _suppressFilter = true;
        var categories = await _productService.GetCategoriesAsync();
        var brands = await _productService.GetBrandsAsync();
        var units = await _productService.GetUnitsAsync();
        _categories.Clear();
        _categories.AddRange(categories);
        _brands.Clear();
        _brands.AddRange(brands);
        _units.Clear();
        _units.AddRange(units);

        BindFilter(_categoryCombo, "All categories", _categories.Select(x => new LookupItem { Id = x.Id, Name = x.Name ?? $"Category {x.Id}" }));
        BindFilter(_brandCombo, "All brands", _brands.Select(x => new LookupItem { Id = x.Id, Name = x.Name ?? $"Brand {x.Id}" }));
        BindFilter(_unitCombo, "All units", _units.Select(x => new LookupItem { Id = x.Id, Name = x.Name ?? $"Unit {x.Id}" }));
        _lookupsReady = true;
        _suppressFilter = false;
    }

    private async Task FilterChangedAsync()
    {
        if (_suppressFilter || !_lookupsReady)
        {
            return;
        }

        _skipCount = 0;
        await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        var loadId = ++_loadId;
        SetBusy(true, "Loading products...");
        try
        {
            var page = await _productService.GetAllAsync(
                _searchBox.Text,
                SelectedFilterId(_categoryCombo),
                SelectedFilterId(_brandCombo),
                SelectedFilterId(_unitCombo),
                _skipCount,
                _pageSize);

            if (loadId != _loadId || IsDisposed)
            {
                return;
            }

            _products.Clear();
            _products.AddRange(page.Items);
            _totalCount = page.TotalCount;
            BindGrid();
            UpdatePager();
            HideStatus();
            _ = LoadRowImagesAsync(loadId);
        }
        catch (ApiException ex)
        {
            if (loadId == _loadId)
            {
                ShowStatus(ex.Message);
            }
        }
        catch (Exception)
        {
            if (loadId == _loadId)
            {
                ShowStatus("Unable to load products.");
            }
        }
        finally
        {
            if (loadId == _loadId)
            {
                SetBusy(false);
            }
        }
    }

    private void BindGrid()
    {
        ClearGridImages();
        _grid.Rows.Clear();
        var canEdit = PermissionService.IsGranted(PermissionService.PagesProductsEdit);
        var canDelete = PermissionService.IsGranted(PermissionService.PagesProductsDelete);
        _grid.Columns["Edit"]!.Visible = canEdit;
        _grid.Columns["Delete"]!.Visible = canDelete;

        foreach (var product in _products)
        {
            var index = _grid.Rows.Add(
                _placeholderImage,
                product.Name ?? string.Empty,
                product.Barcode ?? string.Empty,
                product.Price.ToString("0.00"),
                product.StockQuantity.ToString("0.##"),
                "Edit",
                "Delete");
            _grid.Rows[index].Tag = product;
            if (product.IsLockedGrocery)
            {
                _grid.Rows[index].Cells["Edit"].Value = "Locked";
                _grid.Rows[index].Cells["Delete"].Value = "Locked";
            }
        }
    }

    private async Task LoadRowImagesAsync(int loadId)
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (loadId != _loadId || IsDisposed)
            {
                return;
            }

            if (row.Tag is not ProductDto product)
            {
                continue;
            }

            var bytes = await _productService.GetImageAsync(product.ImagePath);
            if (loadId != _loadId || bytes == null || bytes.Length == 0 || IsDisposed)
            {
                continue;
            }

            try
            {
                using var stream = new MemoryStream(bytes);
                using var image = Image.FromStream(stream);
                if (row.Cells["Image"].Value is Image previous && !ReferenceEquals(previous, _placeholderImage))
                {
                    previous.Dispose();
                }

                row.Cells["Image"].Value = new Bitmap(image);
            }
            catch (Exception)
            {
                row.Cells["Image"].Value = _placeholderImage;
            }
        }
    }

    private async Task HandleGridActionAsync(DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        var product = GetProductAt(e.RowIndex);
        if (product == null)
        {
            return;
        }

        var column = _grid.Columns[e.ColumnIndex].Name;
        if (column == "Edit")
        {
            await OpenEditorAsync(product);
        }
        else if (column == "Delete")
        {
            await DeleteProductAsync(product);
        }
    }

    private async Task OpenEditorAsync(ProductDto? product)
    {
        if (product == null && !PermissionService.IsGranted(PermissionService.PagesProductsCreate))
        {
            ShowStatus("You do not have permission to create products.");
            return;
        }

        if (product != null && !PermissionService.IsGranted(PermissionService.PagesProductsEdit))
        {
            ShowStatus("You do not have permission to edit products.");
            return;
        }

        if (product?.IsLockedGrocery == true)
        {
            ShowStatus("The default Grocery entry cannot be edited.");
            return;
        }

        ProductDto? existing = product;
        if (product != null)
        {
            SetBusy(true, "Loading product...");
            try
            {
                existing = await _productService.GetAsync(product.Id);
            }
            catch (ApiException ex)
            {
                ShowStatus(ex.Message);
                return;
            }
            finally
            {
                SetBusy(false);
                if (_statusLabel.ForeColor != Theme.Danger)
                {
                    HideStatus();
                }
            }
        }

        using var dialog = new ProductEditForm(_productService, _categories, _brands, _units, existing);
        if (dialog.ShowDialog(FindForm() ?? this) == DialogResult.OK)
        {
            await LoadProductsAsync();
        }
    }

    private async Task DeleteProductAsync(ProductDto product)
    {
        if (!PermissionService.IsGranted(PermissionService.PagesProductsDelete))
        {
            ShowStatus("You do not have permission to delete products.");
            return;
        }

        if (product.IsLockedGrocery)
        {
            ShowStatus("The default Grocery entry cannot be deleted.");
            return;
        }

        var confirm = MessageBox.Show(
            FindForm() ?? this,
            $"Delete {product.Name}? This cannot be undone.",
            "Delete product",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        SetBusy(true, "Deleting product...");
        try
        {
            await _productService.DeleteAsync(product.Id);
            if (_skipCount >= _totalCount - 1 && _skipCount > 0)
            {
                _skipCount = Math.Max(0, _skipCount - _pageSize);
            }

            await LoadProductsAsync();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message);
        }
        catch (Exception)
        {
            ShowStatus("The product could not be deleted.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void UpdatePager()
    {
        var pageCount = Math.Max(1, (int)Math.Ceiling(_totalCount / (double)_pageSize));
        var currentPage = (_skipCount / _pageSize) + 1;
        _pageLabel.Text = $"Page {currentPage} of {pageCount} ({_totalCount} products)";
        _prevButton.Enabled = _skipCount > 0 && !_busy;
        _nextButton.Enabled = _skipCount + _pageSize < _totalCount && !_busy;
    }

    private ProductDto? GetProductAt(int rowIndex)
    {
        return _grid.Rows[rowIndex].Tag as ProductDto;
    }

    private void StyleGrid()
    {
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.ReadOnly = true;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Theme.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.GreenDeep;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = Theme.LabelFont;
        _grid.ColumnHeadersHeight = 42;
        _grid.DefaultCellStyle.Font = Theme.BodyFont;
        _grid.DefaultCellStyle.SelectionBackColor = Theme.GreenSoft;
        _grid.DefaultCellStyle.SelectionForeColor = Theme.TextPrimary;
        _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 251);
        _grid.RowTemplate.Height = 64;
        _grid.GridColor = Theme.CardBorder;

        _grid.Columns.Add(new DataGridViewImageColumn
        {
            Name = "Image",
            HeaderText = "Image",
            ImageLayout = DataGridViewImageCellLayout.Zoom,
            FillWeight = 70,
            DefaultCellStyle = { NullValue = _placeholderImage }
        });
        _grid.Columns.Add("Name", "Name");
        _grid.Columns.Add("Code", "Code");
        _grid.Columns.Add("Price", "Price");
        _grid.Columns.Add("Stock", "Stock");
        _grid.Columns.Add(new DataGridViewButtonColumn
        {
            Name = "Edit",
            HeaderText = "Edit",
            Text = "Edit",
            UseColumnTextForButtonValue = false,
            FillWeight = 60
        });
        _grid.Columns.Add(new DataGridViewButtonColumn
        {
            Name = "Delete",
            HeaderText = "Delete",
            Text = "Delete",
            UseColumnTextForButtonValue = false,
            FillWeight = 60
        });
        _grid.Columns["Name"]!.FillWeight = 160;
        _grid.Columns["Code"]!.FillWeight = 110;
    }

    private void ClearGridImages()
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells["Image"].Value is Image image && !ReferenceEquals(image, _placeholderImage))
            {
                image.Dispose();
                row.Cells["Image"].Value = _placeholderImage;
            }
        }
    }

    private void SetBusy(bool busy, string? message = null)
    {
        _busy = busy;
        _progressBar.Visible = busy;
        UseWaitCursor = busy;
        _addButton.Enabled = !busy;
        UpdatePager();
        if (!string.IsNullOrWhiteSpace(message))
        {
            _statusLabel.ForeColor = Theme.TextMuted;
            _statusLabel.Text = message;
            _statusLabel.Visible = true;
            LayoutProducts();
        }
    }

    private void ShowStatus(string message)
    {
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.Text = message;
        _statusLabel.Visible = true;
        LayoutProducts();
    }

    private void HideStatus()
    {
        _statusLabel.Visible = false;
        _statusLabel.Text = string.Empty;
        LayoutProducts();
    }

    private static void BindFilter(ComboBox combo, string allText, IEnumerable<LookupItem> items)
    {
        combo.Items.Clear();
        combo.Items.Add(new LookupItem { Id = null, Name = allText });
        foreach (var item in items)
        {
            combo.Items.Add(item);
        }

        combo.SelectedIndex = 0;
    }

    private static int? SelectedFilterId(ComboBox combo)
    {
        return combo.SelectedItem is LookupItem item ? item.Id : null;
    }

    private static ComboBox CreateFilterCombo()
    {
        return new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.BodyFont
        };
    }

    private static void StyleGhostButton(Button button, string text)
    {
        button.Text = text;
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Theme.GreenSoft;
        button.ForeColor = Theme.GreenDeep;
        button.Font = Theme.LabelFont;
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderSize = 0;
    }

    private static void ConfigureLabel(Label label, string text, Font font, Color color)
    {
        label.Text = text;
        label.Font = font;
        label.ForeColor = color;
        label.AutoSize = false;
        label.AutoEllipsis = false;
        label.UseMnemonic = false;
    }

    private static int MeasureLabel(Label label, int width)
    {
        if (string.IsNullOrWhiteSpace(label.Text))
        {
            return 24;
        }

        var size = TextRenderer.MeasureText(
            label.Text,
            label.Font,
            new Size(Math.Max(40, width), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
        return Math.Max(label.Font.Height + 6, size.Height + 6);
    }

    private static Image CreatePlaceholderImage()
    {
        var image = new Bitmap(48, 48);
        using var graphics = Graphics.FromImage(image);
        graphics.Clear(Theme.GreenSoft);
        using var pen = new Pen(Theme.CardBorder);
        graphics.DrawRectangle(pen, 0, 0, 47, 47);
        return image;
    }
}
