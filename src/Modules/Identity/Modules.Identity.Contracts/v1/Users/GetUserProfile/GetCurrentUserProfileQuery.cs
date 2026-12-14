using GhaylInsight.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylInsight.Modules.Identity.Contracts.v1.Users.GetUserProfile;

public sealed record GetCurrentUserProfileQuery(string UserId) : IQuery<UserDto>;