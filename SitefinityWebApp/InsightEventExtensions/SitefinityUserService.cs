using System;
using Telerik.Sitefinity.Data;
using Telerik.Sitefinity.Security;
using Telerik.Sitefinity.Security.Model;

namespace SitefinityWebApp.InsightEventExtensions
{
    public class SitefinityUserService
    {
        public User GetUser(string userId, string membershipProviderName = null)
        {
            var id = Guid.Parse(userId);
            var manager = UserManager.GetManager(membershipProviderName);
            using (new ElevatedModeRegion(manager))
            {
                return manager.GetUser(id);
            }
        }
    }
}
