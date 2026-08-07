using Rhino;
using Rhino.Commands;

namespace MediaViewer
{
    public class MediaViewerCommand : Command
    {
        public override string EnglishName => "MediaViewer";

        protected override Result RunCommand(RhinoDoc doc, RunMode mode)
        {
            MediaViewerPanelHost.TogglePanel();
            return Result.Success;
        }
    }
}
