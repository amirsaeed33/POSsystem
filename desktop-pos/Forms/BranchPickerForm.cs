using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Models;

namespace desktop_pos.Forms;

public sealed class BranchPickerForm : Form
{
    private readonly ComboBox _branchCombo;
    private readonly Label _errorLabel;
    private readonly ModernButton _continueButton;

    public BranchLookupDto? SelectedBranch { get; private set; }

    public BranchPickerForm(IReadOnlyList<BranchLookupDto> branches)
    {
        Text = "Select branch";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(480, 260);
        BackColor = Theme.Surface;
        Font = Theme.BodyFont;

        var title = new Label
        {
            Text = "Choose the active branch",
            Font = Theme.HeadingFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = false
        };
        title.SetBounds(28, 24, 424, 40);

        var hint = new Label
        {
            Text = "Sales, stock, tax, and customers use this branch.",
            Font = Theme.BodyFont,
            ForeColor = Theme.TextMuted,
            AutoSize = false
        };
        hint.SetBounds(28, 68, 424, 40);

        _branchCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.BodyFont
        };
        _branchCombo.SetBounds(28, 116, 424, 32);
        _branchCombo.Items.AddRange(branches.Cast<object>().ToArray());
        if (_branchCombo.Items.Count > 0)
        {
            _branchCombo.SelectedIndex = 0;
        }

        _errorLabel = new Label
        {
            ForeColor = Theme.Danger,
            AutoSize = false,
            Visible = false
        };
        _errorLabel.SetBounds(28, 154, 424, 36);

        _continueButton = new ModernButton
        {
            Text = "Continue"
        };
        _continueButton.SetBounds(28, 196, 424, 44);
        _continueButton.Click += (_, _) => Confirm();

        Controls.Add(title);
        Controls.Add(hint);
        Controls.Add(_branchCombo);
        Controls.Add(_errorLabel);
        Controls.Add(_continueButton);
        AcceptButton = null;
    }

    private void Confirm()
    {
        if (_branchCombo.SelectedItem is not BranchLookupDto branch)
        {
            _errorLabel.Text = "Select a branch to continue.";
            _errorLabel.Visible = true;
            return;
        }

        SelectedBranch = branch;
        DialogResult = DialogResult.OK;
        Close();
    }
}
