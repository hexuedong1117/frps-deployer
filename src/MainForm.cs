using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FrpsDeployer
{
    public class MainForm : Form
    {
        private AppSettings _settings;
        private ServerProfile _current;
        private RemoteInfo _remote;
        private DeployOptions _options;
        private DeploymentResult _lastResult;
        private int _step;
        private bool _busy;
        private bool _logExpanded;

        private ListBox _serverList;
        private Label _lblServerCount;
        private Label _lblHeaderTitle;
        private Label _lblHeaderSub;
        private Label _lblTopStatus;
        private StepBar _stepBar;

        private Panel _pageHost;
        private Panel _page1;
        private Panel _page2;
        private Panel _page3;

        private TextBox _txtName;
        private TextBox _txtHost;
        private TextBox _txtPort;
        private TextBox _txtUser;
        private DarkCombo _cboAuth;
        private TextBox _txtPassword;
        private TextBox _txtKeyPath;
        private TextBox _txtKeyPass;
        private Panel _authFields;
        private Panel _pnlPassword;
        private Panel _pnlKey;
        private Label _lblConnStatus;
        private Label _lblFingerprint;
        private DarkButton _btnTest;
        private DarkButton _btnSaveProfile;

        private TextBox _txtVersion;
        private DarkCombo _cboSource;
        private TextBox _txtCustomUrl;
        private TextBox _txtBindPort;
        private TextBox _txtDashPort;
        private TextBox _txtDashUser;
        private TextBox _txtDashPass;
        private TextBox _txtToken;
        private CheckBox _chkShowSecrets;
        private Label _lblDetectedOs;
        private Label _lblDetectedArch;
        private Label _lblDetectedSystemd;
        private Label _lblDetectedFrps;
        private Label _lblConfigState;

        private Label _lblReview;
        private Label _lblDeployState;
        private Label _lblWarning;
        private RoundedProgress _progress;
        private DarkButton _btnDeploy;
        private DarkButton _btnCopyTunnel;

        private DarkButton _btnBack;
        private DarkButton _btnNext;
        private Label _lblFooter;

        private RoundedPanel _logCard;
        private TextBox _txtLog;
        private DarkButton _btnLogToggle;
        private TableLayoutPanel _contentLayout;
        private bool _closing;

        public MainForm()
        {
            InitializeMain();
        }

        private void InitializeMain()
        {
            _settings = Storage.Load();
            _options = new DeployOptions();
            _step = 0;
            _logExpanded = false;

            Text = "FRPS 部署器";
            StartPosition = FormStartPosition.CenterScreen;
            Rectangle working = Screen.PrimaryScreen.WorkingArea;
            int initialWidth = Math.Min(1500, Math.Max(1000, working.Width - 80));
            int initialHeight = Math.Min(1000, Math.Max(700, working.Height - 80));
            ClientSize = new Size(initialWidth, initialHeight);
            MinimumSize = new Size(Math.Min(1000, initialWidth), Math.Min(680, initialHeight));
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Font(9.2f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();
            LoadSettingsIntoUi();
            FormClosing += MainForm_FormClosing;
            Shown += MainForm_Shown;
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            try { DarkTitleBar.Apply(this); } catch { }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _closing = true;
            SaveCurrentProfileFromForm(false);
            Storage.Save(_settings);
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 2;
            root.RowCount = 1;
            root.BackColor = Theme.Bg;
            root.Padding = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 274));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);

            root.Controls.Add(BuildSidebar(), 0, 0);

            _contentLayout = new TableLayoutPanel();
            _contentLayout.Dock = DockStyle.Fill;
            _contentLayout.ColumnCount = 1;
            _contentLayout.RowCount = 5;
            _contentLayout.BackColor = Theme.Bg;
            _contentLayout.Padding = new Padding(26, 0, 26, 0);
            _contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            _contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            _contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            _contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            root.Controls.Add(_contentLayout, 1, 0);

            _contentLayout.Controls.Add(BuildHeader(), 0, 0);
            _stepBar = new StepBar();
            _stepBar.Dock = DockStyle.Fill;
            _stepBar.Margin = new Padding(0, 0, 0, 0);
            _contentLayout.Controls.Add(_stepBar, 0, 1);

            _pageHost = new Panel();
            _pageHost.Dock = DockStyle.Fill;
            _pageHost.BackColor = Theme.Bg;
            _pageHost.Padding = new Padding(0, 0, 0, 8);
            _contentLayout.Controls.Add(_pageHost, 0, 2);

            _page1 = BuildPage1();
            _page2 = BuildPage2();
            _page3 = BuildPage3();
            _page1.Dock = DockStyle.Fill;
            _page2.Dock = DockStyle.Fill;
            _page3.Dock = DockStyle.Fill;
            _pageHost.Controls.Add(_page3);
            _pageHost.Controls.Add(_page2);
            _pageHost.Controls.Add(_page1);

            _logCard = BuildLogCard();
            _logCard.Dock = DockStyle.Fill;
            _logCard.Margin = new Padding(0, 0, 0, 6);
            _contentLayout.Controls.Add(_logCard, 0, 3);

            _contentLayout.Controls.Add(BuildFooter(), 0, 4);

            ShowPage(0);
            UpdateNavigation();
        }

        private Control BuildSidebar()
        {
            Panel side = new Panel();
            side.Dock = DockStyle.Fill;
            side.BackColor = Theme.Sidebar;
            side.Padding = new Padding(18, 22, 18, 16);

            Panel logoRow = new Panel();
            logoRow.Dock = DockStyle.Top;
            logoRow.Height = 60;
            side.Controls.Add(logoRow);

            RoundedPanel logo = new RoundedPanel();
            logo.CornerRadius = 9;
            logo.FillColor = Theme.Accent;
            logo.BorderColor = Theme.Accent;
            logo.Size = new Size(36, 36);
            logo.Location = new Point(0, 2);
            logoRow.Controls.Add(logo);
            Label logoText = new Label();
            logoText.Text = "F";
            logoText.Dock = DockStyle.Fill;
            logoText.TextAlign = ContentAlignment.MiddleCenter;
            logoText.ForeColor = Color.FromArgb(7, 30, 25);
            logoText.Font = Theme.FontBold(16f);
            logo.Controls.Add(logoText);

            Label title = new Label();
            title.Text = "FRPS 部署器";
            title.AutoSize = false;
            title.Location = new Point(48, 1);
            title.Size = new Size(190, 24);
            title.ForeColor = Theme.Text;
            title.Font = Theme.FontBold(12f);
            logoRow.Controls.Add(title);

            Label sub = new Label();
            sub.Text = "Linux 服务端一键配置";
            sub.AutoSize = false;
            sub.Location = new Point(49, 26);
            sub.Size = new Size(190, 20);
            sub.ForeColor = Theme.Muted;
            sub.Font = Theme.Font(8.5f);
            logoRow.Controls.Add(sub);

            Panel sep = new Panel();
            sep.Dock = DockStyle.Top;
            sep.Height = 1;
            sep.BackColor = Theme.BorderSoft;
            sep.Margin = new Padding(0, 12, 0, 0);
            side.Controls.Add(sep);
            sep.BringToFront();

            Panel listHeader = new Panel();
            listHeader.Dock = DockStyle.Top;
            listHeader.Height = 42;
            side.Controls.Add(listHeader);
            listHeader.BringToFront();

            Label lblServers = new Label();
            lblServers.Text = "服务器";
            lblServers.AutoSize = true;
            lblServers.Location = new Point(0, 16);
            lblServers.ForeColor = Theme.Muted;
            lblServers.Font = Theme.FontBold(8.8f);
            listHeader.Controls.Add(lblServers);

            _lblServerCount = new Label();
            _lblServerCount.Text = "0";
            _lblServerCount.AutoSize = false;
            _lblServerCount.TextAlign = ContentAlignment.MiddleRight;
            _lblServerCount.Location = new Point(180, 14);
            _lblServerCount.Size = new Size(56, 20);
            _lblServerCount.ForeColor = Theme.Faint;
            _lblServerCount.Font = Theme.Font(8.5f);
            listHeader.Controls.Add(_lblServerCount);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 144;
            bottom.BackColor = Theme.Sidebar;
            side.Controls.Add(bottom);

            DarkButton add = new DarkButton();
            add.Text = "+  新增服务器";
            add.Primary = true;
            add.Dock = DockStyle.Top;
            add.Height = 36;
            add.Click += delegate { AddServer(); };
            bottom.Controls.Add(add);

            DarkButton del = new DarkButton();
            del.Text = "删除当前服务器";
            del.Quiet = true;
            del.Dock = DockStyle.Top;
            del.Height = 32;
            del.Margin = new Padding(0, 6, 0, 0);
            del.Click += delegate { DeleteServer(); };
            bottom.Controls.Add(del);
            del.BringToFront();

            Label secure = new Label();
            secure.Text = "DPAPI 加密保存\r\n仅当前 Windows 用户可用";
            secure.AutoSize = false;
            secure.Dock = DockStyle.Bottom;
            secure.Height = 56;
            secure.BackColor = Theme.Sidebar;
            secure.ForeColor = Theme.Faint;
            secure.Font = Theme.Font(7.8f);
            bottom.Controls.Add(secure);

            _serverList = new ListBox();
            _serverList.Dock = DockStyle.Fill;
            _serverList.BorderStyle = BorderStyle.None;
            _serverList.BackColor = Theme.Sidebar;
            _serverList.ForeColor = Theme.Text;
            _serverList.Font = Theme.Font(9.2f);
            _serverList.ItemHeight = 58;
            _serverList.DrawMode = DrawMode.OwnerDrawFixed;
            _serverList.IntegralHeight = false;
            _serverList.SelectedIndexChanged += ServerList_SelectedIndexChanged;
            _serverList.DrawItem += ServerList_DrawItem;
            side.Controls.Add(_serverList);
            _serverList.BringToFront();

            Label version = new Label();
            version.Text = "v1.0.0  ·  systemd";
            version.Dock = DockStyle.Bottom;
            version.Height = 24;
            version.ForeColor = Theme.Faint;
            version.Font = Theme.Font(7.8f);
            side.Controls.Add(version);

            return side;
        }

        private Control BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Theme.Bg;

            _lblHeaderTitle = new Label();
            _lblHeaderTitle.Text = "部署 frps";
            _lblHeaderTitle.AutoSize = false;
            _lblHeaderTitle.Location = new Point(0, 14);
            _lblHeaderTitle.Size = new Size(500, 40);
            _lblHeaderTitle.ForeColor = Theme.Text;
            _lblHeaderTitle.Font = Theme.FontBold(18f);
            header.Controls.Add(_lblHeaderTitle);

            _lblHeaderSub = new Label();
            _lblHeaderSub.Text = "通过 SSH 在 Linux 服务器上安装并托管 frp 服务端";
            _lblHeaderSub.AutoSize = false;
            _lblHeaderSub.Location = new Point(1, 55);
            _lblHeaderSub.Size = new Size(620, 22);
            _lblHeaderSub.ForeColor = Theme.Muted;
            _lblHeaderSub.Font = Theme.Font(8.8f);
            header.Controls.Add(_lblHeaderSub);

            _lblTopStatus = new Label();
            _lblTopStatus.Text = "SSH 未连接";
            _lblTopStatus.AutoSize = false;
            _lblTopStatus.Size = new Size(132, 28);
            _lblTopStatus.Location = new Point(0, 28);
            _lblTopStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblTopStatus.TextAlign = ContentAlignment.MiddleCenter;
            _lblTopStatus.BackColor = Theme.CardAlt;
            _lblTopStatus.ForeColor = Theme.Muted;
            _lblTopStatus.Font = Theme.FontBold(8.4f);
            header.Controls.Add(_lblTopStatus);
            header.Resize += delegate
            {
                _lblTopStatus.Left = header.ClientSize.Width - _lblTopStatus.Width;
            };

            return header;
        }

        private Panel BuildPage1()
        {
            Panel page = new Panel();
            page.BackColor = Theme.Bg;
            page.AutoScroll = true;

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 1;
            grid.BackColor = Theme.Bg;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            page.Controls.Add(grid);

            RoundedPanel left = new RoundedPanel();
            left.Dock = DockStyle.Fill;
            left.Padding = new Padding(20, 14, 20, 14);
            left.Margin = new Padding(0, 0, 10, 0);
            grid.Controls.Add(left, 0, 0);

            TableLayoutPanel form = new TableLayoutPanel();
            form.Dock = DockStyle.Fill;
            form.ColumnCount = 1;
            form.BackColor = Theme.Card;
            form.AutoScroll = true;
            left.Controls.Add(form);

            form.RowCount = 8;
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            form.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label section = new Label();
            section.Text = "SSH 连接";
            section.Dock = DockStyle.Fill;
            section.ForeColor = Theme.Text;
            section.Font = Theme.FontBold(10.3f);
            form.Controls.Add(section, 0, 0);

            _txtName = MakeText();
            form.Controls.Add(Field("配置名称", _txtName, 58), 0, 1);

            _txtHost = MakeText();
            form.Controls.Add(Field("服务器地址（公网 IP 或域名）", _txtHost, 58), 0, 2);

            TableLayoutPanel portUser = new TableLayoutPanel();
            portUser.Dock = DockStyle.Fill;
            portUser.ColumnCount = 2;
            portUser.RowCount = 1;
            portUser.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            portUser.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            _txtPort = MakeText();
            _txtUser = MakeText();
            portUser.Controls.Add(Field("SSH 端口", _txtPort, 58), 0, 0);
            portUser.Controls.Add(Field("用户名", _txtUser, 58), 1, 0);
            form.Controls.Add(portUser, 0, 3);

            _cboAuth = new DarkCombo();
            _cboAuth.Items.Add("密码");
            _cboAuth.Items.Add("私钥");
            _cboAuth.SelectedIndex = 0;
            _cboAuth.SelectedIndexChanged += delegate { UpdateAuthFields(); };
            form.Controls.Add(Field("认证方式", _cboAuth, 58), 0, 4);

            _authFields = new Panel();
            _authFields.Dock = DockStyle.Fill;
            _authFields.BackColor = Theme.Card;
            form.Controls.Add(_authFields, 0, 5);

            _pnlPassword = new Panel();
            _pnlPassword.Dock = DockStyle.Fill;
            _pnlPassword.BackColor = Theme.Card;
            _txtPassword = MakeText(true);
            _pnlPassword.Controls.Add(Field("SSH 密码", _txtPassword, 64));
            _authFields.Controls.Add(_pnlPassword);

            _pnlKey = new Panel();
            _pnlKey.Dock = DockStyle.Fill;
            _pnlKey.BackColor = Theme.Card;
            _pnlKey.Visible = false;
            _txtKeyPath = MakeText();
            _txtKeyPass = MakeText(true);
            Panel keyPath = Field("私钥文件", _txtKeyPath, 60);
            keyPath.Dock = DockStyle.None;
            keyPath.Location = new Point(0, 0);
            keyPath.Width = _pnlKey.Width;
            keyPath.Height = 60;
            keyPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            DarkButton browse = new DarkButton();
            browse.Text = "浏览";
            browse.Quiet = true;
            browse.Size = new Size(54, 30);
            browse.Location = new Point(keyPath.Width - 58, 23);
            browse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            browse.Click += delegate { BrowseKey(); };
            keyPath.Controls.Add(browse);
            browse.BringToFront();
            _txtKeyPath.Width = keyPath.Width - 62;
            keyPath.Resize += delegate { _txtKeyPath.Width = Math.Max(80, keyPath.ClientSize.Width - 62); browse.Left = keyPath.ClientSize.Width - 58; };
            _pnlKey.Controls.Add(keyPath);
            Panel keyPass = Field("私钥口令（没有则留空）", _txtKeyPass, 60);
            keyPass.Dock = DockStyle.None;
            keyPass.Location = new Point(0, 60);
            keyPass.Width = _pnlKey.Width;
            keyPass.Height = 60;
            keyPass.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _pnlKey.Controls.Add(keyPass);
            _authFields.Controls.Add(_pnlKey);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            actions.BackColor = Theme.Card;
            actions.Padding = new Padding(0, 6, 0, 0);
            _btnTest = new DarkButton();
            _btnTest.Text = "测试连接";
            _btnTest.Primary = true;
            _btnTest.Width = 116;
            _btnTest.Click += BtnTest_Click;
            actions.Controls.Add(_btnTest);
            _btnSaveProfile = new DarkButton();
            _btnSaveProfile.Text = "保存连接信息";
            _btnSaveProfile.Quiet = true;
            _btnSaveProfile.Width = 150;
            _btnSaveProfile.Click += delegate { SaveCurrentProfileFromForm(true); AppendLog("连接信息已保存。"); };
            actions.Controls.Add(_btnSaveProfile);
            form.Controls.Add(actions, 0, 6);

            _lblConnStatus = new Label();
            _lblConnStatus.Text = "填写连接信息后点击“测试连接”。";
            _lblConnStatus.Dock = DockStyle.Fill;
            _lblConnStatus.ForeColor = Theme.Muted;
            _lblConnStatus.Font = Theme.Font(8.7f);
            _lblConnStatus.Padding = new Padding(0, 4, 0, 0);
            form.Controls.Add(_lblConnStatus, 0, 7);

            RoundedPanel right = new RoundedPanel();
            right.Dock = DockStyle.Fill;
            right.Padding = new Padding(20, 16, 20, 16);
            right.Margin = new Padding(10, 0, 0, 0);
            grid.Controls.Add(right, 1, 0);

            TableLayoutPanel info = new TableLayoutPanel();
            info.Dock = DockStyle.Fill;
            info.ColumnCount = 1;
            info.RowCount = 8;
            info.BackColor = Theme.Card;
            right.Controls.Add(info);
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            info.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

            Label infoTitle = new Label();
            infoTitle.Text = "连接须知";
            infoTitle.Dock = DockStyle.Fill;
            infoTitle.ForeColor = Theme.Text;
            infoTitle.Font = Theme.FontBold(10.3f);
            info.Controls.Add(infoTitle, 0, 0);

            Label note = new Label();
            note.Text = "当前版本要求 root 账号和 systemd。\r\n部署会安装 frps 二进制、/etc/frp/frps.toml\r\n和 frps.service，并备份旧文件。";
            note.Dock = DockStyle.Fill;
            note.ForeColor = Theme.Muted;
            note.Font = Theme.Font(8.7f);
            info.Controls.Add(note, 0, 1);

            Label fpTitle = new Label();
            fpTitle.Text = "SSH 主机密钥指纹";
            fpTitle.Dock = DockStyle.Fill;
            fpTitle.ForeColor = Theme.Faint;
            fpTitle.Font = Theme.FontBold(8.2f);
            info.Controls.Add(fpTitle, 0, 2);

            _lblFingerprint = new Label();
            _lblFingerprint.Text = "连接后显示，请与服务器核对";
            _lblFingerprint.Dock = DockStyle.Fill;
            _lblFingerprint.ForeColor = Theme.Muted;
            _lblFingerprint.Font = new Font("Consolas", 8f);
            info.Controls.Add(_lblFingerprint, 0, 3);

            Label dTitle = new Label();
            dTitle.Text = "支持的系统";
            dTitle.Dock = DockStyle.Fill;
            dTitle.ForeColor = Theme.Faint;
            dTitle.Font = Theme.FontBold(8.2f);
            info.Controls.Add(dTitle, 0, 4);

            Label supported = new Label();
            supported.Text = "Ubuntu · Debian · CentOS · Rocky\r\nAlibaba Cloud Linux · RHEL / Alma\r\nCPU：amd64 / arm64 / arm / 386";
            supported.Dock = DockStyle.Fill;
            supported.ForeColor = Theme.Muted;
            supported.Font = Theme.Font(8.5f);
            info.Controls.Add(supported, 0, 5);

            Label hint = new Label();
            hint.Text = "提示：云服务器还需要在安全组放行 frps 绑定端口。\r\n本工具不会自动修改安全组，也不会改动现有防火墙规则。";
            hint.Dock = DockStyle.Fill;
            hint.ForeColor = Theme.Faint;
            hint.Font = Theme.Font(8.2f);
            info.Controls.Add(hint, 0, 6);

            return page;
        }

        private Panel BuildPage2()
        {
            Panel page = new Panel();
            page.BackColor = Theme.Bg;
            page.AutoScroll = true;

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 1;
            grid.BackColor = Theme.Bg;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            page.Controls.Add(grid);

            RoundedPanel left = new RoundedPanel();
            left.Dock = DockStyle.Fill;
            left.Padding = new Padding(20, 14, 20, 14);
            left.Margin = new Padding(0, 0, 10, 0);
            grid.Controls.Add(left, 0, 0);

            TableLayoutPanel form = new TableLayoutPanel();
            form.Dock = DockStyle.Fill;
            form.ColumnCount = 1;
            form.BackColor = Theme.Card;
            form.AutoScroll = true;
            left.Controls.Add(form);
            form.RowCount = 11;
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            Label section = new Label();
            section.Text = "服务配置";
            section.Dock = DockStyle.Fill;
            section.ForeColor = Theme.Text;
            section.Font = Theme.FontBold(10.3f);
            form.Controls.Add(section, 0, 0);

            _txtVersion = MakeText();
            form.Controls.Add(Field("frp 版本（建议与客户端一致）", _txtVersion, 52), 0, 1);

            _cboSource = new DarkCombo();
            _cboSource.Items.Add("GitHub 官方");
            _cboSource.Items.Add("国内镜像 ghfast.top");
            _cboSource.Items.Add("自定义 URL");
            _cboSource.SelectedIndex = 0;
            _cboSource.SelectedIndexChanged += delegate { UpdateSourceState(); };
            form.Controls.Add(Field("下载源", _cboSource, 52), 0, 2);

            _txtCustomUrl = MakeText();
            _txtCustomUrl.Enabled = false;
            form.Controls.Add(Field("自定义下载 URL（支持 {version} / {arch}）", _txtCustomUrl, 52), 0, 3);

            TableLayoutPanel ports = new TableLayoutPanel();
            ports.Dock = DockStyle.Fill;
            ports.ColumnCount = 2;
            ports.RowCount = 1;
            ports.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            ports.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _txtBindPort = MakeText();
            _txtDashPort = MakeText();
            ports.Controls.Add(Field("frps 绑定端口", _txtBindPort, 52), 0, 0);
            ports.Controls.Add(Field("面板端口（仅本机）", _txtDashPort, 52), 1, 0);
            form.Controls.Add(ports, 0, 4);

            TableLayoutPanel dash = new TableLayoutPanel();
            dash.Dock = DockStyle.Fill;
            dash.ColumnCount = 2;
            dash.RowCount = 1;
            dash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            dash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            _txtDashUser = MakeText();
            _txtDashPass = MakeText(true);
            dash.Controls.Add(Field("面板用户名", _txtDashUser, 52), 0, 0);
            dash.Controls.Add(Field("面板密码", _txtDashPass, 52), 1, 0);
            form.Controls.Add(dash, 0, 5);

            _txtToken = MakeText(true);
            form.Controls.Add(Field("连接 Token（至少 16 位）", _txtToken, 52), 0, 6);

            Panel path = Field("安装路径", MakeReadOnlyText("/usr/local/bin/frps"), 52);
            form.Controls.Add(path, 0, 7);

            _chkShowSecrets = new CheckBox();
            _chkShowSecrets.Text = "显示 Token 和面板密码";
            _chkShowSecrets.AutoSize = true;
            _chkShowSecrets.MinimumSize = new Size(220, 28);
            _chkShowSecrets.ForeColor = Theme.Muted;
            _chkShowSecrets.BackColor = Theme.Card;
            _chkShowSecrets.FlatStyle = FlatStyle.Flat;
            _chkShowSecrets.Font = Theme.Font(8.6f);
            _chkShowSecrets.CheckedChanged += delegate
            {
                _txtToken.UseSystemPasswordChar = !_chkShowSecrets.Checked;
                _txtDashPass.UseSystemPasswordChar = !_chkShowSecrets.Checked;
            };
            form.Controls.Add(_chkShowSecrets, 0, 8);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            actions.BackColor = Theme.Card;
            actions.Padding = new Padding(0, 4, 0, 0);
            DarkButton regen = new DarkButton();
            regen.Text = "重新生成 Token";
            regen.Quiet = true;
            regen.Width = 170;
            regen.Click += delegate { _txtToken.Text = DeployOptions.RandomText(32); };
            actions.Controls.Add(regen);
            DarkButton randomPass = new DarkButton();
            randomPass.Text = "随机面板密码";
            randomPass.Quiet = true;
            randomPass.Width = 132;
            randomPass.Click += delegate { _txtDashPass.Text = DeployOptions.RandomText(14); };
            actions.Controls.Add(randomPass);
            form.Controls.Add(actions, 0, 9);

            RoundedPanel right = new RoundedPanel();
            right.Dock = DockStyle.Fill;
            right.Padding = new Padding(20, 16, 20, 16);
            right.Margin = new Padding(10, 0, 0, 0);
            grid.Controls.Add(right, 1, 0);

            TableLayoutPanel info = new TableLayoutPanel();
            info.Dock = DockStyle.Fill;
            info.ColumnCount = 1;
            info.RowCount = 9;
            info.BackColor = Theme.Card;
            right.Controls.Add(info);
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            info.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            Label t = new Label();
            t.Text = "环境检测";
            t.Dock = DockStyle.Fill;
            t.ForeColor = Theme.Text;
            t.Font = Theme.FontBold(10.3f);
            info.Controls.Add(t, 0, 0);

            _lblDetectedOs = InfoLine("发行版", "尚未检测");
            info.Controls.Add(_lblDetectedOs, 0, 1);
            _lblDetectedArch = InfoLine("CPU 架构", "尚未检测");
            info.Controls.Add(_lblDetectedArch, 0, 2);
            _lblDetectedSystemd = InfoLine("systemd", "尚未检测");
            info.Controls.Add(_lblDetectedSystemd, 0, 3);
            _lblDetectedFrps = InfoLine("已有 frps", "尚未检测");
            info.Controls.Add(_lblDetectedFrps, 0, 4);

            Label firewallTitle = new Label();
            firewallTitle.Text = "部署前检查";
            firewallTitle.Dock = DockStyle.Fill;
            firewallTitle.ForeColor = Theme.Faint;
            firewallTitle.Font = Theme.FontBold(8.2f);
            info.Controls.Add(firewallTitle, 0, 5);

            Label firewall = new Label();
            firewall.Text = "• 云安全组放行绑定端口（如 7000）\r\n• 主机防火墙允许该端口\r\n• 配置会备份到 /var/backups/frps-deploy-*";
            firewall.Dock = DockStyle.Fill;
            firewall.ForeColor = Theme.Muted;
            firewall.Font = Theme.Font(8.5f);
            info.Controls.Add(firewall, 0, 6);

            _lblConfigState = new Label();
            _lblConfigState.Text = "";
            _lblConfigState.Dock = DockStyle.Fill;
            _lblConfigState.ForeColor = Theme.Muted;
            _lblConfigState.Font = Theme.Font(8.4f);
            info.Controls.Add(_lblConfigState, 0, 7);

            return page;
        }

        private Panel BuildPage3()
        {
            Panel page = new Panel();
            page.BackColor = Theme.Bg;

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 1;
            grid.BackColor = Theme.Bg;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            page.Controls.Add(grid);

            RoundedPanel left = new RoundedPanel();
            left.Dock = DockStyle.Fill;
            left.Padding = new Padding(22, 16, 22, 16);
            left.Margin = new Padding(0, 0, 10, 0);
            grid.Controls.Add(left, 0, 0);

            TableLayoutPanel info = new TableLayoutPanel();
            info.Dock = DockStyle.Fill;
            info.ColumnCount = 1;
            info.RowCount = 3;
            info.BackColor = Theme.Card;
            left.Controls.Add(info);
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            info.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

            Label title = new Label();
            title.Text = "部署确认";
            title.Dock = DockStyle.Fill;
            title.ForeColor = Theme.Text;
            title.Font = Theme.FontBold(10.8f);
            info.Controls.Add(title, 0, 0);

            _lblReview = new Label();
            _lblReview.Dock = DockStyle.Fill;
            _lblReview.ForeColor = Theme.Text;
            _lblReview.Font = Theme.Font(9.2f);
            _lblReview.Padding = new Padding(0, 4, 0, 4);
            _lblReview.Text = "";
            info.Controls.Add(_lblReview, 0, 1);

            Label backup = new Label();
            backup.Text = "安装器会先备份旧二进制、配置和 service 文件；失败时自动回滚。";
            backup.Dock = DockStyle.Fill;
            backup.ForeColor = Theme.Faint;
            backup.Font = Theme.Font(8.2f);
            info.Controls.Add(backup, 0, 2);

            RoundedPanel right = new RoundedPanel();
            right.Dock = DockStyle.Fill;
            right.Padding = new Padding(22, 16, 22, 16);
            right.Margin = new Padding(10, 0, 0, 0);
            grid.Controls.Add(right, 1, 0);

            TableLayoutPanel action = new TableLayoutPanel();
            action.Dock = DockStyle.Fill;
            action.ColumnCount = 1;
            action.RowCount = 7;
            action.BackColor = Theme.Card;
            right.Controls.Add(action);
            action.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            action.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            action.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            action.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            action.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            action.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            action.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            Label at = new Label();
            at.Text = "执行";
            at.Dock = DockStyle.Fill;
            at.ForeColor = Theme.Text;
            at.Font = Theme.FontBold(10.8f);
            action.Controls.Add(at, 0, 0);

            _lblWarning = new Label();
            _lblWarning.Text = "将安装/替换远程 frps 服务。\r\n会备份旧文件，失败自动回滚。";
            _lblWarning.Dock = DockStyle.Fill;
            _lblWarning.ForeColor = Theme.Warning;
            _lblWarning.Font = Theme.Font(8.8f);
            action.Controls.Add(_lblWarning, 0, 1);

            Label progressLabel = new Label();
            progressLabel.Text = "部署进度";
            progressLabel.Dock = DockStyle.Fill;
            progressLabel.ForeColor = Theme.Faint;
            progressLabel.Font = Theme.Font(8.2f);
            action.Controls.Add(progressLabel, 0, 2);

            _progress = new RoundedProgress();
            _progress.Dock = DockStyle.Fill;
            _progress.Margin = new Padding(0, 8, 0, 8);
            action.Controls.Add(_progress, 0, 3);

            _btnDeploy = new DarkButton();
            _btnDeploy.Text = "开始部署";
            _btnDeploy.Primary = true;
            _btnDeploy.Dock = DockStyle.Fill;
            _btnDeploy.Height = 44;
            _btnDeploy.Click += BtnDeploy_Click;
            action.Controls.Add(_btnDeploy, 0, 4);

            _lblDeployState = new Label();
            _lblDeployState.Text = "等待部署";
            _lblDeployState.Dock = DockStyle.Fill;
            _lblDeployState.ForeColor = Theme.Muted;
            _lblDeployState.Font = Theme.Font(8.8f);
            _lblDeployState.Padding = new Padding(0, 8, 0, 0);
            action.Controls.Add(_lblDeployState, 0, 5);

            _btnCopyTunnel = new DarkButton();
            _btnCopyTunnel.Text = "复制面板 SSH 隧道命令";
            _btnCopyTunnel.Quiet = true;
            _btnCopyTunnel.Dock = DockStyle.Fill;
            _btnCopyTunnel.Visible = false;
            _btnCopyTunnel.Click += delegate
            {
                if (_lastResult != null && !string.IsNullOrEmpty(_lastResult.DashboardCommand))
                {
                    try { Clipboard.SetText(_lastResult.DashboardCommand); AppendLog("已复制面板 SSH 隧道命令。"); }
                    catch { }
                }
            };
            action.Controls.Add(_btnCopyTunnel, 0, 6);

            return page;
        }

        private RoundedPanel BuildLogCard()
        {
            RoundedPanel card = new RoundedPanel();
            card.CornerRadius = 10;
            card.FillColor = Theme.Card;
            card.Padding = new Padding(12, 0, 12, 0);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.BackColor = Theme.Card;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            card.Controls.Add(layout);

            Panel head = new Panel();
            head.Dock = DockStyle.Fill;
            head.BackColor = Theme.Card;
            layout.Controls.Add(head, 0, 0);

            Label title = new Label();
            title.Text = "运行日志";
            title.AutoSize = true;
            title.Location = new Point(2, 10);
            title.ForeColor = Theme.Muted;
            title.Font = Theme.FontBold(8.8f);
            head.Controls.Add(title);

            DarkButton copy = new DarkButton();
            copy.Text = "复制";
            copy.Quiet = true;
            copy.Size = new Size(64, 26);
            copy.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            copy.Click += delegate { try { if (_txtLog.TextLength > 0) Clipboard.SetText(_txtLog.Text); } catch { } };
            head.Controls.Add(copy);

            DarkButton clear = new DarkButton();
            clear.Text = "清空";
            clear.Quiet = true;
            clear.Size = new Size(64, 26);
            clear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            clear.Click += delegate { _txtLog.Clear(); };
            head.Controls.Add(clear);

            _btnLogToggle = new DarkButton();
            _btnLogToggle.Text = "展开";
            _btnLogToggle.Quiet = true;
            _btnLogToggle.Size = new Size(58, 26);
            _btnLogToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnLogToggle.Click += delegate { ToggleLog(); };
            head.Controls.Add(_btnLogToggle);

            head.Resize += delegate
            {
                copy.Left = head.ClientSize.Width - copy.Width;
                clear.Left = copy.Left - clear.Width - 4;
                _btnLogToggle.Left = clear.Left - _btnLogToggle.Width - 4;
            };

            _txtLog = new TextBox();
            _txtLog.Dock = DockStyle.Fill;
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.BorderStyle = BorderStyle.None;
            _txtLog.BackColor = Theme.Input;
            _txtLog.ForeColor = Theme.Text;
            _txtLog.Font = new Font("Consolas", 8.5f);
            _txtLog.WordWrap = true;
            _txtLog.Visible = false;
            layout.Controls.Add(_txtLog, 0, 1);

            return card;
        }

        private Control BuildFooter()
        {
            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Theme.Bg;

            _lblFooter = new Label();
            _lblFooter.Text = "选择或新增一个服务器开始";
            _lblFooter.AutoSize = false;
            _lblFooter.Location = new Point(0, 23);
            _lblFooter.Size = new Size(420, 22);
            _lblFooter.ForeColor = Theme.Faint;
            _lblFooter.Font = Theme.Font(8.4f);
            footer.Controls.Add(_lblFooter);

            _btnNext = new DarkButton();
            _btnNext.Text = "下一步";
            _btnNext.Primary = true;
            _btnNext.Size = new Size(150, 38);
            _btnNext.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnNext.Click += delegate { NextStep(); };
            footer.Controls.Add(_btnNext);

            _btnBack = new DarkButton();
            _btnBack.Text = "上一步";
            _btnBack.Quiet = true;
            _btnBack.Size = new Size(100, 38);
            _btnBack.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnBack.Click += delegate { PreviousStep(); };
            footer.Controls.Add(_btnBack);

            footer.Resize += delegate
            {
                _btnNext.Left = footer.ClientSize.Width - _btnNext.Width;
                _btnNext.Top = 12;
                _btnBack.Left = _btnNext.Left - _btnBack.Width - 8;
                _btnBack.Top = 12;
            };

            return footer;
        }

        private void LoadSettingsIntoUi()
        {
            if (_settings.Servers.Count == 0)
            {
                ServerProfile p = new ServerProfile();
                p.Name = "我的服务器";
                _settings.Servers.Add(p);
                _settings.SelectedServerId = p.Id;
            }
            _serverList.Items.Clear();
            foreach (ServerProfile p in _settings.Servers) _serverList.Items.Add(p);
            _lblServerCount.Text = _settings.Servers.Count.ToString(CultureInfo.InvariantCulture);
            int idx = 0;
            for (int i = 0; i < _settings.Servers.Count; i++)
            {
                if (_settings.Servers[i].Id == _settings.SelectedServerId) { idx = i; break; }
            }
            _serverList.SelectedIndex = idx;
        }

        private void ServerList_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _serverList.Items.Count) return;
            ServerProfile p = _serverList.Items[e.Index] as ServerProfile;
            if (p == null) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color back = selected ? Theme.CardAlt : Theme.Sidebar;
            using (SolidBrush b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
            if (selected)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                {
                    e.Graphics.FillRectangle(b, new Rectangle(e.Bounds.X, e.Bounds.Y + 8, 3, e.Bounds.Height - 16));
                }
            }
            Rectangle nameRect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 9, e.Bounds.Width - 24, 22);
            TextRenderer.DrawText(e.Graphics, p.DisplayName, Theme.FontBold(9.4f), nameRect,
                selected ? Theme.Text : Color.FromArgb(202, 218, 224), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            Rectangle hostRect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 31, e.Bounds.Width - 24, 18);
            TextRenderer.DrawText(e.Graphics, p.DisplayHost, Theme.Font(8.1f), hostRect,
                selected ? Theme.Muted : Theme.Faint, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void ServerList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_serverList.SelectedItem == null) return;
            ServerProfile p = _serverList.SelectedItem as ServerProfile;
            if (p == null) return;
            if (!SaveCurrentProfileFromForm(false) && _current != null) return;
            _current = p;
            _settings.SelectedServerId = p.Id;
            LoadProfileToForm(p);
            ResetRemoteState();
            Storage.Save(_settings);
        }

        private void LoadProfileToForm(ServerProfile p)
        {
            _txtName.Text = p.Name;
            _txtHost.Text = p.Host;
            _txtPort.Text = p.SshPort.ToString(CultureInfo.InvariantCulture);
            _txtUser.Text = p.User;
            _cboAuth.SelectedIndex = string.Equals(p.AuthType, "key", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _txtPassword.Text = Storage.Unprotect(p.PasswordProtected);
            _txtKeyPath.Text = p.KeyPath;
            _txtKeyPass.Text = Storage.Unprotect(p.KeyPassphraseProtected);
            _lblFingerprint.Text = string.IsNullOrEmpty(p.LastFingerprint) ? "连接后显示，请与服务器核对" : p.LastFingerprint;
            _lblConnStatus.Text = "填写连接信息后点击“测试连接”。";
            _lblConnStatus.ForeColor = Theme.Muted;
            UpdateAuthFields();
            UpdateHeader();
        }

        private bool SaveCurrentProfileFromForm(bool showMessage)
        {
            if (_current == null) return false;
            string oldName = _current.Name;
            _current.Name = string.IsNullOrEmpty(_txtName.Text.Trim()) ? "未命名服务器" : _txtName.Text.Trim();
            _current.Host = _txtHost.Text.Trim();
            int port;
            if (!int.TryParse(_txtPort.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out port)
                || port < 1 || port > 65535)
            {
                if (showMessage) MessageBox.Show(this, "SSH 端口应为 1-65535 的数字。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            _current.SshPort = port;
            _current.User = string.IsNullOrEmpty(_txtUser.Text.Trim()) ? "root" : _txtUser.Text.Trim();
            _current.AuthType = _cboAuth.SelectedIndex == 1 ? "key" : "password";
            _current.PasswordProtected = Storage.Protect(_txtPassword.Text);
            _current.KeyPath = _txtKeyPath.Text.Trim();
            _current.KeyPassphraseProtected = Storage.Protect(_txtKeyPass.Text);
            if (_remote != null)
            {
                _current.LastOs = _remote.OsDisplay;
                _current.LastArch = _remote.ArchRaw;
                _current.LastFingerprint = _remote.Fingerprint;
            }
            Storage.Save(_settings);
            if (showMessage) UpdateHeader();
            _serverList.Invalidate();
            if (oldName != _current.Name) UpdateHeader();
            return true;
        }

        private void UpdateAuthFields()
        {
            bool key = _cboAuth.SelectedIndex == 1;
            if (_pnlPassword != null) _pnlPassword.Visible = !key;
            if (_pnlKey != null) _pnlKey.Visible = key;
        }

        private void UpdateSourceState()
        {
            if (_txtCustomUrl == null || _cboSource == null) return;
            _txtCustomUrl.Enabled = _cboSource.SelectedIndex == 2;
        }

        private void UpdateHeader()
        {
            if (_current == null) return;
            _lblHeaderSub.Text = _current.DisplayHost + "  ·  通过 SSH 安装 systemd 服务";
            _lblServerCount.Text = _settings.Servers.Count.ToString(CultureInfo.InvariantCulture);
            if (_remote != null)
            {
                _lblTopStatus.Text = _remote.IsSupported && _remote.IsRoot ? "环境已就绪" : "环境不满足";
                _lblTopStatus.BackColor = _remote.IsSupported && _remote.IsRoot ? Theme.AccentSoft : Color.FromArgb(58, 40, 26);
                _lblTopStatus.ForeColor = _remote.IsSupported && _remote.IsRoot ? Theme.Accent : Theme.Warning;
            }
            else
            {
                _lblTopStatus.Text = "SSH 未连接";
                _lblTopStatus.BackColor = Theme.CardAlt;
                _lblTopStatus.ForeColor = Theme.Muted;
            }
        }

        private void ResetRemoteState()
        {
            _remote = null;
            _lblFingerprint.Text = string.IsNullOrEmpty(_current.LastFingerprint) ? "连接后显示，请与服务器核对" : _current.LastFingerprint;
            _lblConnStatus.Text = "填写连接信息后点击“测试连接”。";
            _lblConnStatus.ForeColor = Theme.Muted;
            UpdateDetectedLabels();
            UpdateNavigation();
            UpdateHeader();
        }

        private void UpdateDetectedLabels()
        {
            if (_remote == null)
            {
                if (_lblDetectedOs != null) _lblDetectedOs.Text = "发行版：尚未检测";
                if (_lblDetectedArch != null) _lblDetectedArch.Text = "CPU 架构：尚未检测";
                if (_lblDetectedSystemd != null) _lblDetectedSystemd.Text = "systemd：尚未检测";
                if (_lblDetectedFrps != null) _lblDetectedFrps.Text = "已有 frps：尚未检测";
                return;
            }
            _lblDetectedOs.Text = "发行版：" + _remote.OsDisplay + (RemoteInfo.IsSupportedOsId(_remote.OsId) ? "" : "（不支持）");
            _lblDetectedArch.Text = "CPU 架构：" + (string.IsNullOrEmpty(_remote.Arch) ? _remote.ArchRaw + "（不支持）" : _remote.Arch);
            _lblDetectedSystemd.Text = "systemd：" + (_remote.HasSystemd ? "可用" : "未检测到");
            _lblDetectedFrps.Text = "已有 frps：" + (_remote.ExistingFrps ? "是，将备份并替换" : "否");
            _lblDetectedOs.ForeColor = RemoteInfo.IsSupportedOsId(_remote.OsId) ? Theme.Text : Theme.Warning;
            _lblDetectedArch.ForeColor = string.IsNullOrEmpty(_remote.Arch) ? Theme.Warning : Theme.Text;
            _lblDetectedSystemd.ForeColor = _remote.HasSystemd ? Theme.Text : Theme.Danger;
        }

        private async void BtnTest_Click(object sender, EventArgs e)
        {
            if (_busy) return;
            if (!SaveCurrentProfileFromForm(true)) return;
            if (string.IsNullOrEmpty(_current.Host))
            {
                MessageBox.Show(this, "请先填写服务器地址。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SshCredentials creds;
            try { creds = BuildCredentials(_current); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "连接信息不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            _lblConnStatus.Text = "正在连接 SSH，请稍候...";
            _lblConnStatus.ForeColor = Theme.Warning;
            _lblTopStatus.Text = "连接中...";
            _lblTopStatus.BackColor = Color.FromArgb(58, 50, 26);
            _lblTopStatus.ForeColor = Theme.Warning;
            try
            {
                RemoteInfo info = await Task.Run<RemoteInfo>(delegate
                {
                    using (SshRunner runner = new SshRunner(creds))
                    {
                        runner.Connect();
                        RemoteInfo r = runner.Detect();
                        if (string.IsNullOrEmpty(r.Fingerprint)) r.Fingerprint = runner.Fingerprint;
                        return r;
                    }
                });

                _remote = info;
                _current.LastOs = info.OsDisplay;
                _current.LastArch = info.ArchRaw;
                _current.LastFingerprint = info.Fingerprint;
                Storage.Save(_settings);
                _lblFingerprint.Text = string.IsNullOrEmpty(info.Fingerprint) ? "未获取到指纹" : info.Fingerprint;
                _lblConnStatus.Text = "连接成功：" + info.OsDisplay + " · " + info.ArchRaw
                    + (info.IsRoot ? " · root" : " · 非 root（当前版本不支持）");
                _lblConnStatus.ForeColor = info.IsSupported && info.IsRoot ? Theme.Success : Theme.Warning;
                UpdateDetectedLabels();
                UpdateHeader();
                UpdateNavigation();
                AppendLog("SSH 连接成功：" + info.OsDisplay + " / " + info.ArchRaw + " / " + (info.HasSystemd ? "systemd" : "无 systemd"));
                if (!info.IsRoot) AppendLog("警告：当前账号不是 root，部署会被拒绝。");
                if (!RemoteInfo.IsSupportedOsId(info.OsId)) AppendLog("警告：暂不支持该发行版。");
            }
            catch (Exception ex)
            {
                _lblConnStatus.Text = "连接失败：" + ex.Message;
                _lblConnStatus.ForeColor = Theme.Danger;
                _lblTopStatus.Text = "连接失败";
                _lblTopStatus.BackColor = Color.FromArgb(58, 28, 28);
                _lblTopStatus.ForeColor = Theme.Danger;
                AppendLog("连接失败：" + ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void NextStep()
        {
            if (_busy) return;
            if (_step == 0)
            {
                if (_remote == null)
                {
                    MessageBox.Show(this, "请先点击“测试连接”并确认服务器环境。", "还不能继续", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!_remote.IsRoot)
                {
                    MessageBox.Show(this, "当前版本只支持 root 部署，请换用 root 账号。", "环境不满足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!_remote.HasSystemd || !RemoteInfo.IsSupportedOsId(_remote.OsId) || string.IsNullOrEmpty(_remote.Arch))
                {
                    MessageBox.Show(this, "当前系统不是受支持的 systemd 发行版，或 CPU 架构不受支持。", "环境不满足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!SaveCurrentProfileFromForm(true)) return;
                _step = 1;
                ShowPage(1);
                FillOptionsToForm();
                UpdateDetectedLabels();
                return;
            }
            if (_step == 1)
            {
                DeployOptions o;
                try { o = ReadOptionsFromForm(); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "配置有误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _options = o;
                _step = 2;
                ShowPage(2);
                RefreshReview();
            }
        }

        private void PreviousStep()
        {
            if (_busy) return;
            if (_step <= 0) return;
            if (_step == 2 && _lastResult != null && _lastResult.Success)
            {
                _lastResult = null;
                _btnCopyTunnel.Visible = false;
                _btnDeploy.Text = "开始部署";
            }
            _step--;
            ShowPage(_step);
            if (_step == 1) FillOptionsToForm();
        }

        private void ShowPage(int index)
        {
            _page1.Visible = index == 0;
            _page2.Visible = index == 1;
            _page3.Visible = index == 2;
            if (index == 1) ShowPage2Visible();
            _stepBar.Step = index;
            UpdateNavigation();
        }

        private void ShowPage2Visible()
        {
            // 让检测信息在进入配置页时保持最新
            UpdateDetectedLabels();
            UpdateSourceState();
        }

        private void UpdateNavigation()
        {
            if (_btnBack == null) return;
            _btnBack.Enabled = !_busy && _step > 0;
            _btnNext.Visible = _step < 2;
            _btnNext.Enabled = !_busy && (_step == 0 ? _remote != null : true);
            _btnNext.Text = _step == 0 ? "下一步：配置" : "下一步：确认";
            if (_step == 1) _btnNext.Text = "下一步：确认";
            if (_step == 2)
            {
                _btnNext.Visible = false;
            }
            if (_lblFooter != null)
            {
                if (_busy) _lblFooter.Text = "正在执行，请稍候...";
                else if (_step == 0) _lblFooter.Text = "第 1 步，共 3 步 · 先测试 SSH 连接";
                else if (_step == 1) _lblFooter.Text = "第 2 步，共 3 步 · 检查端口、Token 和下载源";
                else _lblFooter.Text = "第 3 步，共 3 步 · 确认后会修改服务器配置";
            }
        }

        private void FillOptionsToForm()
        {
            if (_options == null) _options = new DeployOptions();
            _txtVersion.Text = _options.FrpVersion;
            _cboSource.SelectedIndex = _options.DownloadSource == "ghfast" ? 1 : (_options.DownloadSource == "custom" ? 2 : 0);
            _txtCustomUrl.Text = _options.CustomDownloadUrl;
            _txtBindPort.Text = _options.BindPort.ToString(CultureInfo.InvariantCulture);
            _txtDashPort.Text = _options.DashboardPort.ToString(CultureInfo.InvariantCulture);
            _txtDashUser.Text = _options.DashboardUser;
            _txtDashPass.Text = _options.DashboardPassword;
            _txtToken.Text = _options.Token;
            _chkShowSecrets.Checked = false;
            _txtToken.UseSystemPasswordChar = true;
            _txtDashPass.UseSystemPasswordChar = true;
            UpdateSourceState();
        }

        private DeployOptions ReadOptionsFromForm()
        {
            DeployOptions o = new DeployOptions();
            o.FrpVersion = _txtVersion.Text.Trim();
            o.DownloadSource = _cboSource.SelectedIndex == 1 ? "ghfast" : (_cboSource.SelectedIndex == 2 ? "custom" : "github");
            o.CustomDownloadUrl = _txtCustomUrl.Text.Trim();
            int port;
            if (!int.TryParse(_txtBindPort.Text.Trim(), out port) || port < 1 || port > 65535)
                throw new InvalidOperationException("frps 绑定端口应为 1-65535。");
            o.BindPort = port;
            if (!int.TryParse(_txtDashPort.Text.Trim(), out port) || port < 1 || port > 65535)
                throw new InvalidOperationException("面板端口应为 1-65535。");
            o.DashboardPort = port;
            if (o.BindPort == o.DashboardPort) throw new InvalidOperationException("frps 绑定端口和面板端口不能相同。");
            o.DashboardUser = _txtDashUser.Text.Trim();
            o.DashboardPassword = _txtDashPass.Text;
            o.Token = _txtToken.Text;
            if (o.Token.Length < 16) throw new InvalidOperationException("Token 至少 16 位。");
            if (o.DashboardPassword.Length < 8) throw new InvalidOperationException("面板密码至少 8 位。");
            if (o.DownloadSource == "custom" && string.IsNullOrEmpty(o.CustomDownloadUrl))
                throw new InvalidOperationException("选择自定义下载源时必须填写 URL。");
            return o;
        }

        private void RefreshReview()
        {
            string token = _options.Token;
            string masked = token.Length <= 4 ? "****" : "••••••••" + token.Substring(token.Length - 4);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("服务器");
            sb.AppendLine("    " + _current.DisplayHost + "  （" + _current.Name + "）");
            sb.AppendLine();
            sb.AppendLine("系统 / 架构");
            sb.AppendLine("    " + _remote.OsDisplay + "  ·  " + _remote.ArchRaw + " → " + _remote.Arch);
            sb.AppendLine();
            sb.AppendLine("frps 版本 / 下载源");
            sb.AppendLine("    " + _options.FrpVersion + "  ·  " + (_options.DownloadSource == "ghfast" ? "国内镜像" : (_options.DownloadSource == "custom" ? "自定义" : "GitHub 官方")));
            sb.AppendLine();
            sb.AppendLine("端口");
            sb.AppendLine("    绑定端口 " + _options.BindPort + "  ·  面板 127.0.0.1:" + _options.DashboardPort);
            sb.AppendLine();
            sb.AppendLine("安装位置");
            sb.AppendLine("    /usr/local/bin/frps");
            sb.AppendLine("    /etc/frp/frps.toml");
            sb.AppendLine("    /etc/systemd/system/frps.service");
            sb.AppendLine();
            sb.AppendLine("Token");
            sb.AppendLine("    " + masked);
            _lblReview.Text = sb.ToString();
            _lblWarning.Text = "将安装/替换远程 frps 服务。\r\n会备份旧文件，失败自动回滚。\r\n不会自动修改云安全组或防火墙。";
        }

        private async void BtnDeploy_Click(object sender, EventArgs e)
        {
            if (_busy || _remote == null || _current == null) return;
            DeployOptions o;
            try { o = ReadOptionsFromForm(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "配置有误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _options = o;
            SshCredentials creds;
            try { creds = BuildCredentials(_current); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "连接信息不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _lastResult = null;
            _btnCopyTunnel.Visible = false;
            _btnDeploy.Text = "部署中...";
            _lblDeployState.Text = "正在准备部署...";
            _lblDeployState.ForeColor = Theme.Warning;
            _progress.Value = 0;
            ExpandLog();
            SetBusy(true);
            AppendLog("开始部署 " + _current.DisplayHost);
            try
            {
                DeploymentResult result = await Task.Run<DeploymentResult>(delegate
                {
                    Deployer d = new Deployer(
                        delegate(string msg) { LogFromWorker(msg); },
                        delegate(int p) { ProgressFromWorker(p); });
                    return d.Deploy(creds, _remote, o);
                });
                _lastResult = result;
                if (result.Success)
                {
                    _progress.Value = 100;
                    _lblDeployState.Text = result.Message;
                    _lblDeployState.ForeColor = result.PortReachable ? Theme.Success : Theme.Warning;
                    _btnDeploy.Text = "重新部署";
                    _btnCopyTunnel.Visible = !string.IsNullOrEmpty(result.DashboardCommand);
                    AppendLog("部署完成：" + result.Message);
                    if (!string.IsNullOrEmpty(result.ServiceStatus)) AppendLog("服务状态：" + FirstLine(result.ServiceStatus));
                }
                else
                {
                    _progress.Value = 0;
                    _lblDeployState.Text = result.Message;
                    _lblDeployState.ForeColor = Theme.Danger;
                    _btnDeploy.Text = "重试部署";
                    AppendLog("部署失败：" + result.Message);
                }
            }
            catch (Exception ex)
            {
                _lblDeployState.Text = "部署异常：" + ex.Message;
                _lblDeployState.ForeColor = Theme.Danger;
                _btnDeploy.Text = "重试部署";
                AppendLog("部署异常：" + ex.Message);
            }
            finally
            {
                SetBusy(false);
                UpdateNavigation();
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (_btnTest != null) _btnTest.Enabled = !busy;
            if (_btnSaveProfile != null) _btnSaveProfile.Enabled = !busy;
            if (_btnDeploy != null) _btnDeploy.Enabled = !busy;
            if (_btnBack != null) _btnBack.Enabled = !busy && _step > 0;
            if (_btnNext != null) _btnNext.Enabled = !busy && (_step == 0 ? _remote != null : true);
            if (_btnLogToggle != null) _btnLogToggle.Enabled = true;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private SshCredentials BuildCredentials(ServerProfile p)
        {
            SshCredentials c = new SshCredentials();
            c.Host = p.Host;
            c.Port = p.SshPort;
            c.User = p.User;
            c.AuthType = p.AuthType;
            c.Password = Storage.Unprotect(p.PasswordProtected);
            c.KeyPath = p.KeyPath;
            c.KeyPassphrase = Storage.Unprotect(p.KeyPassphraseProtected);
            if (string.IsNullOrEmpty(c.Host)) throw new InvalidOperationException("服务器地址不能为空");
            if (string.Equals(c.AuthType, "key", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(c.KeyPath)) throw new InvalidOperationException("请选择私钥文件");
                if (!File.Exists(c.KeyPath)) throw new InvalidOperationException("私钥文件不存在：" + c.KeyPath);
            }
            else if (string.IsNullOrEmpty(c.Password))
            {
                throw new InvalidOperationException("请填写 SSH 密码");
            }
            return c;
        }

        private void AddServer()
        {
            if (_busy) return;
            SaveCurrentProfileFromForm(false);
            ServerProfile p = new ServerProfile();
            p.Name = "服务器 " + (_settings.Servers.Count + 1).ToString(CultureInfo.InvariantCulture);
            _settings.Servers.Add(p);
            _settings.SelectedServerId = p.Id;
            _serverList.Items.Add(p);
            _lblServerCount.Text = _settings.Servers.Count.ToString(CultureInfo.InvariantCulture);
            _serverList.SelectedIndex = _serverList.Items.Count - 1;
            Storage.Save(_settings);
            _txtName.Focus();
            _txtName.SelectAll();
        }

        private void DeleteServer()
        {
            if (_busy || _current == null) return;
            if (_settings.Servers.Count <= 1)
            {
                MessageBox.Show(this, "至少保留一个服务器配置。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, "删除配置“" + _current.Name + "”？\n这不会卸载服务器上的 frps。", "删除服务器",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int index = _settings.Servers.IndexOf(_current);
            _settings.Servers.Remove(_current);
            _serverList.Items.Remove(_current);
            _current = null;
            _settings.SelectedServerId = _settings.Servers[Math.Max(0, index - 1)].Id;
            _lblServerCount.Text = _settings.Servers.Count.ToString(CultureInfo.InvariantCulture);
            _serverList.SelectedIndex = Math.Max(0, Math.Min(index, _serverList.Items.Count - 1));
            Storage.Save(_settings);
        }

        private void BrowseKey()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选择 SSH 私钥";
                dlg.Filter = "私钥文件|*.pem;*.key;id_rsa;id_ed25519|所有文件|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _txtKeyPath.Text = dlg.FileName;
                }
            }
        }

        private void ToggleLog()
        {
            _logExpanded = !_logExpanded;
            if (_contentLayout != null)
                _contentLayout.RowStyles[3].Height = _logExpanded ? 190 : 44;
            if (_txtLog != null) _txtLog.Visible = _logExpanded;
            if (_btnLogToggle != null) _btnLogToggle.Text = _logExpanded ? "收起" : "展开";
        }

        private void ExpandLog()
        {
            if (!_logExpanded) ToggleLog();
        }

        private void AppendLog(string message)
        {
            if (_txtLog == null) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(AppendLog), message); } catch { }
                return;
            }
            bool atBottom = _txtLog.SelectionStart >= _txtLog.TextLength - 2;
            _txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + "\r\n");
            if (atBottom)
            {
                _txtLog.SelectionStart = _txtLog.TextLength;
                _txtLog.ScrollToCaret();
            }
        }

        private void LogFromWorker(string message)
        {
            if (_closing) return;
            try { BeginInvoke(new Action<string>(AppendLog), message); } catch { }
        }

        private void ProgressFromWorker(int value)
        {
            if (_closing) return;
            try
            {
                BeginInvoke(new Action<int>(delegate(int p)
                {
                    if (_progress != null) _progress.Value = p;
                }), value);
            }
            catch { }
        }

        private static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int i = s.IndexOfAny(new char[] { '\r', '\n' });
            return i < 0 ? s : s.Substring(0, i);
        }

        private TextBox MakeText()
        {
            return MakeText(false);
        }

        private TextBox MakeText(bool password)
        {
            TextBox t = new TextBox();
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Theme.Input;
            t.ForeColor = Theme.Text;
            t.Font = Theme.Font(9.2f);
            t.Height = 32;
            t.UseSystemPasswordChar = password;
            return t;
        }

        private TextBox MakeReadOnlyText(string text)
        {
            TextBox t = MakeText(false);
            t.Text = text;
            t.ReadOnly = true;
            t.ForeColor = Theme.Muted;
            return t;
        }

        private Panel Field(string label, Control input, int height)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.Height = height;
            p.BackColor = Theme.Card;
            p.Margin = new Padding(0, 0, 0, 4);

            Label l = new Label();
            l.Text = label;
            l.AutoSize = true;
            l.Location = new Point(0, 1);
            l.ForeColor = Theme.Muted;
            l.Font = Theme.Font(8.3f);
            p.Controls.Add(l);

            input.Location = new Point(0, 20);
            input.Width = p.Width;
            input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            p.Controls.Add(input);
            p.Resize += delegate
            {
                input.Width = Math.Max(40, p.ClientSize.Width);
            };
            return p;
        }

        private Label InfoLine(string label, string value)
        {
            Label l = new Label();
            l.Text = label + "：" + value;
            l.Dock = DockStyle.Fill;
            l.ForeColor = Theme.Muted;
            l.Font = Theme.Font(8.8f);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private static string FirstNonEmpty(string a, string b)
        {
            return string.IsNullOrEmpty(a) ? (b ?? "") : a;
        }
    }
}
