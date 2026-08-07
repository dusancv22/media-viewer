using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using Rhino.PlugIns;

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
        private Icon? panelIcon;

        protected override LoadReturnCode OnLoad(ref string errorMessage)
        {
            try
            {
                var panelType = typeof(MediaViewerPanelHost);
                panelIcon = LoadEmbeddedIcon("MediaViewer.Resources.plugin-utility16.ico");
                Rhino.UI.Panels.RegisterPanel(
                    this,
                    panelType,
                    "Media Viewer",
                    panelIcon,
                    Rhino.UI.PanelType.System);
                return LoadReturnCode.Success;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return LoadReturnCode.ErrorShowDialog;
            }
        }

        private static Icon LoadEmbeddedIcon(string resourceName)
        {
            using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new InvalidOperationException("Embedded plugin icon was not found: " + resourceName);
            }

            using var source = new Icon(stream);
            return (Icon)source.Clone();
        }

    }
}
