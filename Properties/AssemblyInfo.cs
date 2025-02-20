using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Rhino.PlugIns;

// The following GUID is for the ID of the typelib if this project is exposed to COM
// This will also be the Guid of the Rhino plug-in
[assembly: Guid("fc647413-3ed6-42dc-b089-0da35aee59de")]

// Basic plugin information
[assembly: AssemblyTitle("MediaViewer")]
[assembly: AssemblyDescription("Image plugin for Rhino that allows you to view images directly within Rhino.")]
[assembly: AssemblyCompany("How to Rhino")]
[assembly: AssemblyProduct("MediaViewer")]
[assembly: AssemblyCopyright("Copyright © 2025")]
// Contact information - Use PlugInDescription for these
[assembly: PlugInDescription(DescriptionType.Address, "Černisevskog 18/7; 11000 Belgrade")]
[assembly: PlugInDescription(DescriptionType.Country, "Serbia")]
[assembly: PlugInDescription(DescriptionType.Email, "dusan@howtorhino.com")]
[assembly: PlugInDescription(DescriptionType.WebSite, "https://howtorhino.com")]