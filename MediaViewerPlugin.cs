using System;
using System.Reflection;
using Rhino.PlugIns;

namespace MediaViewer
{
    /// <summary>
    /// Rhino creates and owns the single plug-in instance for this assembly.
    /// </summary>
    public class MediaViewerPlugin : Rhino.PlugIns.PlugIn
    {
        protected override LoadReturnCode OnLoad(ref string errorMessage)
        {
            try
            {
                Rhino.UI.Panels.RegisterPanel(
                    this,
                    typeof(MediaViewerPanelHost),
                    "Media Viewer",
                    Assembly.GetExecutingAssembly(),
                    "MediaViewer.Resources.plugin-utility16.ico",
                    Rhino.UI.PanelType.System);
                return LoadReturnCode.Success;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return LoadReturnCode.ErrorShowDialog;
            }
        }
    }
}
