using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using WinBGMuter.Config;
using WinBGMuter.Media;
using WinBGMuter.Policy;

namespace WinBGMuter
{
    public partial class MainForm
    {
        private bool _ignoredSourcesDialogOpen;

        private void ShowIgnoredAudioSources()
        {
            if (_ignoredSourcesDialogOpen) return;
            _ignoredSourcesDialogOpen = true;
            try
            {
                using var dialog = new Form
                {
                    Text = "Ignore as audio source", StartPosition = FormStartPosition.CenterScreen,
                    ClientSize = new Size(640, 390), MinimumSize = new Size(480, 320),
                    AutoScaleMode = AutoScaleMode.Dpi, ShowInTaskbar = false
                };
                var layout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10)
                };
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                var explanation = new Label
                {
                    Text = "Check transport apps that must not pause background music. Start the streamer and click Refresh. This does not change Never Mute.",
                    AutoSize = true, MaximumSize = new Size(580, 0)
                };
                var list = new CheckedListBox
                {
                    Dock = DockStyle.Fill, CheckOnClick = true, HorizontalScrollbar = true, IntegralHeight = false
                };
                var status = new Label { AutoSize = true, Text = "Loading Windows media sessions…" };
                var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
                var refresh = new Button { Text = "Refresh", AutoSize = true };
                var save = new Button { Text = "Apply", AutoSize = true, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
                buttons.Controls.AddRange(new Control[] { refresh, save, cancel });
                layout.Controls.Add(explanation, 0, 0);
                layout.Controls.Add(list, 0, 1);
                layout.Controls.Add(status, 0, 2);
                layout.Controls.Add(buttons, 0, 3);
                dialog.Controls.Add(layout);
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                foreach (var id in AudioSourcePolicy.Parse(Properties.Settings.Default.IgnoredAudioSources).OrderBy(x => x))
                    list.Items.Add(id, true);

                async Task RefreshAsync()
                {
                    refresh.Enabled = false;
                    save.Enabled = false;
                    try
                    {
                        var sessions = await new GsmtcMediaController().ListSessionsAsync();
                        if (dialog.IsDisposed || dialog.Disposing) return;
                        var selected = list.CheckedItems.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
                        var live = sessions.Select(AudioSourcePolicy.GetIdentity).OfType<string>()
                            .ToHashSet(StringComparer.OrdinalIgnoreCase);
                        var all = live.Concat(selected).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToArray();
                        list.BeginUpdate();
                        try
                        {
                            list.Items.Clear();
                            foreach (var id in all) list.Items.Add(id, selected.Contains(id));
                        }
                        finally { list.EndUpdate(); }
                        status.Text = $"{live.Count} current Windows media source(s). Checked saved entries are retained.";
                    }
                    catch (Exception ex)
                    {
                        if (!dialog.IsDisposed && !dialog.Disposing)
                            status.Text = "Could not list media sources: " + ex.Message;
                    }
                    finally
                    {
                        if (!dialog.IsDisposed && !dialog.Disposing)
                        {
                            refresh.Enabled = true;
                            save.Enabled = true;
                        }
                    }
                }
                refresh.Click += async (s, e) => await RefreshAsync();
                dialog.Shown += async (s, e) => await RefreshAsync();

                if (dialog.ShowDialog() != DialogResult.OK) return;
                var value = string.Join("\n", list.CheckedItems.Cast<string>());
                Properties.Settings.Default.IgnoredAudioSources = value;
                if (_appController != null) _appController.IgnoredAudioSources = value;
                SettingsFileStore.Save();
                LoggingEngine.LogLine("[AutoPlay] Ignored audio sources updated", category: LoggingEngine.LogCategory.MediaControl);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Audio source settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { _ignoredSourcesDialogOpen = false; }
        }
    }
}
