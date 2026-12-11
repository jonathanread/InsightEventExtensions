using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SitefinityWebApp.InsightEventExtensions
{
    public sealed class InsightContact
    {
        internal InsightContact(string subject, IDictionary<string, string> properties)
        {
            this.Subject = subject;

            var otherProperties = new Dictionary<string, string>(properties, StringComparer.OrdinalIgnoreCase);
            string email;
            if (otherProperties.TryGetValue("Email", out email))
            {
                this.Email = email;
                otherProperties.Remove("Email");
            }

            this.Properties = new ReadOnlyDictionary<string, string>(otherProperties);
        }

        public string Subject { get; private set; }

        public string Email { get; private set; }

        public IReadOnlyDictionary<string, string> Properties { get; private set; }
    }
}
