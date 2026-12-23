using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Vsky.Api.Extensions;
using Vsky.Models;
using Vsky.Services.Authorization;

namespace Vsky.Api.Authorization
{
    /// <summary>
    /// Requires the /user-management permission in the active site, whatever the user's role. Like the
    /// admin attributes it enforces itself in every authorization mode. System Super Admins always pass.
    /// The action still has to check the target site and user (see AdminAccess).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RequireUserManagementAttribute : Attribute, IAsyncAuthorizationFilter, IEndpointTierAttribute
    {
        public RequireUserManagementAttribute(AccessLevel level = AccessLevel.Manage)
        {
            Level = level;
        }

        public AccessLevel Level { get; }

        /// <summary>Also accepts the Sites menu, for the read-only user list of the Sites screen.</summary>
        public bool AllowSites { get; set; }

        public EndpointTier Tier => EndpointTier.Admin;

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (context.HttpContext.User?.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var services = context.HttpContext.RequestServices;
            var userId = context.HttpContext.User.GetLoggedInUserId<string>();

            if (await services.GetRequiredService<AdminAccess>().IsSystemAdminAsync(userId))
                return;

            var snapshot = await services.GetRequiredService<IPermissionService>()
                .GetSnapshotAsync(userId, services.GetRequiredService<GlobalVariable>().SiteId);

            var links = AllowSites
                ? new[] { MenuLinks.UserManagement, MenuLinks.Sites }
                : new[] { MenuLinks.UserManagement };

            if (!snapshot.IsSiteMember || !snapshot.Allows(links, Level))
                context.Result = AdminDenied.Result();
        }
    }
}
