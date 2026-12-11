using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Telerik.DigitalExperienceCloud.Client;
using Telerik.Microsoft.Practices.EnterpriseLibrary.Caching;
using Telerik.Microsoft.Practices.EnterpriseLibrary.Caching.Expirations;
using Telerik.Sitefinity.Abstractions;
using Telerik.Sitefinity.DataIntelligenceConnector.Clients;
using Telerik.Sitefinity.DataIntelligenceConnector.Configuration;
using Telerik.Sitefinity.DataIntelligenceConnector.Cookies;
using Telerik.Sitefinity.DataIntelligenceConnector.Managers;
using Telerik.Sitefinity.Services;

namespace SitefinityWebApp.InsightEventExtensions
{
    public class InsightContactService
    {
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
        private static readonly object PropertyNamesLock = new object();

        public InsightContact GetCurrentContact()
        {
            return this.GetContact(this.GetCurrentSubject());
        }

        /// <summary>
        /// Uses the Insight tracking cookie, falling back to the interaction subject when the cookie is empty.
        /// </summary>
        public string GetCurrentSubject()
        {
            var subject = ObjectFactory.Resolve<ICookiesManager>().GetCookieValue();
            return string.IsNullOrWhiteSpace(subject)
                ? ObjectFactory.Resolve<IInteractionManager>().GetInteractionSubject()
                : subject;
        }

        /// <summary>
        /// Gets a contact with Email and case-insensitive, named Properties, or null when Insight returns no contact.
        /// Property definitions are cached per site for five minutes; contacts are retrieved on every call.
        /// </summary>
        public InsightContact GetContact(string subject)
        {
            if (string.IsNullOrWhiteSpace(subject))
            {
                throw new ArgumentException("An Insight contact subject is required.", "subject");
            }

            var config = ObjectFactory.Resolve<IDataIntelligenceConnectorConfigWrapper>();
            var apiKey = config.GetApiKeyForCurrentSite();
            var cache = SystemManager.GetCacheManager(CacheManagerInstance.Global);
            var propertyNamesKey = typeof(InsightContactService).FullName + ":PropertyNames:" + SystemManager.CurrentContext.CurrentSite.Id;

            var clientFactory = ObjectFactory.Resolve<IInsightClientFactory>();
            var client = clientFactory.GetPersonalizationClient(apiKey);
            var context = new PersonalizationContext { ContactProperties = true };

            // Avoid capturing ASP.NET's synchronization context in the synchronous event handler.
            var info = Task.Run(() => client.BuildPersonalizationInfo(config.ApplicationName, subject, context, TimeSpan.FromSeconds(3))).GetAwaiter().GetResult();
            if (info == null)
            {
                return null;
            }

            if (info.HasTimedOut)
            {
                throw new TimeoutException("The Insight contact lookup timed out.");
            }

            var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (info.Properties != null && info.Properties.Count > 0)
            {
                var propertyNames = GetPropertyNames(cache, propertyNamesKey, clientFactory, apiKey);
                foreach (var property in info.Properties)
                {
                    string name;
                    if (!propertyNames.TryGetValue(property.Key, out name))
                    {
                        throw new InvalidOperationException("Insight returned a contact property without a matching property definition: " + property.Key);
                    }

                    properties.Add(name, property.Value);
                }
            }

            return new InsightContact(subject, properties);
        }

        private static IDictionary<Guid, string> GetPropertyNames(ICacheManager cache, string key, IInsightClientFactory clientFactory, string apiKey)
        {
            var propertyNames = cache.GetData(key) as IDictionary<Guid, string>;
            if (propertyNames != null)
            {
                return propertyNames;
            }

            lock (PropertyNamesLock)
            {
                propertyNames = cache.GetData(key) as IDictionary<Guid, string>;
                if (propertyNames != null)
                {
                    return propertyNames;
                }

                var client = clientFactory.GetContactPropertiesClientV3(apiKey);
                var names = new Dictionary<Guid, string>();
                const int pageSize = 100;
                var skip = 0;
                while (true)
                {
                    var options = new LoadOptions { Skip = skip, Take = pageSize };
                    var response = Task.Run(() => client.GetAll(options)).GetAwaiter().GetResult();
                    if (response == null || response.Items == null)
                    {
                        throw new InvalidOperationException("Insight returned an invalid contact property definition response.");
                    }

                    foreach (var property in response.Items)
                    {
                        names.Add(property.Id, property.Name);
                    }

                    skip += response.Items.Length;
                    if (response.Items.Length == 0 || (response.Count.HasValue && skip >= response.Count.Value))
                    {
                        break;
                    }
                }

                cache.Add(key, names, CacheItemPriority.Normal, null, new AbsoluteTime(CacheDuration));
                return names;
            }
        }
    }
}
