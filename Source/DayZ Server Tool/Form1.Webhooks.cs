using System.Text;
using Newtonsoft.Json;

namespace DayZ_Server_Tool
{
    // Discord messages sent when the server starts and restarts
    public partial class Form1
    {
        /// <summary>The boxes on the "On Start" or "On Restart" tab.</summary>
        private sealed record EmbedBoxes(CheckBox DisplayTime, TextBox Color, TextBox BotName, TextBox BotAvatar,
            TextBox MessagePrior, TextBox ServerName, TextBox ServerIcon, TextBox ServerNameUrl, TextBox Title,
            TextBox TitleUrl, TextBox BottomTitle, TextBox BottomText, TextBox BottomTextUrl, TextBox ContentImage, TextBox BigLogo);

        private EmbedBoxes OnStartEmbed => new(OnStartDisplayTime, OnStartEmbedColor, OnStartBotName, OnStartBotAvatar,
            OnStartMessagePrior, OnStartServerName, OnStartServerIcon, OnStartServerNameURL, OnStartTitle,
            OnStartTitleURL, OnStartBottomTitle, OnStartBottomText, OnStartBottomTextURL, OnStartContentImage, OnStartBigLogo);

        private EmbedBoxes OnRestartEmbed => new(OnRestartDisplayTime, OnRestartEmbedColor, OnRestartBotName, OnRestartBotAvatar,
            OnRestartMessagePrior, OnRestartServerName, OnRestartServerIcon, OnRestartServerNameURL, OnRestartTitle,
            OnRestartTitleURL, OnRestartBottomTitle, OnRestartBottomText, OnRestartBottomTextURL, OnRestartContentImage, OnRestartBigLogo);

        private void EnableWebhookCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            ToggleWebhookField();
        }

        private void ToggleWebhookField()
        {
            bool enabled = EnableWebhookCheckbox.Checked;
            webhookTextBox.Enabled = enabled;
            StartWebhookCheckbox.Enabled = enabled;
            RestartWebhookCheckbox.Enabled = enabled;
        }

        private async void WebhookStartMessageSend()
        {
            if (!StartWebhookCheckbox.Checked) return;

            await SendWebhookAsync(OnStartEmbed, "Server Is Starting", "The DayZ server is starting.",
                defaultColor: 0x00FF00); // green
        }

        private async void SendRestartingWebhook()
        {
            if (!RestartWebhookCheckbox.Checked) return;

            await SendWebhookAsync(OnRestartEmbed, "Server Is Preparing For Restart", "The DayZ server is currently preparing for restart.",
                defaultColor: 0xFF0000); // red
        }

        // Accepts "00FF00" or "#00FF00"
        private static int ParseEmbedColor(string text, int fallback)
        {
            bool valid = int.TryParse(text.Trim().TrimStart('#'), System.Globalization.NumberStyles.HexNumber, null, out int color);
            return valid && color >= 0 && color <= 0xFFFFFF ? color : fallback;
        }

        private async Task SendWebhookAsync(EmbedBoxes boxes, string status, string description, int defaultColor)
        {
            if (!EnableWebhookCheckbox.Checked) return;

            string webhookUrl = webhookTextBox.Text.Trim();
            if (WebLink(webhookUrl) == null)
            {
                MessageBox.Show("Invalid webhook URL provided.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                using var client = new HttpClient();
                var content = new StringContent(BuildWebhookMessage(boxes, status, description, defaultColor), Encoding.UTF8, "application/json");
                HttpResponseMessage response = await client.PostAsync(webhookUrl, content);

                if (!response.IsSuccessStatusCode)
                {
                    // Discord says in the reply which part it did not accept
                    string reason = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error sending webhook: {(int)response.StatusCode} {response.StatusCode}\n\n{Shorten(reason, 600)}",
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error sending webhook: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Shorten(string text, int max) => text.Length > max ? text[..max] : text;

        // Null when empty, so that it is left out of the message. The limits are Discord's.
        private static string? MessageText(TextBox box, int max) =>
            string.IsNullOrWhiteSpace(box.Text) ? null : Shorten(box.Text.Trim(), max);

        // Null for anything that is not a web address: Discord refuses the whole message over one bad link
        private static string? WebLink(string text) =>
            Uri.TryCreate(text.Trim(), UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? uri.AbsoluteUri : null;

        private static object? Picture(TextBox box) => WebLink(box.Text) is string url ? new { url } : null;

        private static string BuildWebhookMessage(EmbedBoxes boxes, string status, string description, int defaultColor)
        {
            var fields = new List<object> { new { name = "Status", value = status, inline = true } };
            if (boxes.DisplayTime.Checked)
            {
                fields.Add(new { name = "Server Time", value = DateTime.Now.ToString("HH:mm:ss"), inline = true });
            }

            // The bottom line: text, link, or the text as a link
            string? bottomText = MessageText(boxes.BottomText, 500);
            string? bottomLink = WebLink(boxes.BottomTextUrl.Text);
            string? bottom = bottomText != null && bottomLink != null ? $"[{bottomText}]({bottomLink})" : bottomText ?? bottomLink;
            if (bottom != null)
            {
                // A field needs a name; a zero width space shows as none
                fields.Add(new { name = MessageText(boxes.BottomTitle, 256) ?? "\u200B", value = Shorten(bottom, 1024), inline = false });
            }

            string? serverName = MessageText(boxes.ServerName, 256);

            var payload = new
            {
                username = MessageText(boxes.BotName, 80),
                avatar_url = WebLink(boxes.BotAvatar.Text),
                content = MessageText(boxes.MessagePrior, 2000),
                embeds = new[]
                {
                    new
                    {
                        title = MessageText(boxes.Title, 256),
                        description,
                        url = WebLink(boxes.TitleUrl.Text),
                        color = ParseEmbedColor(boxes.Color.Text, defaultColor),
                        author = serverName == null ? null
                            : new { name = serverName, icon_url = WebLink(boxes.ServerIcon.Text), url = WebLink(boxes.ServerNameUrl.Text) },
                        image = Picture(boxes.ContentImage),
                        thumbnail = Picture(boxes.BigLogo),
                        fields,
                        footer = new { text = "Powered By | DzST | DayZ Server Tool by DaBoiJason" },
                        timestamp = DateTime.UtcNow.ToString("o")
                    }
                }
            };

            return JsonConvert.SerializeObject(payload, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        }
    }
}
