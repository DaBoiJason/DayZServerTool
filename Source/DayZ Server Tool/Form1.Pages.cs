namespace DayZ_Server_Tool
{
    // How the pages look. The controls come from the designer; here they are grouped into cards and labelled.
    // Positions are design units: FluidLayout zooms them and stretches what is listed in DescribeLayout.
    public partial class Form1
    {
        private readonly List<(Control Control, Stretch Stretch)> pageStretches = new();
        private readonly Label serverStateLabel = new();

        private void InitializePages()
        {
            toolTip ??= new ToolTip();
            menuStrip1.BackColor = Color.White;
            BackColor = Color.FromArgb(209, 213, 219);

            BuildServerPage();
            BuildMainPage();
            BuildModsPage();
            BuildLogsPage();
            BuildParametersPage();
            BuildWebhookPage();
            BuildRconSettingsPage();
            BuildConsolePage();
            BuildPlayersPage();

            tabPage12.UseVisualStyleBackColor = false;
            tabPage12.BackColor = Theme.Page;
        }

        // ---- building blocks ----

        private static void Prepare(TabPage page)
        {
            page.Controls.Clear(); // whatever is used again is put into a card
            page.UseVisualStyleBackColor = false;
            page.BackColor = Theme.Page;
        }

        private Card NewCard(Control parent, string title, int x, int y, int width, int height, Stretch stretch = default)
        {
            var card = new Card(title, x, y, width, height);
            parent.Controls.Add(card);
            Grows(card, stretch);
            return card;
        }

        private void Grows(Control control, Stretch stretch)
        {
            if (stretch != default) pageStretches.Add((control, stretch));
        }

        private T Place<T>(Control parent, T control, int x, int y, int width, int height = 26, Stretch stretch = default) where T : Control
        {
            control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            control.Font = Theme.Body;
            control.Margin = Padding.Empty;
            parent.Controls.Add(control);
            control.SetBounds(x, y, width, height);
            Grows(control, stretch);
            return control;
        }

        private Label Caption(Control parent, string text, int x, int y, Color? colour = null, Stretch stretch = default)
        {
            var label = new Label { Text = text, AutoSize = true, Location = new Point(x, y), Font = Theme.Body, ForeColor = colour ?? Theme.Text };
            parent.Controls.Add(label);
            Grows(label, stretch);
            return label;
        }

        private Label Hint(Control parent, string text, int x, int y, Stretch stretch = default) =>
            Caption(parent, text, x, y, Theme.Muted, stretch);

        private void Option(Control parent, CheckBox box, string text, int x, int y, Color? colour = null, Stretch stretch = default)
        {
            box.Text = text;
            box.AutoSize = true;
            box.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            box.Font = Theme.Strong;
            box.ForeColor = colour ?? Theme.Text;
            box.BackColor = Color.Transparent;
            box.Location = new Point(x, y);
            parent.Controls.Add(box);
            Grows(box, stretch);
        }

        private void Action(Control parent, Button button, string text, ButtonKind kind, int x, int y, int width, int height = 32,
            string? help = null, Stretch stretch = default)
        {
            button.Text = text;
            Place(parent, button, x, y, width, height, stretch);
            Theme.Button(button, kind);
            if (help != null) toolTip.SetToolTip(button, help);
        }

        // ---- the pages ----

        private void BuildServerPage()
        {
            Prepare(tabPage1);

            Card profile = NewCard(tabPage1, "Profile", 16, 12, 1116, 122, new Stretch(GrowWidth: 1));
            comboBoxProfiles.DropDownStyle = ComboBoxStyle.DropDown;
            Place(profile, comboBoxProfiles, 16, 48, 360);
            Action(profile, loadFileToolStripMenu, "Load", ButtonKind.Primary, 392, 44, 120, help: "Show the chosen profile's settings");
            Action(profile, saveFileToolStripMenuItem, "Save", ButtonKind.Secondary, 520, 44, 120, help: "Save all settings under this name");
            Action(profile, newProfileButton, "New profile", ButtonKind.Secondary, 648, 44, 120, help: "Start with empty settings");
            Action(profile, DeleteProfile, "Delete", ButtonKind.Danger, 776, 44, 120);
            Hint(profile, "A profile keeps all your settings. Choose one and press Load, or type a new name and press Save.", 16, 88);

            Card control = NewCard(tabPage1, "Server control", 16, 146, 690, 210, new Stretch(GrowWidth: 0.5f));
            Action(control, buttonStart, "▶  Start server", ButtonKind.Success, 16, 50, 206, 64);
            Action(control, buttonRestart, "⟳  Restart server", ButtonKind.Primary, 234, 50, 206, 64, help: "Closes the server and starts it again");
            Action(control, buttonStop, "■  Stop server", ButtonKind.Danger, 452, 50, 206, 64, help: "Closes the server and cancels planned restarts");
            buttonStart.Font = buttonRestart.Font = buttonStop.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            buttonRestart.Click += buttonRestart_Click;
            Option(control, minimiseServerBox, "Start server minimised", 452, 132);
            toolTip.SetToolTip(minimiseServerBox, "Keeps the server's window on the taskbar, out of the way");
            minimiseServerBox.CheckedChanged += (s, e) => ShowServerWindows(minimised: minimiseServerBox.Checked);
            Option(control, trayCheckBox, "Minimise tool to the tray", 452, 166);
            toolTip.SetToolTip(trayCheckBox, "When minimised, the tool waits by the clock instead of on the taskbar");
            InitializeTray();
            serverStateLabel.AutoSize = true;
            serverStateLabel.Location = new Point(16, 134);
            serverStateLabel.Font = Theme.Strong;
            serverStateLabel.ForeColor = Theme.Muted;
            serverStateLabel.Text = "Checking the server...";
            control.Controls.Add(serverStateLabel);
            Hint(control, "Set the server's files on the Main tab before the first start.", 16, 170);

            Card usage = NewCard(tabPage1, "Performance", 718, 146, 414, 210, new Stretch(MoveX: 0.5f, GrowWidth: 0.5f));
            Caption(usage, "DayZ server", 16, 46, Theme.Heading).Font = Theme.Strong;
            Place(usage, lblProcessCpuUsage, 16, 70, 380, 22);
            Place(usage, lblProcessRamUsage, 16, 92, 380, 22);
            Caption(usage, "This tool", 16, 130, Theme.Heading).Font = Theme.Strong;
            Place(usage, lblAppCpuUsage, 16, 154, 380, 22);
            Place(usage, lblAppRamUsage, 16, 176, 380, 22);
            foreach (Label label in new[] { lblProcessCpuUsage, lblProcessRamUsage, lblAppCpuUsage, lblAppRamUsage }) label.AutoSize = false;

            Card updates = NewCard(tabPage1, "Updates", 16, 368, 1116, 150, new Stretch(GrowWidth: 1));
            Place(updates, UpdateVersionLabel, 16, 44, 600, 40);
            UpdateVersionLabel.AutoSize = false;
            UpdateVersionLabel.Font = Theme.Strong;
            Option(updates, DontShowAgainCheckbox, "Don't show update pop-ups", 16, 88);
            Hint(updates, "Keep your own copy of your server config: the auto-updater can replace the one next to the tool.", 16, 120);
        }

        private void BuildMainPage()
        {
            Prepare(tabPage2);

            Card files = NewCard(tabPage2, "Server files", 16, 12, 696, 330, new Stretch(GrowWidth: 1));
            Caption(files, "Server program (DayZServer_x64.exe)", 16, 46);
            Place(files, textBoxExePath, 16, 70, 556, stretch: new Stretch(GrowWidth: 1));
            Action(files, buttonBrowseExe, "Browse...", ButtonKind.Primary, 580, 68, 98, 29, stretch: new Stretch(MoveX: 1));
            Hint(files, "Usually in steamapps\\common\\DayZServer", 16, 100);

            Option(files, BePathCheckbox, "Use a custom BattlEye folder", 16, 146);
            Place(files, textboxBePath, 16, 176, 556, stretch: new Stretch(GrowWidth: 1));
            Action(files, buttonBrowseBeExe, "Browse...", ButtonKind.Secondary, 580, 174, 98, 29, stretch: new Stretch(MoveX: 1));
            Hint(files, "Usually steamapps\\common\\DayZServer\\battleye", 16, 206);
            Caption(files, "Not recommended unless you know what you are doing.\nThe server is protected by BattlEye without this.", 16, 236, Theme.Warning);

            Card launch = NewCard(tabPage2, "Launch settings", 724, 12, 408, 330, new Stretch(MoveX: 1));
            var rows = new (string Name, Control Box, string? Help)[]
            {
                ("Profile folder", profileTextBox, "Folder for logs and BattlEye files"),
                ("Port", textBoxPort, "Usually 2302"),
                ("Config file", textBoxConfig, "For example serverDZ.cfg"),
                ("CPU cores", comboBoxCpu, "4 is the usual choice"),
            };
            int y = 46;
            foreach (var (name, box, help) in rows)
            {
                Caption(launch, name, 16, y + 3);
                Place(launch, box, 140, y, 248);
                Hint(launch, help!, 140, y + 29);
                y += 58;
            }
            Option(launch, FreezeCheckbox, "Freeze check", 16, 288);
            toolTip.SetToolTip(FreezeCheckbox, "Lets the server close itself if it stops responding (-freezecheck)");
        }

        private void BuildModsPage()
        {
            Prepare(tabPage3);

            Card folder = NewCard(tabPage3, "Mods folder", 16, 12, 1116, 108, new Stretch(GrowWidth: 1));
            Place(folder, modDir, 16, 46, 952, stretch: new Stretch(GrowWidth: 1));
            Action(folder, buttonBrowseMods, "Browse mods...", ButtonKind.Primary, 976, 44, 122, 29, stretch: new Stretch(MoveX: 1));
            Hint(folder, "Choose the !Workshop folder in steamapps\\common\\DayZ\\!Workshop", 16, 78);
            modsLockedLabel.Text = "The server is running: stop it to change mods.";
            modsLockedLabel.AutoSize = true;
            modsLockedLabel.Font = Theme.Strong;
            modsLockedLabel.ForeColor = Theme.Warning;
            modsLockedLabel.Location = new Point(560, 76);
            modsLockedLabel.Visible = false;
            folder.Controls.Add(modsLockedLabel);

            BuildModColumn("Mods  (players need these too)", 16, new Stretch(GrowWidth: 0.5f, GrowHeight: 1),
                ModsCheckedListBox, textBoxMods, ModKeys, Mods, progressBar, progressBar1);
            BuildModColumn("Server-only mods", 580, new Stretch(MoveX: 0.5f, GrowWidth: 0.5f, GrowHeight: 1),
                ServerModsCheckedListBox, textBoxServerMods, ServerKeys, ServerMods, progressBar2, progressBar3);
        }

        private void BuildModColumn(string title, int x, Stretch stretch, CheckedListBox list,
            TextBox chosen, Button keys, Button copy, ProgressBar keysProgress, ProgressBar copyProgress)
        {
            Card card = NewCard(tabPage3, title, x, 132, 552, 540, stretch);
            var half = new Stretch(GrowWidth: 0.5f, GrowHeight: 1);
            var order = new ListBox();

            Caption(card, "Installed: tick to use", 16, 40);
            list.CheckOnClick = true;
            list.IntegralHeight = false;
            list.HorizontalScrollbar = true;
            Place(card, list, 16, 62, 255, 286, half);

            Caption(card, "Load order: first at the top", 279, 40, stretch: new Stretch(MoveX: 0.5f));
            order.IntegralHeight = false;
            order.HorizontalScrollbar = true;
            Place(card, order, 279, 62, 255, 286, new Stretch(MoveX: 0.5f, GrowWidth: 0.5f, GrowHeight: 1));

            var column = new ModColumn(list, chosen, order);
            var moves = new (string Text, string Help, Func<int, int> To)[]
            {
                ("Top", "Load this mod first", i => 0),
                ("▲ Up", "Load it earlier (Alt + Up)", i => i - 1),
                ("▼ Down", "Load it later (Alt + Down)", i => i + 1),
                ("Bottom", "Load this mod last", i => int.MaxValue),
            };
            for (int i = 0; i < moves.Length; i++)
            {
                var (text, help, to) = moves[i];
                var button = new Button();
                int[] left = { 279, 331, 393, 471 }, width = { 50, 60, 76, 63 };
                Action(card, button, text, ButtonKind.Secondary, left[i], 356, width[i], 29,
                    stretch: new Stretch(MoveX: 0.5f, MoveY: 1), help: help);
                button.Click += (s, e) => MoveMod(column, order.SelectedIndex, to(order.SelectedIndex));
            }
            Hint(card, "Drag mods in the right list to reorder.", 16, 362, new Stretch(MoveY: 1));

            var below = new Stretch(MoveY: 1);
            Caption(card, "The server starts with (filled in for you):", 16, 394, stretch: below);
            Place(card, chosen, 16, 416, 518, stretch: new Stretch(MoveY: 1, GrowWidth: 1));
            chosen.PlaceholderText = "Tick mods above, or type names separated by ;";
            Action(card, keys, "Copy keys", ButtonKind.Secondary, 16, 452, 170, stretch: below,
                help: "Copies the mods' .bikey files into the server's keys folder");
            Action(card, copy, "Copy mods to server", ButtonKind.Secondary, 196, 452, 200, stretch: below,
                help: "Copies the mod folders into the server folder");
            Place(card, keysProgress, 16, 492, 170, 14, below);
            Place(card, copyProgress, 196, 492, 200, 14, below);
            Hint(card, "After ticking: copy the keys and mods once, then press Save.", 16, 512, below);

            InitializeModColumn(column);
        }

        private void BuildLogsPage()
        {
            Prepare(tabPage4);

            Card logs = NewCard(tabPage4, "Server logs", 16, 12, 1116, 240, new Stretch(GrowWidth: 1));
            var options = new (CheckBox Box, string Text, string Help)[]
            {
                (checkBoxDoLogs, "Write server logs", "The general log of what the server does (-doLogs)"),
                (checkBoxAdminLog, "Write the admin log", "Players joining, leaving, being hurt and killed (-adminlog)"),
                (checkBoxNetLog, "Write the network log", "Network traffic, useful when looking for lag (-netlog)"),
            };
            int y = 50;
            foreach (var (box, text, help) in options)
            {
                Option(logs, box, text, 16, y);
                Hint(logs, help, 38, y + 26);
                y += 60;
            }
        }

        private void BuildParametersPage()
        {
            Prepare(tabPage5);

            Card extra = NewCard(tabPage5, "Extra launch parameters", 16, 12, 1116, 170, new Stretch(GrowWidth: 1));
            Option(extra, checkBoxAllowExtraParams, "Allow extra parameters", 16, 46);
            Place(extra, textBoxParameters, 16, 80, 1082, stretch: new Stretch(GrowWidth: 1));
            textBoxParameters.PlaceholderText = "For example -limitFPS=60";
            Caption(extra, "Wrong parameters can stop the server from working properly.", 16, 118, Theme.Warning);
        }

        private void BuildWebhookPage()
        {
            // Read before the page is cleared
            var onStart = OnStartEmbed;
            var onRestart = OnRestartEmbed;
            var examples = tabPage10;
            Prepare(tabPage7);

            Card hook = NewCard(tabPage7, "Discord webhook", 16, 12, 1116, 150, new Stretch(GrowWidth: 1));
            Option(hook, EnableWebhookCheckbox, "Send messages to Discord", 16, 44);
            Caption(hook, "Webhook URL", 16, 81);
            Place(hook, webhookTextBox, 120, 78, 978, stretch: new Stretch(GrowWidth: 1));
            webhookTextBox.PlaceholderText = "https://discord.com/api/webhooks/...";
            Option(hook, StartWebhookCheckbox, "When the server starts", 16, 116);
            Option(hook, RestartWebhookCheckbox, "When the server restarts", 240, 116);

            Card design = NewCard(tabPage7, "What the messages look like", 16, 174, 1116, 498, new Stretch(GrowWidth: 1, GrowHeight: 1));
            Place(design, tabControl2, 16, 44, 1082, 440, new Stretch(GrowWidth: 1, GrowHeight: 1));
            tabPage8.Text = "Server start";
            tabPage9.Text = "Server restart";
            examples.Text = "Where things appear";
            BuildEmbedEditor(tabPage8, onStart, "00FF00");
            BuildEmbedEditor(tabPage9, onRestart, "FF0000");
            Prepare(examples);
            examples.BackColor = Color.White;
            examples.AutoScroll = true;
            Place(examples, new EmbedPreview(), 254, 16, 566, 366, new Stretch(MoveX: 0.5f));
        }

        private void BuildEmbedEditor(TabPage page, EmbedBoxes boxes, string defaultColour)
        {
            Prepare(page);
            page.BackColor = Color.White;
            page.AutoScroll = true;

            var columns = new (string Caption, TextBox Box)[][]
            {
                new[] { ("Bot name", boxes.BotName), ("Bot picture link  (1)", boxes.BotAvatar), ("Text above the box", boxes.MessagePrior),
                        ("Colour of the side line (hex)", boxes.Color) },
                new[] { ("Server name", boxes.ServerName), ("Server icon link  (2)", boxes.ServerIcon), ("Server name opens this link", boxes.ServerNameUrl),
                        ("Title", boxes.Title), ("Title opens this link", boxes.TitleUrl) },
                new[] { ("Bottom heading", boxes.BottomTitle), ("Bottom link text", boxes.BottomText), ("Bottom link address", boxes.BottomTextUrl),
                        ("Large picture link  (3)", boxes.ContentImage), ("Corner picture link  (4)", boxes.BigLogo) },
            };

            for (int column = 0; column < columns.Length; column++)
            {
                var spread = new Stretch(MoveX: column / 3f, GrowWidth: 1 / 3f);
                int x = 16 + column * 354, y = 10;
                foreach (var (caption, box) in columns[column])
                {
                    Caption(page, caption, x, y, stretch: new Stretch(MoveX: column / 3f));
                    Place(page, box, x, y + 21, 334, stretch: spread);
                    y += 58;
                }
            }

            boxes.Color.PlaceholderText = defaultColour;
            Option(page, boxes.DisplayTime, "Show the server time", 16, 252);
            Hint(page, "Picture links must be Discord links. Leave a box empty to show nothing there.", 16, 312);
        }

        private void BuildRconSettingsPage()
        {
            Prepare(tabPage13);

            Card connection = NewCard(tabPage13, "Connection", 16, 12, 546, 224, new Stretch(GrowWidth: 0.5f));
            Option(connection, RconEnableCheckBox, "Use RCON", 16, 44);
            Caption(connection, "Port", 16, 89);
            Place(connection, RconPortNumeric, 110, 86, 160);
            Caption(connection, "Password", 16, 129);
            Place(connection, RconPasswordTextBox, 110, 126, 280);
            Action(connection, ShowRconPass, "Show", ButtonKind.Secondary, 398, 124, 70, 29, help: "Hold to see the password");
            Action(connection, RandomGeneratePassowrd, "Generate a strong password", ButtonKind.Secondary, 110, 166, 220);

            Card restrict = NewCard(tabPage13, "Who can connect", 16, 248, 546, 124, new Stretch(GrowWidth: 0.5f));
            Caption(restrict, "Local network only", 16, 49);
            Place(restrict, RestrictRcoComboBox, 160, 46, 110);
            Hint(restrict, "YES: only computers on your network.  NO: anyone, also from the internet.", 16, 88);

            Card config = NewCard(tabPage13, "BattlEye config file", 16, 384, 546, 190, new Stretch(GrowWidth: 0.5f));
            Caption(config, "File", 16, 49);
            Place(config, RconConfigFileComboBox, 110, 46, 280);
            Action(config, WriteRconCFG, "Save to this file", ButtonKind.Primary, 110, 86, 150,
                help: "Writes the port, password and restriction into the chosen file");
            Action(config, OverWriteButtonRcon, "Delete all and create new", ButtonKind.Danger, 270, 86, 210);
            rconConfigHint.AutoSize = true;
            rconConfigHint.Font = Theme.Body;
            rconConfigHint.Location = new Point(16, 126);
            config.Controls.Add(rconConfigHint);

            Card antiDupe = NewCard(tabPage13, "AntiDupe/Rollback", 574, 12, 546, 224, new Stretch(MoveX: 0.5f, GrowWidth: 0.5f));
            Option(antiDupe, AntiDupeCheckbox, "Protect against duping and rollbacks", 16, 44);
            Caption(antiDupe, "2 minutes before a restart everyone is kicked\nand the server is then locked.", 16, 82);
            Hint(antiDupe, "Needs \"Use RCON\" with the right port and password.\nWorks for restarts planned on the Restart tab.", 16, 134);
        }

        private void BuildConsolePage()
        {
            Prepare(tabPage14);

            Card console = NewCard(tabPage14, "Server console", 16, 12, 842, 626, new Stretch(GrowWidth: 1, GrowHeight: 1));
            Place(console, RConsoleOutput, 16, 44, 808, 528, new Stretch(GrowWidth: 1, GrowHeight: 1));
            RConsoleOutput.BackColor = Color.FromArgb(17, 24, 39);
            RConsoleOutput.ForeColor = Color.FromArgb(229, 231, 235);
            RConsoleOutput.Font = new Font("Consolas", 10F);
            Place(console, RconCommandLineTextBox, 16, 584, 716, stretch: new Stretch(MoveY: 1, GrowWidth: 1));
            RconCommandLineTextBox.PlaceholderText = "Type a command and press Enter, for example: players";
            Action(console, ConsoleSendButton, "Send", ButtonKind.Primary, 740, 582, 84, 29, stretch: new Stretch(MoveX: 1, MoveY: 1));

            var right = new Stretch(MoveX: 1);
            Card connection = NewCard(tabPage14, "RCON", 870, 12, 250, 136, right);
            Action(connection, RconConnectButton, "Connect", ButtonKind.Success, 14, 44, 106);
            Action(connection, RconDisconnectButton, "Disconnect", ButtonKind.Secondary, 128, 44, 106);
            Action(connection, ClearConsoleButton, "Clear console", ButtonKind.Secondary, 14, 86, 220);

            Card actions = NewCard(tabPage14, "Server actions", 870, 160, 250, 176, right);
            Action(actions, LockServerButton, "Lock server", ButtonKind.Secondary, 14, 44, 220, help: "Nobody new can join");
            Action(actions, UnlockServerButton, "Unlock server", ButtonKind.Secondary, 14, 84, 220);
            Action(actions, ServerShutdownViaRcon, "Shut down server", ButtonKind.Danger, 14, 126, 220);

            Card alert = NewCard(tabPage14, "Admin alert", 870, 348, 250, 196, right);
            Option(alert, checkBox1, "Voice alert when someone\nwrites \"admin\" in chat", 14, 44);
            checkBox1.Font = Theme.Body;
            Caption(alert, "Volume", 14, 96);
            Place(alert, AdminVolume, 14, 118, 220, 28);
            Action(alert, AdminSoundTest, "Test the sound", ButtonKind.Secondary, 14, 154, 220);
        }

        private void BuildPlayersPage()
        {
            Prepare(tabPage15);

            Place(tabPage15, playerSearchBox, 16, 14, 420);
            Action(tabPage15, banListButton, "Ban list...", ButtonKind.Secondary, 448, 11, 110, 29);
            Hint(tabPage15, "Right-click a player to kick, ban or message them.", 574, 17);

            Card online = NewCard(tabPage15, "", 16, 50, 1104, 366, new Stretch(GrowWidth: 1, GrowHeight: 0.65f));
            PlayerHeading(online, label63);
            Place(online, onlinePlayerListView, 14, 40, 1074, 310, new Stretch(GrowWidth: 1, GrowHeight: 1));

            Card offline = NewCard(tabPage15, "", 16, 426, 1104, 214, new Stretch(MoveY: 0.65f, GrowWidth: 1, GrowHeight: 0.35f));
            PlayerHeading(offline, label64);
            Place(offline, offlinePlayerListView, 14, 40, 1074, 158, new Stretch(GrowWidth: 1, GrowHeight: 1));
        }

        private static void PlayerHeading(Card card, Label label)
        {
            card.Controls.Add(label);
            label.BringToFront();
            label.AutoSize = true;
            label.Location = new Point(14, 8);
            label.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            label.ForeColor = Theme.Heading;
        }
    }
}
