namespace DeskHider;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        Cleanup();
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        this.cmbLanguage = new ComboBox();
        this.lblLanguage = new Label();
        this.grpActions = new ThemeGroupBox();
        this.chkRoundedCorner = new CheckBox();
        this.numCornerRadius = new NumericUpDown();
        this.lblCornerRadius = new Label();
        this.chkMemoryOptimization = new CheckBox();
        this.numMemoryInterval = new NumericUpDown();
        this.lblMemoryInterval = new Label();
        this.chkAutoMinimize = new CheckBox();
        this.numMinimizeDelay = new NumericUpDown();
        this.lblMinimizeDelay = new Label();
        this.lblProcessNames = new Label();
        this.txtProcessNames = new TextBox();
        this.chkRightClickMenu = new CheckBox();
        this.chkOnlyDesktopTrigger = new CheckBox();
        this.chkAutoStart = new CheckBox();
        this.grpHotkeys = new ThemeGroupBox();
        this.chkDesktopSwitch = new CheckBox();
        this.chkAutoClick = new CheckBox();
        this.lblAutoClickKey = new Label();
        this.cmbAutoClickKey = new ComboBox();
        this.lblClickInterval = new Label();
        this.numClickInterval = new NumericUpDown();
        this.chkWindowTopMost = new CheckBox();
        this.grpScreenshot = new ThemeGroupBox();
        this.chkScreenshotHotkey = new CheckBox();
        this.lblScreenshotKeys = new Label();
        this.chkSsCtrl = new CheckBox();
        this.chkSsAlt = new CheckBox();
        this.chkSsShift = new CheckBox();
        this.chkSsTab = new CheckBox();
        this.chkSsWin = new CheckBox();
        this.txtSsKeys = new TextBox();
        this.lblScreenshotMouse = new Label();
        this.chkSsMouseLeft = new CheckBox();
        this.chkSsMouseMiddle = new CheckBox();
        this.chkSsMouseRight = new CheckBox();
        this.chkSsMouseX1 = new CheckBox();
        this.chkSsMouseX2 = new CheckBox();
        this.grpRegionScreenshot = new ThemeGroupBox();
        this.chkRegionScreenshot = new CheckBox();
        this.lblRegionKeys = new Label();
        this.chkRsCtrl = new CheckBox();
        this.chkRsAlt = new CheckBox();
        this.chkRsShift = new CheckBox();
        this.chkRsTab = new CheckBox();
        this.chkRsWin = new CheckBox();
        this.txtRsKeys = new TextBox();
        this.lblRegionMouse = new Label();
        this.chkRsMouseLeft = new CheckBox();
        this.chkRsMouseMiddle = new CheckBox();
        this.chkRsMouseRight = new CheckBox();
        this.chkRsMouseX1 = new CheckBox();
        this.chkRsMouseX2 = new CheckBox();
        this.btnSave = new Button();
        this.lblTitle = new Label();

        ((System.ComponentModel.ISupportInitialize)(this.numCornerRadius)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.numMemoryInterval)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.numMinimizeDelay)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.numClickInterval)).BeginInit();
        this.grpActions.SuspendLayout();
        this.grpHotkeys.SuspendLayout();
        this.grpScreenshot.SuspendLayout();
        this.grpRegionScreenshot.SuspendLayout();
        this.SuspendLayout();

        //
        // lblTitle
        //
        this.lblTitle.AutoSize = true;
        this.lblTitle.Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold);
        this.lblTitle.Location = new Point(12, 9);
        this.lblTitle.Name = "lblTitle";
        this.lblTitle.Size = new Size(147, 31);
        this.lblTitle.TabIndex = 0;
        this.lblTitle.Text = AppBrand.DisplayName;

        //
        // lblLanguage
        //
        this.lblLanguage.AutoSize = true;
        this.lblLanguage.Location = new Point(12, 50);
        this.lblLanguage.Name = "lblLanguage";
        this.lblLanguage.Size = new Size(92, 17);
        this.lblLanguage.TabIndex = 1;
        this.lblLanguage.Text = "语言 / Language";

        //
        // cmbLanguage
        //
        this.cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
        this.cmbLanguage.FormattingEnabled = true;
        this.cmbLanguage.Items.AddRange(new object[] { "中文", "English" });
        this.cmbLanguage.Location = new Point(110, 47);
        this.cmbLanguage.Name = "cmbLanguage";
        this.cmbLanguage.Size = new Size(200, 25);
        this.cmbLanguage.TabIndex = 2;

        //
        // grpActions
        //
        this.grpActions.Controls.Add(this.chkAutoStart);
        this.grpActions.Controls.Add(this.chkOnlyDesktopTrigger);
        this.grpActions.Controls.Add(this.chkRightClickMenu);
        this.grpActions.Controls.Add(this.chkAutoMinimize);
        this.grpActions.Controls.Add(this.lblMinimizeDelay);
        this.grpActions.Controls.Add(this.numMinimizeDelay);
        this.grpActions.Controls.Add(this.lblProcessNames);
        this.grpActions.Controls.Add(this.txtProcessNames);
        this.grpActions.Controls.Add(this.chkMemoryOptimization);
        this.grpActions.Controls.Add(this.lblMemoryInterval);
        this.grpActions.Controls.Add(this.numMemoryInterval);
        this.grpActions.Controls.Add(this.chkRoundedCorner);
        this.grpActions.Controls.Add(this.lblCornerRadius);
        this.grpActions.Controls.Add(this.numCornerRadius);
        this.grpActions.Location = new Point(12, 85);
        this.grpActions.Name = "grpActions";
        this.grpActions.Size = new Size(380, 350);
        this.grpActions.TabIndex = 3;
        this.grpActions.TabStop = false;
        this.grpActions.Text = "行为";

        //
        // chkAutoStart
        //
        this.chkAutoStart.AutoSize = true;
        this.chkAutoStart.Location = new Point(15, 30);
        this.chkAutoStart.Name = "chkAutoStart";
        this.chkAutoStart.Size = new Size(75, 21);
        this.chkAutoStart.TabIndex = 0;
        this.chkAutoStart.Text = "开机自启";
        this.chkAutoStart.UseVisualStyleBackColor = true;

        //
        // chkOnlyDesktopTrigger
        //
        this.chkOnlyDesktopTrigger.AutoSize = true;
        this.chkOnlyDesktopTrigger.Location = new Point(15, 60);
        this.chkOnlyDesktopTrigger.Name = "chkOnlyDesktopTrigger";
        this.chkOnlyDesktopTrigger.Size = new Size(171, 21);
        this.chkOnlyDesktopTrigger.TabIndex = 1;
        this.chkOnlyDesktopTrigger.Text = "只在鼠标位于桌面时触发";
        this.chkOnlyDesktopTrigger.UseVisualStyleBackColor = true;

        //
        // chkRightClickMenu
        //
        this.chkRightClickMenu.AutoSize = true;
        this.chkRightClickMenu.Location = new Point(15, 90);
        this.chkRightClickMenu.Name = "chkRightClickMenu";
        this.chkRightClickMenu.Size = new Size(147, 21);
        this.chkRightClickMenu.TabIndex = 2;
        this.chkRightClickMenu.Text = "右键直接打开经典菜单";
        this.chkRightClickMenu.UseVisualStyleBackColor = true;

        //
        // chkAutoMinimize
        //
        this.chkAutoMinimize.AutoSize = true;
        this.chkAutoMinimize.Location = new Point(15, 120);
        this.chkAutoMinimize.Name = "chkAutoMinimize";
        this.chkAutoMinimize.Size = new Size(171, 21);
        this.chkAutoMinimize.TabIndex = 3;
        this.chkAutoMinimize.Text = "开机自动最小化指定窗口";
        this.chkAutoMinimize.UseVisualStyleBackColor = true;

        //
        // lblMinimizeDelay
        //
        this.lblMinimizeDelay.AutoSize = true;
        this.lblMinimizeDelay.Location = new Point(35, 150);
        this.lblMinimizeDelay.Name = "lblMinimizeDelay";
        this.lblMinimizeDelay.Size = new Size(92, 17);
        this.lblMinimizeDelay.TabIndex = 4;
        this.lblMinimizeDelay.Text = "持续时间(秒):";

        //
        // numMinimizeDelay
        //
        this.numMinimizeDelay.Location = new Point(133, 148);
        this.numMinimizeDelay.Maximum = new decimal(new int[] { 3600, 0, 0, 0 });
        this.numMinimizeDelay.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this.numMinimizeDelay.Name = "numMinimizeDelay";
        this.numMinimizeDelay.Size = new Size(80, 23);
        this.numMinimizeDelay.TabIndex = 5;
        this.numMinimizeDelay.Value = new decimal(new int[] { 90, 0, 0, 0 });

        //
        // lblProcessNames
        //
        this.lblProcessNames.AutoSize = true;
        this.lblProcessNames.Location = new Point(35, 180);
        this.lblProcessNames.Name = "lblProcessNames";
        this.lblProcessNames.Size = new Size(116, 17);
        this.lblProcessNames.TabIndex = 6;
        this.lblProcessNames.Text = "进程名(逗号分隔):";

        //
        // txtProcessNames
        //
        this.txtProcessNames.Location = new Point(35, 200);
        this.txtProcessNames.Name = "txtProcessNames";
        this.txtProcessNames.Size = new Size(300, 23);
        this.txtProcessNames.TabIndex = 7;

        //
        // chkMemoryOptimization
        //
        this.chkMemoryOptimization.AutoSize = true;
        this.chkMemoryOptimization.Location = new Point(15, 235);
        this.chkMemoryOptimization.Name = "chkMemoryOptimization";
        this.chkMemoryOptimization.Size = new Size(99, 21);
        this.chkMemoryOptimization.TabIndex = 8;
        this.chkMemoryOptimization.Text = "启用内存优化";
        this.chkMemoryOptimization.UseVisualStyleBackColor = true;

        //
        // lblMemoryInterval
        //
        this.lblMemoryInterval.AutoSize = true;
        this.lblMemoryInterval.Location = new Point(35, 265);
        this.lblMemoryInterval.Name = "lblMemoryInterval";
        this.lblMemoryInterval.Size = new Size(92, 17);
        this.lblMemoryInterval.TabIndex = 9;
        this.lblMemoryInterval.Text = "优化间隔(秒):";

        //
        // numMemoryInterval
        //
        this.numMemoryInterval.Location = new Point(133, 263);
        this.numMemoryInterval.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
        this.numMemoryInterval.Minimum = new decimal(new int[] { 5, 0, 0, 0 });
        this.numMemoryInterval.Name = "numMemoryInterval";
        this.numMemoryInterval.Size = new Size(80, 23);
        this.numMemoryInterval.TabIndex = 10;
        this.numMemoryInterval.Value = new decimal(new int[] { 10, 0, 0, 0 });

        //
        // chkRoundedCorner
        //
        this.chkRoundedCorner.AutoSize = true;
        this.chkRoundedCorner.Location = new Point(15, 295);
        this.chkRoundedCorner.Name = "chkRoundedCorner";
        this.chkRoundedCorner.Size = new Size(147, 21);
        this.chkRoundedCorner.TabIndex = 11;
        this.chkRoundedCorner.Text = "启用桌面四角圆角遮罩";
        this.chkRoundedCorner.UseVisualStyleBackColor = true;

        //
        // lblCornerRadius
        //
        this.lblCornerRadius.AutoSize = true;
        this.lblCornerRadius.Location = new Point(35, 320);
        this.lblCornerRadius.Name = "lblCornerRadius";
        this.lblCornerRadius.Size = new Size(92, 17);
        this.lblCornerRadius.TabIndex = 12;
        this.lblCornerRadius.Text = "桌面圆角半径:";

        //
        // numCornerRadius
        //
        this.numCornerRadius.Location = new Point(133, 318);
        this.numCornerRadius.Maximum = new decimal(new int[] { 100, 0, 0, 0 });
        this.numCornerRadius.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this.numCornerRadius.Name = "numCornerRadius";
        this.numCornerRadius.Size = new Size(80, 23);
        this.numCornerRadius.TabIndex = 13;
        this.numCornerRadius.Value = new decimal(new int[] { 32, 0, 0, 0 });

        //
        // grpHotkeys
        //
        this.grpHotkeys.Controls.Add(this.chkDesktopSwitch);
        this.grpHotkeys.Controls.Add(this.chkAutoClick);
        this.grpHotkeys.Controls.Add(this.lblAutoClickKey);
        this.grpHotkeys.Controls.Add(this.cmbAutoClickKey);
        this.grpHotkeys.Controls.Add(this.lblClickInterval);
        this.grpHotkeys.Controls.Add(this.numClickInterval);
        this.grpHotkeys.Controls.Add(this.chkWindowTopMost);
        this.grpHotkeys.Location = new Point(410, 85);
        this.grpHotkeys.Name = "grpHotkeys";
        this.grpHotkeys.Size = new Size(380, 150);
        this.grpHotkeys.TabIndex = 4;
        this.grpHotkeys.TabStop = false;
        this.grpHotkeys.Text = "快捷键功能";

        //
        // chkDesktopSwitch
        //
        this.chkDesktopSwitch.AutoSize = true;
        this.chkDesktopSwitch.Location = new Point(15, 30);
        this.chkDesktopSwitch.Name = "chkDesktopSwitch";
        this.chkDesktopSwitch.Size = new Size(123, 21);
        this.chkDesktopSwitch.TabIndex = 0;
        this.chkDesktopSwitch.Text = "启用桌面中键切换";
        this.chkDesktopSwitch.UseVisualStyleBackColor = true;

        //
        // chkAutoClick
        //
        this.chkAutoClick.AutoSize = true;
        this.chkAutoClick.Location = new Point(15, 60);
        this.chkAutoClick.Name = "chkAutoClick";
        this.chkAutoClick.Size = new Size(99, 21);
        this.chkAutoClick.TabIndex = 1;
        this.chkAutoClick.Text = "启用鼠标连点";
        this.chkAutoClick.UseVisualStyleBackColor = true;

        //
        // lblAutoClickKey
        //
        this.lblAutoClickKey.AutoSize = true;
        this.lblAutoClickKey.Location = new Point(35, 90);
        this.lblAutoClickKey.Name = "lblAutoClickKey";
        this.lblAutoClickKey.Size = new Size(68, 17);
        this.lblAutoClickKey.TabIndex = 2;
        this.lblAutoClickKey.Text = "连点开关键:";

        //
        // cmbAutoClickKey
        //
        this.cmbAutoClickKey.DropDownStyle = ComboBoxStyle.DropDownList;
        this.cmbAutoClickKey.FormattingEnabled = true;
        this.cmbAutoClickKey.Items.AddRange(new object[] { "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12" });
        this.cmbAutoClickKey.Location = new Point(110, 87);
        this.cmbAutoClickKey.Name = "cmbAutoClickKey";
        this.cmbAutoClickKey.Size = new Size(80, 25);
        this.cmbAutoClickKey.TabIndex = 3;

        //
        // lblClickInterval
        //
        this.lblClickInterval.AutoSize = true;
        this.lblClickInterval.Location = new Point(200, 90);
        this.lblClickInterval.Name = "lblClickInterval";
        this.lblClickInterval.Size = new Size(80, 17);
        this.lblClickInterval.TabIndex = 4;
        this.lblClickInterval.Text = "点击间隔(ms):";

        //
        // numClickInterval
        //
        this.numClickInterval.Location = new Point(285, 88);
        this.numClickInterval.Maximum = new decimal(new int[] { 5000, 0, 0, 0 });
        this.numClickInterval.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
        this.numClickInterval.Name = "numClickInterval";
        this.numClickInterval.Size = new Size(80, 23);
        this.numClickInterval.TabIndex = 5;
        this.numClickInterval.Value = new decimal(new int[] { 100, 0, 0, 0 });

        //
        // chkWindowTopMost
        //
        this.chkWindowTopMost.AutoSize = true;
        this.chkWindowTopMost.Location = new Point(15, 120);
        this.chkWindowTopMost.Name = "chkWindowTopMost";
        this.chkWindowTopMost.Size = new Size(171, 21);
        this.chkWindowTopMost.TabIndex = 6;
        this.chkWindowTopMost.Text = "启用窗口中键双击置顶";
        this.chkWindowTopMost.UseVisualStyleBackColor = true;

        //
        // grpScreenshot
        //
        this.grpScreenshot.Controls.Add(this.chkScreenshotHotkey);
        this.grpScreenshot.Controls.Add(this.lblScreenshotKeys);
        this.grpScreenshot.Controls.Add(this.chkSsCtrl);
        this.grpScreenshot.Controls.Add(this.chkSsAlt);
        this.grpScreenshot.Controls.Add(this.chkSsShift);
        this.grpScreenshot.Controls.Add(this.chkSsTab);
        this.grpScreenshot.Controls.Add(this.chkSsWin);
        this.grpScreenshot.Controls.Add(this.txtSsKeys);
        this.grpScreenshot.Controls.Add(this.lblScreenshotMouse);
        this.grpScreenshot.Controls.Add(this.chkSsMouseLeft);
        this.grpScreenshot.Controls.Add(this.chkSsMouseMiddle);
        this.grpScreenshot.Controls.Add(this.chkSsMouseRight);
        this.grpScreenshot.Controls.Add(this.chkSsMouseX1);
        this.grpScreenshot.Controls.Add(this.chkSsMouseX2);
        this.grpScreenshot.Location = new Point(410, 245);
        this.grpScreenshot.Name = "grpScreenshot";
        this.grpScreenshot.Size = new Size(380, 190);
        this.grpScreenshot.TabIndex = 5;
        this.grpScreenshot.TabStop = false;
        this.grpScreenshot.Text = "全屏截图快捷键";

        //
        // chkScreenshotHotkey
        //
        this.chkScreenshotHotkey.AutoSize = true;
        this.chkScreenshotHotkey.Location = new Point(15, 25);
        this.chkScreenshotHotkey.Name = "chkScreenshotHotkey";
        this.chkScreenshotHotkey.Size = new Size(99, 21);
        this.chkScreenshotHotkey.TabIndex = 0;
        this.chkScreenshotHotkey.Text = "启用全屏截图";
        this.chkScreenshotHotkey.UseVisualStyleBackColor = true;

        //
        // lblScreenshotKeys
        //
        this.lblScreenshotKeys.AutoSize = true;
        this.lblScreenshotKeys.Location = new Point(15, 55);
        this.lblScreenshotKeys.Name = "lblScreenshotKeys";
        this.lblScreenshotKeys.Size = new Size(56, 17);
        this.lblScreenshotKeys.TabIndex = 1;
        this.lblScreenshotKeys.Text = "修饰键：";

        //
        // chkSsCtrl
        //
        this.chkSsCtrl.AutoSize = true;
        this.chkSsCtrl.Location = new Point(15, 80);
        this.chkSsCtrl.Name = "chkSsCtrl";
        this.chkSsCtrl.Size = new Size(45, 21);
        this.chkSsCtrl.TabIndex = 2;
        this.chkSsCtrl.Text = "Ctrl";
        this.chkSsCtrl.UseVisualStyleBackColor = true;

        //
        // chkSsAlt
        //
        this.chkSsAlt.AutoSize = true;
        this.chkSsAlt.Location = new Point(70, 80);
        this.chkSsAlt.Name = "chkSsAlt";
        this.chkSsAlt.Size = new Size(42, 21);
        this.chkSsAlt.TabIndex = 3;
        this.chkSsAlt.Text = "Alt";
        this.chkSsAlt.UseVisualStyleBackColor = true;

        //
        // chkSsShift
        //
        this.chkSsShift.AutoSize = true;
        this.chkSsShift.Location = new Point(120, 80);
        this.chkSsShift.Name = "chkSsShift";
        this.chkSsShift.Size = new Size(51, 21);
        this.chkSsShift.TabIndex = 4;
        this.chkSsShift.Text = "Shift";
        this.chkSsShift.UseVisualStyleBackColor = true;

        //
        // chkSsTab
        //
        this.chkSsTab.AutoSize = true;
        this.chkSsTab.Location = new Point(180, 80);
        this.chkSsTab.Name = "chkSsTab";
        this.chkSsTab.Size = new Size(47, 21);
        this.chkSsTab.TabIndex = 5;
        this.chkSsTab.Text = "Tab";
        this.chkSsTab.UseVisualStyleBackColor = true;

        //
        // chkSsWin
        //
        this.chkSsWin.AutoSize = true;
        this.chkSsWin.Location = new Point(235, 80);
        this.chkSsWin.Name = "chkSsWin";
        this.chkSsWin.Size = new Size(48, 21);
        this.chkSsWin.TabIndex = 6;
        this.chkSsWin.Text = "Win";
        this.chkSsWin.UseVisualStyleBackColor = true;

        //
        // txtSsKeys
        //
        this.txtSsKeys.Location = new Point(15, 110);
        this.txtSsKeys.Name = "txtSsKeys";
        this.txtSsKeys.PlaceholderText = "字母/数字键(逗号分隔), 如: A,1";
        this.txtSsKeys.Size = new Size(340, 23);
        this.txtSsKeys.TabIndex = 7;

        //
        // lblScreenshotMouse
        //
        this.lblScreenshotMouse.AutoSize = true;
        this.lblScreenshotMouse.Location = new Point(15, 140);
        this.lblScreenshotMouse.Name = "lblScreenshotMouse";
        this.lblScreenshotMouse.Size = new Size(68, 17);
        this.lblScreenshotMouse.TabIndex = 8;
        this.lblScreenshotMouse.Text = "鼠标按键：";

        //
        // chkSsMouseLeft
        //
        this.chkSsMouseLeft.AutoSize = true;
        this.chkSsMouseLeft.Location = new Point(15, 165);
        this.chkSsMouseLeft.Name = "chkSsMouseLeft";
        this.chkSsMouseLeft.Size = new Size(51, 21);
        this.chkSsMouseLeft.TabIndex = 9;
        this.chkSsMouseLeft.Text = "左键";
        this.chkSsMouseLeft.UseVisualStyleBackColor = true;

        //
        // chkSsMouseMiddle
        //
        this.chkSsMouseMiddle.AutoSize = true;
        this.chkSsMouseMiddle.Location = new Point(75, 165);
        this.chkSsMouseMiddle.Name = "chkSsMouseMiddle";
        this.chkSsMouseMiddle.Size = new Size(51, 21);
        this.chkSsMouseMiddle.TabIndex = 10;
        this.chkSsMouseMiddle.Text = "中键";
        this.chkSsMouseMiddle.UseVisualStyleBackColor = true;

        //
        // chkSsMouseRight
        //
        this.chkSsMouseRight.AutoSize = true;
        this.chkSsMouseRight.Location = new Point(135, 165);
        this.chkSsMouseRight.Name = "chkSsMouseRight";
        this.chkSsMouseRight.Size = new Size(51, 21);
        this.chkSsMouseRight.TabIndex = 11;
        this.chkSsMouseRight.Text = "右键";
        this.chkSsMouseRight.UseVisualStyleBackColor = true;

        //
        // chkSsMouseX1
        //
        this.chkSsMouseX1.AutoSize = true;
        this.chkSsMouseX1.Location = new Point(195, 165);
        this.chkSsMouseX1.Name = "chkSsMouseX1";
        this.chkSsMouseX1.Size = new Size(63, 21);
        this.chkSsMouseX1.TabIndex = 12;
        this.chkSsMouseX1.Text = "侧键1";
        this.chkSsMouseX1.UseVisualStyleBackColor = true;

        //
        // chkSsMouseX2
        //
        this.chkSsMouseX2.AutoSize = true;
        this.chkSsMouseX2.Location = new Point(265, 165);
        this.chkSsMouseX2.Name = "chkSsMouseX2";
        this.chkSsMouseX2.Size = new Size(63, 21);
        this.chkSsMouseX2.TabIndex = 13;
        this.chkSsMouseX2.Text = "侧键2";
        this.chkSsMouseX2.UseVisualStyleBackColor = true;

        //
        // grpRegionScreenshot
        //
        this.grpRegionScreenshot.Controls.Add(this.chkRegionScreenshot);
        this.grpRegionScreenshot.Controls.Add(this.lblRegionKeys);
        this.grpRegionScreenshot.Controls.Add(this.chkRsCtrl);
        this.grpRegionScreenshot.Controls.Add(this.chkRsAlt);
        this.grpRegionScreenshot.Controls.Add(this.chkRsShift);
        this.grpRegionScreenshot.Controls.Add(this.chkRsTab);
        this.grpRegionScreenshot.Controls.Add(this.chkRsWin);
        this.grpRegionScreenshot.Controls.Add(this.txtRsKeys);
        this.grpRegionScreenshot.Controls.Add(this.lblRegionMouse);
        this.grpRegionScreenshot.Controls.Add(this.chkRsMouseLeft);
        this.grpRegionScreenshot.Controls.Add(this.chkRsMouseMiddle);
        this.grpRegionScreenshot.Controls.Add(this.chkRsMouseRight);
        this.grpRegionScreenshot.Controls.Add(this.chkRsMouseX1);
        this.grpRegionScreenshot.Controls.Add(this.chkRsMouseX2);
        this.grpRegionScreenshot.Location = new Point(810, 85);
        this.grpRegionScreenshot.Name = "grpRegionScreenshot";
        this.grpRegionScreenshot.Size = new Size(380, 190);
        this.grpRegionScreenshot.TabIndex = 6;
        this.grpRegionScreenshot.TabStop = false;
        this.grpRegionScreenshot.Text = "区域截图快捷键";

        //
        // chkRegionScreenshot
        //
        this.chkRegionScreenshot.AutoSize = true;
        this.chkRegionScreenshot.Location = new Point(15, 25);
        this.chkRegionScreenshot.Name = "chkRegionScreenshot";
        this.chkRegionScreenshot.Size = new Size(99, 21);
        this.chkRegionScreenshot.TabIndex = 0;
        this.chkRegionScreenshot.Text = "启用区域截图";
        this.chkRegionScreenshot.UseVisualStyleBackColor = true;

        //
        // lblRegionKeys
        //
        this.lblRegionKeys.AutoSize = true;
        this.lblRegionKeys.Location = new Point(15, 55);
        this.lblRegionKeys.Name = "lblRegionKeys";
        this.lblRegionKeys.Size = new Size(56, 17);
        this.lblRegionKeys.TabIndex = 1;
        this.lblRegionKeys.Text = "修饰键：";

        //
        // chkRsCtrl
        //
        this.chkRsCtrl.AutoSize = true;
        this.chkRsCtrl.Location = new Point(15, 80);
        this.chkRsCtrl.Name = "chkRsCtrl";
        this.chkRsCtrl.Size = new Size(45, 21);
        this.chkRsCtrl.TabIndex = 2;
        this.chkRsCtrl.Text = "Ctrl";
        this.chkRsCtrl.UseVisualStyleBackColor = true;

        //
        // chkRsAlt
        //
        this.chkRsAlt.AutoSize = true;
        this.chkRsAlt.Location = new Point(70, 80);
        this.chkRsAlt.Name = "chkRsAlt";
        this.chkRsAlt.Size = new Size(42, 21);
        this.chkRsAlt.TabIndex = 3;
        this.chkRsAlt.Text = "Alt";
        this.chkRsAlt.UseVisualStyleBackColor = true;

        //
        // chkRsShift
        //
        this.chkRsShift.AutoSize = true;
        this.chkRsShift.Location = new Point(120, 80);
        this.chkRsShift.Name = "chkRsShift";
        this.chkRsShift.Size = new Size(51, 21);
        this.chkRsShift.TabIndex = 4;
        this.chkRsShift.Text = "Shift";
        this.chkRsShift.UseVisualStyleBackColor = true;

        //
        // chkRsTab
        //
        this.chkRsTab.AutoSize = true;
        this.chkRsTab.Location = new Point(180, 80);
        this.chkRsTab.Name = "chkRsTab";
        this.chkRsTab.Size = new Size(47, 21);
        this.chkRsTab.TabIndex = 5;
        this.chkRsTab.Text = "Tab";
        this.chkRsTab.UseVisualStyleBackColor = true;

        //
        // chkRsWin
        //
        this.chkRsWin.AutoSize = true;
        this.chkRsWin.Location = new Point(235, 80);
        this.chkRsWin.Name = "chkRsWin";
        this.chkRsWin.Size = new Size(48, 21);
        this.chkRsWin.TabIndex = 6;
        this.chkRsWin.Text = "Win";
        this.chkRsWin.UseVisualStyleBackColor = true;

        //
        // txtRsKeys
        //
        this.txtRsKeys.Location = new Point(15, 110);
        this.txtRsKeys.Name = "txtRsKeys";
        this.txtRsKeys.PlaceholderText = "字母/数字键(逗号分隔), 如: A,1";
        this.txtRsKeys.Size = new Size(340, 23);
        this.txtRsKeys.TabIndex = 7;

        //
        // lblRegionMouse
        //
        this.lblRegionMouse.AutoSize = true;
        this.lblRegionMouse.Location = new Point(15, 140);
        this.lblRegionMouse.Name = "lblRegionMouse";
        this.lblRegionMouse.Size = new Size(68, 17);
        this.lblRegionMouse.TabIndex = 8;
        this.lblRegionMouse.Text = "鼠标按键：";

        //
        // chkRsMouseLeft
        //
        this.chkRsMouseLeft.AutoSize = true;
        this.chkRsMouseLeft.Location = new Point(15, 165);
        this.chkRsMouseLeft.Name = "chkRsMouseLeft";
        this.chkRsMouseLeft.Size = new Size(51, 21);
        this.chkRsMouseLeft.TabIndex = 9;
        this.chkRsMouseLeft.Text = "左键";
        this.chkRsMouseLeft.UseVisualStyleBackColor = true;

        //
        // chkRsMouseMiddle
        //
        this.chkRsMouseMiddle.AutoSize = true;
        this.chkRsMouseMiddle.Location = new Point(75, 165);
        this.chkRsMouseMiddle.Name = "chkRsMouseMiddle";
        this.chkRsMouseMiddle.Size = new Size(51, 21);
        this.chkRsMouseMiddle.TabIndex = 10;
        this.chkRsMouseMiddle.Text = "中键";
        this.chkRsMouseMiddle.UseVisualStyleBackColor = true;

        //
        // chkRsMouseRight
        //
        this.chkRsMouseRight.AutoSize = true;
        this.chkRsMouseRight.Location = new Point(135, 165);
        this.chkRsMouseRight.Name = "chkRsMouseRight";
        this.chkRsMouseRight.Size = new Size(51, 21);
        this.chkRsMouseRight.TabIndex = 11;
        this.chkRsMouseRight.Text = "右键";
        this.chkRsMouseRight.UseVisualStyleBackColor = true;

        //
        // chkRsMouseX1
        //
        this.chkRsMouseX1.AutoSize = true;
        this.chkRsMouseX1.Location = new Point(195, 165);
        this.chkRsMouseX1.Name = "chkRsMouseX1";
        this.chkRsMouseX1.Size = new Size(63, 21);
        this.chkRsMouseX1.TabIndex = 12;
        this.chkRsMouseX1.Text = "侧键1";
        this.chkRsMouseX1.UseVisualStyleBackColor = true;

        //
        // chkRsMouseX2
        //
        this.chkRsMouseX2.AutoSize = true;
        this.chkRsMouseX2.Location = new Point(265, 165);
        this.chkRsMouseX2.Name = "chkRsMouseX2";
        this.chkRsMouseX2.Size = new Size(63, 21);
        this.chkRsMouseX2.TabIndex = 13;
        this.chkRsMouseX2.Text = "侧键2";
        this.chkRsMouseX2.UseVisualStyleBackColor = true;

        //
        // btnSave
        //
        this.btnSave.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        this.btnSave.Location = new Point(1040, 450);
        this.btnSave.Name = "btnSave";
        this.btnSave.Size = new Size(150, 40);
        this.btnSave.TabIndex = 7;
        this.btnSave.Text = "保存配置";
        this.btnSave.UseVisualStyleBackColor = true;
        this.btnSave.Click += new EventHandler(this.btnSave_Click);

        //
        // MainForm
        //
        this.AutoScaleDimensions = new SizeF(7F, 17F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(1210, 510);
        this.Controls.Add(this.btnSave);
        this.Controls.Add(this.grpRegionScreenshot);
        this.Controls.Add(this.grpScreenshot);
        this.Controls.Add(this.grpHotkeys);
        this.Controls.Add(this.grpActions);
        this.Controls.Add(this.cmbLanguage);
        this.Controls.Add(this.lblLanguage);
        this.Controls.Add(this.lblTitle);
        this.FormBorderStyle = FormBorderStyle.Sizable;
        this.MaximizeBox = true;
        this.MinimumSize = new Size(1000, 500);
        this.Name = "MainForm";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Text = "星环 Orbit · 桌面工具";
        ((System.ComponentModel.ISupportInitialize)(this.numCornerRadius)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.numMemoryInterval)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.numMinimizeDelay)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.numClickInterval)).EndInit();
        this.grpActions.ResumeLayout(false);
        this.grpActions.PerformLayout();
        this.grpHotkeys.ResumeLayout(false);
        this.grpHotkeys.PerformLayout();
        this.grpScreenshot.ResumeLayout(false);
        this.grpScreenshot.PerformLayout();
        this.grpRegionScreenshot.ResumeLayout(false);
        this.grpRegionScreenshot.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion

    private Label lblTitle;
    private Label lblLanguage;
    private ComboBox cmbLanguage;
    private GroupBox grpActions;
    private CheckBox chkAutoStart;
    private CheckBox chkOnlyDesktopTrigger;
    private CheckBox chkRightClickMenu;
    private CheckBox chkAutoMinimize;
    private Label lblMinimizeDelay;
    private NumericUpDown numMinimizeDelay;
    private Label lblProcessNames;
    private TextBox txtProcessNames;
    private CheckBox chkMemoryOptimization;
    private Label lblMemoryInterval;
    private NumericUpDown numMemoryInterval;
    private CheckBox chkRoundedCorner;
    private Label lblCornerRadius;
    private NumericUpDown numCornerRadius;
    private GroupBox grpHotkeys;
    private CheckBox chkDesktopSwitch;
    private CheckBox chkAutoClick;
    private Label lblAutoClickKey;
    private ComboBox cmbAutoClickKey;
    private Label lblClickInterval;
    private NumericUpDown numClickInterval;
    private CheckBox chkWindowTopMost;
    private GroupBox grpScreenshot;
    private CheckBox chkScreenshotHotkey;
    private Label lblScreenshotKeys;
    private CheckBox chkSsCtrl;
    private CheckBox chkSsAlt;
    private CheckBox chkSsShift;
    private CheckBox chkSsTab;
    private CheckBox chkSsWin;
    private TextBox txtSsKeys;
    private Label lblScreenshotMouse;
    private CheckBox chkSsMouseLeft;
    private CheckBox chkSsMouseMiddle;
    private CheckBox chkSsMouseRight;
    private CheckBox chkSsMouseX1;
    private CheckBox chkSsMouseX2;
    private GroupBox grpRegionScreenshot;
    private CheckBox chkRegionScreenshot;
    private Label lblRegionKeys;
    private CheckBox chkRsCtrl;
    private CheckBox chkRsAlt;
    private CheckBox chkRsShift;
    private CheckBox chkRsTab;
    private CheckBox chkRsWin;
    private TextBox txtRsKeys;
    private Label lblRegionMouse;
    private CheckBox chkRsMouseLeft;
    private CheckBox chkRsMouseMiddle;
    private CheckBox chkRsMouseRight;
    private CheckBox chkRsMouseX1;
    private CheckBox chkRsMouseX2;
    private Button btnSave;
}
