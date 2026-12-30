#nullable enable
using System;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Threading;
using NwApplication = Autodesk.Navisworks.Api.Application;
using NwDocument = Autodesk.Navisworks.Api.Document;

namespace NavisworksConnection.Plugin.Ui
{
    /// <summary>Dock pane content: live status of the connection inside Navisworks.</summary>
    public partial class StatusPanel : UserControl
    {
        private readonly DispatcherTimer _timer;

        public StatusPanel()
        {
            InitializeComponent();
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (sender, args) => Refresh();
            Loaded += (sender, args) =>
            {
                Refresh();
                _timer.Start();
            };
            Unloaded += (sender, args) => _timer.Stop();
        }

        private void Refresh()
        {
            try
            {
                StatusText.Text = ConnectionRuntime.IsRunning ? "Connection: running" : "Connection: stopped";

                NwDocument? doc = NwApplication.ActiveDocument;
                DocumentText.Text = doc == null
                    ? "Document: (none)"
                    : "Document: " + (string.IsNullOrEmpty(doc.Title) ? "(untitled)" : doc.Title);

                string pipe = ConnectionRuntime.PipeName;
                PipeText.Text = "Pipe: " + (string.IsNullOrEmpty(pipe) ? "(not started)" : pipe);
                OperationsText.Text = "Operations served: " + ConnectionRuntime.OperationsServed.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                ConnectionLog.Error("StatusPanel.Refresh", ex);
            }
        }
    }
}
