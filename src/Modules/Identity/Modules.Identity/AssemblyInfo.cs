using GhaylInsight.Framework.Web.Modules;
using System.Runtime.CompilerServices;

[assembly: GhaylModule(typeof(GhaylInsight.Modules.Identity.IdentityModule), 100)]
[assembly: InternalsVisibleTo("Identity.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]