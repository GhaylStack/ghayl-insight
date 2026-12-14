using System.Runtime.CompilerServices;
using GhaylInsight.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylInsight.Modules.Notifications.NotificationsModule), 750)]
[assembly: InternalsVisibleTo("Notifications.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
