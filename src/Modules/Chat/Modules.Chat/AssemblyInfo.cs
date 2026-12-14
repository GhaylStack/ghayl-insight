using System.Runtime.CompilerServices;
using GhaylInsight.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylInsight.Modules.Chat.ChatModule), 800)]
[assembly: InternalsVisibleTo("Chat.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
