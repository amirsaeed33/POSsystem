using System.Globalization;
using System.Reflection;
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
    private readonly Panel _toolbarCard;
    private readonly Panel _searchHost;
    private readonly TextBox _searchBox;
    private readonly Button _clearSearchButton;
    private readonly RoundedFilterCombo _categoryFilter;
    private readonly RoundedFilterCombo _brandFilter;
    private readonly RoundedFilterCombo _unitFilter;
    private readonly ComboBox _categoryCombo;
    private readonly ComboBox _brandCombo;
    private readonly ComboBox _unitCombo;
    private readonly ModernButton _addButton;
    private readonly Panel _tableCard;
    private readonly DataGridView _grid;
    private readonly Panel _emptyPanel;
    private readonly Panel _pager;
    private readonly Button _prevButton;
    private readonly Button _nextButton;
    private readonly Label _pageLabel;
    private readonly Label _pageSizeLabel;
    private readonly ComboBox _pageSizeCombo;
    private readonly Label _statusLabel;
    private readonly ProgressBar _progressBar;
    private readonly System.Windows.Forms.Timer _searchTimer;
    private readonly ProductActionMenu _actionMenu;
    private readonly List<CategoryLookupDto> _categories = new();
    private readonly List<BrandLookupDto> _brands = new();
    private readonly List<UnitLookupDto> _units = new();
    private readonly List<ProductDto> _products = new();
    private readonly Dictionary<int, Image> _rowImages = new();
    private int _skipCount;
    private int _pageSize = 20;
    private int _totalCount;
    private int _loadId;
    private int _hoverRow = -1;
    private bool _busy;
    private bool _lookupsReady;
    private bool _hasLoaded;
    private bool _suppressFilter;
    private bool _embedded;
    private bool _searchFocused;
    private bool _canEdit;
    private bool _canDelete;

    public event EventHandler<int>? CatalogCountChanged;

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
        _toolbarCard = new CardPanel();
        _searchHost = new Panel();
        _searchBox = new TextBox();
        _clearSearchButton = new Button();
        _categoryFilter = new RoundedFilterCombo();
        _brandFilter = new RoundedFilterCombo();
        _unitFilter = new RoundedFilterCombo();
        _categoryCombo = _categoryFilter.Combo;
        _brandCombo = _brandFilter.Combo;
        _unitCombo = _unitFilter.Combo;
        _addButton = new ModernButton();
        _tableCard = new CardPanel();
        _grid = new DataGridView();
        _emptyPanel = new Panel();
        _pager = new Panel();
        _prevButton = new Button();
        _nextButton = new Button();
        _pageLabel = new Label();
        _pageSizeLabel = new Label();
        _pageSizeCombo = CreateFilterCombo();
        _statusLabel = new Label();
        _progressBar = new ProgressBar();
        _searchTimer = new System.Windows.Forms.Timer { Interval = 320 };
        _actionMenu = new ProductActionMenu();

        InitializeForm();
        BuildLayout();
        WireEvents();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _searchTimer.Stop();
        _searchTimer.Dispose();
        _actionMenu.Dispose();
        ClearGridImages();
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
        AutoScaleMode = AutoScaleMode.None;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1280, 800);
        BackColor = Theme.Canvas;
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
        ConfigureLabel(_titleLabel, "Products", Theme.LabelFont, Theme.LoginEmerald700);
        ConfigureLabel(_userLabel, SessionContext.DisplayName ?? SessionContext.UserName ?? "Signed in", Theme.BodyFont, Theme.TextMuted);
        ConfigureLabel(_branchLabel, SessionContext.BranchName ?? "No branch", Theme.LabelFont, Theme.LoginEmerald700);
        _userLabel.TextAlign = ContentAlignment.MiddleRight;
        _branchLabel.TextAlign = ContentAlignment.MiddleRight;

        _toolbarCard.BackColor = Theme.White;
        _searchHost.BackColor = Theme.White;
        _searchHost.Paint += SearchHost_Paint;
        _searchBox.BorderStyle = BorderStyle.None;
        _searchBox.Font = new Font("Segoe UI", 10f);
        _searchBox.ForeColor = Theme.LoginSlate900;
        _searchBox.BackColor = Color.FromArgb(248, 250, 252);
        _searchBox.PlaceholderText = "Search name or barcode";
        _clearSearchButton.Text = "Clear";
        _clearSearchButton.FlatStyle = FlatStyle.Flat;
        _clearSearchButton.FlatAppearance.BorderSize = 0;
        _clearSearchButton.BackColor = Color.FromArgb(248, 250, 252);
        _clearSearchButton.ForeColor = Theme.LoginSlate500;
        _clearSearchButton.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        _clearSearchButton.Cursor = Cursors.Hand;
        _clearSearchButton.Visible = false;
        _clearSearchButton.TabStop = false;

        _addButton.Text = "Add Product";
        _addButton.ShowLeadingPlus = true;
        _addButton.FillColor = Theme.LoginEmerald700;
        _addButton.HoverColor = Theme.LoginEmerald800;
        _addButton.PressedColor = Theme.LoginEmerald900;
        _addButton.CornerRadius = 12;
        _addButton.Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
        _addButton.Visible = false;

        StyleGrid();

        _emptyPanel.BackColor = Theme.White;
        _emptyPanel.Visible = false;
        _emptyPanel.Paint += EmptyPanel_Paint;

        _tableCard.BackColor = Theme.White;
        _pager.BackColor = Theme.White;
        _pager.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.LoginSlate200);
            e.Graphics.DrawLine(pen, 0, 0, _pager.Width, 0);
        };
        StylePagerButton(_prevButton, "Previous", false);
        StylePagerButton(_nextButton, "Next", true);
        ConfigureLabel(_pageLabel, "Page 1 of 1 • 0 products", new Font("Segoe UI", 9.5f), Theme.LoginSlate500);
        _pageLabel.TextAlign = ContentAlignment.MiddleLeft;
        ConfigureLabel(_pageSizeLabel, "Rows per page", new Font("Segoe UI", 9f), Theme.LoginSlate500);
        _pageSizeLabel.TextAlign = ContentAlignment.MiddleLeft;
        _pageSizeCombo.Items.AddRange(new object[] { "20", "50", "100" });
        _pageSizeCombo.SelectedItem = "20";

        _statusLabel.AutoSize = false;
        _statusLabel.AutoEllipsis = true;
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
        _searchHost.Controls.Add(_searchBox);
        _searchHost.Controls.Add(_clearSearchButton);
        _toolbarCard.Controls.Add(_searchHost);
        _toolbarCard.Controls.Add(_addButton);
        _toolbarCard.Controls.Add(_categoryFilter);
        _toolbarCard.Controls.Add(_brandFilter);
        _toolbarCard.Controls.Add(_unitFilter);
        _pager.Controls.Add(_prevButton);
        _pager.Controls.Add(_nextButton);
        _pager.Controls.Add(_pageLabel);
        _pager.Controls.Add(_pageSizeLabel);
        _pager.Controls.Add(_pageSizeCombo);
        _tableCard.Controls.Add(_grid);
        _tableCard.Controls.Add(_emptyPanel);
        _tableCard.Controls.Add(_pager);
        Controls.Add(_tableCard);
        Controls.Add(_toolbarCard);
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
            _clearSearchButton.Visible = _searchBox.Text.Length > 0;
            LayoutSearchInner();
            _searchTimer.Stop();
            _searchTimer.Start();
        };
        _searchBox.GotFocus += (_, _) =>
        {
            _searchFocused = true;
            _searchHost.Invalidate();
        };
        _searchBox.LostFocus += (_, _) =>
        {
            _searchFocused = false;
            _searchHost.Invalidate();
        };
        _searchHost.Click += (_, _) => _searchBox.Focus();
        _clearSearchButton.Click += (_, _) =>
        {
            _searchBox.Clear();
            _searchBox.Focus();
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
        _grid.CellMouseClick += async (_, e) => await HandleGridActionAsync(e);
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && _grid.Columns[e.ColumnIndex].Name != "Actions")
            {
                await OpenEditorAsync(GetProductAt(e.RowIndex));
            }
        };
        _grid.CellMouseEnter += (_, e) => SetHoverRow(e.RowIndex);
        _grid.CellMouseLeave += (_, _) => SetHoverRow(-1);
        _grid.MouseLeave += (_, _) => SetHoverRow(-1);
        _grid.CellPainting += Grid_CellPainting;
    }

    private void LayoutProducts()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var topHeight = _embedded ? 0 : S(72);
        _topBar.Visible = !_embedded;
        if (!_embedded)
        {
            _topBar.SetBounds(0, 0, ClientSize.Width, topHeight);
            var brandWidth = Math.Max(S(180), TextRenderer.MeasureText(_brandLabel.Text, _brandLabel.Font).Width + S(16));
            _brandLabel.SetBounds(S(20), S(8), brandWidth, S(32));
            _titleLabel.SetBounds(S(20), S(40), Math.Max(brandWidth, S(120)), S(22));
            var sideWidth = Math.Min(S(340), Math.Max(S(220), ClientSize.Width - brandWidth - S(60)));
            _branchLabel.SetBounds(ClientSize.Width - sideWidth - S(20), S(12), sideWidth, S(24));
            _userLabel.SetBounds(ClientSize.Width - sideWidth - S(20), S(38), sideWidth, S(24));
        }

        var pad = S(20);
        var toolbarHeight = S(124);
        _toolbarCard.SetBounds(pad, topHeight + S(16), Math.Max(S(320), ClientSize.Width - (pad * 2)), toolbarHeight);

        var addWidth = S(148);
        var innerPad = S(14);
        var searchWidth = Math.Max(S(220), _toolbarCard.ClientSize.Width - (innerPad * 2) - (_addButton.Visible ? addWidth + S(12) : 0));
        _searchHost.SetBounds(innerPad, innerPad, searchWidth, S(42));
        _addButton.SetBounds(_toolbarCard.ClientSize.Width - innerPad - addWidth, innerPad, addWidth, S(42));
        LayoutSearchInner();

        var filterTop = innerPad + S(42) + S(10);
        var filterGap = S(10);
        var filterWidth = Math.Max(S(140), (_toolbarCard.ClientSize.Width - (innerPad * 2) - (filterGap * 2)) / 3);
        _categoryFilter.SetBounds(innerPad, filterTop, filterWidth, S(40));
        _brandFilter.SetBounds(innerPad + filterWidth + filterGap, filterTop, filterWidth, S(40));
        _unitFilter.SetBounds(innerPad + ((filterWidth + filterGap) * 2), filterTop, filterWidth, S(40));

        var statusHeight = _statusLabel.Visible ? S(28) : 0;
        _statusLabel.SetBounds(pad, _toolbarCard.Bottom + S(8), ClientSize.Width - (pad * 2), Math.Max(statusHeight, S(8)));
        _progressBar.SetBounds(pad, _toolbarCard.Bottom + S(6), ClientSize.Width - (pad * 2), S(4));

        var tableTop = _toolbarCard.Bottom + S(16) + statusHeight;
        var tableHeight = Math.Max(S(220), ClientSize.Height - tableTop - S(16));
        _tableCard.SetBounds(pad, tableTop, Math.Max(S(320), ClientSize.Width - (pad * 2)), tableHeight);

        var pagerHeight = S(58);
        _pager.SetBounds(1, _tableCard.ClientSize.Height - pagerHeight, Math.Max(S(200), _tableCard.ClientSize.Width - 2), pagerHeight);
        _prevButton.SetBounds(S(16), S(12), S(96), S(34));
        _nextButton.SetBounds(_prevButton.Right + S(8), S(12), S(72), S(34));
        _pageSizeCombo.SetBounds(_pager.Width - S(84), S(12), S(68), S(34));
        var pageSizeLeft = _pageSizeCombo.Left - S(128);
        _pageSizeLabel.SetBounds(pageSizeLeft, S(12), S(120), S(34));
        _pageLabel.SetBounds(_nextButton.Right + S(12), S(12), Math.Max(S(160), pageSizeLeft - _nextButton.Right - S(24)), S(34));
        _pageSizeLabel.BringToFront();
        _pageSizeCombo.BringToFront();

        _grid.ColumnHeadersHeight = S(44);
        _grid.RowTemplate.Height = S(58);
        foreach (DataGridViewRow row in _grid.Rows)
        {
            row.Height = S(58);
        }

        var gridBounds = new Rectangle(1, 1, Math.Max(S(200), _tableCard.ClientSize.Width - 2), Math.Max(S(80), _pager.Top - 1));
        _grid.SetBounds(gridBounds.X, gridBounds.Y, gridBounds.Width, gridBounds.Height);
        _emptyPanel.SetBounds(gridBounds.X, gridBounds.Y, gridBounds.Width, gridBounds.Height);
        _emptyPanel.Visible = _hasLoaded && !_busy && _products.Count == 0 && !_statusLabel.Visible;
        if (_emptyPanel.Visible)
        {
            _emptyPanel.BringToFront();
        }

        _pager.BringToFront();
    }

    private void LayoutSearchInner()
    {
        var clearWidth = _clearSearchButton.Visible ? S(52) : 0;
        _clearSearchButton.SetBounds(Math.Max(S(8), _searchHost.Width - clearWidth - S(8)), S(7), clearWidth, Math.Max(S(20), _searchHost.Height - S(14)));
        var textLeft = S(38);
        var textRight = clearWidth + S(12);
        _searchBox.SetBounds(textLeft, Math.Max(S(8), (_searchHost.Height - _searchBox.PreferredHeight) / 2), Math.Max(S(40), _searchHost.Width - textLeft - textRight), _searchBox.PreferredHeight);
    }

    private async Task LoadScreenAsync()
    {
        SetBusy(true);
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
        SetBusy(true);
        try
        {
            var keyword = _searchBox.Text;
            var categoryId = SelectedFilterId(_categoryCombo);
            var brandId = SelectedFilterId(_brandCombo);
            var unitId = SelectedFilterId(_unitCombo);
            var page = await _productService.GetAllAsync(
                keyword,
                categoryId,
                brandId,
                unitId,
                _skipCount,
                _pageSize);

            if (loadId != _loadId || IsDisposed)
            {
                return;
            }

            _products.Clear();
            _products.AddRange(page.Items);
            _totalCount = page.TotalCount;
            _hasLoaded = true;
            BindGrid();
            UpdatePager();
            HideStatus();
            if (string.IsNullOrWhiteSpace(keyword) && categoryId == null && brandId == null && unitId == null)
            {
                CatalogCountChanged?.Invoke(this, _totalCount);
            }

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
        _canEdit = PermissionService.IsGranted(PermissionService.PagesProductsEdit);
        _canDelete = PermissionService.IsGranted(PermissionService.PagesProductsDelete);
        _hoverRow = -1;

        foreach (var product in _products)
        {
            var index = _grid.Rows.Add(
                string.Empty,
                product.Name ?? string.Empty,
                product.Barcode ?? string.Empty,
                product.Price,
                product.StockQuantity,
                string.Empty);
            _grid.Rows[index].Tag = product;
        }

        _grid.ClearSelection();
        LayoutProducts();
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
                var bitmap = new Bitmap(image);
                if (_rowImages.Remove(product.Id, out var previous))
                {
                    previous.Dispose();
                }

                _rowImages[product.Id] = bitmap;
                _grid.InvalidateRow(row.Index);
            }
            catch (Exception)
            {
                // Keep the placeholder when the stored image cannot be decoded.
            }
        }
    }

    private async Task HandleGridActionAsync(DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "Actions")
        {
            return;
        }

        var product = GetProductAt(e.RowIndex);
        if (product == null)
        {
            return;
        }

        if (product.IsLockedGrocery || (!_canEdit && !_canDelete))
        {
            return;
        }

        var cell = _grid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true);
        ShowActionMenu(product, _grid.PointToScreen(new Point(cell.Right - S(4), cell.Bottom - S(2))));
    }

    private void ShowActionMenu(ProductDto product, Point screenPoint)
    {
        _actionMenu.Items.Clear();
        if (_canEdit)
        {
            _actionMenu.AddEditItem(async (_, _) => await OpenEditorAsync(product));
        }

        if (_canDelete)
        {
            _actionMenu.AddDeleteItem(async (_, _) => await DeleteProductAsync(product));
        }

        if (_actionMenu.Items.Count == 0)
        {
            return;
        }

        BeginInvoke(() =>
        {
            _actionMenu.Show(screenPoint);
            PlaceActionMenu(screenPoint);
        });
    }

    private void PlaceActionMenu(Point anchor)
    {
        var workingArea = Screen.FromControl(_grid).WorkingArea;
        var width = Math.Max(_actionMenu.Width, _actionMenu.PreferredSize.Width);
        var height = Math.Max(_actionMenu.Height, _actionMenu.PreferredSize.Height);
        var left = anchor.X - width;
        var top = anchor.Y;
        if (left < workingArea.Left + S(8))
        {
            left = workingArea.Left + S(8);
        }

        if (left + width > workingArea.Right - S(8))
        {
            left = workingArea.Right - width - S(8);
        }

        if (top + height > workingArea.Bottom - S(8))
        {
            top = Math.Max(workingArea.Top + S(8), anchor.Y - height - S(28));
        }

        _actionMenu.Location = new Point(left, top);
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
            SetBusy(true);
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

        SetBusy(true);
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
        _pageLabel.Text = $"Page {currentPage} of {pageCount} • {_totalCount} products";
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
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.LoginSlate100;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.LoginSlate500;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.LoginSlate100;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.DefaultCellStyle.Font = Theme.BodyFont;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 253, 244);
        _grid.DefaultCellStyle.SelectionForeColor = Theme.LoginSlate900;
        _grid.DefaultCellStyle.BackColor = Theme.White;
        _grid.RowTemplate.Height = 58;
        _grid.ColumnHeadersHeight = 44;
        _grid.GridColor = Theme.LoginSlate100;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        EnableGridDoubleBuffer(_grid);

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Image",
            HeaderText = "IMAGE",
            FillWeight = 70,
            MinimumWidth = 76
        });
        _grid.Columns.Add("Name", "NAME");
        _grid.Columns.Add("Code", "CODE");
        _grid.Columns.Add("Price", "PRICE");
        _grid.Columns.Add("Stock", "STOCK");
        _grid.Columns.Add("Actions", "ACTIONS");
        _grid.Columns["Name"]!.FillWeight = 170;
        _grid.Columns["Code"]!.FillWeight = 130;
        _grid.Columns["Price"]!.FillWeight = 90;
        _grid.Columns["Stock"]!.FillWeight = 80;
        _grid.Columns["Actions"]!.FillWeight = 55;
        _grid.Columns["Actions"]!.MinimumWidth = 84;
        _grid.Columns["Price"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        _grid.Columns["Stock"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _grid.Columns["Actions"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
    }

    private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.Graphics == null || e.ColumnIndex < 0)
        {
            return;
        }

        e.Handled = true;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        if (e.RowIndex < 0)
        {
            PaintHeader(e);
            return;
        }

        var product = GetProductAt(e.RowIndex);
        var hovered = e.RowIndex == _hoverRow || _grid.Rows[e.RowIndex].Selected;
        var back = hovered ? Color.FromArgb(240, 253, 244) : Theme.White;
        var fillBounds = e.CellBounds;
        fillBounds.Width += 1;
        fillBounds.Height += 1;
        using (var brush = new SolidBrush(back))
        {
            e.Graphics.FillRectangle(brush, fillBounds);
        }

        using (var pen = new Pen(Theme.LoginSlate100))
        {
            e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
        }

        if (product == null)
        {
            return;
        }

        var column = _grid.Columns[e.ColumnIndex].Name;
        if (column == "Image")
        {
            PaintImage(e.Graphics, e.CellBounds, product);
            return;
        }

        if (column == "Name")
        {
            using var font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            TextRenderer.DrawText(
                e.Graphics,
                product.Name ?? string.Empty,
                font,
                Rectangle.Inflate(e.CellBounds, -S(8), 0),
                hovered ? Theme.LoginEmerald900 : Theme.LoginSlate900,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            return;
        }

        if (column == "Code")
        {
            PaintCode(e.Graphics, e.CellBounds, product.Barcode);
            return;
        }

        if (column == "Price")
        {
            using var font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            var price = "Rs. " + product.Price.ToString("N2", CultureInfo.GetCultureInfo("en-US"));
            TextRenderer.DrawText(
                e.Graphics,
                price,
                font,
                Rectangle.Inflate(e.CellBounds, -S(12), 0),
                Theme.LoginEmerald800,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        if (column == "Stock")
        {
            PaintStock(e.Graphics, e.CellBounds, product.StockQuantity);
            return;
        }

        if (column == "Actions")
        {
            PaintActions(e.Graphics, e.CellBounds, product);
        }
    }

    private void PaintHeader(DataGridViewCellPaintingEventArgs e)
    {
        using var brush = new SolidBrush(Theme.LoginSlate100);
        var headerBounds = e.CellBounds;
        headerBounds.Width += 1;
        headerBounds.Height += 1;
        e.Graphics!.FillRectangle(brush, headerBounds);
        using var pen = new Pen(Theme.LoginSlate200);
        e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);

        var column = _grid.Columns[e.ColumnIndex];
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        var bounds = Rectangle.Inflate(e.CellBounds, -S(12), 0);
        if (column.Name == "Price" || column.Name == "Actions")
        {
            flags |= TextFormatFlags.Right;
        }
        else if (column.Name == "Stock")
        {
            flags |= TextFormatFlags.HorizontalCenter;
        }
        else
        {
            flags |= TextFormatFlags.Left;
        }

        using var font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        TextRenderer.DrawText(e.Graphics, column.HeaderText, font, bounds, Theme.LoginSlate500, flags);
    }

    private void PaintImage(Graphics graphics, Rectangle cell, ProductDto product)
    {
        var size = S(40);
        var bounds = new Rectangle(cell.X + S(16), cell.Y + (cell.Height - size) / 2, size, size);
        using var clip = GraphicsHelper.CreateRoundedRectangle(bounds, S(10));
        var state = graphics.Save();
        graphics.SetClip(clip);
        if (_rowImages.TryGetValue(product.Id, out var image))
        {
            graphics.DrawImage(image, bounds);
        }
        else
        {
            using var fill = new SolidBrush(Theme.EmeraldTint);
            graphics.FillRectangle(fill, bounds);
            GraphicsHelper.DrawBoxIcon(graphics, Rectangle.Inflate(bounds, -S(10), -S(10)), Theme.LoginEmerald700);
        }

        graphics.Restore(state);
        using var pen = new Pen(Color.FromArgb(28, Theme.LoginEmerald700));
        GraphicsHelper.DrawRoundedRectangle(graphics, pen, bounds, S(10));
    }

    private void PaintCode(Graphics graphics, Rectangle cell, string? barcode)
    {
        var text = string.IsNullOrWhiteSpace(barcode) ? "—" : barcode;
        using var font = new Font("Consolas", 9f);
        var textSize = TextRenderer.MeasureText(text, font);
        var width = Math.Min(cell.Width - S(16), textSize.Width + S(16));
        var height = S(26);
        var bounds = new Rectangle(cell.X + S(8), cell.Y + (cell.Height - height) / 2, Math.Max(S(36), width), height);
        using var fill = new SolidBrush(Theme.LoginSlate100);
        using var pen = new Pen(Theme.LoginSlate200);
        GraphicsHelper.FillRoundedRectangle(graphics, fill, bounds, S(6));
        GraphicsHelper.DrawRoundedRectangle(graphics, pen, bounds, S(6));
        TextRenderer.DrawText(
            graphics,
            text,
            font,
            bounds,
            Theme.LoginSlate600,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    private void PaintStock(Graphics graphics, Rectangle cell, decimal stock)
    {
        var inStock = stock > 0;
        var text = stock.ToString("0.##", CultureInfo.InvariantCulture);
        using var font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        var textSize = TextRenderer.MeasureText(text, font);
        var width = Math.Max(S(54), textSize.Width + S(28));
        var height = S(26);
        var bounds = new Rectangle(cell.X + (cell.Width - width) / 2, cell.Y + (cell.Height - height) / 2, width, height);
        var fillColor = inStock ? Color.FromArgb(236, 253, 245) : Theme.RoseSoft;
        var textColor = inStock ? Color.FromArgb(4, 120, 87) : Theme.RoseText;
        var dotColor = inStock ? Color.FromArgb(16, 185, 129) : Theme.LoginRose500;
        using var fill = new SolidBrush(fillColor);
        using var pen = new Pen(inStock ? Color.FromArgb(167, 243, 208) : Color.FromArgb(254, 205, 211));
        GraphicsHelper.FillRoundedRectangle(graphics, fill, bounds, height / 2);
        GraphicsHelper.DrawRoundedRectangle(graphics, pen, bounds, height / 2);
        using var dot = new SolidBrush(dotColor);
        graphics.FillEllipse(dot, bounds.X + S(8), bounds.Y + (height - S(6)) / 2, S(6), S(6));
        TextRenderer.DrawText(
            graphics,
            text,
            font,
            new Rectangle(bounds.X + S(16), bounds.Y, bounds.Width - S(20), bounds.Height),
            textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void PaintActions(Graphics graphics, Rectangle cell, ProductDto product)
    {
        if (product.IsLockedGrocery)
        {
            using var font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
            TextRenderer.DrawText(
                graphics,
                "Locked",
                font,
                Rectangle.Inflate(cell, -S(12), 0),
                Theme.LoginSlate500,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        if (!_canEdit && !_canDelete)
        {
            return;
        }

        var bounds = GetMoreButtonRect(cell);
        using var fill = new SolidBrush(Theme.White);
        using var pen = new Pen(Theme.LoginSlate200);
        GraphicsHelper.FillRoundedRectangle(graphics, fill, bounds, S(8));
        GraphicsHelper.DrawRoundedRectangle(graphics, pen, bounds, S(8));
        GraphicsHelper.DrawMoreIcon(graphics, Rectangle.Inflate(bounds, -S(8), -S(6)), Theme.LoginSlate600);
    }

    private Rectangle GetMoreButtonRect(Rectangle cell)
    {
        var size = S(32);
        return new Rectangle(cell.Right - size - S(12), cell.Y + (cell.Height - size) / 2, size, size);
    }

    private void SetHoverRow(int rowIndex)
    {
        if (_hoverRow == rowIndex)
        {
            return;
        }

        var previous = _hoverRow;
        _hoverRow = rowIndex;
        if (previous >= 0 && previous < _grid.Rows.Count)
        {
            _grid.InvalidateRow(previous);
        }

        if (_hoverRow >= 0 && _hoverRow < _grid.Rows.Count)
        {
            _grid.InvalidateRow(_hoverRow);
        }
    }

    private void SearchHost_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.White);
        var bounds = new Rectangle(0, 0, _searchHost.Width - 1, _searchHost.Height - 1);
        var fillColor = _searchFocused ? Theme.White : Color.FromArgb(248, 250, 252);
        using var fill = new SolidBrush(fillColor);
        using var pen = new Pen(_searchFocused ? Theme.LoginEmerald700 : Theme.LoginSlate200, _searchFocused ? 1.6f : 1.2f);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, S(12));
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, S(12));
        _searchBox.BackColor = fillColor;
        _clearSearchButton.BackColor = fillColor;
        GraphicsHelper.DrawSearchIcon(
            e.Graphics,
            new Rectangle(S(12), (_searchHost.Height - S(16)) / 2, S(16), S(16)),
            _searchFocused ? Theme.LoginEmerald700 : Theme.LoginSlate400);
    }

    private void EmptyPanel_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.Clear(Theme.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var iconBox = new Rectangle((_emptyPanel.Width - S(48)) / 2, Math.Max(S(28), (_emptyPanel.Height / 2) - S(56)), S(48), S(48));
        using var fill = new SolidBrush(Theme.LoginSlate100);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, iconBox, S(14));
        GraphicsHelper.DrawSearchIcon(e.Graphics, Rectangle.Inflate(iconBox, -S(14), -S(14)), Theme.LoginSlate400);
        using var titleFont = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold);
        using var bodyFont = new Font("Segoe UI", 9.5f);
        TextRenderer.DrawText(
            e.Graphics,
            "No matching products",
            titleFont,
            new Rectangle(S(16), iconBox.Bottom + S(12), _emptyPanel.Width - S(32), S(24)),
            Theme.LoginSlate700,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            e.Graphics,
            "Try adjusting your search or filter selections.",
            bodyFont,
            new Rectangle(S(16), iconBox.Bottom + S(36), _emptyPanel.Width - S(32), S(22)),
            Theme.LoginSlate500,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void ClearGridImages()
    {
        foreach (var image in _rowImages.Values)
        {
            image.Dispose();
        }

        _rowImages.Clear();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _progressBar.Visible = busy;
        UseWaitCursor = busy;
        _addButton.Enabled = !busy;
        UpdatePager();
        LayoutProducts();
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
            Font = new Font("Segoe UI", 9.5f),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.White,
            ForeColor = Theme.LoginSlate700
        };
    }

    private static void StylePagerButton(Button button, string text, bool accent)
    {
        button.Text = text;
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = accent ? Theme.EmeraldTint : Theme.White;
        button.ForeColor = accent ? Theme.LoginEmerald800 : Theme.LoginSlate500;
        button.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderColor = accent ? Color.FromArgb(50, Theme.LoginEmerald700) : Theme.LoginSlate200;
        button.FlatAppearance.BorderSize = 1;
    }

    private static void ConfigureLabel(Label label, string text, Font font, Color color)
    {
        label.Text = text;
        label.Font = font;
        label.ForeColor = color;
        label.AutoSize = false;
        label.AutoEllipsis = true;
        label.UseMnemonic = false;
        label.BackColor = Color.Transparent;
    }

    private static void EnableGridDoubleBuffer(DataGridView grid)
    {
        typeof(DataGridView).InvokeMember(
            "DoubleBuffered",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
            null,
            grid,
            new object[] { true });
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    private sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.White;
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            ApplyRoundRegion();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Canvas);
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            var radius = Math.Max(8, DpiScale.Px(this, 12));
            using var fill = new SolidBrush(Theme.White);
            using var pen = new Pen(Color.FromArgb(204, Theme.LoginSlate200));
            GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, radius);
            GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, radius);
        }

        private void ApplyRoundRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            using var path = GraphicsHelper.CreateRoundedRectangle(new Rectangle(0, 0, Width, Height), Math.Max(8, DpiScale.Px(this, 12)));
            Region?.Dispose();
            Region = new Region(path);
        }
    }
}
