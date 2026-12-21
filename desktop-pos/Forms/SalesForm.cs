using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Models;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class SalesForm : Form
{
    private readonly AbpApiClient _apiClient;
    private readonly SalePosService _salePosService;
    private readonly Panel _topBar;
    private readonly Label _brandLabel;
    private readonly Label _userLabel;
    private readonly Label _branchLabel;
    private readonly Panel _leftPanel;
    private readonly Panel _rightPanel;
    private readonly Panel _searchHost;
    private readonly Label _barcodeChip;
    private readonly TextBox _searchBox;
    private readonly ListBox _suggestionList;
    private readonly Panel _categoryHost;
    private readonly FlowLayoutPanel _categoryPanel;
    private readonly Label _catalogTitle;
    private readonly Label _itemCountBadge;
    private readonly Label _catalogHint;
    private readonly FlowLayoutPanel _productPanel;
    private readonly Label _customerCaption;
    private readonly ComboBox _customerCombo;
    private readonly Label _cartTitle;
    private readonly Label _cartCountBadge;
    private readonly LinkLabel _clearCartLink;
    private readonly Panel _emptyCartPanel;
    private readonly FlowLayoutPanel _cartPanel;
    private readonly Panel _paymentHost;
    private readonly Button _cashButton;
    private readonly Button _cardButton;
    private readonly Button _creditButton;
    private readonly Label _subtotalValue;
    private readonly Label _discountValue;
    private readonly Label _taxValue;
    private readonly Label _totalValue;
    private readonly Label _statusLabel;
    private readonly ProgressBar _progressBar;
    private readonly ModernButton _checkoutButton;
    private readonly System.Windows.Forms.Timer _suggestionTimer;
    private readonly List<PosProductDto> _products = new();
    private readonly List<PosCustomerDto> _customers = new();
    private readonly List<CategoryLookupDto> _categories = new();
    private readonly List<CartLine> _cart = new();
    private readonly List<ProductCard> _productCards = new();
    private int? _selectedCategoryId;
    private int _paymentType;
    private bool _busy;
    private bool _loadingCatalog;
    private bool _embedded;
    private bool _layingOut;
    private bool _layoutDirty;

    public SalesForm()
    {
        _apiClient = new AbpApiClient();
        _salePosService = new SalePosService(_apiClient);

        _topBar = new Panel();
        _brandLabel = new Label();
        _userLabel = new Label();
        _branchLabel = new Label();
        _leftPanel = new Panel();
        _rightPanel = new Panel();
        _searchHost = new ResizePanel();
        _barcodeChip = new Label();
        _searchBox = new TextBox();
        _suggestionList = new ListBox();
        _categoryHost = new ResizePanel();
        _categoryPanel = new FlowLayoutPanel();
        _catalogTitle = new Label();
        _itemCountBadge = new Label();
        _catalogHint = new Label();
        _productPanel = new FlowLayoutPanel();
        _customerCaption = new Label();
        _customerCombo = new ComboBox();
        _cartTitle = new Label();
        _cartCountBadge = new Label();
        _clearCartLink = new LinkLabel();
        _emptyCartPanel = new ResizePanel();
        _cartPanel = new FlowLayoutPanel();
        _paymentHost = new ResizePanel();
        _cashButton = CreatePaymentButton("Cash");
        _cardButton = CreatePaymentButton("Card");
        _creditButton = CreatePaymentButton("Credit");
        _subtotalValue = CreateTotalValue();
        _discountValue = CreateTotalValue();
        _taxValue = CreateTotalValue();
        _totalValue = CreateTotalValue();
        _statusLabel = new Label();
        _progressBar = new ProgressBar();
        _checkoutButton = new ModernButton();
        _suggestionTimer = new System.Windows.Forms.Timer { Interval = 280 };

        InitializeForm();
        BuildLayout();
        WireEvents();
        HighlightPayment();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _suggestionTimer.Stop();
        _suggestionTimer.Dispose();
        _apiClient.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutSales();
    }

    private void InitializeForm()
    {
        Text = "SmartPos Sales";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.None;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1280, 800);
        BackColor = Theme.Workspace;
        Font = Theme.BodyFont;
        DoubleBuffered = true;
        KeyPreview = true;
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
        LayoutSales();
    }

    private void BuildLayout()
    {
        _topBar.BackColor = Theme.White;
        _topBar.Padding = new Padding(20, 12, 20, 12);

        ConfigureLabel(_brandLabel, "SmartPos", Theme.HeadingFont, Theme.TextPrimary);
        ConfigureLabel(_userLabel, SessionContext.DisplayName ?? SessionContext.UserName ?? "Signed in", Theme.BodyFont, Theme.TextMuted);
        ConfigureLabel(_branchLabel, SessionContext.BranchName ?? "No branch", Theme.LabelFont, Theme.GreenButton);
        _userLabel.TextAlign = ContentAlignment.MiddleRight;
        _branchLabel.TextAlign = ContentAlignment.MiddleRight;

        _leftPanel.BackColor = Theme.Workspace;
        _leftPanel.Padding = new Padding(16);

        _searchHost.BackColor = Theme.White;
        _searchHost.Paint += SearchHost_Paint;
        _searchBox.Font = Theme.BodyFont;
        _searchBox.PlaceholderText = "Search name or scan barcode";
        _searchBox.BorderStyle = BorderStyle.None;
        _searchBox.AutoSize = false;
        _searchBox.BackColor = Theme.White;
        _searchBox.GotFocus += (_, _) => _searchHost.Invalidate();
        _searchBox.LostFocus += (_, _) => _searchHost.Invalidate();
        _barcodeChip.Text = "Barcode";
        _barcodeChip.Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold);
        _barcodeChip.ForeColor = Theme.LoginSlate500;
        _barcodeChip.BackColor = Theme.LoginSlate100;
        _barcodeChip.TextAlign = ContentAlignment.MiddleCenter;
        _barcodeChip.AutoSize = false;

        _suggestionList.Visible = false;
        _suggestionList.Font = Theme.BodyFont;
        _suggestionList.IntegralHeight = false;

        _categoryHost.BackColor = Theme.White;
        _categoryHost.Paint += CategoryHost_Paint;
        _categoryPanel.AutoScroll = true;
        _categoryPanel.WrapContents = false;
        _categoryPanel.FlowDirection = FlowDirection.LeftToRight;
        _categoryPanel.BackColor = Theme.White;
        _categoryPanel.MouseWheel += CategoryPanel_MouseWheel;

        ConfigureLabel(_catalogTitle, "All Items", new Font("Segoe UI Semibold", 10f, FontStyle.Bold), Theme.LoginSlate700);
        ConfigureLabel(_itemCountBadge, "0 items", new Font("Segoe UI Semibold", 8f, FontStyle.Bold), Theme.LoginSlate600);
        _itemCountBadge.BackColor = Theme.LoginSlate200;
        _itemCountBadge.TextAlign = ContentAlignment.MiddleCenter;
        ConfigureLabel(_catalogHint, "Click any product card to add to cart", new Font("Segoe UI", 8.5f), Theme.LoginSlate500);
        _catalogHint.TextAlign = ContentAlignment.MiddleRight;

        _productPanel.AutoScroll = true;
        _productPanel.WrapContents = true;
        _productPanel.Padding = Padding.Empty;
        _productPanel.BackColor = Theme.Workspace;

        _rightPanel.BackColor = Theme.White;
        _rightPanel.Padding = new Padding(16);
        _rightPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.LoginSlate200);
            e.Graphics.DrawLine(pen, 0, 0, 0, _rightPanel.Height);
        };

        ConfigureLabel(_customerCaption, "CUSTOMER", new Font("Segoe UI Semibold", 8f, FontStyle.Bold), Theme.LoginSlate500);
        _customerCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _customerCombo.Font = Theme.BodyFont;
        _customerCombo.BackColor = Theme.LoginSlate100;

        ConfigureLabel(_cartTitle, "Order Cart", new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold), Theme.LoginSlate900);
        ConfigureLabel(_cartCountBadge, "0", new Font("Segoe UI Semibold", 8f, FontStyle.Bold), Theme.LoginEmerald800);
        _cartCountBadge.BackColor = Theme.EmeraldTint;
        _cartCountBadge.TextAlign = ContentAlignment.MiddleCenter;
        _clearCartLink.Text = "Clear all";
        _clearCartLink.AutoSize = true;
        _clearCartLink.LinkColor = Theme.RoseText;
        _clearCartLink.ActiveLinkColor = Theme.Danger;
        _clearCartLink.VisitedLinkColor = Theme.RoseText;
        _clearCartLink.LinkBehavior = LinkBehavior.HoverUnderline;
        _clearCartLink.Visible = false;

        _emptyCartPanel.BackColor = Theme.White;
        _emptyCartPanel.Resize += (_, _) => _emptyCartPanel.Invalidate();
        _emptyCartPanel.Paint += EmptyCart_Paint;

        _cartPanel.AutoScroll = true;
        _cartPanel.WrapContents = false;
        _cartPanel.FlowDirection = FlowDirection.TopDown;
        _cartPanel.BackColor = Theme.White;

        _statusLabel.AutoSize = false;
        _statusLabel.AutoEllipsis = false;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Font = Theme.BodyFont;
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.Visible = false;

        _progressBar.Style = ProgressBarStyle.Marquee;
        _progressBar.MarqueeAnimationSpeed = 30;
        _progressBar.Visible = false;

        _checkoutButton.Text = "Checkout";
        _checkoutButton.Height = 46;
        _checkoutButton.FillColor = Theme.LoginEmerald700;
        _checkoutButton.HoverColor = Theme.LoginEmerald800;
        _checkoutButton.PressedColor = Theme.LoginEmerald900;
        _checkoutButton.CornerRadius = 12;
        _checkoutButton.ShowLeadingCheck = true;

        _paymentHost.BackColor = Theme.LoginSlate100;
        _paymentHost.Paint += PaymentHost_Paint;

        _topBar.Controls.Add(_brandLabel);
        _topBar.Controls.Add(_userLabel);
        _topBar.Controls.Add(_branchLabel);
        _searchHost.Controls.Add(_searchBox);
        _searchHost.Controls.Add(_barcodeChip);
        _categoryHost.Controls.Add(_categoryPanel);
        _leftPanel.Controls.Add(_searchHost);
        _leftPanel.Controls.Add(_suggestionList);
        _leftPanel.Controls.Add(_categoryHost);
        _leftPanel.Controls.Add(_catalogTitle);
        _leftPanel.Controls.Add(_itemCountBadge);
        _leftPanel.Controls.Add(_catalogHint);
        _leftPanel.Controls.Add(_productPanel);
        _rightPanel.Controls.Add(_customerCaption);
        _rightPanel.Controls.Add(_customerCombo);
        _rightPanel.Controls.Add(_cartTitle);
        _rightPanel.Controls.Add(_cartCountBadge);
        _rightPanel.Controls.Add(_clearCartLink);
        _rightPanel.Controls.Add(_emptyCartPanel);
        _rightPanel.Controls.Add(_cartPanel);
        _paymentHost.Controls.Add(_cashButton);
        _paymentHost.Controls.Add(_cardButton);
        _paymentHost.Controls.Add(_creditButton);
        _rightPanel.Controls.Add(_paymentHost);
        AddTotalRow("Subtotal", _subtotalValue, 0);
        AddTotalRow("Discount", _discountValue, 1);
        AddTotalRow("Tax (0%)", _taxValue, 2);
        AddTotalRow("Grand Total", _totalValue, 3);
        _rightPanel.Controls.Add(_subtotalValue);
        _rightPanel.Controls.Add(_discountValue);
        _rightPanel.Controls.Add(_taxValue);
        _rightPanel.Controls.Add(_totalValue);
        _rightPanel.Controls.Add(_statusLabel);
        _rightPanel.Controls.Add(_progressBar);
        _rightPanel.Controls.Add(_checkoutButton);

        Controls.Add(_leftPanel);
        Controls.Add(_rightPanel);
        Controls.Add(_topBar);
        LayoutSales();
    }

    private void WireEvents()
    {
        Shown += async (_, _) =>
        {
            LayoutSales();
            await LoadCatalogAsync();
            _searchBox.Focus();
        };
        _searchBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                await LookupAndAddAsync();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                _suggestionList.Visible = false;
            }
        };
        _searchBox.TextChanged += (_, _) =>
        {
            _suggestionTimer.Stop();
            _suggestionTimer.Start();
            FilterVisibleProducts();
        };
        _suggestionTimer.Tick += async (_, _) =>
        {
            _suggestionTimer.Stop();
            await LoadSuggestionsAsync();
        };
        _suggestionList.Click += (_, _) => AddSelectedSuggestion();
        _suggestionList.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                AddSelectedSuggestion();
            }
        };
        _customerCombo.SelectedIndexChanged += (_, _) => RepriceCart();
        _cashButton.Click += (_, _) => SetPayment(0);
        _cardButton.Click += (_, _) => SetPayment(1);
        _creditButton.Click += (_, _) => SetPayment(2);
        _checkoutButton.Click += async (_, _) => await CheckoutAsync();
        _clearCartLink.Click += (_, _) =>
        {
            _cart.Clear();
            RenderCart();
        };
        _productPanel.Resize += (_, _) => LayoutSales();
        _leftPanel.SizeChanged += (_, _) => LayoutSales();
        _rightPanel.SizeChanged += (_, _) => LayoutSales();
    }

    private void LayoutSales()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        if (_layingOut)
        {
            _layoutDirty = true;
            return;
        }

        _layingOut = true;
        try
        {
            LayoutSalesCore();
        }
        finally
        {
            _layingOut = false;
            if (_layoutDirty)
            {
                _layoutDirty = false;
                LayoutSales();
            }
        }
    }

    private void LayoutSalesCore()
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
            _brandLabel.SetBounds(20, 18, brandWidth, 42);
            var sideWidth = Math.Min(360, Math.Max(220, ClientSize.Width - _brandLabel.Right - 52));
            _branchLabel.SetBounds(ClientSize.Width - sideWidth - 16, 12, sideWidth, 26);
            _userLabel.SetBounds(ClientSize.Width - sideWidth - 16, 40, sideWidth, 26);
        }

        var rightWidth = Math.Max(S(320), Math.Min(S(370), ClientSize.Width / 3));
        _rightPanel.SetBounds(ClientSize.Width - rightWidth, topHeight, rightWidth, ClientSize.Height - topHeight);
        _leftPanel.SetBounds(0, topHeight, ClientSize.Width - rightWidth, ClientSize.Height - topHeight);

        var leftWidth = Math.Max(280, _leftPanel.ClientSize.Width - S(32));
        _searchHost.SetBounds(S(16), S(16), leftWidth, S(46));
        _barcodeChip.SetBounds(leftWidth - S(84), S(10), S(72), S(26));
        _searchBox.SetBounds(S(40), (_searchHost.Height - S(24)) / 2, Math.Max(S(120), leftWidth - S(132)), S(24));
        _searchHost.Invalidate();
        var categoryTop = S(74);
        if (_suggestionList.Visible)
        {
            _suggestionList.SetBounds(S(16), S(66), leftWidth, S(132));
            categoryTop = S(206);
        }
        else
        {
            _suggestionList.SetBounds(S(16), S(66), leftWidth, 0);
        }

        var categoryHeight = MeasureCategoryHeight(leftWidth - S(16));
        _categoryHost.SetBounds(S(16), categoryTop, leftWidth, categoryHeight);
        _categoryPanel.SetBounds(S(8), S(8), leftWidth - S(16), Math.Max(S(32), categoryHeight - S(16)));
        UpdateCategoryScroll();
        var metaTop = categoryTop + categoryHeight + S(12);
        var titleWidth = Math.Min(S(220), TextRenderer.MeasureText(_catalogTitle.Text, _catalogTitle.Font).Width + S(8));
        var badgeWidth = Math.Max(S(72), TextRenderer.MeasureText(_itemCountBadge.Text, _itemCountBadge.Font).Width + S(16));
        _catalogTitle.SetBounds(S(16), metaTop, titleWidth, S(22));
        _itemCountBadge.SetBounds(S(16) + titleWidth + S(8), metaTop, badgeWidth, S(22));
        var hintLeft = _itemCountBadge.Right + S(12);
        _catalogHint.SetBounds(hintLeft, metaTop, Math.Max(S(80), leftWidth - hintLeft + S(16)), S(22));
        var productTop = metaTop + S(28);
        _productPanel.SetBounds(S(16), productTop, leftWidth, Math.Max(180, _leftPanel.ClientSize.Height - productTop - S(12)));
        LayoutProductCards();

        var cartWidth = Math.Max(280, _rightPanel.ClientSize.Width - S(32));
        _customerCaption.SetBounds(S(16), S(16), cartWidth, S(18));
        _customerCombo.SetBounds(S(16), S(38), cartWidth, S(36));
        _cartTitle.SetBounds(S(16), S(86), S(90), S(22));
        _cartCountBadge.SetBounds(S(108), S(86), S(28), S(22));
        _clearCartLink.Location = new Point(S(16) + cartWidth - _clearCartLink.PreferredWidth, S(88));

        var checkoutTop = _rightPanel.ClientSize.Height - S(62);
        var statusHeight = _statusLabel.Visible ? Math.Max(S(36), MeasureLabel(_statusLabel, cartWidth)) : 0;
        var totalsTop = checkoutTop - S(12) - statusHeight - S(118);
        var paymentTop = totalsTop - S(52);
        var cartTop = S(116);
        var cartHeight = Math.Max(S(120), paymentTop - cartTop - S(8));
        _cartPanel.SetBounds(S(16), cartTop, cartWidth, cartHeight);
        _emptyCartPanel.SetBounds(S(16), cartTop, cartWidth, cartHeight);
        _emptyCartPanel.Visible = _cart.Count == 0;
        _emptyCartPanel.Invalidate();
        _cartPanel.Visible = _cart.Count > 0;

        _paymentHost.SetBounds(S(16), paymentTop, cartWidth, S(44));
        var paymentPad = S(4);
        var paymentWidth = (_paymentHost.ClientSize.Width - (paymentPad * 2) - S(4)) / 3;
        _cashButton.SetBounds(paymentPad, paymentPad, paymentWidth, S(36));
        _cardButton.SetBounds(paymentPad + paymentWidth + S(2), paymentPad, paymentWidth, S(36));
        _creditButton.SetBounds(paymentPad + ((paymentWidth + S(2)) * 2), paymentPad, paymentWidth, S(36));
        ApplyRoundedRegion(_cashButton, S(8));
        ApplyRoundedRegion(_cardButton, S(8));
        ApplyRoundedRegion(_creditButton, S(8));

        LayoutTotalRow(0, totalsTop, cartWidth);
        LayoutTotalRow(1, totalsTop + S(24), cartWidth);
        LayoutTotalRow(2, totalsTop + S(48), cartWidth);
        LayoutTotalRow(3, totalsTop + S(76), cartWidth);

        var statusTop = totalsTop + S(104);
        _statusLabel.SetBounds(S(16), statusTop, cartWidth, Math.Max(statusHeight, 8));
        _progressBar.SetBounds(S(16), Math.Min(checkoutTop - S(10), statusTop + Math.Max(statusHeight, 8) + 4), cartWidth, 6);
        _checkoutButton.SetBounds(S(16), checkoutTop, cartWidth, S(46));

        var lineWidth = Math.Max(220, _cartPanel.ClientSize.Width - 8);
        foreach (Control control in _cartPanel.Controls)
        {
            control.Width = lineWidth;
        }

        _suggestionList.BringToFront();
    }

    private async Task LoadCatalogAsync()
    {
        SetBusy(true, "Loading products...");
        _loadingCatalog = true;
        try
        {
            var products = await _salePosService.GetProductsAsync();
            var categories = await _salePosService.GetCategoriesAsync();
            var customers = await _salePosService.GetCustomersAsync();

            _products.Clear();
            _products.AddRange(products);
            _categories.Clear();
            _categories.AddRange(categories);
            _customers.Clear();
            _customers.AddRange(customers);

            BindCategories();
            BindCustomers();
            BindProductCards();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message);
        }
        catch (Exception)
        {
            ShowStatus("Unable to load the sales catalog.");
        }
        finally
        {
            _loadingCatalog = false;
            SetBusy(false);
            if (_statusLabel.ForeColor != Theme.Danger)
            {
                HideStatus();
            }
        }
    }

    private void BindCategories()
    {
        var scroll = _categoryPanel.HorizontalScroll.Visible ? _categoryPanel.HorizontalScroll.Value : 0;
        _categoryPanel.SuspendLayout();
        _categoryPanel.Controls.Clear();
        _categoryPanel.Controls.Add(CreateCategoryChip("All", null));
        foreach (var category in _categories)
        {
            _categoryPanel.Controls.Add(CreateCategoryChip(category.Name ?? $"Category {category.Id}", category.Id));
        }

        _categoryPanel.ResumeLayout(true);
        UpdateCategoryScroll();
        ScrollCategories(scroll);
    }

    private void BindCustomers()
    {
        _customerCombo.Items.Clear();
        foreach (var customer in _customers)
        {
            _customerCombo.Items.Add(customer);
        }

        var walkIn = _customers.FindIndex(c => (c.Name ?? string.Empty).Contains("walk", StringComparison.OrdinalIgnoreCase));
        if (_customerCombo.Items.Count > 0)
        {
            _customerCombo.SelectedIndex = walkIn >= 0 ? walkIn : 0;
        }
    }

    private void BindProductCards()
    {
        _productPanel.SuspendLayout();
        foreach (var existing in _productCards)
        {
            existing.Dispose();
        }

        _productCards.Clear();
        _productPanel.Controls.Clear();
        foreach (var product in _products)
        {
            var card = new ProductCard(product, ResolveUnitPrice(product.Price, product.WholesalePrice));
            card.Selected += (_, selected) => AddProduct(selected);
            card.SetCartQuantity(_cart.FirstOrDefault(x => x.ProductId == product.Id)?.Quantity ?? 0);
            _productCards.Add(card);
            _productPanel.Controls.Add(card);
            _ = LoadCardImageAsync(card);
        }

        _productPanel.ResumeLayout(true);
        FilterVisibleProducts();
    }

    private async Task LoadCardImageAsync(ProductCard card)
    {
        var bytes = await _salePosService.GetImageAsync(card.Product.ImagePath);
        if (bytes == null || bytes.Length == 0 || card.IsDisposed)
        {
            return;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            using var image = Image.FromStream(stream);
            card.SetImage(new Bitmap(image));
        }
        catch (Exception)
        {
            // Keep the placeholder when an image cannot be decoded.
        }
    }

    private void FilterVisibleProducts()
    {
        var keyword = _searchBox.Text.Trim();
        var visibleCount = 0;
        _productPanel.SuspendLayout();
        foreach (var card in _productCards)
        {
            var product = card.Product;
            var matchesCategory = !_selectedCategoryId.HasValue || product.CategoryId == _selectedCategoryId.Value;
            var matchesKeyword = string.IsNullOrWhiteSpace(keyword)
                || (product.Name ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || (product.Barcode ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase);
            var visible = matchesCategory && matchesKeyword;
            card.Visible = visible;
            if (!visible)
            {
                continue;
            }

            card.SetPrice(ResolveUnitPrice(product.Price, product.WholesalePrice));
            card.SetCartQuantity(_cart.FirstOrDefault(x => x.ProductId == product.Id)?.Quantity ?? 0);
            visibleCount++;
        }

        _productPanel.ResumeLayout(true);
        _productPanel.AutoScrollPosition = Point.Empty;

        var categoryName = _selectedCategoryId.HasValue
            ? _categories.FirstOrDefault(c => c.Id == _selectedCategoryId.Value)?.Name ?? "Items"
            : "All Items";
        _catalogTitle.Text = categoryName;
        _itemCountBadge.Text = visibleCount == 1 ? "1 item" : $"{visibleCount} items";
        LayoutProductCards();
        LayoutSales();
    }

    private async Task LoadSuggestionsAsync()
    {
        var keyword = _searchBox.Text.Trim();
        if (keyword.Length < 2)
        {
            _suggestionList.Visible = false;
            LayoutSales();
            return;
        }

        try
        {
            var suggestions = await _salePosService.GetSuggestionsAsync(keyword, _selectedCategoryId);
            _suggestionList.Items.Clear();
            foreach (var item in suggestions.Take(12))
            {
                _suggestionList.Items.Add(item.Name ?? item.Barcode ?? $"Product {item.Id}");
            }

            _suggestionList.Tag = suggestions;
            _suggestionList.Visible = suggestions.Count > 0;
            LayoutSales();
        }
        catch (ApiException)
        {
            _suggestionList.Visible = false;
        }
    }

    private void AddSelectedSuggestion()
    {
        if (_suggestionList.SelectedIndex < 0 || _suggestionList.Tag is not List<PosProductDto> suggestions)
        {
            return;
        }

        if (_suggestionList.SelectedIndex >= suggestions.Count)
        {
            return;
        }

        AddProduct(suggestions[_suggestionList.SelectedIndex]);
        _suggestionList.Visible = false;
        _searchBox.Clear();
        _searchBox.Focus();
        LayoutSales();
    }

    private async Task LookupAndAddAsync()
    {
        var keyword = _searchBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return;
        }

        SetBusy(true, "Looking up product...");
        try
        {
            var product = await _salePosService.GetProductAsync(keyword);
            AddProduct(product);
            _searchBox.Clear();
            _suggestionList.Visible = false;
            HideStatus();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message);
        }
        finally
        {
            SetBusy(false);
            _searchBox.Focus();
            LayoutSales();
        }
    }

    private void AddProduct(PosProductDto product)
    {
        var existing = _cart.FirstOrDefault(x => x.ProductId == product.Id);
        var allowDecimal = AllowsDecimalQty();
        var minAddQty = SaleQuantityRules.MinQty(allowDecimal);
        var nextQty = (existing?.Quantity ?? 0) + 1;
        if (!CanUseStock(product.StockQuantity, existing == null ? minAddQty : nextQty))
        {
            ShowStatus($"Not enough stock for {product.Name}.");
            return;
        }

        if (existing == null)
        {
            var initialQty = 1m;
            if (!SessionContext.IsRestaurant && allowDecimal && product.StockQuantity > 0 && product.StockQuantity < 1)
            {
                initialQty = SaleQuantityRules.Round(product.StockQuantity, true);
            }

            _cart.Add(new CartLine
            {
                ProductId = product.Id,
                Name = product.Name ?? $"Product {product.Id}",
                Quantity = initialQty,
                RetailPrice = product.Price,
                WholesalePrice = product.WholesalePrice,
                UnitPrice = ResolveUnitPrice(product.Price, product.WholesalePrice),
                StockQuantity = product.StockQuantity
            });
        }
        else
        {
            existing.Quantity = nextQty;
        }

        HideStatus();
        RenderCart();
    }

    private void ChangeQuantity(int productId, decimal delta)
    {
        var line = _cart.FirstOrDefault(x => x.ProductId == productId);
        if (line == null)
        {
            return;
        }

        var next = SaleQuantityRules.Round(line.Quantity + delta, AllowsDecimalQty());
        if (next <= 0)
        {
            _cart.Remove(line);
        }
        else if (!CanUseStock(line.StockQuantity, next))
        {
            ShowStatus($"Not enough stock for {line.Name}.");
            return;
        }
        else
        {
            line.Quantity = next;
        }

        RenderCart();
    }

    private void SetQuantity(int productId, decimal quantity)
    {
        var line = _cart.FirstOrDefault(x => x.ProductId == productId);
        if (line == null)
        {
            return;
        }

        var allowDecimal = AllowsDecimalQty();
        var next = SaleQuantityRules.Round(quantity, allowDecimal);
        if (next < SaleQuantityRules.MinQty(allowDecimal))
        {
            _cart.Remove(line);
            RenderCart();
            return;
        }

        if (!CanUseStock(line.StockQuantity, next))
        {
            ShowStatus($"Not enough stock for {line.Name}.");
            RenderCart();
            return;
        }

        line.Quantity = next;
        RenderCart();
    }

    private void RemoveLine(int productId)
    {
        _cart.RemoveAll(x => x.ProductId == productId);
        RenderCart();
    }

    private void RepriceCart()
    {
        var allowDecimal = AllowsDecimalQty();
        var roundedWholesaleQty = false;
        foreach (var line in _cart)
        {
            line.UnitPrice = ResolveUnitPrice(line.RetailPrice, line.WholesalePrice);
            var nextQty = SaleQuantityRules.Round(line.Quantity, allowDecimal);
            if (nextQty != line.Quantity)
            {
                line.Quantity = Math.Max(SaleQuantityRules.MinQty(allowDecimal), nextQty);
                roundedWholesaleQty = true;
            }
        }

        if (roundedWholesaleQty)
        {
            ShowStatus("Wholesale quantity was rounded to a whole number.");
        }

        RenderCart();
        FilterVisibleProducts();
    }

    private void RenderCart()
    {
        _cartPanel.Controls.Clear();
        foreach (var line in _cart)
        {
            var control = new CartLineControl(line.ProductId, line.Name, line.Quantity, line.UnitPrice, AllowsDecimalQty())
            {
                Width = Math.Max(240, _cartPanel.ClientSize.Width - 8)
            };
            control.IncreaseClicked += (_, id) => ChangeQuantity(id, 1);
            control.DecreaseClicked += (_, id) => ChangeQuantity(id, -1);
            control.QuantityCommitted += (_, qty) => SetQuantity(line.ProductId, qty);
            _cartPanel.Controls.Add(control);
        }

        var itemCount = _cart.Sum(x => x.Quantity);
        _cartCountBadge.Text = itemCount.ToString("0.##");
        _clearCartLink.Visible = _cart.Count > 0;
        RefreshProductBadges();
        UpdateTotals();
        LayoutSales();
    }

    private void UpdateTotals()
    {
        var subtotal = Math.Round(_cart.Sum(x => x.Quantity * x.UnitPrice), 2);
        var discount = SessionContext.DiscountAmount;
        if (SessionContext.DiscountPercent > 0 && discount <= 0)
        {
            discount = Math.Round(subtotal * SessionContext.DiscountPercent / 100m, 2);
        }

        if (discount < 0)
        {
            discount = 0;
        }

        if (discount > subtotal)
        {
            discount = subtotal;
        }

        var taxable = subtotal - discount;
        var tax = Math.Round(taxable * SessionContext.TaxPercent / 100m, 2);
        var total = Math.Round(taxable + tax, 2);

        _subtotalValue.Text = subtotal.ToString("0.00");
        _discountValue.Text = discount.ToString("0.00");
        _taxValue.Text = tax.ToString("0.00");
        _totalValue.Text = total.ToString("0.00");
        foreach (Control control in _rightPanel.Controls)
        {
            if (Equals(control.Tag, "total-caption-2"))
            {
                control.Text = $"Tax ({SessionContext.TaxPercent:0.##}%)";
            }
        }
    }

    private async Task CheckoutAsync()
    {
        if (_busy)
        {
            return;
        }

        if (_customerCombo.SelectedItem is not PosCustomerDto customer)
        {
            ShowStatus("Select a customer before checkout.");
            return;
        }

        if (_cart.Count == 0)
        {
            ShowStatus("Add at least one product to the cart.");
            return;
        }

        var allowDecimal = AllowsDecimalQty();
        foreach (var line in _cart)
        {
            line.Quantity = SaleQuantityRules.Round(line.Quantity, allowDecimal);
            if (line.Quantity < SaleQuantityRules.MinQty(allowDecimal))
            {
                ShowStatus(allowDecimal
                    ? "Quantity must be greater than zero."
                    : "Wholesale quantity must be a whole number.");
                return;
            }
        }

        SetBusy(true, "Completing sale...");
        try
        {
            var created = await _salePosService.CreateSaleAsync(new CreateSaleRequest
            {
                BranchId = SessionContext.BranchId,
                CustomerId = customer.Id,
                SaleDate = DateTime.Now,
                PaymentType = _paymentType,
                Lines = _cart.Select(line => new CreateSaleLineRequest
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice
                }).ToList()
            });

            _cart.Clear();
            RenderCart();
            await LoadCatalogAsync();
            MessageBox.Show(
                FindForm() ?? this,
                $"Sale completed.{Environment.NewLine}Invoice: {created.InvoiceNo}{Environment.NewLine}Total: {created.TotalAmount:0.00}",
                "SmartPos",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message);
        }
        catch (Exception)
        {
            ShowStatus("The sale could not be completed.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private Button CreateCategoryChip(string text, int? categoryId)
    {
        var selected = _selectedCategoryId == categoryId;
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = selected ? Theme.LoginEmerald700 : Theme.LoginSlate100,
            ForeColor = selected ? Theme.White : Theme.LoginSlate600,
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 6, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.BorderColor = selected ? Theme.LoginEmerald700 : Theme.LoginSlate200;
        button.SizeChanged += (_, _) => ApplyPillRegion(button);
        button.MouseWheel += CategoryPanel_MouseWheel;
        button.Click += (_, _) =>
        {
            _selectedCategoryId = categoryId;
            BindCategories();
            FilterVisibleProducts();
        };
        return button;
    }

    private decimal ResolveUnitPrice(decimal retailPrice, decimal wholesalePrice)
    {
        var customer = _customerCombo.SelectedItem as PosCustomerDto;
        if (customer?.CustomerType == 1)
        {
            return wholesalePrice > 0 ? wholesalePrice : retailPrice;
        }

        return retailPrice;
    }

    private bool AllowsDecimalQty()
    {
        var customer = _customerCombo.SelectedItem as PosCustomerDto;
        return SaleQuantityRules.AllowsDecimal(customer?.CustomerType ?? 0);
    }

    private bool CanUseStock(decimal stockQuantity, decimal requested)
    {
        return SessionContext.IsRestaurant || requested <= stockQuantity;
    }

    private void SetPayment(int paymentType)
    {
        _paymentType = paymentType;
        HighlightPayment();
    }

    private void HighlightPayment()
    {
        StylePayment(_cashButton, _paymentType == 0);
        StylePayment(_cardButton, _paymentType == 1);
        StylePayment(_creditButton, _paymentType == 2);
    }

    private static void StylePayment(Button button, bool selected)
    {
        button.BackColor = selected ? Theme.LoginEmerald700 : Theme.LoginSlate100;
        button.ForeColor = selected ? Theme.White : Theme.LoginSlate600;
    }

    private void SetBusy(bool busy, string? message = null)
    {
        _busy = busy;
        _checkoutButton.Enabled = !busy;
        _progressBar.Visible = busy;
        UseWaitCursor = busy;
        if (!string.IsNullOrWhiteSpace(message))
        {
            _statusLabel.ForeColor = Theme.TextMuted;
            _statusLabel.Text = message;
            _statusLabel.Visible = true;
        }

        LayoutSales();
    }

    private void ShowStatus(string message)
    {
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.Text = message;
        _statusLabel.Visible = true;
        LayoutSales();
    }

    private void HideStatus()
    {
        if (_loadingCatalog)
        {
            return;
        }

        _statusLabel.Visible = false;
        _statusLabel.Text = string.Empty;
        _statusLabel.ForeColor = Theme.Danger;
        LayoutSales();
    }

    private void AddTotalRow(string caption, Label valueLabel, int index)
    {
        var captionLabel = new Label
        {
            Text = caption,
            Font = index == 3 ? new Font("Segoe UI Semibold", 11f, FontStyle.Bold) : Theme.BodyFont,
            ForeColor = index == 3 ? Theme.LoginSlate900 : Theme.LoginSlate600,
            AutoSize = false,
            UseMnemonic = false,
            Tag = "total-caption-" + index
        };
        valueLabel.Tag = "total-value-" + index;
        valueLabel.Font = index == 3 ? new Font("Segoe UI Semibold", 13f, FontStyle.Bold) : Theme.LabelFont;
        valueLabel.ForeColor = index == 3 ? Theme.LoginEmerald800 : Theme.LoginSlate900;
        _rightPanel.Controls.Add(captionLabel);
    }

    private void LayoutTotalRow(int index, int top, int width)
    {
        foreach (Control control in _rightPanel.Controls)
        {
            if (Equals(control.Tag, "total-caption-" + index))
            {
                control.SetBounds(S(16), top, width / 2, S(24));
            }
        }

        var value = index switch
        {
            0 => _subtotalValue,
            1 => _discountValue,
            2 => _taxValue,
            _ => _totalValue
        };
        value.SetBounds(S(16) + (width / 2), top, width / 2, S(24));
        value.TextAlign = ContentAlignment.MiddleRight;
    }

    private Label EnsureRightLabel(string text, int left, int top, int width)
    {
        var existing = _rightPanel.Controls.OfType<Label>().FirstOrDefault(x => Equals(x.Tag, "customer-caption"));
        if (existing == null)
        {
            existing = new Label
            {
                Text = text,
                Font = Theme.LabelFont,
                ForeColor = Theme.TextPrimary,
                AutoSize = false,
                UseMnemonic = false,
                Tag = "customer-caption"
            };
            _rightPanel.Controls.Add(existing);
        }

        existing.SetBounds(left, top, width, 22);
        return existing;
    }

    private int MeasureCategoryHeight(int width)
    {
        var chipHeight = S(32);
        var contentWidth = 0;
        foreach (Control chip in _categoryPanel.Controls)
        {
            chipHeight = Math.Max(chipHeight, Math.Max(chip.Height, chip.PreferredSize.Height));
            contentWidth += chip.PreferredSize.Width + chip.Margin.Horizontal;
        }

        var scrollHeight = contentWidth > width ? SystemInformation.HorizontalScrollBarHeight : 0;
        return Math.Max(S(52), chipHeight + scrollHeight + S(16));
    }

    private void UpdateCategoryScroll()
    {
        var contentWidth = 0;
        var contentHeight = 0;
        foreach (Control chip in _categoryPanel.Controls)
        {
            contentWidth += chip.Width + chip.Margin.Horizontal;
            contentHeight = Math.Max(contentHeight, chip.Height + chip.Margin.Vertical);
        }

        _categoryPanel.AutoScrollMinSize = new Size(contentWidth, Math.Min(contentHeight, _categoryPanel.ClientSize.Height));
    }

    private void CategoryPanel_MouseWheel(object? sender, MouseEventArgs e)
    {
        if (!_categoryPanel.HorizontalScroll.Visible)
        {
            return;
        }

        var step = e.Delta > 0 ? -S(56) : S(56);
        ScrollCategories(_categoryPanel.HorizontalScroll.Value + step);
        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }
    }

    private void ScrollCategories(int value)
    {
        if (!_categoryPanel.HorizontalScroll.Visible)
        {
            return;
        }

        var bar = _categoryPanel.HorizontalScroll;
        var max = Math.Max(bar.Minimum, bar.Maximum - bar.LargeChange + 1);
        var next = Math.Max(bar.Minimum, Math.Min(max, value));
        bar.Value = next;
        bar.Value = next;
    }

    private void LayoutProductCards()
    {
        if (_productCards.Count == 0 || _productPanel.ClientSize.Width <= 0)
        {
            return;
        }

        var margin = S(4);
        var gap = margin * 2;
        var available = Math.Max(S(160), _productPanel.ClientSize.Width);
        var columns = Math.Max(2, Math.Min(5, available / Math.Max(1, S(128) + gap)));
        var cardWidth = FitCardWidth(available, columns, gap);
        if ((cardWidth + gap) * columns > available && columns > 2)
        {
            columns--;
            cardWidth = FitCardWidth(available, columns, gap);
        }

        ApplyCardSize(cardWidth, margin, 0);
        FillCardRow(columns, margin);
        AlignRowHeights(margin);
        FillCardRow(columns, margin);
        AlignRowHeights(margin);
    }

    private int FitCardWidth(int available, int columns, int gap)
    {
        return Math.Max(S(110), (available - (columns * gap)) / columns);
    }

    private void FillCardRow(int columns, int margin)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var row = FirstVisibleRow();
            if (row.Count == 0)
            {
                return;
            }

            var leftover = _productPanel.ClientSize.Width - (row[^1].Right + row[^1].Margin.Right);
            if (row.Count < columns)
            {
                var nextSlot = row[0].Width + row[0].Margin.Horizontal;
                leftover = -Math.Max(columns, nextSlot - leftover);
            }
            else
            {
                columns = row.Count;
            }

            if (leftover == 0)
            {
                return;
            }

            var adjust = leftover / columns;
            var remainder = leftover % columns;
            if (adjust == 0 && remainder == 0)
            {
                return;
            }

            var widths = new int[columns];
            for (var column = 0; column < columns; column++)
            {
                var sourceWidth = row[Math.Min(column, row.Count - 1)].Width;
                var extra = adjust + (column < Math.Abs(remainder) ? Math.Sign(remainder) : 0);
                widths[column] = Math.Max(S(110), sourceWidth + extra);
            }

            var visible = VisibleCards();
            _productPanel.SuspendLayout();
            for (var index = 0; index < visible.Count; index++)
            {
                var width = widths[index % columns];
                visible[index].Margin = new Padding(margin);
                visible[index].SetCardSize(width, visible[index].MeasureNameHeight(width));
            }

            _productPanel.ResumeLayout(true);
        }
    }

    private void AlignRowHeights(int margin)
    {
        var visible = VisibleCards();
        if (visible.Count == 0)
        {
            return;
        }

        _productPanel.SuspendLayout();
        var rowStart = 0;
        while (rowStart < visible.Count)
        {
            var rowTop = visible[rowStart].Top;
            var rowEnd = rowStart + 1;
            while (rowEnd < visible.Count && visible[rowEnd].Top == rowTop)
            {
                rowEnd++;
            }

            var nameHeight = S(18);
            for (var index = rowStart; index < rowEnd; index++)
            {
                nameHeight = Math.Max(nameHeight, visible[index].MeasureNameHeight(visible[index].Width));
            }

            for (var index = rowStart; index < rowEnd; index++)
            {
                visible[index].Margin = new Padding(margin);
                visible[index].SetCardSize(visible[index].Width, nameHeight);
            }

            rowStart = rowEnd;
        }

        _productPanel.ResumeLayout(true);
    }

    private void ApplyCardSize(int cardWidth, int margin, int nameHeight)
    {
        _productPanel.SuspendLayout();
        foreach (var card in _productCards)
        {
            card.Margin = new Padding(margin);
            if (nameHeight > 0)
            {
                card.SetCardSize(cardWidth, nameHeight);
            }
            else
            {
                card.SetCardWidth(cardWidth);
            }
        }

        _productPanel.ResumeLayout(true);
    }

    private List<ProductCard> VisibleCards()
    {
        var cards = new List<ProductCard>();
        foreach (var card in _productCards)
        {
            if (card.Visible)
            {
                cards.Add(card);
            }
        }

        return cards;
    }

    private List<ProductCard> FirstVisibleRow()
    {
        var visible = VisibleCards();
        var row = new List<ProductCard>();
        if (visible.Count == 0)
        {
            return row;
        }

        _productPanel.PerformLayout();
        var rowTop = visible[0].Top;
        foreach (var card in visible)
        {
            if (card.Top != rowTop)
            {
                break;
            }

            row.Add(card);
        }

        return row;
    }

    private void RefreshProductBadges()
    {
        foreach (Control control in _productPanel.Controls)
        {
            if (control is not ProductCard card)
            {
                continue;
            }

            var quantity = _cart.FirstOrDefault(x => x.ProductId == card.Product.Id)?.Quantity ?? 0;
            card.SetCartQuantity(quantity);
        }
    }

    private void SearchHost_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.Workspace);
        using var fill = new SolidBrush(Theme.White);
        using var pen = new Pen(_searchBox.Focused ? Theme.LoginEmerald700 : Theme.LoginSlate200);
        var bounds = new Rectangle(0, 0, _searchHost.Width - 1, _searchHost.Height - 1);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, 12);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, 12);
        GraphicsHelper.DrawSearchIcon(e.Graphics, new Rectangle(S(12), (_searchHost.Height - S(18)) / 2, S(18), S(18)), Theme.LoginSlate400);
    }

    private void PaymentHost_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.White);
        using var fill = new SolidBrush(Theme.LoginSlate100);
        using var pen = new Pen(Theme.LoginSlate200);
        var bounds = new Rectangle(0, 0, _paymentHost.Width - 1, _paymentHost.Height - 1);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, S(12));
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, S(12));
    }

    private static void ApplyPillRegion(Control control)
    {
        ApplyRoundedRegion(control, Math.Max(1, control.Height / 2));
    }

    private static void ApplyRoundedRegion(Control control, int radius)
    {
        if (control.Width <= 0 || control.Height <= 0)
        {
            return;
        }

        using var path = GraphicsHelper.CreateRoundedRectangle(new Rectangle(0, 0, control.Width, control.Height), radius);
        control.Region?.Dispose();
        control.Region = new Region(path);
    }

    private void CategoryHost_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.Workspace);
        using var fill = new SolidBrush(Theme.White);
        using var pen = new Pen(Theme.LoginSlate200);
        var bounds = new Rectangle(0, 0, _categoryHost.Width - 1, _categoryHost.Height - 1);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, 12);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, 12);
    }

    private void EmptyCart_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.White);
        var iconBox = new Rectangle((_emptyCartPanel.ClientSize.Width - S(56)) / 2, Math.Max(S(24), _emptyCartPanel.ClientSize.Height / 2 - S(70)), S(56), S(56));
        using var fill = new SolidBrush(Theme.LoginSlate100);
        using var pen = new Pen(Theme.LoginSlate200);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, iconBox, 14);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, iconBox, 14);
        GraphicsHelper.DrawCartIcon(e.Graphics, new Rectangle(iconBox.X + S(14), iconBox.Y + S(14), S(28), S(28)), Theme.LoginSlate400);

        using var titleFont = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold);
        using var detailFont = new Font("Segoe UI", 9f);
        TextRenderer.DrawText(
            e.Graphics,
            "Your cart is empty",
            titleFont,
            new Rectangle(S(12), iconBox.Bottom + S(12), _emptyCartPanel.ClientSize.Width - S(24), S(24)),
            Theme.LoginSlate700,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            e.Graphics,
            "Select items from the menu grid to start building an order.",
            detailFont,
            new Rectangle(S(24), iconBox.Bottom + S(36), _emptyCartPanel.ClientSize.Width - S(48), S(40)),
            Theme.LoginSlate400,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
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

    private static Button CreatePaymentButton(string text)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.LabelFont,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Label CreateTotalValue()
    {
        return new Label
        {
            Text = "0.00",
            ForeColor = Theme.TextPrimary,
            AutoSize = false,
            UseMnemonic = false
        };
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

    private sealed class ResizePanel : Panel
    {
        public ResizePanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            UpdateStyles();
        }
    }
}
