using DdoLauncher.Models;
using DdoLauncher.Native;
using DdoLauncher.Services;

namespace DdoLauncher.Forms;

public partial class MainForm : Form
{
    private readonly ConfigService _config = new();
    private readonly DdoLaunchService _launcher;
    private readonly WindowManagerService _winMgr;
    private TabControl _tabControl;
    private ListView _accountList;
    private ListView _groupList;
    private ListView _windowList;
    private System.Windows.Forms.Timer _windowRefreshTimer;
    private System.Windows.Forms.Timer _groupLaunchTimer;
    private ListViewItem? _draggedItem;
    private bool _isLaunching;
    private CancellationTokenSource? _launchCts;
    private readonly string[] _knownServers = new[]
    {
        "Argonnessen", "Cannith", "Ghallanda", "Khyber",
        "Orien", "Sarlona", "Thelanis", "Wayfinder",
        "Hardcore", "Shadowdale [US]", "Thrane"
    };

    public MainForm()
    {
        _config.Load();
        _launcher = new DdoLaunchService(_config);
        _winMgr = new WindowManagerService(_config);

        Text = "DDO Launcher";
        Size = new Size(1050, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        InitializeComponents();
        RefreshAccountList();
        RefreshGroupList();

        _windowRefreshTimer = new System.Windows.Forms.Timer { Interval = _config.Settings.WindowRefreshInterval };
        _windowRefreshTimer.Tick += (_, _) => RefreshWindowList();
        _windowRefreshTimer.Start();
    }

    private void InitializeComponents()
    {
        var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

        _tabControl = new TabControl { Dock = DockStyle.Fill };
        _tabControl.TabPages.Add("Accounts");
        _tabControl.TabPages.Add("Groups");
        _tabControl.TabPages.Add("Launch");
        _tabControl.TabPages.Add("Window Manager");
        _tabControl.TabPages.Add("Settings");

        BuildAccountsTab(_tabControl.TabPages[0]);
        BuildGroupsTab(_tabControl.TabPages[1]);
        BuildLaunchTab(_tabControl.TabPages[2]);
        BuildWindowManagerTab(_tabControl.TabPages[3]);
        BuildSettingsTab(_tabControl.TabPages[4]);

        mainPanel.Controls.Add(_tabControl);
        Controls.Add(mainPanel);
    }

    // ===================== ACCOUNTS TAB =====================
    private void BuildAccountsTab(TabPage tab)
    {
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };

        // Top: list panel
        var topPanel = new Panel { Dock = DockStyle.Fill };
        var toolStrip = new ToolStrip();
        toolStrip.Items.Add(new ToolStripButton("Add", null, (_, _) => ShowAccountEditor(null)));
        toolStrip.Items.Add(new ToolStripButton("Edit", null, (_, _) => EditSelectedAccount()));
        toolStrip.Items.Add(new ToolStripButton("Delete", null, (_, _) => DeleteSelectedAccount()));
        toolStrip.Items.Add(new ToolStripButton("Clone", null, (_, _) => CloneSelectedAccount()));

        _accountList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false
        };
        _accountList.Columns.Add("Label", 120);
        _accountList.Columns.Add("Username", 130);
        _accountList.Columns.Add("Display Name", 120);
        _accountList.Columns.Add("Subscription", 120);
        _accountList.DoubleClick += AccountList_DoubleClick;

        topPanel.Controls.Add(_accountList);
        topPanel.Controls.Add(toolStrip);
        toolStrip.Dock = DockStyle.Top;

        // Bottom: quick test panel
        var bottomPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
        var testGroup = new GroupBox
        {
            Text = "Test Launch (built-in test account)",
            Dock = DockStyle.Fill,
            Height = 150
        };

        var testBtn = new Button
        {
            Text = "Test Launch",
            Location = new Point(10, 30),
            Size = new Size(220, 30)
        };
        testBtn.Click += TestLaunch_Click;

        var testInfo = new Label
        {
            Text = "Add a test account in the Accounts tab first\n(New-style account, no subscription needed)",
            Location = new Point(10, 70),
            Size = new Size(400, 40)
        };

        testGroup.Controls.Add(testBtn);
        testGroup.Controls.Add(testInfo);
        bottomPanel.Controls.Add(testGroup);

        split.Panel1.Controls.Add(topPanel);
        split.Panel2.Controls.Add(bottomPanel);
        split.SplitterDistance = 420;

