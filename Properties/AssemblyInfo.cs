using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Rhino.PlugIns;

// Basic plugin information
[assembly: AssemblyTitle("Media Viewer")]
[assembly: AssemblyDescription("Media Viewer is a plugin for Rhino that allows you to view images and YouTube videos directly within Rhino's interface used as a Rhino panel.")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("How to Rhino")]
[assembly: AssemblyProduct("Media Viewer")]
[assembly: AssemblyCopyright("Copyright © 2024")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]
[assembly: AssemblyVersion("1.0.1")]
[assembly: AssemblyFileVersion("1.0.1")]

// The following GUID is for the ID of the typelib if this project is exposed to COM
// This will also be the Guid of the Rhino plug-in
[assembly: Guid("fc647413-3ed6-42dc-b089-0da35aee59de")]

// Plugin specific information
[assembly: PlugInDescription(DescriptionType.Address, "Belgrade, Serbia")]
[assembly: PlugInDescription(DescriptionType.Country, "Serbia")]
[assembly: PlugInDescription(DescriptionType.Email, "dusan@howtorhino.com")]
[assembly: PlugInDescription(DescriptionType.Phone, "+381-00-000-000")]
[assembly: PlugInDescription(DescriptionType.Organization, "How to Rhino")]
[assembly: PlugInDescription(DescriptionType.UpdateUrl, "https://howtorhino.com")]
[assembly: PlugInDescription(DescriptionType.WebSite, "https://howtorhino.com")]
[assembly: PlugInDescription(DescriptionType.Icon, "MediaViewer.Resources.plugin-utility24.ico")]