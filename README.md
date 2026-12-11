# Sitefinity Insight registration tracking extension

This sample extends Sitefinity's server-side Insight tracking for user registrations. It distinguishes a visitor registering themselves from someone registering a guest, so a guest's registration details are not attributed to the person submitting the form in the custom cases.

## How it works

`CustomUserRegisteredTrackingHandler` extends Sitefinity's `UserRegisteredTrackingHandler` and composes interactions as follows:

- **Authenticated submitter:** records `Guest user registered via secured form` for the current subject, using the registered user's email as the interaction value when available (otherwise an empty value). It also records `Invited as guest` for the registered user's ID, with `By: ` followed by the submitter's identity name as the value.
- **Anonymous submitter with a matching Insight contact email:** records `Guest user registered` for the current subject, using the registered user's email as the interaction value when available (otherwise an empty value). It also records `Invited as guest` for the registered user's ID, with `By: ` followed by the contact email as the value.
- **Other anonymous submitters:** delegates to the default Sitefinity handler.

`InsightContactService` resolves the current subject from the Insight tracking cookie, falling back to Sitefinity's interaction subject. It retrieves the Insight contact's email and named properties on each call. Only property definitions are cached, shared across visitors to the same site, for five minutes. `InsightContact` exposes the subject, email, and remaining properties.

`SitefinityUserService` retrieves a Sitefinity user by ID using the built-in `UserManager` inside an `ElevatedModeRegion`, which restores the manager's previous permissions when the lookup finishes, including on failure. Before choosing a registration path, the handler passes `userRegisterIdSubject` and the registration event's membership provider to this service and uses the returned user's email as the registration interaction's value when available. The lookup does not change interaction labels or subjects; invalid IDs and lookup failures propagate to the caller, including for registrations that would otherwise use the default handler.

## Setup and customization

1. Connect the site to Sitefinity Insight and ensure server-side tracking is configured. The sample project targets .NET Framework 4.8 and references the Sitefinity Insight connector and client libraries.
2. Copy the four files from `SitefinityWebApp\InsightEventExtensions` into your Sitefinity web project and include them in the project if necessary. Change the namespace in all four files to match your project; if you do, also update the handler registration in step 5 to use that namespace.
3. In `CustomUserRegisteredTrackingHandler.cs`, replace the example `companyDomains` value (`@admin.com`) with the email-domain strings appropriate for your organization. The sample uses a case-sensitive substring check, not an exact email-domain or authorization check; adapt the matching logic to your requirements before relying on it.
4. Adjust `guestRegisteredPredicate`, `invitedPredicate`, and `invitedBy` if you want different interaction labels or values in Insight. Also review the ` via secured form` suffix for authenticated registrations.
5. In the connector's `serverHandlers` configuration, disable the default registration handler and add the custom handler. For example, within `App_Data\Sitefinity\Configuration\DigitalExperienceCloudConnectorConfig.config`:

   ```xml
   <serverHandlers>
	 <add enabled="False" handlerType="Telerik.Sitefinity.DataIntelligenceConnector.EventHandlers.UserRegisteredTrackingHandler" config:flags="1" />
	 <add title="UserRegisteredTrackingLabel" group="UserGroup" handlerType="SitefinityWebApp.InsightEventExtensions.CustomUserRegisteredTrackingHandler" />
   </serverHandlers>
   ```

   If you changed the namespace, replace `SitefinityWebApp.InsightEventExtensions` in the custom handler's `handlerType` with your namespace. The `config` namespace is declared on the configuration document's root element. Preserve the site's other connector settings and handlers, and do not copy connection credentials from another environment.
6. Build and deploy the project, then verify authenticated guest registration, anonymous registration with a matching contact email, and the default anonymous registration path in Insight.

For more details, see [Track data server-side](https://www.progress.com/documentation/sitefinity-cms/insight/track-data-server-side) and [Insight tracking strategies](https://www.progress.com/documentation/sitefinity-cms/insight/tracking-strategies).