        tab.Controls.Add(split);
    }

    private void ShowAccountEditor(AccountModel? account)
    {
        var form = new Form
        {
            Text = account == null ? "Add Account" : "Edit Account",
            Size = new Size(500, 370),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent
        };

        var tb = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            ColumnCount = 2,
            RowCount = 7
        };
        tb.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        tb.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var labelBox = new TextBox { Dock = DockStyle.Fill };
        var userBox = new TextBox { Dock = DockStyle.Fill };
        var passBox = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
        var displayBox = new TextBox { Dock = DockStyle.Fill };
        var subBox = new TextBox { Dock = DockStyle.Fill };
        var subHint = new Label { Text = "(leave blank for new-style accounts)", Dock = DockStyle.Fill, ForeColor = Color.Gray };

        if (account != null)
        {
            labelBox.Text = account.Label;
            userBox.Text = account.Username;
            passBox.Text = account.Password;
            displayBox.Text = account.DisplayName;
            subBox.Text = account.SubscriptionName;
        }

        void AddRow(int row, string label, Control ctrl, Control? extra = null)
        {
            tb.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight }, 0, row);
            if (extra != null)
            {
                var p = new Panel { Dock = DockStyle.Fill };
                p.Controls.Add(ctrl);
                ctrl.Dock = DockStyle.Fill;
                ctrl.Width -= 120;
                var extraCtrl = extra;
                extraCtrl.Location = new Point(ctrl.Width + 5, 0);
                extraCtrl.Size = new Size(extraCtrl.Width, ctrl.Height);
                p.Controls.Add(extraCtrl);
                tb.Controls.Add(p, 1, row);
            }
            else
            {
                tb.Controls.Add(ctrl, 1, row);
            }
        }

        AddRow(0, "Label:", labelBox);
        AddRow(1, "Username:", userBox);
        AddRow(2, "Password:", passBox);
        AddRow(3, "Display Name:", displayBox);
        AddRow(4, "Subscription:", subBox, subHint);
        tb.SetRowSpan(subHint, 1);

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };
        var saveBtn = new Button { Text = "Save", Size = new Size(100, 30) };
        var cancelBtn = new Button { Text = "Cancel", Size = new Size(100, 30) };
        btnPanel.Controls.Add(saveBtn);
        btnPanel.Controls.Add(cancelBtn);
        tb.Controls.Add(btnPanel, 0, 6);
        tb.SetColumnSpan(btnPanel, 2);

        form.Controls.Add(tb);

        cancelBtn.Click += (_, _) => form.Close();

        saveBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(labelBox.Text) || string.IsNullOrWhiteSpace(userBox.Text))
            {
                MessageBox.Show("Label and Username are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var a = account ?? new AccountModel();
            a.Label = labelBox.Text.Trim();
            a.Username = userBox.Text.Trim();
            a.Password = passBox.Text;
            a.DisplayName = string.IsNullOrWhiteSpace(displayBox.Text) ? userBox.Text.Trim() : displayBox.Text.Trim();
            a.SubscriptionName = subBox.Text.Trim();

            if (account == null)
                _config.AddAccount(a);
            else
                _config.Save();

            RefreshAccountList();
            form.Close();
        };

        form.ShowDialog(this);
    }

    private void EditSelectedAccount()
    {
        if (_accountList.SelectedItems.Count == 0) return;
        var id = _accountList.SelectedItems[0].Tag as string;
        var account = _config.Settings.Accounts.FirstOrDefault(a => a.Id == id);
        if (account != null) ShowAccountEditor(account);
    }

    private void DeleteSelectedAccount()
    {
        if (_accountList.SelectedItems.Count == 0) return;
        var id = _accountList.SelectedItems[0].Tag as string;
        if (id == null) return;
        if (MessageBox.Show("Delete this account? It will also be removed from any groups.",
                "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            _config.DeleteAccount(id);
            RefreshAccountList();
            RefreshGroupList();
        }
    }

    private void CloneSelectedAccount()
    {
        if (_accountList.SelectedItems.Count == 0) return;
        var id = _accountList.SelectedItems[0].Tag as string;
        var original = _config.Settings.Accounts.FirstOrDefault(a => a.Id == id);
        if (original == null) return;
        var clone = original.Clone();
        clone.Id = Guid.NewGuid().ToString("N")[..8];
        clone.Label = original.Label + " (Copy)";
        _config.AddAccount(clone);
        RefreshAccountList();
    }

    private void RefreshAccountList()
    {
        _accountList.Items.Clear();
        foreach (var a in _config.Settings.Accounts)
        {
            var item = new ListViewItem(a.Label) { Tag = a.Id };
            item.SubItems.Add(a.Username);
            item.SubItems.Add(a.DisplayName);
            item.SubItems.Add(a.HasSubscription ? a.SubscriptionName : "(none)");
            _accountList.Items.Add(item);
        }
    }

    private async void AccountList_DoubleClick(object? sender, EventArgs e)
    {
        if (_accountList.SelectedItems.Count == 0) return;
        var id = _accountList.SelectedItems[0].Tag as string;
        var account = _config.Settings.Accounts.FirstOrDefault(a => a.Id == id);
        if (account == null) return;

        if (!_launcher.ValidateSetup(out var error))
        {
            MessageBox.Show(error, "Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _tabControl.SelectedIndex = 4;
            return;
        }

        string prefsPath = !string.IsNullOrEmpty(account.PrefsPath) ? account.PrefsPath : _config.Settings.MasterPrefsPath;
        string serverName = !string.IsNullOrEmpty(account.ServerName) ? account.ServerName : "Shadowdale [US]";

        var result = MessageBox.Show(
            $"Launch DDO with {account.Label}?\nDisplay: {account.DisplayName}\nServer: {serverName}\n(Character select will appear in-game)",
            "Launch Account", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (result != DialogResult.Yes) return;

        var proc = await _launcher.LaunchDdoDirectAsync(account, "", serverName, prefsPath);
        if (proc != null)
            MessageBox.Show($"Launched {account.Label} (PID: {proc.Id})", "Success");
        else
            MessageBox.Show($"Failed to launch {account.Label}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private async void TestLaunch_Click(object? sender, EventArgs e)
    {
        var testAccount = new AccountModel
        {
            Id = "test",
            Label = "Test Account",
            Username = "",
            Password = "",
            DisplayName = ""
        };

        if (!_launcher.ValidateSetup(out var error))
        {
            MessageBox.Show(error, "Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _tabControl.SelectedIndex = 4;
            return;
        }

        string prefsPath = _config.Settings.MasterPrefsPath;
        if (string.IsNullOrWhiteSpace(prefsPath))
            prefsPath = Path.Combine(_config.GetDdoDocumentsFolder(), "userPreferences.ini");

        var result = MessageBox.Show(
            "This will launch DDO with the test account.\nDo you want to proceed?",
            "Test Launch", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (result != DialogResult.Yes) return;

        var proc = await _launcher.LaunchDdoDirectAsync(testAccount, "", "Argonnessen", prefsPath);
        if (proc != null)
        {
            MessageBox.Show($"DDO launched successfully (PID: {proc.Id}).\n" +
                            "The game should log in directly using the GLS ticket.",
                            "Launch Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show("Launch failed. Check the game directory in Settings.",
                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ===================== GROUPS TAB =====================
    private ListView _slotList;
    private ComboBox _groupSelector;
    private ComboBox _accountSelector;
    private ComboBox _serverSelector;
    private TextBox _charNameBox;
    private CheckBox _isMasterBox;
    private CheckBox _manualPlacementBox;
    private NumericUpDown _manX, _manY, _manW, _manH;
    private TextBox _slotPrefsOverride;

    private void BuildGroupsTab(TabPage tab)
    {
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };

        // Left panel - group list/management
        var leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5) };

        var groupLabel = new Label { Text = "Groups", Font = new Font(Font, FontStyle.Bold), Location = new Point(5, 5), Size = new Size(100, 20) };

        _groupSelector = new ComboBox { Location = new Point(5, 28), Size = new Size(200, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        _groupSelector.SelectedIndexChanged += (_, _) => RefreshSlotList();

        var groupAddBtn = new Button { Text = "New Group", Location = new Point(210, 27), Size = new Size(75, 25) };
        groupAddBtn.Click += (_, _) =>
        {
            var name = Microsoft.VisualBasic.Interaction.InputBox("Group name:", "New Group", "New Group");
            if (!string.IsNullOrWhiteSpace(name))
            {
                _config.AddGroup(new LaunchGroup { Name = name });
                RefreshGroupList();
            }
        };

        var groupDeleteBtn = new Button { Text = "Delete", Location = new Point(290, 27), Size = new Size(55, 25) };
        groupDeleteBtn.Click += (_, _) =>
        {
            if (_groupSelector.SelectedItem is LaunchGroup g)
            {
                if (MessageBox.Show($"Delete group '{g.Name}'?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    _config.DeleteGroup(g.Id);
                    RefreshGroupList();
                }
            }
        };

        // Slot editing panel
        var editGroup = new GroupBox { Text = "Slot Editor", Location = new Point(5, 60), Size = new Size(340, 300) };

        var lblAccount = new Label { Text = "Account:", Location = new Point(5, 20), Size = new Size(70, 20) };
        _accountSelector = new ComboBox { Location = new Point(75, 18), Size = new Size(250, 25), DropDownStyle = ComboBoxStyle.DropDownList };

        var lblChar = new Label { Text = "Character:", Location = new Point(5, 48), Size = new Size(70, 20) };
        _charNameBox = new TextBox { Location = new Point(75, 46), Size = new Size(250, 22) };

        var lblServer = new Label { Text = "Server:", Location = new Point(5, 76), Size = new Size(70, 20) };
        _serverSelector = new ComboBox
        {
            Location = new Point(75, 74),
            Size = new Size(250, 25),
            DropDownStyle = ComboBoxStyle.DropDown
        };
        _serverSelector.Items.AddRange(_knownServers.Cast<object>().ToArray());
        _serverSelector.Text = "Argonnessen";

        _isMasterBox = new CheckBox { Text = "Master instance", Location = new Point(5, 102), Size = new Size(150, 20) };

        _manualPlacementBox = new CheckBox { Text = "Manual placement", Location = new Point(5, 126), Size = new Size(150, 20) };
        _manualPlacementBox.CheckedChanged += (_, _) => ToggleManualPlacement();

        _manX = new NumericUpDown { Location = new Point(75, 150), Size = new Size(55, 22), Maximum = 99999 };
        _manY = new NumericUpDown { Location = new Point(135, 150), Size = new Size(55, 22), Maximum = 99999 };
        _manW = new NumericUpDown { Location = new Point(195, 150), Size = new Size(55, 22), Maximum = 99999, Value = 800 };
        _manH = new NumericUpDown { Location = new Point(255, 150), Size = new Size(55, 22), Maximum = 99999, Value = 600 };
        var lblX = new Label { Text = "X", Location = new Point(58, 152), Size = new Size(15, 15) };
        var lblY = new Label { Text = "Y", Location = new Point(118, 152), Size = new Size(15, 15) };
        var lblW = new Label { Text = "W", Location = new Point(178, 152), Size = new Size(15, 15) };
        var lblH = new Label { Text = "H", Location = new Point(238, 152), Size = new Size(15, 15) };

        var lblPrefs = new Label { Text = "Prefs override:", Location = new Point(5, 180), Size = new Size(80, 20) };
        _slotPrefsOverride = new TextBox { Location = new Point(85, 178), Size = new Size(190, 22) };
        var browsePrefsBtn = new Button { Text = "...", Location = new Point(280, 178), Size = new Size(30, 22) };
        browsePrefsBtn.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog { Filter = "INI files|*.ini|All files|*.*" };
            if (dlg.ShowDialog() == DialogResult.OK)
                _slotPrefsOverride.Text = dlg.FileName;
        };

        var slotAddBtn = new Button { Text = "Add Slot", Location = new Point(5, 210), Size = new Size(80, 28) };
        slotAddBtn.Click += (_, _) => AddSlot();
        var slotUpdateBtn = new Button { Text = "Update", Location = new Point(90, 210), Size = new Size(80, 28) };
        slotUpdateBtn.Click += (_, _) => UpdateSlot();
        var slotRemoveBtn = new Button { Text = "Remove", Location = new Point(175, 210), Size = new Size(80, 28) };
        slotRemoveBtn.Click += (_, _) => RemoveSlot();

        editGroup.Controls.AddRange(new Control[] {
            lblAccount, _accountSelector, lblChar, _charNameBox, lblServer, _serverSelector,
            _isMasterBox, _manualPlacementBox, _manX, lblX, _manY, lblY, _manW, lblW, _manH, lblH,
            lblPrefs, _slotPrefsOverride, browsePrefsBtn,
            slotAddBtn, slotUpdateBtn, slotRemoveBtn
        });

        // Delay slider
        var delayLabel = new Label { Text = "Launch delay (ms):", Location = new Point(5, 268), Size = new Size(100, 20) };
        var delayUpDown = new NumericUpDown
        {
            Location = new Point(110, 266),
            Size = new Size(60, 22),
            Minimum = 500,
            Maximum = 30000,
            Increment = 500,
            Value = _config.Settings.DefaultLaunchDelay
        };
        delayUpDown.ValueChanged += (_, _) =>
        {
            if (_groupSelector.SelectedItem is LaunchGroup g)
            {
                g.LaunchDelayMs = (int)delayUpDown.Value;
                _config.Save();
            }
        };
        _groupSelector.SelectedIndexChanged += (_, _) =>
        {
            if (_groupSelector.SelectedItem is LaunchGroup g)
                delayUpDown.Value = g.LaunchDelayMs;
        };
        editGroup.Controls.Add(delayLabel);
        editGroup.Controls.Add(delayUpDown);

        leftPanel.Controls.AddRange(new Control[] { groupLabel, _groupSelector, groupAddBtn, groupDeleteBtn, editGroup });

        // Right panel - slot list
        var rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5) };
        _slotList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false
        };
        _slotList.Columns.Add("Master/Slave", 80);
        _slotList.Columns.Add("Account", 100);
        _slotList.Columns.Add("Character", 100);
        _slotList.Columns.Add("Server", 100);
        _slotList.Columns.Add("Placement", 80);
        _slotList.SelectedIndexChanged += SlotSelected;

        var slotLabel = new Label { Text = "Group Slots", Font = new Font(Font, FontStyle.Bold), Location = new Point(5, 0), Size = new Size(200, 20) };
        rightPanel.Controls.Add(slotLabel);
        rightPanel.Controls.Add(_slotList);
        _slotList.Location = new Point(0, 20);
        _slotList.Width = rightPanel.Width;
        _slotList.Height = rightPanel.Height - 20;

        split.Panel1.Controls.Add(leftPanel);
        split.Panel2.Controls.Add(rightPanel);
        split.SplitterDistance = 360;

        tab.Controls.Add(split);
    }

    private void RefreshGroupList()
    {
        _groupSelector.Items.Clear();
        foreach (var g in _config.Settings.Groups)
            _groupSelector.Items.Add(g);

        _groupSelector.DisplayMember = "Name";
        if (_groupSelector.Items.Count > 0)
            _groupSelector.SelectedIndex = 0;

        RefreshAccountSelector();
    }

    private void RefreshAccountSelector()
    {
        _accountSelector.Items.Clear();
        foreach (var a in _config.Settings.Accounts)
            _accountSelector.Items.Add(a);
        _accountSelector.DisplayMember = "Label";
        if (_accountSelector.Items.Count > 0)
            _accountSelector.SelectedIndex = 0;
    }

    private void RefreshSlotList()
    {
        _slotList.Items.Clear();
        if (_groupSelector.SelectedItem is LaunchGroup g)
        {
            foreach (var slot in g.Slots)
            {
                var account = _config.FindAccount(slot.AccountId);
                var item = new ListViewItem(slot.IsMaster ? "Master" : "Slave");
                item.SubItems.Add(account.Label);
                item.SubItems.Add(slot.CharacterName);
                item.SubItems.Add(slot.ServerName);
                item.SubItems.Add(slot.UseManualPlacement ? "Manual" : "Auto");
                item.Tag = slot;
                _slotList.Items.Add(item);
            }
        }
    }

    private void SlotSelected(object? sender, EventArgs e)
    {
        if (_slotList.SelectedItems.Count == 0) return;
        if (_slotList.SelectedItems[0].Tag is GroupSlot slot)
        {
            var account = _config.FindAccount(slot.AccountId);
            for (int i = 0; i < _accountSelector.Items.Count; i++)
            {
                if ((_accountSelector.Items[i] as AccountModel)?.Id == slot.AccountId)
                {
                    _accountSelector.SelectedIndex = i;
                    break;
                }
            }
            _charNameBox.Text = slot.CharacterName;
            _serverSelector.Text = slot.ServerName;
            _isMasterBox.Checked = slot.IsMaster;
            _manualPlacementBox.Checked = slot.UseManualPlacement;
            _manX.Value = slot.ManualX;
            _manY.Value = slot.ManualY;
            _manW.Value = slot.ManualWidth > 0 ? slot.ManualWidth : 800;
            _manH.Value = slot.ManualHeight > 0 ? slot.ManualHeight : 600;
            _slotPrefsOverride.Text = slot.OverridePrefsPath;
            ToggleManualPlacement();
        }
    }

    private void ToggleManualPlacement()
    {
        bool manual = _manualPlacementBox.Checked;
        _manX.Enabled = manual;
        _manY.Enabled = manual;
        _manW.Enabled = manual;
        _manH.Enabled = manual;
    }

    private void AddSlot()
    {
        if (_groupSelector.SelectedItem is not LaunchGroup g) return;
        if (_accountSelector.SelectedItem is not AccountModel a) return;

        var slot = new GroupSlot
        {
            AccountId = a.Id,
            CharacterName = _charNameBox.Text.Trim(),
            ServerName = _serverSelector.Text.Trim(),
            IsMaster = _isMasterBox.Checked,
            UseManualPlacement = _manualPlacementBox.Checked,
            ManualX = (int)_manX.Value,
            ManualY = (int)_manY.Value,
            ManualWidth = (int)_manW.Value,
            ManualHeight = (int)_manH.Value,
            OverridePrefsPath = _slotPrefsOverride.Text.Trim()
        };
        g.Slots.Add(slot);
        _config.Save();
        RefreshSlotList();
    }

    private void UpdateSlot()
    {
        if (_slotList.SelectedItems.Count == 0) return;
        if (_slotList.SelectedItems[0].Tag is not GroupSlot slot) return;
        if (_accountSelector.SelectedItem is not AccountModel a) return;

        slot.AccountId = a.Id;
        slot.CharacterName = _charNameBox.Text.Trim();
        slot.ServerName = _serverSelector.Text.Trim();
        slot.IsMaster = _isMasterBox.Checked;
        slot.UseManualPlacement = _manualPlacementBox.Checked;
        slot.ManualX = (int)_manX.Value;
        slot.ManualY = (int)_manY.Value;
        slot.ManualWidth = (int)_manW.Value;
        slot.ManualHeight = (int)_manH.Value;
        slot.OverridePrefsPath = _slotPrefsOverride.Text.Trim();
        _config.Save();
        RefreshSlotList();
    }

    private void RemoveSlot()
    {
        if (_slotList.SelectedItems.Count == 0) return;
        if (_slotList.SelectedItems[0].Tag is not GroupSlot slot) return;
        if (_groupSelector.SelectedItem is LaunchGroup g)
        {
            g.Slots.Remove(slot);
            _config.Save();
            RefreshSlotList();
        }
    }

    // ===================== LAUNCH TAB =====================
    private void BuildLaunchTab(TabPage tab)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(20),
            AutoScroll = true
        };

        var headerLabel = new Label
        {
            Text = "Launch DDO",
            Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
            Size = new Size(300, 30)
        };

        var selectGroupLabel = new Label { Text = "Select a group to launch:", Size = new Size(300, 20) };
        var groupCombo = new ComboBox { Size = new Size(350, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        var refreshBtn = new Button { Text = "Refresh", Size = new Size(80, 25) };

        void RefreshCombo()
        {
            groupCombo.Items.Clear();
            foreach (var g in _config.Settings.Groups)
                groupCombo.Items.Add(g);
            groupCombo.DisplayMember = "Name";
            if (groupCombo.Items.Count > 0) groupCombo.SelectedIndex = 0;
        }

        var masterBtn = new Button
        {
            Text = "Launch Master",
            Size = new Size(150, 40),
            Font = new Font(Font.FontFamily, 11, FontStyle.Bold),
            BackColor = Color.LightGreen
        };

        var slavesBtn = new Button
        {
            Text = "Launch Slaves",
            Size = new Size(150, 40),
            Font = new Font(Font.FontFamily, 11, FontStyle.Bold),
            BackColor = Color.LightSkyBlue
        };

        var stopBtn = new Button
        {
            Text = "Stop",
            Size = new Size(80, 40),
            Font = new Font(Font.FontFamily, 11, FontStyle.Bold),
            BackColor = Color.IndianRed,
            ForeColor = Color.White,
            Visible = false
        };

        var progressBox = new RichTextBox
        {
            Size = new Size(700, 200),
            ReadOnly = true,
            BackColor = Color.Black,
            ForeColor = Color.Lime,
            Font = new Font(Font.FontFamily, 9, FontStyle.Regular)
        };

        var launchSingleLabel = new Label { Text = "--- Quick Launch (single account) ---", Size = new Size(300, 20), Margin = new Padding(0, 15, 0, 0) };
        var quickAccountCombo = new ComboBox { Size = new Size(350, 25), DropDownStyle = ComboBoxStyle.DropDown };
        var quickCharBox = new TextBox { Size = new Size(350, 22), Text = "(optional character name)" };
        var quickLaunchBtn = new Button { Text = "Quick Launch", Size = new Size(150, 30) };

        void RefreshQuickCombo()
        {
            quickAccountCombo.Items.Clear();
            foreach (var a in _config.Settings.Accounts)
                quickAccountCombo.Items.Add(a);
            quickAccountCombo.DisplayMember = "Label";
            if (quickAccountCombo.Items.Count > 0) quickAccountCombo.SelectedIndex = 0;
        }

        refreshBtn.Click += (_, _) => { RefreshCombo(); RefreshQuickCombo(); };

        void EnableLaunchButtons(bool enabled)
        {
            masterBtn.Visible = enabled;
            slavesBtn.Visible = enabled;
            stopBtn.Visible = !enabled;
        }

        stopBtn.Click += (_, _) => _launchCts?.Cancel();

        IProgress<string> MakeProgress()
        {
            return new Progress<string>(msg =>
            {
                progressBox.AppendText($"{DateTime.Now:HH:mm:ss} {msg}\n");
                progressBox.ScrollToCaret();
            });
        }

        async Task LaunchAndArrangeAsync(Func<IProgress<string>, CancellationToken, Task> launchAction)
        {
            if (groupCombo.SelectedItem is not LaunchGroup)
            {
                MessageBox.Show("Select a group first.");
                return;
            }

            if (_isLaunching) return;
            _isLaunching = true;
            EnableLaunchButtons(false);
            progressBox.Clear();

            if (!_launcher.ValidateSetup(out var error))
            {
                progressBox.AppendText($"ERROR: {error}\n");
                _isLaunching = false;
                EnableLaunchButtons(true);
                _tabControl.SelectedIndex = 4;
                return;
            }

            _launchCts = new CancellationTokenSource();
            var progress = MakeProgress();

            try
            {
                await launchAction(progress, _launchCts.Token);
                progressBox.AppendText("--- Launch complete ---\n");
            }
            catch (OperationCanceledException)
            {
                progressBox.AppendText("--- Launch cancelled ---\n");
            }
            finally
            {
                _launchCts?.Dispose();
                _launchCts = null;
                _isLaunching = false;
                EnableLaunchButtons(true);
            }
        }

        masterBtn.Click += async (_, _) =>
        {
            await LaunchAndArrangeAsync(async (progress, ct) =>
            {
                var g = (LaunchGroup)groupCombo.SelectedItem!;
                IntPtr hWnd = await _launcher.LaunchMasterAsync(g, progress, ct);
                if (hWnd != IntPtr.Zero)
                {
                    progressBox.AppendText("Arranging master on monitor 1...\n");
                    _winMgr.ArrangeMasterOnMonitor(_config.Settings.MasterMonitor, hWnd);
                }
                else
                {
                    progressBox.AppendText("--- Master window not found, skipping arrangement ---\n");
                }
            });
        };

        slavesBtn.Click += async (_, _) =>
        {
            await LaunchAndArrangeAsync(async (progress, ct) =>
            {
                var g = (LaunchGroup)groupCombo.SelectedItem!;
                var handles = await _launcher.LaunchSlavesAsync(g, progress, ct);
                if (handles.Count > 0)
                {
                    var monitors = _winMgr.GetMonitors();
                    progressBox.AppendText($"Detected monitors: {monitors.Count}\n");
                    foreach (var m in monitors)
                        progressBox.AppendText($"  Monitor {m.Index}: '{m.Name}' primary={m.IsPrimary} work=({m.WorkLeft},{m.WorkTop} {m.WorkWidth}x{m.WorkHeight})\n");
                    progressBox.AppendText($"Arranging {handles.Count} slave(s) on monitor #{_config.Settings.SlaveMonitor} (idx={_config.Settings.SlaveMonitor - 1})...\n");
                    foreach (var h in handles)
                    {
                        NativeMethods.GetWindowRect(h, out var before);
                        progressBox.AppendText($"  Before: window at ({before.Left},{before.Top}) {before.Right - before.Left}x{before.Bottom - before.Top}\n");
                    }
                    _winMgr.ArrangeSlavesOnMonitor(_config.Settings.SlaveMonitor, handles);
                    foreach (var h in handles)
                    {
                        NativeMethods.GetWindowRect(h, out var after);
                        progressBox.AppendText($"  After: window at ({after.Left},{after.Top}) {after.Right - after.Left}x{after.Bottom - after.Top}\n");
                    }
                }
                else
                {
                    progressBox.AppendText("--- No slave windows found, skipping arrangement ---\n");
                }
            });
        };

        quickLaunchBtn.Click += async (_, _) =>
        {
            if (quickAccountCombo.SelectedItem is not AccountModel a)
            {
                MessageBox.Show("Select an account.");
                return;
            }

            if (!_launcher.ValidateSetup(out var error))
            {
                MessageBox.Show(error);
                _tabControl.SelectedIndex = 4;
                return;
            }

            string prefsPath = !string.IsNullOrEmpty(a.PrefsPath) ? a.PrefsPath : _config.Settings.MasterPrefsPath;
            string serverName = !string.IsNullOrEmpty(a.ServerName) ? a.ServerName : "Shadowdale [US]";
            string charName = quickCharBox.Text.Trim();
            if (charName == "(optional character name)") charName = "";

            var result = MessageBox.Show(
                $"Launch DDO with {a.Label}?\nCharacter: {(string.IsNullOrEmpty(charName) ? "(character select)" : charName)}\nServer: {serverName}",
                "Quick Launch", MessageBoxButtons.YesNo);

            if (result == DialogResult.Yes)
            {
                var proc = await _launcher.LaunchDdoDirectAsync(a, charName, serverName, prefsPath);
                if (proc != null)
                    MessageBox.Show($"Launched {a.Label} (PID: {proc.Id})", "Success");
                else
                    MessageBox.Show("Launch failed.", "Error");
            }
        };

        panel.Controls.Add(headerLabel);
        panel.Controls.Add(selectGroupLabel);

        var groupRow = new FlowLayoutPanel { Size = new Size(450, 30) };
        groupRow.Controls.Add(groupCombo);
        groupRow.Controls.Add(refreshBtn);
        panel.Controls.Add(groupRow);

        var launchRow = new FlowLayoutPanel { Size = new Size(400, 45) };
        launchRow.Controls.Add(masterBtn);
        launchRow.Controls.Add(slavesBtn);
        launchRow.Controls.Add(stopBtn);
        panel.Controls.Add(launchRow);
        panel.Controls.Add(progressBox);
        panel.Controls.Add(launchSingleLabel);

        var quickRow1 = new FlowLayoutPanel { Size = new Size(400, 30) };
        quickRow1.Controls.Add(quickAccountCombo);
        panel.Controls.Add(quickRow1);
        panel.Controls.Add(quickCharBox);
        panel.Controls.Add(quickLaunchBtn);

        tab.Controls.Add(panel);

        // Initial load
        RefreshCombo();
        RefreshQuickCombo();
    }

    // ===================== WINDOW MANAGER TAB =====================
    private ComboBox _monitorSelector;
    private Label _layoutStatus;

    private void BuildWindowManagerTab(TabPage tab)
    {
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };

        // Left: window list and actions
        var leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5) };

        var winLabel = new Label { Text = "Detected DDO Windows", Font = new Font(Font, FontStyle.Bold), Location = new Point(5, 5), Size = new Size(200, 20) };

        _windowList = new ListView
        {
            Location = new Point(5, 28),
            Size = new Size(300, 350),
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false
        };
        _windowList.Columns.Add("Handle", 60);
        _windowList.Columns.Add("Title", 140);
        _windowList.Columns.Add("Pos", 100);

        var refreshWinBtn = new Button { Text = "Refresh Windows", Location = new Point(5, 385), Size = new Size(120, 28) };
        refreshWinBtn.Click += (_, _) => RefreshWindowList();

        var restoreBtn = new Button { Text = "Restore", Location = new Point(130, 385), Size = new Size(70, 28) };
        restoreBtn.Click += (_, _) =>
        {
            if (_windowList.SelectedItems.Count > 0)
            {
                var hWnd = (IntPtr)_windowList.SelectedItems[0].Tag;
                _winMgr.RestoreWindow(hWnd);
                _winMgr.BringToForeground(hWnd);
            }
        };

        leftPanel.Controls.AddRange(new Control[] { winLabel, _windowList, refreshWinBtn, restoreBtn });

        // Right: layout management (COH-style)
        var rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

        var y = 10;

        var layoutHeader = new Label
        {
            Text = "Window Layout",
            Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
            Location = new Point(5, y),
            Size = new Size(300, 24)
        };
        y += 30;

        // Auto Layout section
        var autoGroup = new GroupBox
        {
            Text = "Auto Layout",
            Location = new Point(5, y),
            Size = new Size(320, 90)
        };

        var autoDesc = new Label
        {
            Text = "Tiles all windows evenly across the selected monitor.",
            Location = new Point(10, 22),
            Size = new Size(300, 18),
            ForeColor = Color.Gray
        };

        var monLabel = new Label { Text = "Monitor:", Location = new Point(10, 46), Size = new Size(55, 24), TextAlign = ContentAlignment.MiddleLeft };
        _monitorSelector = new ComboBox
        {
            Location = new Point(68, 46),
            Size = new Size(150, 24),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        var autoTileBtn = new Button
        {
            Text = "Auto Tile",
            Location = new Point(225, 46),
            Size = new Size(80, 24)
        };
        autoTileBtn.Click += (_, _) =>
        {
            var windows = _winMgr.EnumerateDdoWindows();
            if (windows.Count == 0)
            {
                _layoutStatus.Text = "No windows detected";
                return;
            }
            if (_monitorSelector.SelectedItem is not MonitorDisplay mon)
            {
                _layoutStatus.Text = "No monitor selected";
                return;
            }
            int count = _winMgr.AutoTileSlaves(mon.Index, windows);
            _layoutStatus.Text = $"Tiled {count} windows on {mon.Name}";
            RefreshWindowList();
        };

        autoGroup.Controls.Add(autoDesc);
        autoGroup.Controls.Add(monLabel);
        autoGroup.Controls.Add(_monitorSelector);
        autoGroup.Controls.Add(autoTileBtn);
        y += 100;

        // Manual Layout section
        var manualGroup = new GroupBox
        {
            Text = "Manual Layout",
            Location = new Point(5, y),
            Size = new Size(320, 80)
        };

        var manualDesc = new Label
        {
            Text = "Position windows manually, then capture the layout to save it.",
            Location = new Point(10, 22),
            Size = new Size(300, 18),
            ForeColor = Color.Gray
        };

        var captureBtn = new Button { Text = "Capture Layout", Location = new Point(10, 46), Size = new Size(130, 24) };
        captureBtn.Click += (_, _) =>
        {
            var windows = _winMgr.EnumerateDdoWindows();
            if (windows.Count == 0)
            {
                _layoutStatus.Text = "No windows to capture";
                return;
            }
            _winMgr.CaptureLayout(windows);
            _layoutStatus.Text = $"Captured layout for {windows.Count} windows";
        };

        var applyBtn = new Button { Text = "Apply Layout", Location = new Point(150, 46), Size = new Size(130, 24) };
        applyBtn.Click += (_, _) =>
        {
            if (_config.Settings.WindowLayouts.Count == 0)
            {
                _layoutStatus.Text = "No saved layout to apply";
                return;
            }
            var windows = _winMgr.EnumerateDdoWindows();
            if (windows.Count == 0)
            {
                _layoutStatus.Text = "No windows to position";
                return;
            }
            int applied = _winMgr.ApplyLayout(windows);
            _layoutStatus.Text = $"Applied layout to {applied} windows";
            RefreshWindowList();
        };

        manualGroup.Controls.Add(manualDesc);
        manualGroup.Controls.Add(captureBtn);
        manualGroup.Controls.Add(applyBtn);
        y += 90;

        // Status display
        var statusGroup = new GroupBox
        {
            Text = "Status",
            Location = new Point(5, y),
            Size = new Size(320, 50)
        };
        _layoutStatus = new Label
        {
            Location = new Point(10, 20),
            Size = new Size(300, 20),
            ForeColor = Color.Gold
        };

        statusGroup.Controls.Add(_layoutStatus);
        y += 60;

        rightPanel.Controls.Add(layoutHeader);
        rightPanel.Controls.Add(autoGroup);
        rightPanel.Controls.Add(manualGroup);
        rightPanel.Controls.Add(statusGroup);

        split.Panel1.Controls.Add(leftPanel);
        split.Panel2.Controls.Add(rightPanel);
        split.SplitterDistance = 330;

        tab.Controls.Add(split);
        RefreshMonitorList();
        RefreshWindowList();
    }

    private void RefreshMonitorList()
    {
        _monitorSelector.Items.Clear();
        var monitors = _winMgr.GetMonitors();
        foreach (var m in monitors)
            _monitorSelector.Items.Add(m);
        _monitorSelector.DisplayMember = "Name";

        var saved = _config.Settings.AutoLayoutMonitor;
        var selected = monitors.FirstOrDefault(m => m.Index == saved);
        _monitorSelector.SelectedItem = selected ?? monitors.FirstOrDefault();
    }

    private void RefreshWindowList()
    {
        if (InvokeRequired)
        {
            Invoke(() => RefreshWindowList());
            return;
        }

        var windows = _winMgr.EnumerateDdoWindows();
        _windowList.Items.Clear();
        foreach (var w in windows)
        {
            var item = new ListViewItem(w.Handle.ToString("X8")) { Tag = w.Handle };
            item.SubItems.Add(string.IsNullOrEmpty(w.Title) ? "(no title)" : w.Title);
            item.SubItems.Add($"{w.X},{w.Y} {w.Width}x{w.Height}");
            _windowList.Items.Add(item);
        }
    }

    // ===================== SETTINGS TAB =====================
    private TextBox _gameDirBox;
    private TextBox _masterPrefsBox;
    private TextBox _slavePrefsBox;
    private NumericUpDown _masterMonBox;
    private NumericUpDown _slaveMonBox;
    private NumericUpDown _marginBox;

    private void BuildSettingsTab(TabPage tab)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(20),
            AutoScroll = true
        };

        var headerLabel = new Label
        {
            Text = "Settings",
            Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
            Size = new Size(300, 30)
        };

        panel.Controls.Add(headerLabel);

        void AddSetting(string label, Control ctrl, Control? browseBtn = null)
        {
            var row = new FlowLayoutPanel { Size = new Size(750, 32) };
            row.Controls.Add(new Label { Text = label, Size = new Size(180, 28), TextAlign = ContentAlignment.MiddleRight });
            row.Controls.Add(ctrl);
            if (browseBtn != null) row.Controls.Add(browseBtn);
            panel.Controls.Add(row);
        }

        // Game directory
        _gameDirBox = new TextBox { Text = _config.Settings.GameDirectory, Size = new Size(400, 22) };
        var browseGameBtn = new Button { Text = "Browse...", Size = new Size(80, 25) };
        browseGameBtn.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog();
            if (dlg.ShowDialog() == DialogResult.OK)
                _gameDirBox.Text = dlg.SelectedPath;
        };
        AddSetting("DDO Game Directory:", _gameDirBox, browseGameBtn);

        // Client exe
        var clientExeBox = new TextBox { Text = _config.Settings.ClientExe, Size = new Size(400, 22) };
        AddSetting("Client executable (optional override):", clientExeBox);

        // Master prefs
        _masterPrefsBox = new TextBox { Text = _config.Settings.MasterPrefsPath, Size = new Size(400, 22) };
        var browseMasterBtn = new Button { Text = "Browse...", Size = new Size(80, 25) };
        browseMasterBtn.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog { Filter = "INI files|*.ini|All files|*.*" };
            if (dlg.ShowDialog() == DialogResult.OK)
                _masterPrefsBox.Text = dlg.FileName;
        };
        AddSetting("Master preference.ini:", _masterPrefsBox, browseMasterBtn);

        // Slave prefs
        _slavePrefsBox = new TextBox { Text = _config.Settings.SlavePrefsPath, Size = new Size(400, 22) };
        var browseSlaveBtn = new Button { Text = "Browse...", Size = new Size(80, 25) };
        browseSlaveBtn.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog { Filter = "INI files|*.ini|All files|*.*" };
            if (dlg.ShowDialog() == DialogResult.OK)
                _slavePrefsBox.Text = dlg.FileName;
        };
        AddSetting("Slave preference.ini:", _slavePrefsBox, browseSlaveBtn);

        // Monitor settings
        _masterMonBox = new NumericUpDown { Value = _config.Settings.MasterMonitor, Minimum = 1, Maximum = 10, Size = new Size(60, 22) };
        AddSetting("Master monitor #:", _masterMonBox);

        _slaveMonBox = new NumericUpDown { Value = _config.Settings.SlaveMonitor, Minimum = 1, Maximum = 10, Size = new Size(60, 22) };
        AddSetting("Slave monitor #:", _slaveMonBox);

        _marginBox = new NumericUpDown { Value = _config.Settings.MarginPixels, Minimum = 0, Maximum = 100, Size = new Size(60, 22) };
        AddSetting("Window margin (px):", _marginBox);

        // Save button
        var saveBtn = new Button
        {
            Text = "Save Settings",
            Size = new Size(120, 35),
            BackColor = Color.LightBlue,
            Font = new Font(Font.FontFamily, 10, FontStyle.Bold),
            Margin = new Padding(0, 15, 0, 0)
        };
        saveBtn.Click += (_, _) =>
        {
            _config.Settings.GameDirectory = _gameDirBox.Text.Trim();
            _config.Settings.ClientExe = clientExeBox.Text.Trim();
            _config.Settings.MasterPrefsPath = _masterPrefsBox.Text.Trim();
            _config.Settings.SlavePrefsPath = _slavePrefsBox.Text.Trim();
            _config.Settings.MasterMonitor = (int)_masterMonBox.Value;
            _config.Settings.SlaveMonitor = (int)_slaveMonBox.Value;
            _config.Settings.MarginPixels = (int)_marginBox.Value;
            _config.Save();
            MessageBox.Show("Settings saved.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        panel.Controls.Add(saveBtn);

        tab.Controls.Add(panel);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _config.Save();
        _windowRefreshTimer?.Stop();
        base.OnFormClosed(e);
    }
}
