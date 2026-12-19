using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Models;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class ProductEditForm : Form
{
    private readonly ProductManagementService _productService;
    private readonly ProductDto? _existing;
    private readonly bool _isCreate;
    private readonly Panel _scrollPanel;
    private readonly Panel _buttonBar;
    private readonly Label _titleLabel;
    private readonly PictureBox _imagePreview;
    private readonly ModernButton _chooseImageButton;
    private readonly TextBox _nameBox;
    private readonly TextBox _barcodeBox;
    private readonly ComboBox _categoryCombo;
    private readonly ComboBox _brandCombo;
    private readonly ComboBox _unitCombo;
    private readonly TextBox _priceBox;
    private readonly TextBox _wholesaleBox;
    private readonly TextBox _costBox;
    private readonly TextBox _stockBox;
    private readonly TextBox _alertBox;
    private readonly TextBox _locationBox;
    private readonly TextBox _descriptionBox;
    private readonly Label _errorLabel;
    private readonly ProgressBar _progressBar;
    private readonly ModernButton _saveButton;
    private readonly Button _cancelButton;
    private readonly List<CategoryLookupDto> _categories;
    private readonly List<BrandLookupDto> _brands;
    private readonly List<UnitLookupDto> _units;
    private string? _imageBase64;
    private bool _busy;

    public ProductEditForm(
        ProductManagementService productService,
        IReadOnlyList<CategoryLookupDto> categories,
        IReadOnlyList<BrandLookupDto> brands,
        IReadOnlyList<UnitLookupDto> units,
        ProductDto? existing)
    {
        _productService = productService;
        _existing = existing;
        _isCreate = existing == null;
        _categories = categories.ToList();
        _brands = brands.ToList();
        _units = units.ToList();

        _scrollPanel = new Panel();
        _buttonBar = new Panel();
        _titleLabel = new Label();
        _imagePreview = new PictureBox();
        _chooseImageButton = new ModernButton();
        _nameBox = CreateTextBox();
        _barcodeBox = CreateTextBox();
        _categoryCombo = CreateCombo();
        _brandCombo = CreateCombo();
        _unitCombo = CreateCombo();
        _priceBox = CreateTextBox();
        _wholesaleBox = CreateTextBox();
        _costBox = CreateTextBox();
        _stockBox = CreateTextBox();
        _alertBox = CreateTextBox();
        _locationBox = CreateTextBox();
        _descriptionBox = CreateTextBox();
        _descriptionBox.Multiline = true;
        _errorLabel = new Label();
        _progressBar = new ProgressBar();
        _saveButton = new ModernButton();
        _cancelButton = new Button();

        InitializeForm();
        BuildLayout();
        BindLookups();
        FillExisting();
    }

    private void InitializeForm()
    {
        Text = _isCreate ? "Add New Product" : "Edit Product";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        MinimumSize = new Size(640, 640);
        ClientSize = new Size(680, 820);
        BackColor = Theme.Surface;
        Font = Theme.BodyFont;
        MinimizeBox = false;
        CancelButton = _cancelButton;
    }

    private void BuildLayout()
    {
        _buttonBar.Dock = DockStyle.Bottom;
        _buttonBar.Height = 76;
        _buttonBar.BackColor = Theme.White;
        _buttonBar.Padding = new Padding(24, 16, 24, 16);

        _scrollPanel.Dock = DockStyle.Fill;
        _scrollPanel.AutoScroll = true;
        _scrollPanel.BackColor = Theme.Surface;
        _scrollPanel.Padding = new Padding(24);

        ConfigureLabel(_titleLabel, _isCreate ? "Add New Product" : "Edit Product", Theme.HeadingFont, Theme.TextPrimary);
        _imagePreview.SizeMode = PictureBoxSizeMode.Zoom;
        _imagePreview.BackColor = Theme.GreenSoft;
        _imagePreview.BorderStyle = BorderStyle.FixedSingle;

        _chooseImageButton.Text = "Choose image";
        _chooseImageButton.Click += (_, _) => ChooseImage();

        _errorLabel.AutoSize = false;
        _errorLabel.ForeColor = Theme.Danger;
        _errorLabel.UseMnemonic = false;
        _errorLabel.Visible = false;

        _progressBar.Style = ProgressBarStyle.Marquee;
        _progressBar.Visible = false;

        _saveButton.Text = _isCreate ? "Save Product" : "Update Product";
        _saveButton.Click += async (_, _) => await SaveAsync();

        _cancelButton.Text = "Cancel";
        _cancelButton.FlatStyle = FlatStyle.Flat;
        _cancelButton.BackColor = Theme.White;
        _cancelButton.ForeColor = Theme.TextPrimary;
        _cancelButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        AddField("Name", _nameBox);
        AddField("Barcode", _barcodeBox);
        AddField("Category", _categoryCombo);
        AddField("Brand", _brandCombo);
        AddField("Unit", _unitCombo);
        AddField("Price", _priceBox);
        AddField("Wholesale price", _wholesaleBox);
        AddField("Cost price", _costBox);
        if (_isCreate)
        {
            AddField("Stock quantity", _stockBox);
        }

        AddField("Alert quantity", _alertBox);
        AddField("Location", _locationBox);
        AddField("Description", _descriptionBox);

        _scrollPanel.Controls.Add(_titleLabel);
        _scrollPanel.Controls.Add(_imagePreview);
        _scrollPanel.Controls.Add(_chooseImageButton);
        _scrollPanel.Controls.Add(_errorLabel);
        _scrollPanel.Controls.Add(_progressBar);
        _buttonBar.Controls.Add(_saveButton);
        _buttonBar.Controls.Add(_cancelButton);
        Controls.Add(_scrollPanel);
        Controls.Add(_buttonBar);

        Resize += (_, _) => LayoutDialog();
        Shown += async (_, _) =>
        {
            LayoutDialog();
            await LoadExistingImageAsync();
        };
        LayoutDialog();
    }

    private void AddField(string caption, Control control)
    {
        var label = new Label
        {
            Text = caption,
            Font = Theme.LabelFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = false,
            UseMnemonic = false,
            Tag = "caption"
        };
        control.Tag = "field";
        _scrollPanel.Controls.Add(label);
        _scrollPanel.Controls.Add(control);
    }

    private void LayoutDialog()
    {
        var width = Math.Max(520, _scrollPanel.ClientSize.Width - 48);
        var left = 24;
        var y = 16;
        _titleLabel.SetBounds(left, y, width, 40);
        y += 52;
        _imagePreview.SetBounds(left, y, 140, 140);
        _chooseImageButton.SetBounds(left + 156, y + 48, 180, 44);
        y += 156;

        var captions = _scrollPanel.Controls.OfType<Label>().Where(x => Equals(x.Tag, "caption")).ToList();
        var fields = _scrollPanel.Controls.Cast<Control>().Where(x => Equals(x.Tag, "field")).ToList();
        for (var i = 0; i < fields.Count; i++)
        {
            captions[i].SetBounds(left, y, width, 22);
            y += 24;
            var height = fields[i] == _descriptionBox ? 84 : 34;
            fields[i].SetBounds(left, y, width, height);
            y += height + 12;
        }

        _errorLabel.SetBounds(left, y, width, 48);
        y += 52;
        _progressBar.SetBounds(left, y, width, 6);
        y += 20;
        _saveButton.SetBounds(24, 16, 200, 44);
        _cancelButton.SetBounds(236, 16, 140, 44);
        _scrollPanel.AutoScrollMinSize = new Size(0, y + 16);
    }

    private void BindLookups()
    {
        _categoryCombo.Items.Clear();
        foreach (var category in _categories)
        {
            _categoryCombo.Items.Add(category);
        }

        _brandCombo.Items.Clear();
        _brandCombo.Items.Add(new LookupItem { Id = null, Name = SessionContext.IsRestaurant ? "Default brand" : "Select brand" });
        foreach (var brand in _brands)
        {
            _brandCombo.Items.Add(brand);
        }

        _unitCombo.Items.Clear();
        foreach (var unit in _units)
        {
            _unitCombo.Items.Add(unit);
        }
    }

    private void FillExisting()
    {
        _alertBox.Text = "10";
        _stockBox.Text = "0";
        _priceBox.Text = "0";
        _wholesaleBox.Text = "0";
        _costBox.Text = "0";
        _brandCombo.SelectedIndex = 0;

        if (_existing == null)
        {
            return;
        }

        _nameBox.Text = _existing.Name ?? string.Empty;
        _barcodeBox.Text = _existing.Barcode ?? string.Empty;
        _priceBox.Text = _existing.Price.ToString("0.##");
        _wholesaleBox.Text = _existing.WholesalePrice.ToString("0.##");
        _costBox.Text = _existing.CostPrice.ToString("0.##");
        _alertBox.Text = _existing.AlertQuantityLimit.ToString("0.##");
        _locationBox.Text = _existing.Location ?? string.Empty;
        _descriptionBox.Text = _existing.Description ?? string.Empty;
        SelectCombo(_categoryCombo, _existing.CategoryId);
        SelectCombo(_brandCombo, _existing.BrandId);
        SelectCombo(_unitCombo, _existing.UnitId);
    }

    private async Task LoadExistingImageAsync()
    {
        if (string.IsNullOrWhiteSpace(_existing?.ImagePath))
        {
            return;
        }

        var bytes = await _productService.GetImageAsync(_existing.ImagePath);
        if (bytes == null || bytes.Length == 0 || IsDisposed)
        {
            return;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            using var image = Image.FromStream(stream);
            _imagePreview.Image = new Bitmap(image);
        }
        catch (Exception)
        {
            // Keep the empty preview when the stored image cannot be decoded.
        }
    }

    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Image files|*.png;*.jpg;*.jpeg;*.gif;*.webp",
            Title = "Choose product image"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var bytes = File.ReadAllBytes(dialog.FileName);
        var extension = Path.GetExtension(dialog.FileName).Trim('.').ToLowerInvariant();
        var mime = extension switch
        {
            "png" => "image/png",
            "gif" => "image/gif",
            "webp" => "image/webp",
            _ => "image/jpeg"
        };
        _imageBase64 = $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
        using var stream = new MemoryStream(bytes);
        using var image = Image.FromStream(stream);
        _imagePreview.Image?.Dispose();
        _imagePreview.Image = new Bitmap(image);
    }

    private async Task SaveAsync()
    {
        if (_busy)
        {
            return;
        }

        if (!TryReadForm(out var name, out var price, out var wholesale, out var cost, out var stock, out var alert, out var categoryId, out var brandId, out var unitId, out var error))
        {
            ShowError(error);
            return;
        }

        SetBusy(true);
        try
        {
            if (_isCreate)
            {
                await _productService.CreateAsync(new CreateProductRequest
                {
                    Name = name,
                    Barcode = NullIfEmpty(_barcodeBox.Text),
                    Description = NullIfEmpty(_descriptionBox.Text),
                    Location = NullIfEmpty(_locationBox.Text),
                    Price = price,
                    WholesalePrice = wholesale,
                    CostPrice = cost,
                    StockQuantity = stock,
                    AlertQuantityLimit = alert,
                    CategoryId = categoryId,
                    BrandId = brandId,
                    UnitId = unitId,
                    BranchId = SessionContext.BranchId ?? 0,
                    ImageBase64 = _imageBase64,
                    IsVisibleOnline = true
                });
            }
            else
            {
                await _productService.UpdateAsync(new UpdateProductRequest
                {
                    Id = _existing!.Id,
                    Name = name,
                    Barcode = NullIfEmpty(_barcodeBox.Text),
                    Description = NullIfEmpty(_descriptionBox.Text),
                    Location = NullIfEmpty(_locationBox.Text),
                    Price = price,
                    WholesalePrice = wholesale,
                    CostPrice = cost,
                    AlertQuantityLimit = alert,
                    CategoryId = categoryId,
                    BrandId = brandId,
                    UnitId = unitId,
                    BranchId = _existing.BranchId,
                    ImagePath = _existing.ImagePath,
                    ImageBase64 = _imageBase64,
                    Specifications = _existing.Specifications,
                    BranchIds = _existing.BranchIds,
                    CardTag = _existing.CardTag,
                    IsVisibleOnline = _existing.IsVisibleOnline
                });
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
        catch (Exception)
        {
            ShowError("The product could not be saved.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private bool TryReadForm(
        out string name,
        out decimal price,
        out decimal wholesale,
        out decimal cost,
        out decimal stock,
        out decimal alert,
        out int categoryId,
        out int? brandId,
        out int unitId,
        out string error)
    {
        name = _nameBox.Text.Trim();
        price = wholesale = cost = stock = alert = 0;
        categoryId = unitId = 0;
        brandId = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            error = "Name is required.";
            return false;
        }

        if (_categoryCombo.SelectedItem is not CategoryLookupDto category)
        {
            error = "Category is required.";
            return false;
        }

        if (_unitCombo.SelectedItem is not UnitLookupDto unit)
        {
            error = "Unit is required.";
            return false;
        }

        categoryId = category.Id;
        unitId = unit.Id;
        brandId = _brandCombo.SelectedItem is BrandLookupDto brand ? brand.Id : null;
        if (!SessionContext.IsRestaurant && (!brandId.HasValue || brandId.Value <= 0))
        {
            error = "Brand is required.";
            return false;
        }

        if (!TryReadDecimal(_priceBox.Text, out price) || price < 0)
        {
            error = "Enter a valid price.";
            return false;
        }

        var categoryName = category.Name;
        var grocery = (!string.IsNullOrWhiteSpace(_barcodeBox.Text) && _barcodeBox.Text.StartsWith("GROCERY-", StringComparison.OrdinalIgnoreCase))
            || string.Equals(name, "Grocery", StringComparison.OrdinalIgnoreCase)
            || string.Equals(categoryName, "Permanent Grocery", StringComparison.OrdinalIgnoreCase);
        if (!grocery && price <= 0)
        {
            error = "Price is required.";
            return false;
        }

        if (!TryReadDecimal(_wholesaleBox.Text, out wholesale) || wholesale < 0)
        {
            error = "Enter a valid wholesale price.";
            return false;
        }

        if (!TryReadDecimal(_costBox.Text, out cost) || cost < 0)
        {
            error = "Enter a valid cost price.";
            return false;
        }

        if (_isCreate && (!TryReadDecimal(_stockBox.Text, out stock) || stock < 0))
        {
            error = "Enter a valid stock quantity.";
            return false;
        }

        if (!TryReadDecimal(_alertBox.Text, out alert) || alert < 0)
        {
            error = "Enter a valid alert quantity.";
            return false;
        }

        return true;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _saveButton.Enabled = !busy;
        _progressBar.Visible = busy;
        UseWaitCursor = busy;
    }

    private void ShowError(string message)
    {
        _errorLabel.Text = message;
        _errorLabel.Visible = true;
        LayoutDialog();
    }

    private static void SelectCombo(ComboBox combo, int? id)
    {
        if (!id.HasValue)
        {
            return;
        }

        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is CategoryLookupDto category && category.Id == id.Value)
            {
                combo.SelectedIndex = i;
                return;
            }

            if (combo.Items[i] is BrandLookupDto brand && brand.Id == id.Value)
            {
                combo.SelectedIndex = i;
                return;
            }

            if (combo.Items[i] is UnitLookupDto unit && unit.Id == id.Value)
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }

    private static bool TryReadDecimal(string text, out decimal value)
    {
        return decimal.TryParse(text.Trim(), out value);
    }

    private static string? NullIfEmpty(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static TextBox CreateTextBox()
    {
        return new TextBox
        {
            Font = Theme.BodyFont,
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    private static ComboBox CreateCombo()
    {
        return new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.BodyFont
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
