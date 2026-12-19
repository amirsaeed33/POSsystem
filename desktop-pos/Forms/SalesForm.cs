using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Models;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class SalesForm : Form
{
    private readonly AbpApiClient _apiClient;
    private readonly SalePosService _salePosService;
    private readonly PermissionService _permissionService;
    private readonly Panel _topBar;
    private readonly Label _brandLabel;
    private readonly Label _userLabel;
    private readonly Label _branchLabel;
    private readonly Button _productsButton;
    private readonly Panel _leftPanel;
    private readonly Panel _rightPanel;
    private readonly Label _searchLabel;
    private readonly TextBox _searchBox;
    private readonly ListBox _suggestionList;
    private readonly FlowLayoutPanel _categoryPanel;
    private readonly FlowLayoutPanel _productPanel;
    private readonly ComboBox _customerCombo;
    private readonly FlowLayoutPanel _cartPanel;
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
    private int? _selectedCategoryId;
    private int _paymentType;
    private bool _busy;
    private bool _loadingCatalog;

    public SalesForm()
    {
        _apiClient = new AbpApiClient();
        _salePosService = new SalePosService(_apiClient);
        _permissionService = new PermissionService(_apiClient);

        _topBar = new Panel();
        _brandLabel = new Label();
        _userLabel = new Label();
        _branchLabel = new Label();
        _productsButton = new Button();
        _leftPanel = new Panel();
        _rightPanel = new Panel();
        _searchLabel = new Label();
        _searchBox = new TextBox();
        _suggestionList = new ListBox();
        _categoryPanel = new FlowLayoutPanel();
        _productPanel = new FlowLayoutPanel();
        _customerCombo = new ComboBox();
        _cartPanel = new FlowLayoutPanel();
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
        AutoScaleMode = AutoScaleMode.Font;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1280, 800);
        BackColor = Theme.Surface;
        Font = Theme.BodyFont;
        DoubleBuffered = true;
        KeyPreview = true;
        WindowState = FormWindowState.Maximized;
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

        _productsButton.Text = "Products";
        _productsButton.FlatStyle = FlatStyle.Flat;
        _productsButton.BackColor = Theme.GreenSoft;
        _productsButton.ForeColor = Theme.GreenDeep;
        _productsButton.Font = Theme.LabelFont;
        _productsButton.Cursor = Cursors.Hand;
        _productsButton.FlatAppearance.BorderSize = 0;
        _productsButton.Visible = false;

        _leftPanel.BackColor = Theme.Surface;
        _leftPanel.Padding = new Padding(16);

        ConfigureLabel(_searchLabel, "Search name or scan barcode", Theme.LabelFont, Theme.TextMuted);
        _searchBox.Font = Theme.BodyFont;
        _searchBox.PlaceholderText = "Search name or scan barcode";
        _searchBox.BorderStyle = BorderStyle.FixedSingle;

        _suggestionList.Visible = false;
        _suggestionList.Font = Theme.BodyFont;
        _suggestionList.IntegralHeight = false;

        _categoryPanel.AutoScroll = true;
        _categoryPanel.WrapContents = true;
        _categoryPanel.BackColor = Theme.Surface;

        _productPanel.AutoScroll = true;
        _productPanel.WrapContents = true;
        _productPanel.BackColor = Theme.Surface;

        _rightPanel.BackColor = Theme.White;
        _rightPanel.Padding = new Padding(16);
        _rightPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.CardBorder);
            e.Graphics.DrawLine(pen, 0, 0, 0, _rightPanel.Height);
        };

        _customerCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _customerCombo.Font = Theme.BodyFont;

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
        _checkoutButton.Height = 48;

        _topBar.Controls.Add(_brandLabel);
        _topBar.Controls.Add(_productsButton);
        _topBar.Controls.Add(_userLabel);
        _topBar.Controls.Add(_branchLabel);
        _leftPanel.Controls.Add(_searchLabel);
        _leftPanel.Controls.Add(_searchBox);
        _leftPanel.Controls.Add(_suggestionList);
        _leftPanel.Controls.Add(_categoryPanel);
        _leftPanel.Controls.Add(_productPanel);
        _rightPanel.Controls.Add(_customerCombo);
        _rightPanel.Controls.Add(_cartPanel);
        _rightPanel.Controls.Add(_cashButton);
        _rightPanel.Controls.Add(_cardButton);
        _rightPanel.Controls.Add(_creditButton);
        AddTotalRow("Preview subtotal", _subtotalValue, 0);
        AddTotalRow("Preview discount", _discountValue, 1);
        AddTotalRow("Preview tax", _taxValue, 2);
        AddTotalRow("Preview grand total", _totalValue, 3);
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
            await LoadPermissionsAsync();
            await LoadCatalogAsync();
            _searchBox.Focus();
        };
        _productsButton.Click += async (_, _) => await OpenProductsAsync();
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
        _productPanel.Resize += (_, _) => LayoutSales();
    }

    private void LayoutSales()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var topHeight = 78;
        _topBar.SetBounds(0, 0, ClientSize.Width, topHeight);
        var brandWidth = Math.Max(220, TextRenderer.MeasureText(_brandLabel.Text, _brandLabel.Font).Width + 24);
        _brandLabel.SetBounds(20, 18, brandWidth, 42);
        var productsLeft = _brandLabel.Right + 16;
        if (_productsButton.Visible)
        {
            _productsButton.SetBounds(productsLeft, 20, 128, 38);
        }

        var leftUsed = _productsButton.Visible ? productsLeft + 148 : _brandLabel.Right + 20;
        var sideWidth = Math.Min(360, Math.Max(220, ClientSize.Width - leftUsed - 32));
        _branchLabel.SetBounds(ClientSize.Width - sideWidth - 16, 12, sideWidth, 26);
        _userLabel.SetBounds(ClientSize.Width - sideWidth - 16, 40, sideWidth, 26);

        var rightWidth = Math.Max(360, Math.Min(440, ClientSize.Width / 3));
        _rightPanel.SetBounds(ClientSize.Width - rightWidth, topHeight, rightWidth, ClientSize.Height - topHeight);
        _leftPanel.SetBounds(0, topHeight, ClientSize.Width - rightWidth, ClientSize.Height - topHeight);

        var leftWidth = Math.Max(280, _leftPanel.ClientSize.Width - 32);
        _searchLabel.SetBounds(16, 12, leftWidth, 22);
        _searchBox.SetBounds(16, 36, leftWidth, 36);
        var categoryTop = 80;
        if (_suggestionList.Visible)
        {
            _suggestionList.SetBounds(16, 76, leftWidth, 132);
            categoryTop = 216;
        }
        else
        {
            _suggestionList.SetBounds(16, 76, leftWidth, 0);
        }

        var categoryHeight = MeasureCategoryHeight(leftWidth);
        _categoryPanel.SetBounds(16, categoryTop, leftWidth, categoryHeight);
        var productTop = categoryTop + categoryHeight + 8;
        _productPanel.SetBounds(16, productTop, leftWidth, Math.Max(180, _leftPanel.ClientSize.Height - productTop - 16));

        var cartWidth = Math.Max(300, _rightPanel.ClientSize.Width - 32);
        var customerLabel = EnsureRightLabel("Customer", 16, 16, cartWidth);
        _customerCombo.SetBounds(16, 42, cartWidth, 32);

        var checkoutTop = _rightPanel.ClientSize.Height - 64;
        var statusHeight = _statusLabel.Visible ? Math.Max(36, MeasureLabel(_statusLabel, cartWidth)) : 0;
        var statusTop = checkoutTop - 12 - statusHeight;
        var progressTop = statusTop - 12;
        var totalsBlockHeight = 112;
        var totalsTop = progressTop - totalsBlockHeight;
        var paymentTop = totalsTop - 48;
        var cartBottom = paymentTop - 12;
        _cartPanel.SetBounds(16, 84, cartWidth, Math.Max(120, cartBottom - 84));

        paymentTop = _cartPanel.Bottom + 12;
        totalsTop = paymentTop + 48;
        var paymentWidth = (cartWidth - 16) / 3;
        _cashButton.SetBounds(16, paymentTop, paymentWidth, 38);
        _cardButton.SetBounds(20 + paymentWidth, paymentTop, paymentWidth, 38);
        _creditButton.SetBounds(24 + (paymentWidth * 2), paymentTop, paymentWidth, 38);

        LayoutTotalRow(0, totalsTop, cartWidth);
        LayoutTotalRow(1, totalsTop + 26, cartWidth);
        LayoutTotalRow(2, totalsTop + 52, cartWidth);
        LayoutTotalRow(3, totalsTop + 80, cartWidth);

        statusTop = totalsTop + 108;
        _statusLabel.SetBounds(16, statusTop, cartWidth, Math.Max(statusHeight, 8));
        _progressBar.SetBounds(16, Math.Min(checkoutTop - 10, statusTop + Math.Max(statusHeight, 8) + 4), cartWidth, 6);
        _checkoutButton.SetBounds(16, checkoutTop, cartWidth, 48);

        var lineWidth = Math.Max(240, _cartPanel.ClientSize.Width - 8);
        foreach (Control control in _cartPanel.Controls)
        {
            control.Width = lineWidth;
        }

        customerLabel.BringToFront();
        _suggestionList.BringToFront();
    }

    private async Task LoadPermissionsAsync()
    {
        try
        {
            await _permissionService.LoadAsync();
            _productsButton.Visible = PermissionService.IsGranted(PermissionService.PagesProducts);
        }
        catch (Exception)
        {
            _productsButton.Visible = false;
        }

        LayoutSales();
    }

    private async Task OpenProductsAsync()
    {
        if (!PermissionService.IsGranted(PermissionService.PagesProducts))
        {
            ShowStatus("You do not have permission to view products.");
            return;
        }

        using var productsForm = new ProductManagementForm();
        productsForm.ShowDialog(this);
        _searchBox.Focus();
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
            RenderProducts(_products);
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
        _categoryPanel.Controls.Clear();
        _categoryPanel.Controls.Add(CreateCategoryChip("All", null));
        foreach (var category in _categories)
        {
            _categoryPanel.Controls.Add(CreateCategoryChip(category.Name ?? $"Category {category.Id}", category.Id));
        }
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

    private void RenderProducts(IEnumerable<PosProductDto> products)
    {
        foreach (Control control in _productPanel.Controls)
        {
            control.Dispose();
        }

        _productPanel.Controls.Clear();
        foreach (var product in products)
        {
            var card = new ProductCard(product, ResolveUnitPrice(product.Price, product.WholesalePrice));
            card.Selected += (_, selected) => AddProduct(selected);
            _productPanel.Controls.Add(card);
            _ = LoadCardImageAsync(card);
        }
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
        IEnumerable<PosProductDto> query = _products;
        if (_selectedCategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == _selectedCategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(p =>
                (p.Name ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || (p.Barcode ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        RenderProducts(query);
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
        var nextQty = (existing?.Quantity ?? 0) + 1;
        if (!CanUseStock(product.StockQuantity, nextQty))
        {
            ShowStatus($"Not enough stock for {product.Name}.");
            return;
        }

        if (existing == null)
        {
            _cart.Add(new CartLine
            {
                ProductId = product.Id,
                Name = product.Name ?? $"Product {product.Id}",
                Quantity = 1,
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

        var next = line.Quantity + delta;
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

    private void RemoveLine(int productId)
    {
        _cart.RemoveAll(x => x.ProductId == productId);
        RenderCart();
    }

    private void RepriceCart()
    {
        foreach (var line in _cart)
        {
            line.UnitPrice = ResolveUnitPrice(line.RetailPrice, line.WholesalePrice);
        }

        RenderCart();
        FilterVisibleProducts();
    }

    private void RenderCart()
    {
        _cartPanel.Controls.Clear();
        foreach (var line in _cart)
        {
            var control = new CartLineControl(line.ProductId, line.Name, line.Quantity, line.UnitPrice)
            {
                Width = Math.Max(240, _cartPanel.ClientSize.Width - 8)
            };
            control.IncreaseClicked += (_, id) => ChangeQuantity(id, 1);
            control.DecreaseClicked += (_, id) => ChangeQuantity(id, -1);
            control.RemoveClicked += (_, id) => RemoveLine(id);
            _cartPanel.Controls.Add(control);
        }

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
        _taxValue.Text = $"{tax:0.00} ({SessionContext.TaxPercent:0.##}%)";
        _totalValue.Text = total.ToString("0.00");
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
                this,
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
            BackColor = selected ? Theme.GreenButton : Theme.White,
            ForeColor = selected ? Theme.White : Theme.TextPrimary,
            Font = Theme.LabelFont,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 8)
        };
        button.FlatAppearance.BorderColor = Theme.CardBorder;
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
        button.BackColor = selected ? Theme.GreenButton : Theme.GreenSoft;
        button.ForeColor = selected ? Theme.White : Theme.GreenDeep;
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
            Font = index == 3 ? Theme.LabelFont : Theme.BodyFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = false,
            UseMnemonic = false,
            Tag = "total-caption-" + index
        };
        valueLabel.Tag = "total-value-" + index;
        valueLabel.Font = index == 3 ? Theme.LabelFont : Theme.BodyFont;
        _rightPanel.Controls.Add(captionLabel);
    }

    private void LayoutTotalRow(int index, int top, int width)
    {
        foreach (Control control in _rightPanel.Controls)
        {
            if (Equals(control.Tag, "total-caption-" + index))
            {
                control.SetBounds(16, top, width / 2, 24);
            }
        }

        var value = index switch
        {
            0 => _subtotalValue,
            1 => _discountValue,
            2 => _taxValue,
            _ => _totalValue
        };
        value.SetBounds(16 + (width / 2), top, width / 2, 24);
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
        if (_categoryPanel.Controls.Count == 0)
        {
            return 48;
        }

        var used = 0;
        var rowHeight = 0;
        var rows = 1;
        foreach (Control chip in _categoryPanel.Controls)
        {
            var chipWidth = chip.PreferredSize.Width + chip.Margin.Horizontal;
            var chipHeight = Math.Max(36, chip.PreferredSize.Height + chip.Margin.Vertical);
            if (used > 0 && used + chipWidth > width)
            {
                rows++;
                used = 0;
            }

            used += chipWidth;
            rowHeight = Math.Max(rowHeight, chipHeight);
        }

        return Math.Min(168, Math.Max(48, (rows * rowHeight) + 8));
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
}
