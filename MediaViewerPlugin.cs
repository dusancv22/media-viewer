using System;
using Rhino;
using Rhino.PlugIns;
using System.Drawing;
using MediaViewer.Properties;

namespace MediaViewer
{
    ///<summary>
    /// <para>Every RhinoCommon .rhp assembly must have one and only one PlugIn-derived
    /// class. DO NOT create instances of this class yourself. It is the
    /// responsibility of Rhino to create an instance of this class.</para>
    /// <para>To complete plug-in information, please also see all PlugInDescription
    /// attributes in AssemblyInfo.cs (you might need to click "Project" ->
    /// "Show All Files" to see it in the "Solution Explorer" window).</para>
    ///</summary>
    public class MediaViewerPlugin : Rhino.PlugIns.PlugIn
    {
        public MediaViewerPlugin()
        {
            Instance = this;
        }

        ///<summary>Gets the only instance of the MediaViewerPlugin plug-in.</summary>
        public static MediaViewerPlugin Instance { get; private set; }

        protected override LoadReturnCode OnLoad(ref string errorMessage)
        {
            try
            {
                var panelType = typeof(MediaViewerPanelHost);
                var icon = Properties.Resources.plugin_utility16;
                Rhino.UI.Panels.RegisterPanel(
                    this,
                    panelType,
                    "Media Viewer",
                    icon,
                    Rhino.UI.PanelType.System);
                return LoadReturnCode.Success;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return LoadReturnCode.ErrorShowDialog;
            }
        }

        // You can override methods here to change the plug-in behavior on
        // loading and shut down, add options pages to the Rhino _Option command
        // and maintain plug-in wide options in a document.
    }
}
