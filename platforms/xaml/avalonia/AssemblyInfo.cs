using System.Runtime.CompilerServices;
using Avalonia.Metadata;

// One prefix for everything: xmlns:vs="urn:vaporsoft".
[assembly: XmlnsDefinition("urn:vaporsoft", "Vaporsoft")]
[assembly: XmlnsPrefix("urn:vaporsoft", "vs")]
[assembly: InternalsVisibleTo("Tests")]
